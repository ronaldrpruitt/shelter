using System;
using System.Collections.Generic;
using Shelter.Logic.Conflict;
using Shelter.Logic.Deployments;

namespace Shelter.Logic.Persistence
{
    /// <summary>
    /// A save file, as plain data.
    ///
    /// DELIBERATELY FORMAT-AGNOSTIC. The rules produce this and nothing more — no JSON
    /// library, no file I/O, no dependency. The web build turns it into JSON, tests
    /// serialise it however they like, and a future backend could send it over a wire.
    ///
    /// Every field is a primitive, a string, or a list of the same, so any serialiser can
    /// handle it. Saves know the fields by name, so renaming one breaks old saves.
    /// </summary>
    [Serializable]
    public sealed class ColonySnapshot
    {
        /// <summary>Bumped whenever the shape changes, so old saves can be migrated or rejected.</summary>
        public int SchemaVersion = 1;

        public int Sol;
        public int VehicleTier;
        public int RivalClaimIntervalSols;
        public int RivalReach;

        // --- Colony-level state that is NOT implied by modules and crew. Every field below
        //     was silently defaulted on load before 2026-09-10, and each was exploitable:
        //     the phase forgot contact with Earth, dust reset to zero (a free panel clean
        //     on every load), the shortfall counters reset the death clock, and a storm in
        //     progress simply vanished. ---

        /// <summary>Mission phase — Blackout until the dish reaches Earth.</summary>
        public int Phase;

        /// <summary>Dust on the arrays, 0..1.</summary>
        public double Dust;

        /// <summary>Consecutive sols without life support. The death clock.</summary>
        public int LifeSupportShortfalls;

        /// <summary>Consecutive sols without food. The other death clock.</summary>
        public int FoodShortfalls;

        /// <summary>People who have moved in since landing.</summary>
        public int Arrivals;

        /// <summary>Supply drops sent so far.</summary>
        public int Drops;

        /// <summary>Autopilot risk posture, a player setting.</summary>
        public int Posture;

        /// <summary>Whether the autopilot places crew at all, a player setting.</summary>
        public bool AutopilotEnabled = true;

        // --- Weather in progress or forecast. ---
        public double StormIntensity;
        public int StormSolsRemaining;
        public int StormWarningSols;
        public double PendingStormIntensity;
        public int PendingStormDuration;

        /// <summary>Where they landed. Null in saves written before 2026-12-22.</summary>
        public string LandingSiteId;

        /// <summary>Sol of the most recent death; Earth will not send crew into a recent one.</summary>
        public int LastDeathSol = -9999;

        /// <summary>Sol the vehicle can leave again after its last trip.</summary>
        public int VehicleReadySol;
        public int RoverReadySol;
        public bool DronesArmed;
        public int Scrap;

        /// <summary>PRNG seed. Stored so a loaded game continues the SAME timeline.</summary>
        public int RandomSeed;

        /// <summary>Draws already taken from the PRNG, replayed on load to restore its position.</summary>
        public int RandomDraws;

        public List<ResourceEntry> Resources = new List<ResourceEntry>();
        public List<CrewEntry> Crew = new List<CrewEntry>();
        public List<ConstructionEntry> Construction = new List<ConstructionEntry>();
        public List<ModuleEntry> Modules = new List<ModuleEntry>();
        public List<OutpostEntry> Outposts = new List<OutpostEntry>();
        public List<SiteEntry> Sites = new List<SiteEntry>();
        public List<RegionEntry> Regions = new List<RegionEntry>();

        /// <summary>The one team that could be away. Only in old saves.</summary>
        public AwayEntry Away;

        /// <summary>Every team that is out.</summary>
        public List<AwayEntry> Teams = new List<AwayEntry>();
        public List<RivalEntry> Rivals = new List<RivalEntry>();
        public List<string> HeldCrew = new List<string>();
        public List<string> HeldAt = new List<string>();

        /// <summary>A night mission still under way. Only in old saves.</summary>
        public MissionEntry Night;

        public List<MissionEntry> Missions = new List<MissionEntry>();

