using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Crew;
using Shelter.Logic.Deployments;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;
using Shelter.Logic.Vehicles;

namespace Shelter.Logic.Colony
{
    /// The vehicle, and the teams that leave in it.
    public sealed partial class MarsColony
    {
        /// <summary>
        /// Sets the vehicle with NO checks. Persistence and test fixtures only — gameplay
        /// must go through <see cref="TryUpgradeVehicle"/>, which charges for it.
        /// </summary>
        public void SetVehicle(VehicleTier tier) { Vehicle = VehicleCatalog.For(tier); }

        /// <summary>
        /// Buys a transport upgrade. Needs an operational vehicle bay and the materials.
        ///
        /// THE BAY GATES ASSEMBLY, NOT DRIVING. You can drive the rover off the descent
        /// stage ramp; you cannot assemble a suborbital hopper in the open. Requiring a bay
        /// to operate the vehicle you LANDED with was tried and was wrong — the bay's 5
        /// power per sol taxed every colony from sol 1 and collapsed the dustiest site
        /// (Hellas went 4/5 to 1/5, silting to 82% dust) for a rule nobody had asked for.
        ///
        /// This is what gives Valles Marineris a real trade instead of a fake one: its good
        /// ground is flight-only, so the site is a wager that you can afford a hopper — a
        /// bay plus 140 materials — before the water runs out. Free upgrades meant there
        /// was nothing to wager.
        /// </summary>
        /// <param name="tier">The vehicle to build.</param>
        /// <param name="reason">Why not, in the words the UI should use.</param>
        public bool TryUpgradeVehicle(VehicleTier tier, out string reason)
        {
            VehicleDefinition next = VehicleCatalog.For(tier);
            reason = WhyNotUpgradeTo(next);
            if (reason != null) return false;

            Resources.Consume(ResourceKind.Materials, next.UpgradeCostMaterials);
            Vehicle = next;
            return true;
        }

        private string WhyNotUpgradeTo(VehicleDefinition next)
        {
            if (next == null) return "no such vehicle";
            if (next.Tier <= Vehicle.Tier) return "already have " + Vehicle.DisplayName;
            if (!HasOperationalVehicleBay) return "needs an operational vehicle bay";
            if (Affords(next.UpgradeCostMaterials)) return null;
            return "needs " + next.UpgradeCostMaterials + " materials (have "
                + Resources.AmountOf(ResourceKind.Materials).ToString("F0") + ")";
        }

        /// <summary>
        /// Starts assembling the next vehicle in the bay. Charged now, driven when finished:
        /// the workshop builds it like anything else.
        /// </summary>
        public ConstructionProject QueueVehicle(out string reason)
        {
            VehicleTier tier = Vehicle.Tier + 1;
            VehicleDefinition next = tier > VehicleTier.Lander ? null : VehicleCatalog.For(tier);
            reason = WhyNotAssemble(next);
            if (reason != null) return null;

            Resources.Consume(ResourceKind.Materials, next.UpgradeCostMaterials);
            ConstructionProject project = new ConstructionProject(
                "vehicle" + (int)tier, next.DisplayName, next.UpgradeCostMaterials * 0.5, ProjectKind.Vehicle);
            _building.Add(project);
            return project;
        }

        private string WhyNotAssemble(VehicleDefinition next)
        {
            if (next == null) return "there is nothing better to build";
            if (_building.Any(p => p.Kind == ProjectKind.Vehicle)) return "already being built";
            if (!HasOperationalVehicleBay) return "needs a working vehicle bay";
            if (!CanQueueBuilds) return "nobody is in the workshop";
            if (!Affords(next.UpgradeCostMaterials)) return "needs " + next.UpgradeCostMaterials + " materials";
            return null;
        }

        /// <summary>A bay that is built and working. Without one, nothing above EVA flies.</summary>
        public bool HasOperationalVehicleBay
        {
            get
            {
                return _modules.Any(m => m.Definition.Type == ModuleType.VehicleBay && m.IsOperational);
            }
        }

        // ------------------------------------------------------- deployments ---

        /// <summary>
        /// Sends a team out. THIS IS THE COST THAT MAKES EXPLORATION A DECISION:
        /// the crew leave their posts, so production drops for as long as they are
        /// gone. Fuel is spent up front, and the vehicle must be able to reach.
        ///
        /// Returns null when the mission cannot be mounted, so the caller can show
        /// the player WHY rather than failing silently.
        /// </summary>
        public Deployment LaunchDeployment(string siteId, IList<string> crewIds)
        {
            List<CrewMember> team = PrepareTrip(siteId, crewIds);
            return team == null ? null : MakeDeployment(Map.ById(siteId), team);
        }

