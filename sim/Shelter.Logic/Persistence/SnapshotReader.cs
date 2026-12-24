using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Colony;
using Shelter.Logic.Conflict;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Map;
using Shelter.Logic.Mission;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;
using Shelter.Logic.Vehicles;

namespace Shelter.Logic.Persistence
{
    /// <summary>
    /// Builds a live colony from a snapshot. THE ORDER MATTERS: stores need the buildings that
    /// give them room, and a posting needs both the person and the place to exist.
    /// </summary>
    internal static class SnapshotReader
    {
        public static MarsColony Read(ColonySnapshot snap, SeededRandom rng)
        {
            MarsColony colony = new MarsColony(rng, ReadMap(snap, rng));
            colony.SetVehicle((VehicleTier)snap.VehicleTier);
            foreach (ColonySnapshot.ModuleEntry entry in snap.Modules) colony.AddModule(ReadModule(entry));
            foreach (ColonySnapshot.OutpostEntry entry in snap.Outposts) colony.AddOutpost(ReadOutpost(entry));

            // Resources AFTER modules and outposts, so the caps they provide exist and
            // the stored amounts are not clamped away on the way in.
            foreach (ColonySnapshot.ResourceEntry entry in snap.Resources)
                colony.Resources.Add((ResourceKind)entry.Kind, entry.Amount);

            foreach (ColonySnapshot.CrewEntry entry in snap.Crew) colony.AddCrew(ReadCrewMember(entry));
            ReadPostings(snap, colony);
            foreach (ColonySnapshot.CrewEntry entry in snap.Crew) ReadDuties(entry, colony.CrewById(entry.Id));

            foreach (ColonySnapshot.ConstructionEntry entry in snap.Construction) ReadProject(entry, colony);
            ReadTeams(snap, colony);
            ReadScience(snap, colony);
            ReadConflict(snap, colony);
            ReadDrones(snap, colony);
            ReadColony(snap, colony);
            ReadWeatherAndHazards(snap, colony);
            if (!snap.HasHumanoids) colony.ReplaceGuardRobots();
            if (!snap.GotFirstRobot) colony.MakeSureOfFirstRobot();
            colony.KeepTheBest();
            colony.SettleOldBases();
            return colony;
        }

        private static ColonyMap ReadMap(ColonySnapshot snap, SeededRandom rng)
        {
            ColonyMap map = new ColonyMap(rng);
            // Before the colony exists: its constructor reads the site's climate.
            if (!string.IsNullOrEmpty(snap.LandingSiteId))
                map.SetLandingSite(LandingSites.ById(snap.LandingSiteId));
            foreach (ColonySnapshot.RegionEntry entry in snap.Regions)
            {
                map.AddRegion(new MapRegion(
                    entry.Id, entry.Name, (TerrainKind)entry.Terrain, entry.X, entry.Y, entry.Ring));
            }
            foreach (ColonySnapshot.SiteEntry entry in snap.Sites) map.Add(ReadSite(entry));
            return map;
        }

        private static MapSite ReadSite(ColonySnapshot.SiteEntry entry)
        {
            MapSite site = new MapSite(
                entry.Id, entry.Name, entry.Ring, (MapSiteKind)entry.Kind, entry.Yield,
                entry.X, entry.Y, entry.RegionId, (TerrainKind)entry.Terrain, entry.RequiresFlight)
            {
                Charted = entry.Charted,
            };

            // Walk the state machine forward rather than exposing a setter — the
            // transitions stay the single source of truth for what is legal.
            MapSiteState target = (MapSiteState)entry.State;
            if (target == MapSiteState.RivalClaimed)
            {
                site.RivalClaim();
                return site;
            }
            if (target >= MapSiteState.Detected) site.Detect();
            if (target >= MapSiteState.Surveyed) site.Survey();
            if (target >= MapSiteState.Exploited) site.Exploit();
            return site;
        }

        // ------------------------------------------------- buildings and people ---

        private static ModuleInstance ReadModule(ColonySnapshot.ModuleEntry entry)
        {
            ModuleDefinition definition = ModuleCatalog.Find((ModuleType)entry.Type, entry.Tier);
            if (definition == null)
                throw new NotSupportedException("Unknown module: type " + entry.Type + " tier " + entry.Tier);
            ModuleInstance module = new ModuleInstance(entry.Id, definition);
            if (!entry.IsOperational) module.Fail();
            module.RepairDone = entry.RepairDone;
            return module;
        }