        /// <summary>A raid that had arrived but not been fought. Null rival when there is none.</summary>
        public string RaidRivalId;
        public int RaidCount;
        public int RaidQuality;
        public int WeaponTier;
        public int ArmourTier;
        public int NextSaboteurSol;
        public string PrisonerOf;
        public int Waiting;
        public List<string> WaitingFrom = new List<string>();
        public int FlareLeft;
        public int NextFlareSol;
        public int NextStrikeSol;
        public int NextQuakeSol;
        public int NextAmbushSol;
        public bool WasStorming;
        public bool PrisonerTalked;
        public bool PrisonerRefused;
        public int NextJoinSol;
        public bool Testing;
        public int EmptyTrips;
        public int RobotParts;
        public List<string> Luxuries = new List<string>();
        public List<string> EverOwned = new List<string>();
        public List<string> HiddenGoods = new List<string>();
        public int Awards;
        public double Approval = 65.0;
        public int NextTreatSol;
        public List<Gang> Gangs = new List<Gang>();

        /// <summary>Null as long as nobody has founded one.</summary>
        public City City;
        public double Credits;
        public List<Clunker> Clunkers = new List<Clunker>();
        public int ClunkersEver;
        public bool HasHalfKit;
        public int NextGangSol;
        public int NextEnemySol;

        /// <summary>
        /// From when a robot bay was a pair of guard robots, and Earth sent people by ship: how many are aboard one now.
        /// </summary>
        public int PendingPeople;

        /// <summary>False in saves from before there were humanoids.</summary>
        public bool HasHumanoids;

        /// <summary>False in saves from before every colony landed with a robot.</summary>
        public bool GotFirstRobot;
        public List<int> Finds = new List<int>();
        public List<int> Known = new List<int>();
        public double Studied;
        public List<string> Prisoners = new List<string>();
        public List<string> DroneTargets = new List<string>();
        public List<int> DroneBackSols = new List<int>();

        [Serializable]
        public sealed class AwayEntry
        {
            public string SiteId;
            public List<string> CrewIds = new List<string>();
            public int Phase;
            public int DueSol;
            public int LegSols;
            public List<ResourceEntry> Haul = new List<ResourceEntry>();
            public List<string> Injured = new List<string>();
            public double Dose;
            public bool Lost;
            public bool Recalled;
            public List<string> GuardIds = new List<string>();
            public string Trouble;
            public bool ByJet;

            /// <summary>A TripWay, or -1 in saves from before there were several.</summary>
            public int Way = -1;
        }

        [Serializable]
        public sealed class RivalEntry
        {
            public string Id;
            public string Name;
            public double Angle;
            public double Alert;
            public double Relation;
            public double Unrest;
            public int Treaty;
            public int TreatyEndSol;
            public int NextTradeSol;
            public int Deals;
            public bool Trading;
            public int Trades;
            public int LastTradeSol;
            public double Blame;
            public int TermsGive;
            public double TermsGiveAmount;
            public int TermsGet;
            public double TermsGetAmount;
            public int TermsUntilSol;
            public int LentUntilSol;
            public int NextHelpSol;
            public int DistressUntilSol;
            public string AttackedBy;
            public int BesiegersDown, ReadyUntilSol;
            public int Unreturned;
            public int ThanksSol;
            public List<string> Cellar = new List<string>();
            public int NextCellarSol;
            public int Tasted;
            public int Taught;
            public bool ThanksForLives;
            public bool AtWar;
            public bool Stood;
            public bool Disarmed;
            public double NeedAmount;
            public double Stores = 100.0;
            public int LentMen;
            public int Owed;
            public int Gifts;
            public int NextGiftSol;
            public int NextUnionSol;
            public int PleaUntilSol;
            public List<string> DownNames = new List<string>();
            public List<int> DownWork = new List<int>();
            /// <summary>From before anybody repaired them: the sol a building stood again.</summary>
            public List<int> DownUntil = new List<int>();
            public int ResearchLost;
            public int Leader;
            public int Character;
            public int ListensUntilSol;
            public double AskingPrice;
            public int PriceUntilSol, NextSaleSol;
            public bool HasHaggled, TalksAreAboutSale;
            public int BidsUntilSol;
            public double YourBid;
            public int NeedKind;
            public int NeedUntilSol;
            public int NextNeedSol;
            public int MeetSol;
            public bool Lands;
            public bool Grudge;
            public double Distance;
            public int Strength;
            public int Intel;
            public int KnownUntilSol;
            public int SeenStrength;
            public int SeenSol;
            public int NextRaidSol;
            public int RaidsSent;
            public int RevoltUntilSol;
            public int Peak;
            public int NextOfferSol;
            public int WearySol;
        }

