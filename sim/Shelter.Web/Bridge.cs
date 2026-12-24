using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices.JavaScript;
using Shelter.Logic.Colony;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;

/// <summary>
/// The adapter between the browser and the simulation.
/// Strings in, JSON out, NO RULES: anything that decides something
/// belongs in Shelter.Logic, where it is tested. Commands return "" or why not.
/// </summary>
public static partial class Bridge
{
    private static GameSession _game;
    private static List<TripReport> _lastTrips = new List<TripReport>();

    private static MarsColony Colony => _game.Colony;

    public static void Main() { }

    // ------------------------------------------------------------- lifecycle ---

    [JSExport]
    public static string Sites() => JsonText.Build(LandingSiteWriter.WriteAll);

    [JSExport]
    public static void New(string siteId, int seed) => Open(GameSession.Start(siteId, seed));

    [JSExport]
    public static string Save() => _game == null ? "" : _game.ToSave();

    [JSExport]
    public static void Load(string json) => Open(GameSession.FromSave(json));

    /// <summary>The last trip belonged to the game before this one.</summary>
    private static void Open(GameSession game)
    {
        _game = game;
        _lastTrips.Clear();
    }

    /// <summary>Everything the screen shows.</summary>
    [JSExport]
    public static string State() => JsonText.Build(json => StateWriter.Write(json, Colony));

    /// <summary>One sol goes by. Answers with what happened.</summary>
    [JSExport]
    public static string Tick()
    {
        List<ResourceKind> wellStocked = ResourcePool.AllKinds.Where(kind => Colony.Resources.AmountOf(kind) > 0.5).ToList();
        _game.Fight = null;
        TickReport report = Colony.Tick();

        EventLog events = new EventLog();
        events.AddSol(Colony, report, wellStocked);
        _lastTrips = report.TripsHome.Select(outcome => new TripReport(outcome)).ToList();
        foreach (TripReport trip in _lastTrips) events.AddTrip(trip);
        events.AddScan(Colony.RoutineScan());
        return events.ToJson();
    }

    // -------------------------------------------------------------- building ---

    [JSExport]
    public static string Build(int type, int tier) => BuildOrders.Build(_game, (ModuleType)type, tier);

    [JSExport]
    public static string Upgrade(string moduleId) => BuildOrders.Upgrade(_game, moduleId);

    [JSExport]
    public static string Outpost(string siteId, string name) => BuildOrders.Outpost(_game, siteId, name);

    [JSExport]
    public static string BuildHumanoid() => BuildOrders.Humanoid(Colony);

    /// <summary>Pays extra to have it done in two sols.</summary>
    [JSExport]
    public static string Rush(string projectId) => BuildOrders.Rush(Colony, projectId);

    [JSExport]
    public static string UpgradeVehicle() => BuildOrders.UpgradeVehicle(Colony);

    // ---------------------------------------------------------------- people ---

    [JSExport]
    public static string Order(string crewId, int order)
        => Phrases.Sentence(Colony.GiveOrder(crewId, (StandingOrder)order));

    /// <summary>Puts somebody on a particular building's roster, by hand.</summary>
    [JSExport]
    public static string Post(string crewId, string moduleId) => CrewOrders.Post(Colony, crewId, moduleId);

    /// <summary>Everybody goes where they are needed now, whoever was placed by hand too.</summary>
    [JSExport]
    public static string FillEveryPlace() => Phrases.Sentence(Colony.FillEveryPlace());

    /// <summary>Sends somebody to work at one of our mines.</summary>
    [JSExport]
    public static string WorkAt(string crewId, string outpostId) => CrewOrders.WorkAt(Colony, crewId, outpostId);

    /// <summary>Better gear or a hard week for one person. Empty, or why not.</summary>
    [JSExport]
    public static string Kit(string crewId, string what) => CrewOrders.Kit(Colony, crewId, what);

    [JSExport]
    public static string BringHome(string crewId) => Phrases.Sentence(Colony.BringHome(crewId));

    [JSExport]
    public static string StandDown(string crewId) => Phrases.Sentence(Colony.StandDown(crewId));

    // ----------------------------------------------------------- expeditions ---

    [JSExport]
    public static string Launch(string siteId, string crewCsv, string guardCsv)
        => CrewOrders.Launch(Colony, siteId, Arguments.Ids(crewCsv), Arguments.Ids(guardCsv));

    /// <summary>What a team would bring to a trip, before it is sent.</summary>
    [JSExport]
    public static string TeamWorth(string crewCsv, string guardCsv)
        => JsonText.Build(json => TripWriter.WriteTeamWorth(json, KnownCrew(crewCsv), KnownCrew(guardCsv)));