        private static OutpostInstance ReadOutpost(ColonySnapshot.OutpostEntry entry)
        {
            OutpostDefinition definition = OutpostCatalog.Find(entry.DefinitionName);
            if (definition == null) throw new NotSupportedException("Unknown outpost: " + entry.DefinitionName);
            OutpostInstance outpost = new OutpostInstance(entry.Id, definition)
            {
                SiteId = entry.SiteId,
                Silent = entry.Silent,
                SilentSol = entry.SilentSol,
                Raiders = entry.Raiders,
                RaidedBy = entry.RaidedBy,
                TheirWorker = entry.TheirWorker,
                Size = entry.Size,
                Locals = entry.Locals,
                Work = entry.Work,
                WorkDueSol = entry.WorkDueSol,
                Seen = entry.Seen,
            };
            if (entry.Added != null) outpost.Added.AddRange(entry.Added);
            return outpost;
        }

        private static CrewMember ReadCrewMember(ColonySnapshot.CrewEntry entry)
        {
            CrewMember member = new CrewMember(entry.Id, entry.Name, entry.Skill, entry.IsHumanoid);
            int fields = Math.Min(entry.Xp?.Count ?? 0, Experience.Fields);
            for (int i = 0; i < fields; i++) member.Learn((Field)i, entry.Xp[i]);
            member.AccrueDose(entry.DoseMSv);
            if (entry.SolsInfirm > 0) member.Injure(entry.SolsInfirm);
            if ((CrewStatus)entry.Status == CrewStatus.Dead) member.Kill();
            return member;
        }

        /// <summary>
        /// Both sides of the crew/module link must already exist.
        ///
        /// fromAutopilot: true ON PURPOSE. The player-facing assign methods mark a crew
        /// member as Manual so the autopilot cannot undo a deliberate posting — correct
        /// during play, catastrophic during a load, where it rewrote every colonist's
        /// standing order to Manual and switched the autopilot off for the whole colony.
        /// Restoring is not a player decision; it is putting back what was already there.
        /// </summary>
        private static void ReadPostings(ColonySnapshot snap, MarsColony colony)
        {
            foreach (ColonySnapshot.ModuleEntry module in snap.Modules)
            {
                foreach (string crewId in module.CrewIds)
                    colony.AssignCrewToModule(crewId, module.Id, fromAutopilot: true);
            }
            foreach (ColonySnapshot.OutpostEntry outpost in snap.Outposts)
            {
                foreach (string crewId in outpost.CrewIds)
                    colony.AssignCrewToOutpost(crewId, outpost.Id, fromAutopilot: true);
            }
        }

        /// <summary>
        /// Standing orders are restored AFTER assignments, because assigning is what
        /// would otherwise have clobbered them.
        /// </summary>
        private static void ReadDuties(ColonySnapshot.CrewEntry entry, CrewMember member)
        {
            if (member == null) return;
            AssignmentKind assignment = (AssignmentKind)entry.Assignment;
            if ((int)assignment == RetiredTrainingAssignment) assignment = AssignmentKind.Idle;
            bool hasPost = assignment == AssignmentKind.Module || assignment == AssignmentKind.Outpost;
            if (!hasPost && (member.IsAvailable || assignment == AssignmentKind.Captive)) member.AssignTo(assignment);

            member.SetStandingOrder(ReadOrder(entry.StandingOrder));
            member.OrderBeforeDeployment = ReadOrder(entry.OrderBeforeDeployment);
            member.TrainedSol = entry.TrainedSol;
            foreach (int talent in entry.Talents ?? new List<int>()) member.Master((Talent)talent);
            member.HasJetpack = entry.HasJetpack;
            member.From = entry.From ?? "";
            member.Gun = string.IsNullOrEmpty(entry.Gun) ? null : entry.Gun;
            member.Watching = string.IsNullOrEmpty(entry.Watching) ? null : entry.Watching;
            member.Weapon = entry.Weapon;
            member.Armour = entry.Armour;
        }

        private const int RetiredSpyOrder = 5, RetiredRestOrder = 6, RetiredTrainingAssignment = 6;

        /// <summary>The spy is in security now, and nobody is ordered to rest any more.</summary>
        private static StandingOrder ReadOrder(int saved)
        {
            switch (saved)
            {
                case RetiredSpyOrder: return StandingOrder.Guard;
                case RetiredRestOrder: return StandingOrder.Operations;
                default: return (StandingOrder)saved;
            }
        }