        [Serializable]
        public sealed class MissionEntry
        {
            public string RivalId;
            public int Kind;
            public int ReturnSol;
            public bool ByHopper;
            public bool IsAtCamp;
            public bool? Won;
            public Pursuit Pursuit;
            public string Target;
            public List<string> CrewIds = new List<string>();
        }

        [Serializable]
        public sealed class ResourceEntry
        {
            public int Kind;
            public double Amount;
        }

        /// <summary>
        /// Work in progress on the build queue.
        ///
        /// NOT PERSISTED AT ALL until 2026-09-10. Queueing a build spends the materials
        /// immediately, so a save — or on a phone, simply backgrounding the app — destroyed
        /// both the project and everything it had cost. Nothing errored; the build had
        /// simply never existed when you came back.
        /// </summary>
        [Serializable]
        public sealed class ConstructionEntry
        {
            /// <summary>Module or outpost id the project will become.</summary>
            public string Id;
            public string What;
            public string SiteId;
            public double WorkRequired;
            public double WorkDone;
            public int Kind;

            /// <summary>Module being built or upgraded to. -1 when this is an outpost.</summary>
            public int ModuleType = -1;
            public int ModuleTier;
            public bool IsRushed;

            /// <summary>Outpost display name, or null when this is a module.</summary>
            public string OutpostName;
        }

        [Serializable]
        public sealed class CrewEntry
        {
            public string Id;
            public string Watching;
            public string Name;
            public int Skill;
            public int Assignment;
            public string AssignedModuleId;
            public double DoseMSv;
            public int Status;
            public int SolsInfirm;

            /// <summary>
            /// What this crew member is FOR. Without it a loaded game came back with every
            /// colonist on Manual — the autopilot silently switched off for the whole crew,
            /// permanently, and nobody ever took a post again.
            /// </summary>
            public int StandingOrder;
            public bool IsHumanoid;

            /// <summary>The order to restore when a deployment ends, so a save mid-trip is safe.</summary>
            public int OrderBeforeDeployment;

            /// <summary>First sol they can take another lesson.</summary>
            public int TrainedSol;
            public List<int> Talents = new List<int>();
            public string From;
            public string Gun;
            public bool HasJetpack;
            public int Weapon;
            public int Armour;

            /// <summary>Experience by field. Empty in saves from before people learned anything.</summary>
            public List<double> Xp = new List<double>();
        }

        [Serializable]
        public sealed class ModuleEntry
        {
            public string Id;
            public int Type;
            public int Tier;
            public bool IsOperational;
            public double RepairDone;
            public List<string> CrewIds = new List<string>();
        }

        [Serializable]
        public sealed class OutpostEntry
        {
            public string SiteId;
            public string Id;
            public string DefinitionName;
            public bool Silent;
            public bool Seen;
            public int SilentSol;
            public int Raiders;
            public string RaidedBy;
            public bool TheirWorker;
            public int Size, Locals;
            public List<string> Added = new List<string>();
            public string Work;
            public int WorkDueSol;
            public List<string> CrewIds = new List<string>();
        }

        [Serializable]
        public sealed class SiteEntry
        {
            public string Id;
            public string Name;
            public int Ring;
            public int Kind;
            public double Yield;
            public int State;
            public bool Charted;

            // Geography. Dropping these moved every site to the origin on load and let a
            // rover drive to canyon floors only the hopper can reach.
            public double X;
            public double Y;
            public string RegionId;
            public int Terrain;
            public bool RequiresFlight;
        }

        /// <summary>A named place on the map.</summary>
        [Serializable]
        public sealed class RegionEntry
        {
            public string Id;
            public string Name;
            public int Terrain;
            public double X;
            public double Y;
            public int Ring;
        }
    }
}
