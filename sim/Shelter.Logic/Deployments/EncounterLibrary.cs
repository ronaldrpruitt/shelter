using System.Collections.Generic;
using Shelter.Logic.Map;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Deployments
{
    /// <summary>
    /// Authored encounters. CONTENT, NOT CODE — this file is where the game gets
    /// longer, per the governing rule in §1. Every entry follows one shape:
    ///
    ///     a PUSH option — more reward, more oxygen, real risk
    ///     a CAUTIOUS option — less reward, cheap, safe
    ///     sometimes a TURN BACK option — bank everything now
    ///
    /// That shape is the press-your-luck engine. Keep it.
    /// </summary>
    public static class EncounterLibrary
    {
        private static Dictionary<ResourceKind, double> Reward(ResourceKind kind, double amount)
        {
            return new Dictionary<ResourceKind, double> { { kind, amount } };
        }

        public static Encounter DustSlope()
        {
            return new Encounter("dust_slope",
                "A dust-choked slope drops toward the deposit. The regolith here is loose.",
                new List<EncounterChoice>
                {
                    new EncounterChoice("Descend directly — fast, and the footing is bad.",
                        oxygenCost: 18, successChance: 0.60, hoursCost: 12,
                        rewardOnSuccess: Reward(ResourceKind.Materials, 22),
                        doseOnFailure: 4, injuresOnFailure: true),
                    new EncounterChoice("Traverse the rim. Slower, but nobody falls.",
                        oxygenCost: 30, successChance: 0.92, hoursCost: 42,
                        rewardOnSuccess: Reward(ResourceKind.Materials, 12)),
                });
        }

        public static Encounter CollapsedLander()
        {
            return new Encounter("collapsed_lander",
                "A supply lander, decades down. The hull is intact. The tanks might not be.",
                new List<EncounterChoice>
                {
                    new EncounterChoice("Cut into the pressure vessel.",
                        oxygenCost: 22, successChance: 0.55,
                        rewardOnSuccess: Reward(ResourceKind.Materials, 34),
                        doseOnFailure: 9, injuresOnFailure: true),
                    new EncounterChoice("Strip the external panels only.",
                        oxygenCost: 12, successChance: 0.90, hoursCost: 20,
                        rewardOnSuccess: Reward(ResourceKind.Materials, 11)),
                    new EncounterChoice("Photograph it and go home.",
                        oxygenCost: 4, successChance: 1.0, endsDeployment: true),
                });
        }

        public static Encounter SolarWarning()
        {
            // The solar particle event: real, and the best acute threat available
            // precisely because it comes with WARNING. Preparation must matter.
            return new Encounter("spe_warning",
                "Comms relays a flare alert. Particles arrive within the hour.",
                new List<EncounterChoice>
                {
                    new EncounterChoice("Finish the survey. It is one more hour.",
                        oxygenCost: 14, successChance: 0.45,
                        rewardOnSuccess: Reward(ResourceKind.Materials, 26),
                        doseOnFailure: 38),
                    new EncounterChoice("Shelter in the rover and wait it out.",
                        oxygenCost: 26, successChance: 0.95, hoursCost: 40,
                        doseOnFailure: 8),
                    new EncounterChoice("Abort and run for the colony.",
                        oxygenCost: 8, successChance: 1.0, endsDeployment: true),
                });
        }

        public static Encounter IceShelf()
        {
            return new Encounter("ice_shelf",
                "Subsurface ice, shallower than the survey suggested. It is a lot of water.",
                new List<EncounterChoice>
                {
                    new EncounterChoice("Core deep and haul what you can carry.",
                        oxygenCost: 24, successChance: 0.70,
                        rewardOnSuccess: Reward(ResourceKind.LifeSupport, 40),
                        doseOnFailure: 5),
                    new EncounterChoice("Take a shallow sample and mark it for an outpost.",
                        oxygenCost: 10, successChance: 0.95, hoursCost: 18,
                        rewardOnSuccess: Reward(ResourceKind.LifeSupport, 14)),
                });
        }

        /// <summary>
        /// Dark catches the team out. Not a threat that arrives — a CONSEQUENCE of
        /// having spent the day the way you did.
        /// </summary>
        public static Encounter Nightfall()
        {
            return new Encounter("nightfall",
                "The sun is on the horizon and the temperature is already falling. " +
                "It will be eighty below within the hour.",
                new List<EncounterChoice>
                {
                    new EncounterChoice("Work through it. The lamps will hold.",
                        oxygenCost: 20, successChance: 0.50, hoursCost: 30,
                        rewardOnSuccess: Reward(ResourceKind.Materials, 28),
                        doseOnFailure: 3, injuresOnFailure: true),
                    new EncounterChoice("Button up and start back now.",
                        oxygenCost: 8, successChance: 1.0, hoursCost: 10,
                        endsDeployment: true),
                });
        }

        public static Encounter NarrowFissure()
        {
            return new Encounter("fissure",
                "The tube narrows. Somebody would have to go through without a pack.",
                new List<EncounterChoice>
                {
                    new EncounterChoice("Send the smallest crew member through.",
                        oxygenCost: 20, successChance: 0.50,
                        rewardOnSuccess: Reward(ResourceKind.Materials, 30),
                        doseOnFailure: 6, injuresOnFailure: true),
                    new EncounterChoice("Map the entrance and withdraw.",
                        oxygenCost: 9, successChance: 1.0,
                        rewardOnSuccess: Reward(ResourceKind.Materials, 5)),
                });
        }

        /// <summary>
        /// Descent to a flight-only site. THE MOMENT THE HOPPER EARNS ITS FUEL —
        /// and the closest this game gets to piloting: a decision under pressure with
        /// real stakes, rather than a physics minigame that would cost a real-time 3D
        /// terrain renderer and throw out the pre-rendered art pipeline.
        /// </summary>
        public static Encounter Descent()
        {
            return new Encounter("descent",
                "Terrain radar is returning worse numbers than the orbital survey showed. " +
                "Boulder field across the primary landing zone.",
                new List<EncounterChoice>
                {
                    new EncounterChoice("Commit to the primary. The gear can take it.",
                        oxygenCost: 10, successChance: 0.62,
                        rewardOnSuccess: Reward(ResourceKind.Materials, 20),
                        doseOnFailure: 7, injuresOnFailure: true),
                    new EncounterChoice("Divert to the alternate, four kilometres out.",
                        oxygenCost: 28, successChance: 0.93,
                        rewardOnSuccess: Reward(ResourceKind.Materials, 8)),
                    new EncounterChoice("Abort. Burn back to the colony.",
                        oxygenCost: 6, successChance: 1.0, endsDeployment: true),
                });
        }

        // ---------------------------------------------------- scenes by place ---
        //
        // Every destination used to draw from the same three scenes, so by the third trip
        // there was nothing left to read (playtest, 2026-12-22). Each kind of place now has
        // its own pool, and what you can bring home depends on where you went.

        private static EncounterChoice Push(string text, double air, double odds, ResourceKind kind, double amount,
            double hours = 0, double dose = 4, bool hurts = true)
        {
            return new EncounterChoice(text, air, odds, hours, Reward(kind, amount), dose, hurts);
        }

        private static EncounterChoice Careful(string text, double air, double odds, ResourceKind kind, double amount,
            double hours)
        {
            return new EncounterChoice(text, air, odds, hours, Reward(kind, amount));
        }

        private static EncounterChoice Leave(string text)
        {
            return new EncounterChoice(text, oxygenCost: 5, successChance: 1.0, endsDeployment: true);
        }

        private static Encounter Scene(string id, string text, params EncounterChoice[] choices)
        {
            return new Encounter(id, text, choices);
        }

        private const ResourceKind Mats = ResourceKind.Materials, Water = ResourceKind.LifeSupport,
            Food = ResourceKind.Food, Fuel = ResourceKind.Fuel;

        private static Encounter[] IceScenes()
        {
            return new[]
            {
                IceShelf(),
                Scene("ice_scarp",
                    "A scarp has slumped in the night. Clean blue ice is showing at the top of it, and the top is not steady.",
                    Push("Climb and cut from the fresh face.", 20, .58, Water, 46, 14),
                    Careful("Work the fallen blocks at the bottom.", 16, .90, Water, 18, 34)),
                Scene("ice_brine",
                    "The drill comes up wet. Brine, under pressure, and the bit is starting to freeze in.",
                    Push("Keep it turning and fill every tank.", 24, .55, Water, 52, 16, 5, false),
                    Careful("Pull the bit and bag the slush.", 12, .94, Water, 15, 22),
                    Leave("Save the drill. Go home.")),
                Scene("ice_hollow",
                    "The rover's front wheels break through a crust. There is a hollow under you, and ice in the walls.",
                    Push("Lower someone in on the winch.", 22, .60, Water, 44, 24),
                    Careful("Back out slowly and sample the edge.", 14, .92, Water, 12, 28)),
            };
        }

        private static Encounter[] OreScenes()
        {
            return new[]
            {
                DustSlope(),
                Scene("ore_seam",
                    "A dark seam runs along the cliff at head height. The rock above it is cracked right through.",
                    Push("Undercut it. The good ore is at the back.", 20, .57, Mats, 36, 18),
                    Careful("Break off what is already loose.", 14, .92, Mats, 14, 30)),
                Scene("ore_boulders",
                    "A field of iron boulders, fresh from an impact. The best one is half the weight of the rover.",
                    Push("Winch it aboard whole.", 14, .62, Mats, 30, 26, 0),
                    Careful("Split it and carry pieces.", 28, .90, Mats, 20, 36)),
                Scene("ore_dustbowl",
                    "The survey stakes are in a bowl of dust as fine as flour. Nobody can see how deep it is.",
                    Push("Rope up and wade in.", 22, .60, Mats, 32, 20),
                    Careful("Probe the edge with poles.", 18, .93, Mats, 11, 34),
                    Leave("Mark it and go home.")),
            };
        }

        private static Encounter[] WreckScenes()
        {
            return new[]
            {
                CollapsedLander(),
                Scene("wreck_battery",
                    "The power bay still reads live after all these years. Good cells, if nobody bridges them.",
                    Push("Pull the whole pack while it is hot.", 16, .58, Mats, 36, 14, 0),
                    Careful("Discharge it first, then strip it.", 18, .92, Mats, 16, 44)),
                Scene("wreck_tanks", "Two propellant tanks lie clear of the hull. One is ticking in the sun.",
                    Push("Tap the full one.", 18, .60, Fuel, 34, 16, 3),
                    Careful("Drain the cold one.", 14, .93, Fuel, 13, 26)),
                Scene("wreck_galley", "The cargo ring is crushed, but the ration lockers behind it look sealed.",
                    Push("Cut through the ring.", 22, .60, Food, 40, 20),
                    Careful("Reach in and take the nearest locker.", 12, .92, Food, 14, 18)),
                Scene("wreck_log",
                    "The flight recorder is still in its cradle, under a beam that is holding up the roof.",
                    Push("Jack the beam and take the avionics too.", 20, .55, Mats, 40, 24),
                    Careful("Cut the recorder out from outside.", 20, .94, Mats, 12, 36),
                    Leave("Leave it to rest.")),
            };
        }

        private static Encounter[] CacheScenes()
        {
            return new[]
            {
                Scene("pod_chute",
                    "The parachute is still attached, and the wind keeps filling it. The pod rocks each time.",
                    Push("Run in and cut the lines.", 10, .64, Mats, 22, 6, 0),
                    Careful("Wait for the wind to drop.", 14, .95, Mats, 10, 46)),
                Scene("pod_hatch", "It came down on its side with the hatch underneath.",
                    Push("Dig under it.", 24, .62, Food, 32, 20, 0),
                    Careful("Unbolt the far panel instead.", 20, .93, Food, 14, 34)),
                Scene("pod_scatter",
                    "The hold split on the way down. Crates are spread for a kilometre, and the light is going to matter.",
                    Push("Split up and grab everything.", 26, .64, Mats, 34, 24),
                    Careful("Stay together and take the near ones.", 14, .95, Mats, 15, 24)),
                Scene("pod_leak", "One landing tank is venting. The frost is spreading towards the cargo.",
                    Push("Close the valve by hand and keep the fuel.", 16, .60, Fuel, 32, 10, 0),
                    Careful("Move the cargo clear and let it vent.", 18, .95, Mats, 12, 24)),
            };
        }

        private static Encounter[] CaveScenes()
        {
            return new[]
            {
                NarrowFissure(),
                Scene("cave_skylight",
                    "The roof has fallen in further on. A shaft of sun, a long drop, and something pale at the bottom.",
                    Push("Rappel down.", 26, .56, Water, 42, 22),
                    Careful("Lower the camera and a scoop.", 14, .93, Water, 12, 28)),
                Scene("cave_floor", "The floor rings hollow under their boots.",
                    Push("Break through. There is metal in the lava below.", 20, .58, Mats, 36, 18),
                    Careful("Keep to the walls and chip samples.", 18, .94, Mats, 14, 26)),
                Scene("cave_dark", "Four hundred metres in, the radio goes quiet. The tube keeps going.",
                    Push("Lay a line and carry on.", 28, .60, Mats, 38, 26, 0),
                    Careful("Turn at the last good signal.", 12, .96, Mats, 9, 16),
                    Leave("Nobody goes out of contact. Home.")),
            };
        }

        private static Encounter[] RidgeScenes()
        {
            return new[]
            {
                Scene("ridge_scree",
                    "The last hundred metres is loose scree at the angle where it only just stays put.",
                    Push("Straight up with the mast on their backs.", 18, .64, Mats, 20, 12),
                    Careful("Cut a zigzag path.", 26, .95, Mats, 8, 38)),
                Scene("ridge_gust", "There is wind on the crest, enough to lean on. The dish wants to fly.",
                    Push("Raise it now, before it gets worse.", 14, .62, Mats, 22, 8),
                    Careful("Lie flat and wait for a lull.", 20, .94, Mats, 9, 40)),
                Scene("ridge_vein", "From up here they can see a bright vein crossing the next slope down.",
                    Push("Drop down and take some.", 22, .60, Mats, 32, 22),
                    Careful("Photograph it for later.", 8, .98, Mats, 4, 10)),
                Scene("ridge_probe",
                    "An old weather probe is wedged in the rocks at the top, its panel still tilting to follow the sun.",
                    Push("Pry it loose in one piece.", 16, .60, Mats, 28, 14, 0),
                    Careful("Unscrew what will unscrew.", 20, .93, Mats, 13, 30)),
            };
        }

        private static Encounter[] StrangeScenes()
        {
            return new[]
            {
                Scene("strange_edge", "It has edges. Nothing here has edges. Dust does not settle on it.",
                    Push("Touch it.", 14, .50, Mats, 40, 8, 26, false),
                    Careful("Walk round it with every instrument running.", 24, .92, Mats, 12, 38),
                    Leave("Record the position and leave.")),
                Scene("strange_hum",
                    "The suits' heaters all come on at once. Close to the surface, the ground is warm.",
                    Push("Core the warm ground.", 22, .54, Water, 50, 18, 20, false),
                    Careful("Set a sensor and step back.", 16, .95, Mats, 10, 22)),
                Scene("strange_track",
                    "A straight line of shallow pits leads away from it, each exactly as far apart as the last.",
                    Push("Follow them.", 28, .56, Mats, 44, 34, 8),
                    Careful("Cast one and go no further.", 14, .95, Mats, 12, 24)),
            };
        }

        /// <summary>The transmission itself. The far end of the map, and of the story.</summary>
        public static Encounter TheSignal()
        {
            return Scene("the_signal",
                "The carrier wave is so strong it is in their teeth. At the centre of the crater is a small mast, " +
                "hand-made, and beside it a shelter dug into the ground. Somebody lived here.",
                Push("Open the shelter.", 18, .70, Mats, 60, 14, 0, false),
                Careful("Answer first, on the same frequency.", 12, .97, Mats, 25, 20));
        }

        /// <summary>Trouble that belongs to the journey rather than the place.</summary>
        private static Encounter[] RoadScenes()
        {
            return new[]
            {
                SolarWarning(),
                Scene("road_front",
                    "A wall of dust is coming over the horizon, brown at the bottom and pink at the top.",
                    Push("Keep working until it hits.", 16, .52, Mats, 28, 16, 2),
                    new EncounterChoice("Park nose to the wind and sit it out.", 22, .95, 44),
                    Leave("Race it home.")),
                Scene("road_seal",
                    "Somebody's suit is losing pressure. Slowly. The patch kit is rated for exactly this, once.",
                    Push("Patch it and carry on.", 20, .66, Mats, 24, 12, 0),
                    new EncounterChoice("Swap them into the rover and finish short-handed.", 24, .94, 34),
                    Leave("Everyone back in. Home.")),
                Scene("road_wheel", "A wheel motor has seized. The rover will move, but it will not like it.",
                    Push("Strip the motor out here and save it.", 22, .60, Mats, 26, 30, 0),
                    new EncounterChoice("Lock the wheel and drag it.", 12, .92, 36)),
            };
        }

        private static Encounter[] PoolFor(MapSiteKind kind)
        {
            switch (kind)
            {
                case MapSiteKind.IceDeposit: return IceScenes();
                case MapSiteKind.OreDeposit:
                case MapSiteKind.RareMetals: return OreScenes();
                case MapSiteKind.Wreck: return WreckScenes();
                case MapSiteKind.SupplyDrop:
                case MapSiteKind.PreDeployedCache: return CacheScenes();
                case MapSiteKind.LavaTube: return CaveScenes();
                case MapSiteKind.HighGround: return RidgeScenes();
                default: return StrangeScenes();
            }
        }

        private static void Draw(List<Encounter> into, Encounter[] pool, int count, IRandomSource rng)
        {
            List<Encounter> left = new List<Encounter>(pool);
            for (int i = 0; i < count && left.Count > 0; i++)
            {
                int pick = rng.NextInt(0, left.Count);
                into.Add(left[pick]);
                left.RemoveAt(pick);
            }
        }

        /// <summary>
        /// Builds an encounter run for a site: scenes that belong to the place, then trouble
        /// on the way. Deeper rings get more, so the far map is a longer press-your-luck
        /// chain as well as a richer one.
        /// </summary>
        public static List<Encounter> For(MapSite site, IRandomSource rng)
        {
            List<Encounter> run = new List<Encounter>();

            // Looking at ground, knocking on a door or opening a box is not an adventure in itself.
            if (site.Kind == MapSiteKind.BaseSpot || site.Kind == MapSiteKind.Settlement || site.Kind == MapSiteKind.Box)
            {
                if (site.Ring >= 2) Draw(run, RoadScenes(), 1, rng);
                return run;
            }

            // Getting there is the hard part when there is no road.
            if (site.RequiresFlight) run.Add(Descent());

            Draw(run, PoolFor(site.Kind), site.Ring >= 4 ? 3 : 2, rng);

            // Distance means exposure.
            if (site.Ring >= 2) Draw(run, RoadScenes(), 1, rng);

            // The further out, the likelier the day runs out before the work does.
            if (site.Ring >= 3) run.Add(Nightfall());

            // Nothing after this one could matter.
            if (site.Kind == MapSiteKind.SignalSource)
            {
                run.RemoveAll(e => e.Id == "nightfall" || e.Id == "strange_track");
                run.Add(TheSignal());
            }
            return run;
        }
    }
}