        private static void ReadProject(ColonySnapshot.ConstructionEntry entry, MarsColony colony)
        {
            ConstructionProject project = new ConstructionProject(
                entry.Id, entry.What, entry.WorkRequired, (ProjectKind)entry.Kind)
            {
                SiteId = entry.SiteId,
                IsRushed = entry.IsRushed,
            };
            if (entry.WorkDone > 0.0) project.ApplyWork(entry.WorkDone);

            OutpostDefinition outpost = string.IsNullOrEmpty(entry.OutpostName)
                ? null
                : OutpostCatalog.Find(entry.OutpostName);
            ModuleDefinition module = entry.ModuleType < 0
                ? null
                : ModuleCatalog.Find((ModuleType)entry.ModuleType, entry.ModuleTier);
            colony.RestoreConstruction(project, module, outpost);
        }

        private static void ReadTeams(ColonySnapshot snap, MarsColony colony)
        {
            IEnumerable<ColonySnapshot.AwayEntry> teams = snap.Teams ?? new List<ColonySnapshot.AwayEntry>();
            foreach (ColonySnapshot.AwayEntry entry in teams.Append(snap.Away))
            {
                Expedition team = ReadAway(entry, colony);
                if (team != null) colony.AddExpedition(team);
            }
        }

        private static Expedition ReadAway(ColonySnapshot.AwayEntry entry, MarsColony colony)
        {
            if (entry == null || string.IsNullOrEmpty(entry.SiteId)) return null;
            return new Expedition
            {
                SiteId = entry.SiteId,
                CrewIds = entry.CrewIds.ToList(),
                GuardIds = OrEmpty(entry.GuardIds).ToList(),
                Phase = (ExpeditionPhase)entry.Phase,
                DueSol = entry.DueSol,
                LegSols = entry.LegSols,
                Haul = entry.Haul.ToDictionary(resource => (ResourceKind)resource.Kind, resource => resource.Amount),
                Injured = entry.Injured.ToList(),
                Dose = entry.Dose,
                Lost = entry.Lost,
                Recalled = entry.Recalled,
                Trouble = entry.Trouble,
                Way = entry.Way < 0 ? colony.WayFromBefore(entry.SiteId, entry.ByJet) : (TripWay)entry.Way,
            };
        }

        /// <summary>For lists that saves from before they existed do not have.</summary>
        private static List<string> OrEmpty(List<string> list) { return list ?? new List<string>(); }

        // -------------------------------------------------------- everything else ---

        private static void ReadScience(ColonySnapshot snap, MarsColony colony)
        {
            colony.RestoreScience(snap.Finds, snap.Known);
            colony.Studied = snap.Studied;
            colony.EmptyTrips = snap.EmptyTrips;
        }

        private static void ReadConflict(ColonySnapshot snap, MarsColony colony)
        {
            colony.WeaponTier = snap.WeaponTier;
            colony.ArmourTier = snap.ArmourTier;
            colony.NextSaboteurSol = snap.NextSaboteurSol;
            colony.PrisonerOf = snap.PrisonerOf;
            colony.PrisonerTalked = snap.PrisonerTalked;
            colony.PrisonerRefused = snap.PrisonerRefused;
            colony.NextJoinSol = snap.NextJoinSol;
            colony.NextGangSol = snap.NextGangSol;
            colony.NextEnemySol = snap.NextEnemySol;
            foreach (Gang gang in snap.Gangs ?? new List<Gang>()) colony.RestoreGang(gang);
            colony.City = snap.City;
            colony.Credits = snap.Credits;
            colony.HasHalfKit = snap.HasHalfKit;
            colony.RestoreClunkers(snap.Clunkers, snap.ClunkersEver);
            foreach (string rivalId in OrEmpty(snap.Prisoners)) colony.RestorePrisoner(rivalId);
            foreach (ColonySnapshot.RivalEntry entry in snap.Rivals)
            {
                Rival rival = ReadRival(entry, snap.Sol);
                rival.Cellar.AddRange(OrEmpty(entry.Cellar));
                bool hasFoundYou = entry.MeetSol <= snap.Sol;
                if (hasFoundYou) colony.RestoreRival(rival);
                else colony.RestoreStranger(rival);
            }
            for (int i = 0; i < OrEmpty(snap.HeldCrew).Count; i++) colony.RestoreHeld(snap.HeldCrew[i], snap.HeldAt[i]);
            ReadMissions(snap, colony);
            if (string.IsNullOrEmpty(snap.RaidRivalId)) return;
            colony.PendingRaid = new Raid { RivalId = snap.RaidRivalId, Count = snap.RaidCount, Quality = snap.RaidQuality };
        }