        /// <summary>Checks everything, spends the fuel and pulls the team off their posts. Null when it cannot be done.</summary>
        private List<CrewMember> PrepareTrip(string siteId, IList<string> crewIds, int escorts = 0)
        {
            MapSite site = Map.ById(siteId);
            if (site == null || !site.IsAvailable) return null;
            if (crewIds == null || crewIds.Count == 0) return null;
            if ((!CanReach(site) && !CanFlyTo(site, crewIds)) || !HasSeatsFor(crewIds.Count, escorts)) return null;

            List<CrewMember> team = crewIds.Select(CrewById).ToList();
            if (team.Any(member => member == null || !member.CanEva || IsAway(member) || IsOutThere(member))) return null;   // dose ceiling, injury, death
            if (!IsWalk(site) && !GoesByJet(site, crewIds) && Sol < VehicleReadySol) return null;

            double fuel = TripFuel(site, crewIds);
            if (!Resources.Has(ResourceKind.Fuel, fuel)) return null;
            Resources.Consume(ResourceKind.Fuel, fuel);

            foreach (CrewMember member in team) LeavePostFor(member, AssignmentKind.Deployment);
            return team;
        }

        /// <summary>Everything this near is walked to.</summary>
        private const int WalkingRing = 1;

        /// <summary>
        /// Near places are reached on foot: no fuel, and the vehicle stays free for the far ones (asked for,
        /// 2026-12-23).
        /// </summary>
        public static bool IsWalk(MapSite site) { return site.Ring <= WalkingRing && !site.RequiresFlight; }

        public double TripFuel(MapSite site) { return IsWalk(site) ? 0.0 : Vehicle.FuelCostFor(site.Ring); }

        /// <summary>
        /// Network reach, not raw vehicle range — a depot out there is what lets
        /// you go further than the rover could carry fuel for.
        /// </summary>
        private bool CanReach(MapSite site)
        {
            return site.Ring <= EffectiveReach && (!site.RequiresFlight || Vehicle.CanFly);
        }

        private bool HasSeatsFor(int people, int escorts)
        {
            return people - escorts <= Vehicle.CrewCapacity && escorts <= EscortSeats && escorts < people;
        }

        /// <summary>
        /// Off their post and out of the door, remembering what they did before.
        ///
        /// Going out is the player's decision by definition — the autopilot would never have
        /// sent anybody. They go to Manual so it cannot reel them back in on the next tick,
        /// and get their old order back when they are home. A trip is not a career change.
        /// </summary>
        private void LeavePostFor(CrewMember member, AssignmentKind job)
        {
            DetachFromCurrentModule(member);
            member.AssignTo(job);
            if (member.StandingOrder != StandingOrder.Manual)
                member.OrderBeforeDeployment = member.StandingOrder;
            member.SetStandingOrder(StandingOrder.Manual);
        }

        private Deployment MakeDeployment(MapSite site, List<CrewMember> team)
        {
            Deployment trip = new Deployment(site, Vehicle, team.Select(m => m.Id).ToList(),
                EncounterLibrary.For(site, _rng), _rng,
                startingOxygen: 100.0, effectiveReach: EffectiveReach,
                daylightHours: 100.0,
                shelterQuality: ShelterAt(site));
            // A place a drone has filmed is a place you can plan for.
            double charted = site.Charted ? Deployment.OddsWhenCharted : 0.0;
            trip.SetTeam(team.Count, team.Max(m => m.LevelIn(Field.Scouting)), charted);
            return trip;
        }

        /// <summary>
        /// A manned installation beats the cabin you arrived in; the cabin beats nothing at
        /// all. Pressurised rovers are real shelter — just not enough of it to retire the
        /// night clock.
        /// </summary>
        private ShelterQuality ShelterAt(MapSite site)
        {
            if (HasShelterNear(site.Ring)) return ShelterQuality.Installation;
            return Vehicle.Pressurised ? ShelterQuality.Vehicle : ShelterQuality.None;
        }

