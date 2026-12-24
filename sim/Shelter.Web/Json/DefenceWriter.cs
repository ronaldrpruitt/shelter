using System;
using System.Linq;
using System.Text.Json;
using Shelter.Logic.Colony;
using Shelter.Logic.Crew;
using Shelter.Logic.Mission;
using Shelter.Logic.Modules;

/// <summary>Guards, prisoners, gear and drones, with the prices the fighting screens quote.</summary>
internal static class DefenceWriter
{
    public static void Write(Utf8JsonWriter json, MarsColony colony)
    {
        WriteGuards(json, colony);
        WritePrisoners(json, colony);
        WriteKit(json);
        json.WriteNumber("tradeFor", MarsColony.TradeMaterials);
        LuxuryWriter.Write(json, colony);
        WriteDrones(json, colony);
        WriteGear(json, colony);
        json.WriteBoolean("settled", colony.MarsIsSettled && MissionControl.SignalFound(colony));
        json.WriteNumber("mostGuards", MarsColony.MostGuards);
        json.WriteNumber("gift", MarsColony.GiftMaterials);
        json.WriteNumber("missionFuel", MarsColony.MissionFuel);
        json.WriteNumber("helpFuel", MarsColony.DefendFuel);
        json.WriteNumber("bountyStep", MarsColony.BountyStep);
        json.WriteNumber("highestReward", MarsColony.HighestReward);
        json.WriteNumbers("huntBudgets", MarsColony.HuntBudgets);
        json.WriteNumber("neighbours", colony.Neighbours);
        json.WriteNumber("mostNeighbours", MarsColony.MostNeighbours);
        json.WriteNumber("ransom", MarsColony.RansomMaterials);
    }

    private static void WriteGuards(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteNumber("guards", colony.GuardsOnDuty);
        json.WriteNumber("catchOdds", colony.CatchOdds);
        json.WriteNumber("guests", colony.Guests);
    }

    private static void WritePrisoners(Utf8JsonWriter json, MarsColony colony)
    {
        if (colony.PrisonerOf != null)
        {
            json.WriteString("prisoner", colony.WhoIs(colony.PrisonerOf).Name);
            json.WriteBoolean("outlaw", colony.GangById(colony.PrisonerOf) != null);
            json.WriteBoolean("talked", colony.PrisonerTalked);
            json.WriteBoolean("refused", colony.PrisonerRefused);
            json.WriteBoolean("struggling", colony.IsStruggling(colony.WhoIs(colony.PrisonerOf)));
        }
        json.WriteStrings("locked", colony.Prisoners.Select(id => colony.WhoIs(id)?.Name ?? id));
        json.WriteNumber("prisonerWork", MarsColony.PrisonerWork);
        json.WriteString("prisonersDig", Phrases.NameOf(colony.PrisonersDig));
        json.WriteNumber("prisonRoom", MarsColony.MaxPrisoners - colony.Prisoners.Count);
    }

    private static void WriteKit(Utf8JsonWriter json)
    {
        json.WriteStartObject("kit");
        json.WriteNumber("jet", MarsColony.JetpackCost);
        json.WriteNumber("jetFuel", MarsColony.JetFuel);
        json.WriteNumber("max", CrewMember.MaxKit);
        json.WriteStartArray("cost");
        for (int level = 0; level < CrewMember.MaxKit; level++) json.WriteNumberValue(MarsColony.KitCost(level));
        json.WriteEndArray();
        json.WriteNumber("train", MarsColony.TrainingMaterials);
        json.WriteNumber("seats", MarsColony.EscortSeats);
        json.WriteEndObject();
    }

    private static void WriteDrones(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteStartObject("drones");
        json.WriteNumber("pads", colony.Modules.Count(module => module.Definition.Type == ModuleType.DronePad));
        json.WriteNumber("ready", colony.DronesReady);
        json.WriteNumber("reach", colony.EffectiveReach + colony.DroneReach);
        json.WriteNumber("power", MarsColony.DronePower);
        json.WriteBoolean("armed", colony.DronesArmed);
        json.WriteStartObject("out");
        foreach (DroneFlight drone in colony.Drones)
        {
            json.WriteNumber(drone.TargetId, Math.Max(0, drone.BackSol - colony.Sol));
        }
        json.WriteEndObject();
        json.WriteEndObject();
    }

    private static void WriteGear(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteStartObject("gear");
        json.WriteNumber("weapons", colony.WeaponTier);
        json.WriteNumber("armour", colony.ArmourTier);
        json.WriteNumber("max", MarsColony.MaxGear);
        json.WriteEndObject();
    }
}
