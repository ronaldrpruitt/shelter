using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Colony;
using Shelter.Logic.Conflict;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Persistence
{
    /// <summary>Writes a live colony down as plain data, one subject at a time.</summary>
    internal static class SnapshotWriter
    {
        public static ColonySnapshot Write(MarsColony colony, SeededRandom rng)
        {
            ColonySnapshot snap = new ColonySnapshot
            {
                Sol = colony.Sol,
                RandomSeed = rng?.Seed ?? 0,
                RandomDraws = rng?.Draws ?? 0,
                Teams = colony.Expeditions.Select(WriteAway).ToList(),
            };
            WriteColony(snap, colony);
            WriteArrivals(snap, colony);
            WriteWeatherAndHazards(snap, colony);
            WriteScience(snap, colony);
            WriteConflict(snap, colony);
            WriteDrones(snap, colony);

            foreach (ResourceKind kind in ResourcePool.AllKinds)
                snap.Resources.Add(WriteResource(kind, colony.Resources.AmountOf(kind)));
            snap.Crew.AddRange(colony.Crew.Select(WriteCrewMember));
            snap.Construction.AddRange(colony.UnderConstruction.Select(WriteProject));
            snap.Modules.AddRange(colony.Modules.Select(WriteModule));
            snap.Outposts.AddRange(colony.Outposts.Select(WriteOutpost));
            snap.Sites.AddRange(colony.Map.Sites.Select(WriteSite));
            snap.Regions.AddRange(colony.Map.Regions.Select(WriteRegion));
            return snap;
        }

        private static void WriteColony(ColonySnapshot snap, MarsColony colony)
        {
            snap.LandingSiteId = colony.Map.Site?.Id;
            snap.Phase = (int)colony.Phase;
            snap.VehicleTier = (int)colony.Vehicle.Tier;
            snap.Posture = (int)colony.Posture;
            snap.LifeSupportShortfalls = colony.ConsecutiveLifeSupportShortfalls;
            snap.FoodShortfalls = colony.ConsecutiveFoodShortfalls;
            snap.Testing = colony.Testing;
            snap.VehicleReadySol = colony.VehicleReadySol;
            snap.RoverReadySol = colony.RoverReadySol;
            snap.DronesArmed = colony.PaidForDroneArms;
            snap.Scrap = colony.Scrap;
            snap.Dust = colony.Dust;
            snap.LastDeathSol = colony.LastDeathSol;
            snap.AutopilotEnabled = colony.AutopilotEnabled;
            snap.RivalClaimIntervalSols = colony.RivalClaimIntervalSols;
            snap.RivalReach = colony.RivalReach;
        }

        private static void WriteArrivals(ColonySnapshot snap, MarsColony colony)
        {
            snap.Arrivals = colony.ArrivalsSoFar;
            snap.Drops = colony.DropsSoFar;
            snap.HasHumanoids = true;
            snap.GotFirstRobot = true;
            snap.RobotParts = colony.RobotParts;
            snap.Luxuries = colony.Luxuries.ToList();
            snap.EverOwned = colony.EverOwned.ToList();
            snap.HiddenGoods = colony.HiddenGoods.ToList();
            snap.Awards = colony.Awards;
            snap.Approval = colony.Approval;
            snap.NextTreatSol = colony.NextTreatSol;
            snap.Waiting = colony.Waiting;
            snap.WaitingFrom = colony.WaitingFrom.ToList();
        }

        private static void WriteWeatherAndHazards(ColonySnapshot snap, MarsColony colony)
        {
            snap.StormIntensity = colony.Weather.StormIntensity;
            snap.StormSolsRemaining = colony.Weather.StormSolsRemaining;
            snap.StormWarningSols = colony.Weather.StormWarningSols;
            snap.PendingStormIntensity = colony.Weather.PendingStormIntensity;
            snap.PendingStormDuration = colony.Weather.PendingStormDuration;
            snap.FlareLeft = colony.FlareLeft;
            snap.NextFlareSol = colony.NextFlareSol;
            snap.NextStrikeSol = colony.NextStrikeSol;
            snap.NextQuakeSol = colony.NextQuakeSol;
            snap.NextAmbushSol = colony.NextAmbushSol;
            snap.WasStorming = colony.WasStorming;
        }

        private static void WriteScience(ColonySnapshot snap, MarsColony colony)
        {
            snap.Finds.AddRange(colony.Finds.Select(science => (int)science));
            snap.Known.AddRange(colony.Breakthroughs.Select(science => (int)science));
            snap.Studied = colony.Studied;
            snap.EmptyTrips = colony.EmptyTrips;
        }

        private static void WriteConflict(ColonySnapshot snap, MarsColony colony)
        {
            snap.WeaponTier = colony.WeaponTier;
            snap.ArmourTier = colony.ArmourTier;
            snap.NextSaboteurSol = colony.NextSaboteurSol;
            snap.PrisonerOf = colony.PrisonerOf;
            snap.PrisonerTalked = colony.PrisonerTalked;
            snap.PrisonerRefused = colony.PrisonerRefused;
            snap.NextJoinSol = colony.NextJoinSol;
            snap.Prisoners.AddRange(colony.Prisoners);
            snap.NextGangSol = colony.NextGangSol;
            snap.NextEnemySol = colony.NextEnemySol;
            snap.Gangs.AddRange(colony.AllGangs);
            snap.City = colony.City;
            snap.Credits = colony.Credits;
            snap.Clunkers.AddRange(colony.Clunkers);
            snap.ClunkersEver = colony.ClunkersEver;
            snap.HasHalfKit = colony.HasHalfKit;
            foreach (KeyValuePair<string, string> held in colony.Held)
            {
                snap.HeldCrew.Add(held.Key);
                snap.HeldAt.Add(held.Value);
            }
            snap.Rivals.AddRange(colony.Rivals.Concat(colony.Strangers).Select(WriteRival));
            snap.Missions.AddRange(colony.Missions.Select(WriteMission));
            if (colony.PendingRaid == null) return;
            snap.RaidRivalId = colony.PendingRaid.RivalId;
            snap.RaidCount = colony.PendingRaid.Count;
            snap.RaidQuality = colony.PendingRaid.Quality;
        }

        private static void WriteDrones(ColonySnapshot snap, MarsColony colony)
        {
            foreach (DroneFlight drone in colony.Drones)
            {
                snap.DroneTargets.Add(drone.TargetId);
                snap.DroneBackSols.Add(drone.BackSol);
            }
        }

        // ----------------------------------------------------------- one entry ---

        private static ColonySnapshot.ResourceEntry WriteResource(ResourceKind kind, double amount)
        {
            return new ColonySnapshot.ResourceEntry { Kind = (int)kind, Amount = amount };
        }

        private static ColonySnapshot.CrewEntry WriteCrewMember(CrewMember member)
        {
            return new ColonySnapshot.CrewEntry
            {
                Id = member.Id,
                Name = member.Name,
                Skill = member.Skill,
                IsHumanoid = member.IsHumanoid,
                Assignment = (int)member.Assignment,
                AssignedModuleId = member.AssignedModuleId,
                DoseMSv = member.CumulativeDoseMSv,
                Status = (int)member.Status,
                SolsInfirm = member.SolsInfirm,
                StandingOrder = (int)member.StandingOrder,
                OrderBeforeDeployment = (int)member.OrderBeforeDeployment,
                TrainedSol = member.TrainedSol,
                Talents = member.Talents.Select(talent => (int)talent).ToList(),
                HasJetpack = member.HasJetpack,
                From = member.From,
                Gun = member.Gun,
                Watching = member.Watching,
                Weapon = member.Weapon,
                Armour = member.Armour,
                Xp = Enumerable.Range(0, Experience.Fields).Select(field => member.ExperienceIn((Field)field)).ToList(),
            };
        }

        private static ColonySnapshot.AwayEntry WriteAway(Expedition away)
        {
            return new ColonySnapshot.AwayEntry
            {
                SiteId = away.SiteId,
                CrewIds = away.CrewIds.ToList(),
                GuardIds = away.GuardIds.ToList(),
                Phase = (int)away.Phase,
                DueSol = away.DueSol,
                LegSols = away.LegSols,
                Haul = away.Haul.Select(entry => WriteResource(entry.Key, entry.Value)).ToList(),
                Injured = away.Injured.ToList(),
                Dose = away.Dose,
                Lost = away.Lost,
                Recalled = away.Recalled,
                Trouble = away.Trouble,
                Way = (int)away.Way,
            };
        }

        private static ColonySnapshot.RivalEntry WriteRival(Rival rival)
        {
            return new ColonySnapshot.RivalEntry
            {
                Id = rival.Id,
                Name = rival.Name,
                MeetSol = rival.MeetSol,
                Lands = rival.Lands,
                Grudge = rival.Grudge,
                Distance = rival.Distance,
                Angle = rival.Angle,
                Alert = rival.Alert,
                Relation = rival.Relation,
                Treaty = (int)rival.Treaty,
                TreatyEndSol = rival.TreatyEndSol,
                NextTradeSol = rival.NextTradeSol,
                Deals = rival.Deals,
                Trading = rival.Trading,
                Trades = rival.Trades,
                LastTradeSol = rival.LastTradeSol,
                Blame = rival.Blame,
                TermsGive = (int)(rival.Terms?.Give ?? 0),
                TermsGiveAmount = rival.Terms?.GiveAmount ?? 0.0,
                TermsGet = (int)(rival.Terms?.Get ?? 0),
                TermsGetAmount = rival.Terms?.GetAmount ?? 0.0,
                TermsUntilSol = rival.Terms?.UntilSol ?? 0,
                LentUntilSol = rival.LentUntilSol,
                LentMen = rival.LentMen,
                Owed = rival.Owed,
                Stores = rival.Stores,
                NextHelpSol = rival.NextHelpSol,
                DistressUntilSol = rival.DistressUntilSol,
                AttackedBy = rival.AttackedBy,
                BesiegersDown = rival.BesiegersDown,
                ReadyUntilSol = rival.ReadyUntilSol,
                Unreturned = rival.Unreturned,
                ThanksSol = rival.ThanksSol,
                Cellar = rival.Cellar.ToList(),
                NextCellarSol = rival.NextCellarSol,
                Tasted = rival.Tasted,
                Taught = rival.Taught,
                ThanksForLives = rival.ThanksForLives,
                Strength = rival.Strength,
                Intel = rival.Intel,
                AtWar = rival.AtWar,
                KnownUntilSol = rival.KnownUntilSol,
                SeenStrength = rival.SeenStrength,
                SeenSol = rival.SeenSol,
                NextRaidSol = rival.NextRaidSol,
                RaidsSent = rival.RaidsSent,
                Disarmed = rival.Disarmed,
                Unrest = rival.Unrest,
                RevoltUntilSol = rival.RevoltUntilSol,
                Gifts = rival.Gifts,
                NextGiftSol = rival.NextGiftSol,
                NextUnionSol = rival.NextUnionSol,
                PleaUntilSol = rival.PleaUntilSol,
                DownNames = rival.Down.Keys.ToList(),
                DownWork = rival.Down.Values.ToList(),
                ResearchLost = rival.ResearchLost,
                Leader = rival.Leader,
                Character = (int)rival.Character,
                ListensUntilSol = rival.ListensUntilSol,
                AskingPrice = rival.AskingPrice,
                PriceUntilSol = rival.PriceUntilSol,
                NextSaleSol = rival.NextSaleSol,
                HasHaggled = rival.HasHaggled,
                TalksAreAboutSale = rival.TalksAreAboutSale,
                BidsUntilSol = rival.BidsUntilSol,
                YourBid = rival.YourBid,
                NeedKind = rival.NeedKind,
                NeedAmount = rival.NeedAmount,
                NeedUntilSol = rival.NeedUntilSol,
                NextNeedSol = rival.NextNeedSol,
                Stood = rival.Stood,
                Peak = rival.Peak,
                NextOfferSol = rival.NextOfferSol,
                WearySol = rival.WearySol,
            };
        }

        private static ColonySnapshot.MissionEntry WriteMission(Operation mission)
        {
            return new ColonySnapshot.MissionEntry
            {
                RivalId = mission.RivalId,
                Kind = (int)mission.Kind,
                ReturnSol = mission.ReturnSol,
                ByHopper = mission.ByHopper,
                IsAtCamp = mission.IsAtCamp,
                Won = mission.Won,
                Pursuit = mission.Pursuit,
                Target = mission.Target,
                CrewIds = mission.CrewIds.ToList(),
            };
        }

        /// <summary>
        /// IN-PROGRESS BUILDS. Queueing spends the materials immediately, so losing the
        /// queue on save destroys the project AND everything it cost, silently.
        /// </summary>
        private static ColonySnapshot.ConstructionEntry WriteProject(ConstructionProject project)
        {
            ColonySnapshot.ConstructionEntry entry = new ColonySnapshot.ConstructionEntry
            {
                Id = project.Id,
                What = project.What,
                SiteId = project.SiteId,
                WorkRequired = project.WorkRequired,
                WorkDone = project.WorkDone,
                Kind = (int)project.Kind,
                IsRushed = project.IsRushed,
            };

            // The definition is found by display name, which both catalogs already
            // support for exactly this purpose.
            OutpostDefinition outpost = project.Kind == ProjectKind.Outpost ? OutpostCatalog.Find(project.What) : null;
            if (outpost != null)
            {
                entry.OutpostName = outpost.DisplayName;
                return entry;
            }
            ModuleDefinition module = ModuleCatalog.All.FirstOrDefault(m => m.DisplayName == project.What);
            if (module == null) return entry;
            entry.ModuleType = (int)module.Type;
            entry.ModuleTier = module.Tier;
            return entry;
        }

        private static ColonySnapshot.ModuleEntry WriteModule(ModuleInstance module)
        {
            return new ColonySnapshot.ModuleEntry
            {
                Id = module.Id,
                Type = (int)module.Definition.Type,
                Tier = module.Definition.Tier,
                IsOperational = module.IsOperational,
                RepairDone = module.RepairDone,
                CrewIds = module.AssignedCrewIds.ToList(),
            };
        }

        private static ColonySnapshot.OutpostEntry WriteOutpost(OutpostInstance outpost)
        {
            return new ColonySnapshot.OutpostEntry
            {
                Id = outpost.Id,
                DefinitionName = outpost.Definition.DisplayName,
                SiteId = outpost.SiteId,
                Silent = outpost.Silent,
                SilentSol = outpost.SilentSol,
                Raiders = outpost.Raiders,
                RaidedBy = outpost.RaidedBy,
                TheirWorker = outpost.TheirWorker,
                Size = outpost.Size,
                Locals = outpost.Locals,
                Added = outpost.Added.ToList(),
                Work = outpost.Work,
                WorkDueSol = outpost.WorkDueSol,
                Seen = outpost.Seen,
                CrewIds = outpost.AssignedCrewIds.ToList(),
            };
        }

        private static ColonySnapshot.SiteEntry WriteSite(MapSite site)
        {
            return new ColonySnapshot.SiteEntry
            {
                Id = site.Id,
                Name = site.Name,
                Ring = site.Ring,
                Kind = (int)site.Kind,
                Yield = site.Yield,
                State = (int)site.State,
                Charted = site.Charted,
                X = site.X,
                Y = site.Y,
                RegionId = site.RegionId,
                Terrain = (int)site.Terrain,
                RequiresFlight = site.RequiresFlight,
            };
        }

        private static ColonySnapshot.RegionEntry WriteRegion(MapRegion region)
        {
            return new ColonySnapshot.RegionEntry
            {
                Id = region.Id,
                Name = region.Name,
                Terrain = (int)region.Terrain,
                X = region.X,
                Y = region.Y,
                Ring = region.Ring,
            };
        }
    }
}
