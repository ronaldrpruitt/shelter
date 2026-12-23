using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Shelter.Logic.Colony;
using Shelter.Logic.Conflict;
using Shelter.Logic.Content;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Persistence;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;
using Shelter.Logic.Vehicles;

[JsonSourceGenerationOptions(IncludeFields = true)]
[JsonSerializable(typeof(ColonySnapshot))]
internal partial class SaveJson : JsonSerializerContext { }

/// <summary>One game being played: the colony, its random numbers and the raid on screen, if there is one.</summary>
internal sealed class GameSession
{
    private readonly SeededRandom _random;
    private int _nextId;

    private GameSession(MarsColony colony, SeededRandom random, int nextId)
    {
        Colony = colony;
        _random = random;
        _nextId = nextId;
    }

    public MarsColony Colony { get; }

    /// <summary>The raid being fought on screen, or null.</summary>
    public Skirmish Fight { get; set; }

    public static GameSession Start(string siteId, int seed)
    {
        SeededRandom random = new SeededRandom(seed);
        ColonyMap map = MapGenerator.Generate(new SeededRandom(seed + 1), LandingSites.ById(siteId));
        MarsColony colony = new MarsColony(random, map);

        AddLandingModules(colony);
        colony.AddLandingParty();
        colony.StartConflict(new SeededRandom(seed + 2));
        colony.SettleRegion(new SeededRandom(seed + 3));
        AddLandingStores(colony.Resources);
        colony.SetVehicle(VehicleTier.Rover);
        colony.RivalClaimIntervalSols = 40;
        colony.RivalReach = 3;
        colony.Map.Sweep(2, 4);
        colony.Tick();                       // landing sol: the autopilot puts everyone to work
        return new GameSession(colony, random, nextId: 1);
    }

    public static GameSession FromSave(string save)
    {
        ColonySnapshot snapshot = JsonSerializer.Deserialize(save, SaveJson.Default.ColonySnapshot);
        MarsColony colony = ColonySerializer.Restore(snapshot, out SeededRandom random);
        colony.StartConflict(new SeededRandom(snapshot.RandomSeed + 2));          // saves from before there were rivals
        colony.SettleRegion(new SeededRandom(snapshot.RandomSeed + 3));
        int idsInUse = colony.Modules.Count + colony.Outposts.Count + colony.UnderConstruction.Count();
        return new GameSession(colony, random, nextId: 1 + idsInUse);
    }

    public string ToSave()
    {
        return JsonSerializer.Serialize(ColonySerializer.Capture(Colony, _random), SaveJson.Default.ColonySnapshot);
    }

    /// <summary>An id nothing in the colony has yet.</summary>
    public string FreshId(string stem)
    {
        string id;
        do id = stem + "-" + _nextId++;
        while (IsTaken(id));
        return id;
    }

    private bool IsTaken(string id)
    {
        return Colony.ModuleById(id) != null
            || Colony.OutpostById(id) != null
            || Colony.UnderConstruction.Any(project => project.Id == id);
    }

    /// <summary>The landing loadout the balance harness is tuned against (PlaySession / Campaign).</summary>
    private static void AddLandingModules(MarsColony colony)
    {
        foreach ((string id, ModuleDefinition definition) in new[]
        {
            ("hab1", ModuleCatalog.HabitatT1), ("ls1", ModuleCatalog.LifeSupportT1),
            ("gh1", ModuleCatalog.GreenhouseT1), ("gh2", ModuleCatalog.GreenhouseT1),
            ("shop", ModuleCatalog.WorkshopT1), ("fuel", ModuleCatalog.FuelPlantT1),
            ("gen1", ModuleCatalog.GeneratorT1), ("gen2", ModuleCatalog.GeneratorT1),
            ("gen3", ModuleCatalog.GeneratorT1),
        })
        {
            colony.AddModule(new ModuleInstance(id, definition));
        }
    }

    private static void AddLandingStores(ResourcePool stores)
    {
        stores.Add(ResourceKind.Food, 600);
        stores.Add(ResourceKind.Materials, 220);
        stores.Add(ResourceKind.LifeSupport, 2000);
        stores.Add(ResourceKind.Fuel, 140);
    }
}