    [JSExport]
    public static string PlanTrip(string siteId, string crewCsv, string guardCsv)
    {
        List<string> guards = KnownCrew(guardCsv).Select(c => c.Id).ToList();
        List<string> everyone = KnownCrew(crewCsv).Select(c => c.Id).Union(guards).ToList();
        return JsonText.Build(json => TripWriter.WritePlan(json, Colony.PlanTrip(siteId, everyone, guards.Count)));
    }

    /// <summary>What the teams that came home this sol brought, for the card the player reads.</summary>
    [JSExport]
    public static string LastTrips() => JsonText.Build(json => TripWriter.WriteLast(json, _lastTrips));

    [JSExport]
    public static string RecallTrip(string siteId) => Phrases.Sentence(Colony.RecallTrip(siteId));

    // ---------------------------------------------------------------- flying ---

    [JSExport]
    public static string TakeOff() => Phrases.Sentence(Colony.TakeOff());

    /// <summary>Where the drone is now, dt seconds later. Answers with its state and anything that came into view.</summary>
    [JSExport]
    public static string Fly(double dt, double x, double y, double push)
    {
        List<News> seen = Colony.Fly(dt, x, y, push);
        return JsonText.Build(json => FlightWriter.WriteFlight(json, Colony, seen));
    }

    /// <summary>A shot of the drone came down. Answers like Fly, with what it did in place of what came into view.</summary>
    [JSExport]
    public static string Strike(string colonyId, int attackers, int defenders, string building, bool isMissile)
    {
        List<News> news = Colony.Strike(colonyId, attackers, defenders, building, isMissile);
        return JsonText.Build(json => FlightWriter.WriteFlight(json, Colony, news));
    }

    /// <summary>Everything out there, found or not. Only for drawing it under a flying drone.</summary>
    [JSExport]
    public static string Below() => JsonText.Build(json => FlightWriter.WriteGround(json, Colony));

    /// <summary>Marks this ground for a second base. Empty when it cannot go here.</summary>
    [JSExport]
    public static string Tag(double x, double y, double rough) => Colony.Tag(x, y, rough) ?? "";

    /// <summary>True when the drone made it back.</summary>
    [JSExport]
    public static bool Land() => Colony.Land();

    [JSExport]
    public static string SendDrone(string targetId) => Phrases.Sentence(Colony.SendDrone(targetId));

    // -------------------------------------------------------------- outposts ---

    [JSExport]
    public static string SendHelp(string outpostId, string crewCsv)
        => Phrases.Sentence(Colony.SendHelp(outpostId, Arguments.Ids(crewCsv)));

    /// <summary>On sends the best free guard there. Off calls everybody guarding it home.</summary>
    [JSExport]
    public static string GuardOutpost(string id, bool on)
        => Phrases.Sentence(on ? Colony.GuardOutpost(id) : Colony.LeaveOutpost(id));

    /// <summary>Sends this guard to that outpost, also straight from another one.</summary>
    [JSExport]
    public static string SendGuard(string crewId, string outpostId)
        => Phrases.Sentence(Colony.SendGuard(crewId, outpostId));

    /// <summary>This guard leaves their outpost and guards the base again.</summary>
    [JSExport]
    public static string CallGuardHome(string crewId) => Phrases.Sentence(Colony.CallGuardHome(crewId));

    // ---------------------------------------------------------------- rivals ---

    [JSExport]
    public static string Forecast(string rivalId, int kind, string crewCsv, string building)
    {
        MissionKind mission = (MissionKind)kind;
        List<string> team = Arguments.Ids(crewCsv);
        MissionForecast forecast = Colony.Forecast(rivalId, mission, team, building);
        return JsonText.Build(json => RivalWriter.WriteForecast(json, forecast, mission, team.Count));
    }

    [JSExport]
    public static string SendMission(string rivalId, int kind, string crewCsv, string building)
        => Phrases.Sentence(Colony.SendMission(rivalId, (MissionKind)kind, Arguments.Ids(crewCsv), building));

    /// <summary>Answers with what came of it.</summary>
    [JSExport]
    public static string Prisoner(int fate) => Phrases.Sentence(Colony.DecidePrisoner((PrisonerFate)fate));

    [JSExport]
    public static string Ransom() => Phrases.Sentence(Colony.Ransom());

    [JSExport]
    public static string Trade(string rivalId, int offer) => Phrases.Sentence(Colony.Trade(rivalId, offer));

    [JSExport]
    public static string AskForHelp(string rivalId, bool soldiers)
        => Phrases.Sentence(Colony.AskForHelp(rivalId, soldiers));