        /// <summary>Buildings that lie in ruins, with the work left on each. Older saves say on which sol each stood again.</summary>
        private static Dictionary<string, int> ReadWrecks(ColonySnapshot.RivalEntry entry, int sol)
        {
            List<int> work = entry.DownWork?.Count > 0
                ? entry.DownWork
                : (entry.DownUntil ?? new List<int>()).Select(until => until - sol).ToList();
            return OrEmpty(entry.DownNames).Zip(work, (name, left) => (name, left))
                .Where(wreck => wreck.left > 0)
                .ToDictionary(wreck => wreck.name, wreck => wreck.left);
        }

        private static Rival ReadRival(ColonySnapshot.RivalEntry entry, int sol)
        {
            // Saves from before trade agreements: whoever traded with you, or had a treaty, goes on doing so.
            bool tradedBefore = !entry.Trading && entry.LastTradeSol == 0 && entry.Deals == 0
                && (entry.NextTradeSol > 0 || entry.Treaty != (int)Treaty.None);
            return new Rival(entry.Id, entry.Name, entry.Angle)
            {
                MeetSol = entry.MeetSol,
                Lands = entry.Lands,
                Grudge = entry.Grudge,
                Distance = entry.Distance > 0.0 ? entry.Distance : Rival.Near,
                Alert = entry.Alert,
                Relation = entry.Relation,
                Treaty = (Treaty)entry.Treaty,
                TreatyEndSol = entry.TreatyEndSol,
                NextTradeSol = entry.NextTradeSol,
                Deals = entry.Deals,
                Trading = entry.Trading || tradedBefore,
                Trades = tradedBefore ? MarsColony.TradesForPeace : entry.Trades,
                LastTradeSol = tradedBefore ? entry.NextTradeSol : entry.LastTradeSol,
                Blame = entry.Blame,
                Terms = ReadTerms(entry),
                LentUntilSol = entry.LentUntilSol,
                LentMen = entry.LentMen,
                Owed = entry.Owed,
                Stores = entry.Stores,
                NextHelpSol = entry.NextHelpSol,
                DistressUntilSol = entry.DistressUntilSol,
                AttackedBy = entry.AttackedBy,
                BesiegersDown = entry.BesiegersDown,
                ReadyUntilSol = entry.ReadyUntilSol,
                Unreturned = entry.Unreturned,
                ThanksSol = entry.ThanksSol,
                NextCellarSol = entry.NextCellarSol,
                Tasted = entry.Tasted,
                Taught = entry.Taught,
                ThanksForLives = entry.ThanksForLives,
                Strength = Math.Min(MarsColony.MostGuards, entry.Strength),
                Intel = entry.Intel,
                AtWar = entry.AtWar,
                KnownUntilSol = entry.KnownUntilSol,
                SeenStrength = entry.SeenSol > 0 ? entry.SeenStrength : entry.Strength,
                SeenSol = entry.SeenSol,
                NextRaidSol = entry.NextRaidSol,
                RaidsSent = entry.RaidsSent,
                Disarmed = entry.Disarmed,
                Unrest = entry.Unrest,
                RevoltUntilSol = entry.RevoltUntilSol,
                Gifts = entry.Gifts,
                NextGiftSol = entry.NextGiftSol,
                NextUnionSol = entry.NextUnionSol,
                PleaUntilSol = entry.PleaUntilSol,
                Down = ReadWrecks(entry, sol),
                ResearchLost = entry.ResearchLost,
                Leader = entry.Leader,
                Character = (Character)entry.Character,
                ListensUntilSol = entry.ListensUntilSol,
                AskingPrice = entry.AskingPrice,
                PriceUntilSol = entry.PriceUntilSol,
                NextSaleSol = entry.NextSaleSol,
                HasHaggled = entry.HasHaggled,
                TalksAreAboutSale = entry.TalksAreAboutSale,
                BidsUntilSol = entry.BidsUntilSol,
                YourBid = entry.YourBid,
                NeedKind = entry.NeedKind,
                NeedAmount = entry.NeedAmount,
                NeedUntilSol = entry.NeedUntilSol,
                NextNeedSol = entry.NextNeedSol,
                Stood = entry.Stood || entry.Treaty == (int)Treaty.Allied,
                Peak = entry.Peak,
                NextOfferSol = entry.NextOfferSol,
                WearySol = entry.WearySol,
            };
        }

