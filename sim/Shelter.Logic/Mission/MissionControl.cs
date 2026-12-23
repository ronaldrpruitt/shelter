using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Colony;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Mission
{
    /// <summary>
    /// The opening act: land, survive, and get a signal home.
    ///
    /// The objectives are deliberately ordered by DEPENDENCY, not by difficulty.
    /// Power first because nothing else runs without it; then the water loop, because
    /// that is the clock you are racing; then food, because rations run out; then the
    /// dish, because it needs the other three to be standing before you can spare the
    /// power and the hands.
    ///
    /// Nobody is told this order. It is simply the only one that works, which is what
    /// makes it a tutorial that never announces itself.
    /// </summary>
    public sealed class MissionControl
    {
        private static bool HasWorking(MarsColony c, ModuleType type)
        {
            return c.Modules.Any(m => m.Definition.Type == type && m.IsOperational);
        }

        private static bool HasWorkingAndStaffed(MarsColony c, ModuleType type)
        {
            return c.Modules.Any(m => m.Definition.Type == type
                                      && m.IsOperational
                                      && m.StaffingFraction > 0.0);
        }

        /// <summary>The blackout objectives, in dependency order.</summary>
        public static IReadOnlyList<Objective> BlackoutObjectives
        {
            get
            {
                return new[]
                {
                    new Objective("power", "Raise the array",
                        "Nothing else runs without it. The descent stage batteries will " +
                        "not last the week.",
                        c => HasWorking(c, ModuleType.Generator), "build"),

                    new Objective("water", "Close the water loop",
                        "Every drop you brought is every drop you have. The reclaimer " +
                        "does not make water — it stops you losing it.",
                        c => HasWorking(c, ModuleType.LifeSupport), "build"),

                    new Objective("food", "Get something growing",
                        "Rations are finite and the next ship is a long way off. " +
                        "Somebody has to be in the bay for anything to grow.",
                        c => HasWorkingAndStaffed(c, ModuleType.Greenhouse), "crew"),

                    new Objective("site", "Find high ground",
                        "The dish at the base cannot see Earth over the horizon without a " +
                        "relay mast on high ground. There is a ridge on the map. Send " +
                        "somebody to survey it.",
                        c => c.HasTransmissionSite, "map"),

                    new Objective("comms", "Get a signal home",
                        "Build a Comms Array. Until it is up, nobody on Earth knows whether the landing " +
                        "was survived. Nothing is coming, because nobody knows to send it.",
                        c => HasWorking(c, ModuleType.CommsArray), "build"),
                };
            }
        }

        /// <summary>
        /// The second act, once Earth is listening: stop depending on what you landed with,
        /// get further out, grow, and find out who else is transmitting. In play the goals
        /// simply stopped at first contact, on sol 7.
        /// </summary>
        public static IReadOnlyList<Objective> SettlementObjectives
        {
            get
            {
                return new[]
                {
                    new Objective("ice", "Secure a source of water",
                        "The loop always leaks. Find ice on the map, build an Ice Mine on it, and " +
                        "give two people Outpost duty. Upgrading the reclaimer to halve the leak also counts.",
                        c => c.Outposts.Any(o => o.StaffingFraction > 0.0
                                 && o.Definition.ProductionPerSol.ContainsKey(ResourceKind.LifeSupport))
                             || c.WaterRecoveryRate >= WaterRecovery.Tier2, "map"),

                    new Objective("robots", "Build your second robot",
                        "A robot bay is where they are built and charged. They need power, and nothing else.",
                        c => c.Humanoids.Count() >= 2, "build"),

                    new Objective("bay", "Build a vehicle bay",
                        "The rover only goes so far. Anything better has to be assembled under cover.",
                        c => c.HasOperationalVehicleBay || c.Vehicle.CanFly, "build"),

                    new Objective("hopper", "Build a hopper",
                        "It flies. Canyon floors and far rings open up, for a lot more fuel. " +
                        "Find it at the bottom of the Build list once the bay is running.",
                        c => c.Vehicle.CanFly, "build"),

                    new Objective("twelve", "Twelve strong",
                        "People and robots together. Every pod from Earth has the parts for one more robot.",
                        c => c.LivingCrew.Count() >= 12, "crew"),

                    new Objective("signal", "Find who is transmitting",
                        "Something at the far edge of the map has been calling since before you " +
                        "landed. Upgrade the Comms Array to hear where it is, then fly the hopper " +
                        "there. It takes 132 fuel, close to a full tank.",
                        SignalFound, "map"),
                };
            }
        }

        /// <summary>True once somebody has stood at the source of the transmission.</summary>
        public static bool SignalFound(MarsColony colony)
        {
            return colony.Map.Sites.Any(s => s.Kind == Map.MapSiteKind.SignalSource
                && (s.State == Map.MapSiteState.Surveyed || s.State == Map.MapSiteState.Exploited));
        }

        /// <summary>The goals for the act the colony is in.</summary>
        public static IReadOnlyList<Objective> CurrentObjectives(MarsColony colony)
        {
            return colony.Phase == MissionPhase.Blackout ? BlackoutObjectives : SettlementObjectives;
        }

        /// <summary>Objectives still outstanding, in order. Empty means contact is possible.</summary>
        public static IReadOnlyList<Objective> Outstanding(MarsColony colony)
        {
            return BlackoutObjectives.Where(o => !o.IsMet(colony)).ToList();
        }

        /// <summary>
        /// The next thing to do. THE COMPULSION LOOP NEEDS A VISIBLE NEXT GOAL (§3),
        /// and during the prologue this is it.
        /// </summary>
        public static Objective NextObjective(MarsColony colony)
        {
            return Outstanding(colony).FirstOrDefault();
        }

        /// <summary>True when every blackout objective is satisfied.</summary>
        public static bool CanEstablishContact(MarsColony colony)
        {
            return Outstanding(colony).Count == 0;
        }

        /// <summary>Progress through the prologue, 0..1, for a bar the player can watch.</summary>
        public static double BlackoutProgress(MarsColony colony)
        {
            int total = BlackoutObjectives.Count;
            if (total == 0) return 1.0;
            return (total - Outstanding(colony).Count) / (double)total;
        }
    }
}