    [JSExport]
    public static string SendDiplomat(string rivalId, string crewId) =>
        Phrases.Sentence(Colony.SendDiplomat(rivalId, crewId));

    [JSExport]
    public static string AcceptTerms(string rivalId) => Phrases.Sentence(Colony.AcceptTerms(rivalId));

    [JSExport]
    public static string Gift(string rivalId) => Phrases.Sentence(Colony.Gift(rivalId));

    [JSExport]
    public static string BuyLuxury(string rivalId, string id) => Phrases.Sentence(Colony.BuyLuxury(rivalId, id));

    [JSExport]
    public static string SwapLuxury(string rivalId, string yours, string theirs) =>
        Phrases.Sentence(Colony.SwapLuxury(rivalId, yours, theirs));

    [JSExport]
    public static string SendLuxury(string rivalId, string item) => Phrases.Sentence(Colony.SendLuxury(rivalId, item));

    [JSExport]
    public static string SellLuxury(string rivalId, string item) => Phrases.Sentence(Colony.SellLuxury(rivalId, item));

    [JSExport]
    public static string ShareWithPeople(string item) => Phrases.Sentence(Colony.ShareWithPeople(item));

    [JSExport]
    public static string HuntGang(string gangId, string crewIds) => Phrases.Sentence(Colony.HuntGang(gangId, Arguments.Ids(crewIds)));

    [JSExport]
    public static double HuntOdds(string gangId, string crewIds) =>
        Colony.GangById(gangId) is { } gang ? Colony.HuntOdds(gang, Arguments.Ids(crewIds)) : 0.0;

    [JSExport]
    public static string StartManhunt(string gangId, string crewId, double budget) =>
        Phrases.Sentence(Colony.StartManhunt(gangId, crewId, budget));

    [JSExport]
    public static string AddToHunt(string gangId, double amount) => Phrases.Sentence(Colony.AddToHunt(gangId, amount));

    [JSExport]
    public static string CallHunterHome(string gangId) => Phrases.Sentence(Colony.CallHunterHome(gangId));

    [JSExport]
    public static string EndManhunt(string gangId, int verdict) => Phrases.Sentence(Colony.EndManhunt(gangId, (Verdict)verdict));

    [JSExport]
    public static string PayGangInGold(string gangId, string item) => Phrases.Sentence(Colony.PayGangInGold(gangId, item));

    /// <summary>Puts something up at a colony you took over.</summary>
    [JSExport]
    public static string BuildAt(string outpostId, string what) => Phrases.Sentence(Colony.BuildAt(outpostId, what));

    [JSExport]
    public static string GiveGun(string crewId, string item) => Phrases.Sentence(Colony.GiveGun(crewId, item));

    [JSExport]
    public static string TakeGun(string crewId) => Phrases.Sentence(Colony.TakeGun(crewId));

    [JSExport]
    public static string PayGang(string gangId) => Phrases.Sentence(Colony.PayGang(gangId));

    [JSExport]
    public static string FinishShootout(string gangId, string shooterId, int down, bool isShooterHurt)
    {
        TickReport report = new TickReport();
        Colony.FinishShootout(gangId, shooterId, down, isShooterHurt, report);
        EventLog events = new EventLog();
        events.AddRaid(report);
        return events.ToJson();
    }

    [JSExport]
    public static string PostBounty(string gangId) => Phrases.Sentence(Colony.PostBounty(gangId));

    [JSExport]
    public static string OfferHome(string gangId) => Phrases.Sentence(Colony.OfferHome(gangId));

    [JSExport]
    public static string ShareDiscovery(string rivalId, int science) =>
        Phrases.Sentence(Colony.ShareDiscovery(rivalId, (Science)science));

    [JSExport]
    public static string SendPerson(string rivalId, string crewId) =>
        Phrases.Sentence(Colony.SendPerson(rivalId, crewId));

    [JSExport]
    public static string Engrave(string item) => Phrases.Sentence(Colony.Engrave(item));

    [JSExport]
    public static string MakeKeepsake(string id) => Phrases.Sentence(Colony.MakeKeepsake(id));

    [JSExport]
    public static string SendNeed(string rivalId) => Phrases.Sentence(Colony.SendWhatTheyNeed(rivalId));

    [JSExport]
    public static string Propose(string rivalId) => Phrases.Sentence(Colony.Propose(rivalId));

    [JSExport]
    public static string LetThemJoin(string rivalId) => Phrases.Sentence(Colony.LetThemJoin(rivalId));