        private static Terms ReadTerms(ColonySnapshot.RivalEntry entry)
        {
            if (entry.TermsUntilSol == 0) return null;
            return new Terms
            {
                Give = (ResourceKind)entry.TermsGive,
                GiveAmount = entry.TermsGiveAmount,
                Get = (ResourceKind)entry.TermsGet,
                GetAmount = entry.TermsGetAmount,
                UntilSol = entry.TermsUntilSol,
            };
        }

        private static void ReadMissions(ColonySnapshot snap, MarsColony colony)
        {
            int nextSol = snap.Sol + 1;
            // A night raid of the old special team: they simply come home.
            if (snap.Night != null && !string.IsNullOrEmpty(snap.Night.RivalId))
                colony.RestoreMission(ReadMission(snap.Night, MissionKind.Night, nextSol));
            foreach (ColonySnapshot.MissionEntry entry in snap.Missions)
            {
                bool isPosting = entry.ReturnSol == int.MaxValue && entry.Pursuit == null;
                int returnSol = isPosting ? nextSol : entry.ReturnSol;
                colony.RestoreMission(ReadMission(entry, (MissionKind)entry.Kind, returnSol));
            }
        }

        private static Operation ReadMission(ColonySnapshot.MissionEntry entry, MissionKind kind, int returnSol)
        {
            return new Operation
            {
                RivalId = entry.RivalId,
                Kind = kind,
                ReturnSol = returnSol,
                ByHopper = entry.ByHopper,
                IsAtCamp = entry.IsAtCamp,
                Won = entry.Won,
                Pursuit = entry.Pursuit,
                Target = entry.Target,
                CrewIds = entry.CrewIds.ToList(),
            };
        }

        private static void ReadDrones(ColonySnapshot snap, MarsColony colony)
        {
            for (int i = 0; i < snap.DroneTargets.Count; i++)
                colony.RestoreDrone(new DroneFlight { TargetId = snap.DroneTargets[i], BackSol = snap.DroneBackSols[i] });
        }

        private static void ReadColony(ColonySnapshot snap, MarsColony colony)
        {
            colony.SetSol(snap.Sol);
            colony.Posture = (RiskPosture)snap.Posture;
            colony.Testing = snap.Testing;
            colony.VehicleReadySol = snap.VehicleReadySol;
            colony.RoverReadySol = snap.RoverReadySol;
            colony.PaidForDroneArms = snap.DronesArmed;
            colony.Scrap = snap.Scrap;
            colony.LastDeathSol = snap.LastDeathSol;
            colony.AutopilotEnabled = snap.AutopilotEnabled;
            colony.Waiting = snap.Waiting;
            colony.WaitingFrom.AddRange(snap.WaitingFrom ?? new List<string>());
            colony.RobotParts = snap.RobotParts;
            colony.RestoreLuxuries(snap.Luxuries, snap.EverOwned);
            colony.RestoreHidden(snap.HiddenGoods);
            colony.Awards = snap.Awards;
            colony.Approval = snap.Approval;
            colony.NextTreatSol = snap.NextTreatSol;
            // The last ship from Earth: whoever was aboard moves in as soon as there is a bed.
            colony.Welcome(snap.PendingPeople);
            colony.RivalClaimIntervalSols = snap.RivalClaimIntervalSols;
            colony.RivalReach = snap.RivalReach;
            colony.RestoreColonyState(
                (MissionPhase)snap.Phase, snap.Dust,
                snap.LifeSupportShortfalls, snap.FoodShortfalls,
                snap.Arrivals, snap.Drops);
        }

        private static void ReadWeatherAndHazards(ColonySnapshot snap, MarsColony colony)
        {
            colony.FlareLeft = snap.FlareLeft;
            colony.NextFlareSol = snap.NextFlareSol;
            colony.NextStrikeSol = snap.NextStrikeSol;
            colony.NextQuakeSol = snap.NextQuakeSol;
            colony.NextAmbushSol = snap.NextAmbushSol;
            colony.WasStorming = snap.WasStorming;
            colony.Weather.RestoreWeather(snap.StormIntensity, snap.StormSolsRemaining,
                snap.StormWarningSols, snap.PendingStormIntensity, snap.PendingStormDuration);
        }
    }
}
