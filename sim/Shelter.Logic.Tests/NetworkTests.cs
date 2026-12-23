using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;
using Shelter.Logic.Vehicles;

namespace Shelter.Logic.Tests
{
    /// <summary>
    /// The colonisation layer. A base runs; a NETWORK spreads.
    ///
    /// Directly inspired by the logistics problem at the heart of The Martian:
    /// Watney's 3,200 km drive is not a driving problem, it is a POWER AND SUPPLY
    /// CACHING problem. Reach should be a property of what you have built out there,
    /// not of the vehicle you happen to own.
    /// </summary>
    [TestFixture]
    public class NetworkTests
    {
        private static MarsColony Colony(VehicleTier tier = VehicleTier.Rover)
        {
            MarsColony c = new MarsColony(new FixedRandom(1.0),
                MapGenerator.Generate(new SeededRandom(6), LandingSites.HellasPlanitia));
            c.AddModule(new ModuleInstance("gen1", ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("shop", ModuleCatalog.WorkshopT1));
            // A bay, or there is nowhere to keep fuel — Add() clamps to capacity, so
            // without one the 500 methane below silently evaporates and every
            // deployment is refused for lack of fuel.
            c.AddModule(new ModuleInstance("bay", ModuleCatalog.VehicleBayT1));
            c.SetVehicle(tier);
            c.Resources.Add(ResourceKind.Materials, 600);
            return c;
        }

        [Test]
        public void WithoutANetwork_ReachIsJustTheVehicle()
        {
            MarsColony c = Colony();
            Assert.That(c.EffectiveReach, Is.EqualTo(VehicleCatalog.Rover.MaxRange));
        }

        [Test]
        public void AFuelDepotExtendsYourReach()
        {
            // THE COLONISATION MECHANIC. A rover that can top up at ring 3 no longer
            // has to carry a round trip's worth of methane.
            MarsColony c = Colony();
            int before = c.EffectiveReach;

            c.AddOutpost(new OutpostInstance("depot1", OutpostCatalog.FuelDepot));

            Assert.That(c.EffectiveReach, Is.GreaterThan(before),
                "Reach should become a property of the network, not the vehicle.");
            Assert.That(c.EffectiveReach,
                Is.EqualTo(OutpostCatalog.FuelDepot.Range + OutpostCatalog.FuelDepot.ReachExtension));
        }

        [Test]
        public void AnUnsuppliableDepot_IsJustAShed()
        {
            // A link in a broken chain is worth nothing — which is what makes WHERE
            // you place it a decision rather than a formality.
            MarsColony onFoot = Colony(VehicleTier.Eva);   // range 1
            OutpostInstance stranded = new OutpostInstance("far", OutpostCatalog.FuelDepot);
            onFoot.AddOutpost(stranded);

            Assert.That(onFoot.IsLinked(stranded), Is.False,
                "Ring 3 is unreachable on foot, so nothing can supply it.");
            Assert.That(onFoot.EffectiveReach, Is.EqualTo(VehicleCatalog.Eva.MaxRange),
                "And an unsupplied depot extends nothing.");
        }

        [Test]
        public void MinesAreSelfContained_DepotsAreNot()
        {
            // SOME THINGS CHAIN AND SOME DO NOT. A mine digs, crew live there, a rover
            // collects. A depot is part of a network.
            Assert.That(OutpostCatalog.IceMine.RequiresLink, Is.False);
            Assert.That(OutpostCatalog.OreMine.RequiresLink, Is.False);
            Assert.That(OutpostCatalog.Waystation.RequiresLink, Is.False);
            Assert.That(OutpostCatalog.FuelDepot.RequiresLink, Is.True);
            Assert.That(OutpostCatalog.RelayStation.RequiresLink, Is.True);
        }

        [Test]
        public void DeploymentsUseNetworkReach_NotRawVehicleRange()
        {
            MarsColony c = Colony();
            c.AddCrew(new Shelter.Logic.Crew.CrewMember("c0", "Okonkwo", 3));
            c.Resources.Add(ResourceKind.Fuel, 500);
            c.Map.Sweep(6, 60);

            MapSite beyondRover = c.Map.Candidates.FirstOrDefault(
                s => s.Ring == 4 && !s.RequiresFlight);
            if (beyondRover == null) Assert.Ignore("No suitable ring-4 site in this seed.");

            Assert.That(c.LaunchDeployment(beyondRover.Id, new[] { "c0" }), Is.Null,
                "Out of reach with no network.");

            c.AddOutpost(new OutpostInstance("depot1", OutpostCatalog.FuelDepot));

            Assert.That(c.LaunchDeployment(beyondRover.Id, new[] { "c0" }), Is.Not.Null,
                "The depot put it in range. That is what building outward MEANS.");
        }

        [Test]
        public void RelaysExtendWhatYouCanSEE()
        {
            MarsColony c = Colony();
            int bare = c.DetectionRange;

            c.AddModule(new ModuleInstance("comms", ModuleCatalog.CommsArrayT1));
            int withArray = c.DetectionRange;
            Assert.That(withArray, Is.GreaterThan(bare));

            c.AddOutpost(new OutpostInstance("relay1", OutpostCatalog.RelayStation));
            Assert.That(c.DetectionRange, Is.GreaterThanOrEqualTo(withArray),
                "A relay on high ground sees further than the mast at home.");
        }

        [Test]
        public void ADeepSpaceArraySeesFurtherThanASimpleMast()
        {
            MarsColony basic = Colony();
            basic.AddModule(new ModuleInstance("c1", ModuleCatalog.CommsArrayT1));

            MarsColony deep = Colony();
            deep.AddModule(new ModuleInstance("c1", ModuleCatalog.CommsArrayT2));

            Assert.That(deep.DetectionRange, Is.GreaterThan(basic.DetectionRange));
        }

        [Test]
        public void TheColonyHasThingsWorthBuildingNow()
        {
            // A base runs; a network spreads. Twelve module types and five kinds of
            // remote installation is enough to make expansion a plan rather than a
            // sequence of identical greenhouses.
            Assert.That(ModuleCatalog.All.Count, Is.GreaterThanOrEqualTo(12));
            Assert.That(OutpostCatalog.All.Count, Is.GreaterThanOrEqualTo(5));
            Assert.That(OutpostCatalog.All.Select(o => o.Role).Distinct().Count(),
                Is.GreaterThanOrEqualTo(4), "And they should do different jobs.");
        }
    }
}
