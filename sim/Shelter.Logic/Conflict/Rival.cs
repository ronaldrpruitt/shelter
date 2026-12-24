using Shelter.Logic.Colony;

namespace Shelter.Logic.Conflict
{
    /// <summary>
    /// Another settlement that wants your ground. Six numbers, not a simulated colony:
    /// the player sees what it does, never how it lives. See GAME-PLAN.md, "The rival".
    /// </summary>
    public sealed partial class Rival
    {
        public Rival(string id, string name, double angle) { Id = id; Name = name; Angle = angle; }

        public string Id { get; }
        public string Name { get; }

        /// <summary>Direction from the base in radians. It is where they come from.</summary>
        public double Angle { get; }

        /// <summary>How far from you, where the edge of the map is 1.</summary>
        public double Distance { get; internal set; } = Near;
        public const double Near = 0.64, Far = 0.84;

        /// <summary>They come down partway through the game, rather than having been here all along.</summary>
        public bool Lands { get; internal set; }

        /// <summary>They hate you, and refuse to talk until a war has cost them enough.</summary>
        public bool Grudge { get; internal set; }

        /// <summary>The sol they find out you are here. Zero once they have.</summary>
        public int MeetSol { get; internal set; }

        /// <summary>Soldiers they can field. Zero means they have packed up and gone.</summary>
        public int Strength { get; internal set; } = 6;

        /// <summary>0..100. How sure they are that you are behind their bad luck.</summary>
        public double Alert { get; internal set; }

        /// <summary>
        /// 0..4: what your spies have worked out, for good. 1 how many live there, 2 how many can
        /// fight, 3 what they have built, 4 where they are weak. Each one helps every later job.
        /// </summary>
        public int Intel { get; internal set; }
        public const int FullIntel = 4;

        /// <summary>Everybody there, soldiers included.</summary>
        public int People { get { return PeopleWith(Strength); } }
        public static int PeopleWith(int strength) { return strength <= 0 ? 0 : 9 + strength * 2; }

        /// <summary>What stands there. It follows from how strong they are, so it changes as they do.</summary>
        public System.Collections.Generic.IEnumerable<string> Buildings { get { return RivalBase.BuildingsWith(Strength); } }

        /// <summary>Wrecked buildings, and the sols of work until each is repaired.</summary>
        public System.Collections.Generic.Dictionary<string, int> Down { get; internal set; } =
            new System.Collections.Generic.Dictionary<string, int>();

        /// <summary>Sols of weapons research that went up in smoke.</summary>
        public int ResearchLost { get; internal set; }

        /// <summary>First sol your picture of them goes stale.</summary>
        public int KnownUntilSol { get; internal set; }

        /// <summary>How strong they were when you last had a clear picture, and when that was.</summary>
        public int SeenStrength { get; internal set; }
        public int SeenSol { get; internal set; }

        /// <summary>The most soldiers they have ever had. What is missing from it is how badly they have been beaten.</summary>
        public int Peak { get; internal set; }
        public double Losses { get { return Peak <= 0 ? 0.0 : System.Math.Max(0.0, 1.0 - (double)Strength / Peak); } }

        /// <summary>First sol they will listen to another offer.</summary>
        public int NextOfferSol { get; internal set; }

        /// <summary>The last sol they let it be known they have had enough.</summary>
        public int WearySol { get; internal set; }

        /// <summary>0..100. How badly their own people want them gone.</summary>
        public double Unrest { get; internal set; }

        /// <summary>Fighting in their own streets until this sol.</summary>
        public int RevoltUntilSol { get; internal set; }

        /// <summary>Your spy got at their weapons: the next raid is smaller and worse armed.</summary>
        public bool Disarmed { get; internal set; }

        /// <summary>-100 enemies .. 100 friends.</summary>
        public double Relation { get; internal set; }
        public Treaty Treaty { get; internal set; }
        public int TreatyEndSol { get; internal set; }
        public int NextTradeSol { get; internal set; }

        /// <summary>Their soldiers are staying at your base until this sol.</summary>
        public int LentUntilSol { get; internal set; }
        public int NextHelpSol { get; internal set; }

        /// <summary>How many of them there are. They are not at home meanwhile, so they are taken off the strength.</summary>
        public int LentMen { get; internal set; }

        /// <summary>Favours they did you that you have not answered.</summary>
        public int Owed { get; internal set; }

        /// <summary>0..100: how full their store is. Thieves and friends both empty it.</summary>
        public double Stores { get; internal set; } = 100.0;

        /// <summary>Terms you met. A kept deal or two opens regular trade.</summary>
        public int Deals { get; internal set; }

        /// <summary>You have a trade agreement.</summary>
        public bool Trading { get; internal set; }
        /// <summary>Trade partners and friends do not rob you or shoot at you.</summary>
        public bool HasAgreement { get { return Trading || Treaty != Treaty.None; } }

        /// <summary>How many convoys it has brought.</summary>
        public int Trades { get; internal set; }
        public int LastTradeSol { get; internal set; }

        /// <summary>Who started it. Above zero you did them wrong, below zero they did you wrong.</summary>
        public double Blame { get; internal set; }

        /// <summary>What they told your diplomat they want, or null.</summary>
        public Terms Terms { get; internal set; }

        /// <summary>Presents since they last needed something. Each one means less.</summary>
        public int Gifts { get; internal set; }
        public int NextGiftSol { get; internal set; }

        /// <summary>Counts their leaders, from 1. A new one is somebody else.</summary>
        public int Leader { get; internal set; }
        public Character Character { get; internal set; }

        /// <summary>Their leader promised to hear your diplomat out until then.</summary>
        public int ListensUntilSol { get; internal set; }