    [JSExport]
    public static string InviteColony() => Phrases.Sentence(Colony.InviteColony());

    [JSExport]
    public static string Bid(string rivalId, int size) => Phrases.Sentence(Colony.Bid(rivalId, size));

    [JSExport]
    public static string AskToSell(string rivalId, string crewId) =>
        Phrases.Sentence(Colony.AskToSell(rivalId, crewId));

    [JSExport]
    public static string Buy(string rivalId) => Phrases.Sentence(Colony.Buy(rivalId));

    [JSExport]
    public static string DeclareWar(string rivalId) => Phrases.Sentence(Colony.DeclareWar(rivalId));

    // ------------------------------------------------------------- the city ---

    /// <summary>share is a quarter, a half or three quarters.</summary>
    [JSExport]
    public static string FoundCity(bool isHalfway, double share) => Phrases.Sentence(Colony.FoundCity(isHalfway, share));

    [JSExport]
    public static string BuildInCity(string name) => Phrases.Sentence(Colony.BuildInCity(name));

    [JSExport]
    public static string BuyInCity(string item) => Phrases.Sentence(Colony.BuyInCity(item));

    [JSExport]
    public static string SellInCity(string item) => Phrases.Sentence(Colony.SellInCity(item));

    [JSExport]
    public static string SellLoad(int kind) => Phrases.Sentence(Colony.SellLoad((ResourceKind)kind));

    [JSExport]
    public static string HireInCity() => Phrases.Sentence(Colony.Hire());

    [JSExport]
    public static string BuyRumour() => Phrases.Sentence(Colony.BuyRumour());

    [JSExport]
    public static string BuyClunker(string id) => Phrases.Sentence(Colony.BuyClunker(id));

    [JSExport]
    public static string FixClunker(string id) => Phrases.Sentence(Colony.FixClunker(id));

    [JSExport]
    public static string BreakUpClunker(string id) => Phrases.Sentence(Colony.BreakUpClunker(id));

    [JSExport]
    public static string SitDown() => Phrases.Sentence(Colony.SitDown());

    [JSExport]
    public static string DealCards(double bet) => Phrases.Sentence(Colony.DealCards(bet));

    /// <summary>move is hit, stand, double, split, insure or decline.</summary>
    [JSExport]
    public static string PlayCards(string move) => Phrases.Sentence(Colony.PlayCards(move));

    [JSExport]
    public static string Table() => JsonText.Build(json => CityWriter.WriteTable(json, Colony));

    // ----------------------------------------------------------------- raids ---

    /// <summary>
    /// ground is id,x,z,radius joined by semicolons: only the screen knows where things stand.
    /// A turret adds how far it sees each way, split by bars.
    /// </summary>
    [JSExport]
    public static string RaidBegin(string ground)
    {
        if (Colony.PendingRaid == null) return "null";
        _game.Fight = Colony.BeginRaid(Arguments.Structures(ground));
        return FightJson();
    }

    [JSExport]
    public static bool RaidJoin(string crewId, double x, double z)
    {
        CrewMember member = Colony.CrewById(crewId);
        if (_game.Fight == null || member == null || !Colony.Defenders().Contains(member)) return false;
        _game.Fight.Join(Colony.FighterFor(member, x, z));
        return true;
    }

    /// <summary>where is id,x,z joined by semicolons. An x of "gone" means they got away.</summary>
    [JSExport]
    public static string RaidStep(double dt, string where)
    {
        if (_game.Fight == null) return "null";
        Arguments.MoveFighters(_game.Fight, where);
        _game.Fight.Step(dt);
        return FightJson();
    }

    [JSExport]
    public static string RaidEnd()
    {
        if (_game.Fight == null) return "[]";
        TickReport report = new TickReport();
        Colony.ResolveRaid(_game.Fight, report);
        _game.Fight = null;

        EventLog events = new EventLog();
        events.AddRaid(report);
        return events.ToJson();
    }

    // ------------------------------------------------------------- test mode ---

    [JSExport]
    public static void SetTesting(bool on) => Colony.SetTesting(on);

    /// <summary>Makes something happen now. Answers with what to say about it.</summary>
    [JSExport]
    public static string Cheat(string what) => Colony.Cheat(what) ?? "";

    // --------------------------------------------------------------- helpers ---

    private static string FightJson() => JsonText.Build(json => RaidWriter.WriteFight(json, _game.Fight));

    /// <summary>The people behind the ids, leaving out ids nobody answers to.</summary>
    private static List<CrewMember> KnownCrew(string csv)
        => Arguments.Ids(csv).Select(Colony.CrewById).Where(member => member != null).ToList();
}