        /// <summary>
        /// First sol the vehicle can leave again.
        ///
        /// TRIPS TAKE A TOLL BUT NEVER A WAIT. The trip itself is still decided in a minute
        /// of play, with no timer. What it costs is the next one: the vehicle is serviced,
        /// longer for a longer drive. Before this only fuel limited exploration, and a full
        /// tank bought four trips in one sol with the same two people.
        /// </summary>
        public int VehicleReadySol { get; internal set; }

        /// <summary>The team's best rating, which is what a decision is rolled against.</summary>
        public int TeamSkill(Deployment deployment)
        {
            return deployment.CrewIds.Select(CrewById).Where(m => m != null)
                .Select(m => m.Skill).DefaultIfEmpty(3).Max();
        }

        /// <summary>
        /// Brings a finished deployment home: banks the haul, applies dose and
        /// injuries to the actual people who went, and returns survivors to duty.
        ///
        /// A LOST deployment still returns its crew — but with nothing, having taken
        /// the full dose, and injured. Running out of oxygen is a disaster, not a
        /// death sentence; the punishment is the wasted trip and the wrecked people.
        /// </summary>
        public DeploymentOutcome RecoverDeployment(Deployment deployment)
        {
            if (deployment == null) throw new ArgumentNullException(nameof(deployment));
            if (deployment.State == DeploymentState.InProgress)
                throw new InvalidOperationException("That team is still out there.");

            return Bank(deployment.Target, new Expedition
            {
                SiteId = deployment.Target.Id,
                CrewIds = deployment.CrewIds.ToList(),
                Haul = deployment.Haul.ToDictionary(entry => entry.Key, entry => entry.Value),
                Injured = deployment.Injured.ToList(),
                Dose = deployment.AccruedDose,
                Lost = deployment.State == DeploymentState.Lost,
            });
        }

        /// <summary>Unloads the vehicle and hands everybody back to the job they had.</summary>
        private DeploymentOutcome Bank(MapSite site, Expedition trip)
        {
            DeploymentOutcome outcome = new DeploymentOutcome { Site = site };
            StoreHaul(trip.Haul, outcome);

            Scrap = ScrapFromATrip;
            if (!IsWalk(site) && !trip.ByJet)
                VehicleReadySol = Sol + 1 + (BestTier(ModuleType.VehicleBay) > 1 ? site.Ring / 2 : site.Ring);

            List<CrewMember> team = AliveAmong(trip.CrewIds);
            foreach (CrewMember member in team) BringHome(member, trip, outcome);
            foreach (CrewMember member in team) LearnFromTrip(member, trip, outcome);

            outcome.Surveyed = !trip.Lost && site.Survey();
            outcome.Lost = trip.Lost;
            return outcome;
        }

        private void StoreHaul(Dictionary<ResourceKind, double> haul, DeploymentOutcome outcome)
        {
            foreach (KeyValuePair<ResourceKind, double> entry in haul)
            {
                double wasted = Resources.Add(entry.Key, entry.Value);
                outcome.Banked[entry.Key] = entry.Value - wasted;
                if (wasted > 0.0) outcome.WastedForLackOfStorage += wasted;
            }
        }

        private static void BringHome(CrewMember member, Expedition trip, DeploymentOutcome outcome)
        {
            member.AccrueDose(trip.Dose + (trip.Lost ? 25.0 : 0.0));
            if (trip.Lost || trip.Injured.Contains(member.Id))
            {
                member.Injure(trip.Lost ? 12 : 6);
                outcome.Injured.Add(member.Name);
            }
            if (member.Assignment == AssignmentKind.Deployment && member.IsAvailable)
                member.AssignTo(AssignmentKind.Idle);

            // THEY ARE HOME. Hand them back to the autopilot with the job they had
            // before they left, or they stand in the airlock forever.
            member.SetStandingOrder(member.OrderBeforeDeployment);
        }

        /// <summary>Guards learn guarding, whether or not anybody turned up. The rest learn the country.</summary>
        private void LearnFromTrip(CrewMember member, Expedition trip, DeploymentOutcome outcome)
        {
            bool isGuard = trip.GuardIds.Contains(member.Id);
            Field field = isGuard ? Field.Combat : Field.Scouting;
            double lesson = isGuard ? Lesson(member, field, trip.GuardIds.Select(CrewById)) : 1.0;
            double experience = trip.Lost ? Experience.PerLostTrip : Experience.PerTrip;
            if (member.Learn(field, experience * lesson))
                outcome.Promotions.Add(new Promotion(member.Name, field, member.LevelIn(field)));
        }
    }
}