        /// <summary>What they would sell their colony for, once your diplomat has asked. Zero when they have not said.</summary>
        public double AskingPrice { get; internal set; }
        public int PriceUntilSol { get; internal set; }
        public bool HasHaggled { get; internal set; }
        public int NextSaleSol { get; internal set; }

        /// <summary>What the diplomat on the way to them is going to talk about.</summary>
        internal bool TalksAreAboutSale;

        /// <summary>First sol you may ask them again to join you.</summary>
        public int NextUnionSol { get; internal set; }

        /// <summary>They asked to join you, and wait for an answer until then.</summary>
        public int PleaUntilSol { get; internal set; }

        /// <summary>They look for somebody to take them in until then. 0 when they do not.</summary>
        public int BidsUntilSol { get; internal set; }

        /// <summary>Materials you set aside for them, or 0.</summary>
        public double YourBid { get; internal set; }

        /// <summary>What they have asked for, how much, and until when. Nothing when the amount is zero.</summary>
        public int NeedKind { get; internal set; }
        public double NeedAmount { get; internal set; }
        public int NeedUntilSol { get; internal set; }
        public int NextNeedSol { get; internal set; }

        /// <summary>Your people have stood beside theirs. Without it there is no alliance.</summary>
        public bool Stood { get; internal set; }

        /// <summary>Under attack until this sol, and asking for help. Zero when they are not.</summary>
        public int DistressUntilSol { get; internal set; }
        /// <summary>Id of whoever is attacking them, while they ask for help.</summary>
        public string AttackedBy { get; internal set; }
        /// <summary>Times you helped them and got nothing back yet.</summary>
        public int Unreturned { get; internal set; }
        /// <summary>When they send something to thank you, or 0.</summary>
        public int ThanksSol { get; internal set; }
        public bool ThanksForLives { get; internal set; }
        /// <summary>How many of the attackers our drones have stopped.</summary>
        public int BesiegersDown { get; internal set; }

        /// <summary>Until then a drone that attacks finds them waiting.</summary>
        public int ReadyUntilSol { get; internal set; }

        /// <summary>Soldiers a drone can still hit before the rest are in cover.</summary>
        internal int InTheOpen { get; set; }

        /// <summary>
        /// True once they hate you enough to risk their own people. Only then do raids come: an attack
        /// costs them soldiers and invites one back, so nobody does it lightly (played, 2026-12-22).
        /// </summary>
        public bool AtWar { get; internal set; }

        public int NextRaidSol { get; internal set; }
        public int RaidsSent { get; internal set; }

        public Nature Nature { get { return ColonyRoster.NatureOf(Id); } }

        public bool Beaten { get { return Strength <= 0; } }
    }

    /// <summary>The three neighbours in every game, by the names saves know them by.</summary>
    public static class RivalIds
    {
        public const string Vostok = "vostok";
        public const string Tianlong = "tianlong";
        public const string Aurora = "aurora";
    }

    /// <summary>What there is to sign next with a neighbour.</summary>
    public enum LadderStep { None = 0, Trade = 1, Peace = 2, Alliance = 3, Union = 4 }

    public enum Treaty { None = 0, Peace = 1, Allied = 2 }

    /// <summary>Station and Night are no longer handed out; old saves may still have people coming home from one.</summary>
    public enum MissionKind
    {
        Scout = 0,
        Steal = 1,
        Sabotage = 2,
        Accident = 3,
        Rescue = 4,
        Assault = 5,
        Relief = 6,
        Station = 7,
        Defend = 8,
        Night = 9,
        Incite = 10,
        Rob = 11,
        Talks = 12,
        Hunt = 13,
        Manhunt = 14,
    }

    /// <summary>People away on a job against a rival.</summary>
    public sealed class Operation
    {
        public string RivalId;
        public MissionKind Kind;

        /// <summary>The building to wreck, or null for whatever they find.</summary>
        public string Target;
        public System.Collections.Generic.List<string> CrewIds = new System.Collections.Generic.List<string>();
        public int ReturnSol;

        /// <summary>The hopper took them.</summary>
        public bool ByHopper;

        /// <summary>A hunt: they are at the camp and nobody has seen them yet.</summary>
        public bool IsAtCamp;

        /// <summary>The player fought it out in person. Null when the team is left to it.</summary>
        public bool? Won;

        /// <summary>A manhunt only.</summary>
        public Pursuit Pursuit;
    }

    /// <summary>What a finished manhunt ends in.</summary>
    public enum Verdict { None = 0, Arrest = 1, Kill = 2 }

    /// <summary>One hunter on somebody's trail, alone and for as long as it takes. Also written to saved games as it is.</summary>
    public sealed class Pursuit
    {
        /// <summary>What the hunter was given, and how much of it is gone, in materials.</summary>
        public double Budget, Spent;

        /// <summary>From 0, no idea, to 1, there they are.</summary>
        public double Trail;
        public bool HasPapers, IsBroke;

        /// <summary>The hunter has them in sight until then. Zero while still looking.</summary>
        public int InSightUntilSol;
        public Verdict Verdict;
    }

    /// <summary>An attack on the base that somebody has to answer.</summary>
    public sealed class Raid
    {
        public string RivalId;
        public int Count;
        public int Quality;
    }

    /// <summary>What the player is shown before sending anybody.</summary>
    public sealed class MissionForecast
    {
        public double Odds, Traced, Caught;
        public string Refusal;
    }

    /// <summary>One thing worth telling the player.</summary>
    public sealed class News
    {
        public News(string kind, string text) { Kind = kind; Text = text; }
        public string Kind { get; }
        public string Text { get; }
    }
}
