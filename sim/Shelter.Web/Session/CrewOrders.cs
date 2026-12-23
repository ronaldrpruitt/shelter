using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Colony;
using Shelter.Logic.Crew;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;

/// <summary>Passes orders about people to the colony. Each answers "" or why not.</summary>
internal static class CrewOrders
{
    public static string Launch(MarsColony colony, string siteId, List<string> team, List<string> guards)
    {
        if (colony.PendingRaid != null) return "The base is under attack.";
        MapSite site = colony.Map.ById(siteId);
        if (site == null || !site.IsAvailable) return "Nothing left to do there.";
        if (team.Count == 0) return "Pick at least one person.";
        if (colony.ExpeditionTo(siteId) != null) return "A team is already on it.";
        List<string> everyone = team.Union(guards).ToList();
        bool needsVehicle = !MarsColony.IsWalk(site) && !colony.GoesByJet(site, everyone);
        if (needsVehicle && site.Ring > colony.EffectiveReach) return "Only robots with a jetpack get that far.";
        if (needsVehicle && colony.Driving != null)
            return "The " + colony.Vehicle.DisplayName.ToLowerInvariant() + " is out with another team.";
        if (needsVehicle && colony.Sol < colony.VehicleReadySol)
        {
            return "The " + colony.Vehicle.DisplayName.ToLowerInvariant() + " is being serviced. Ready in "
                + (colony.VehicleReadySol - colony.Sol) + " sols.";
        }
        double fuel = colony.TripFuel(site, everyone);
        if (!colony.Resources.Has(ResourceKind.Fuel, fuel)) return "Needs " + fuel.ToString("F0") + " fuel.";
        return colony.SendExpedition(siteId, team, guards) ? "" : "That team cannot make this trip.";
    }

    /// <summary>Puts somebody on a particular building's roster, by hand.</summary>
    public static string Post(MarsColony colony, string crewId, string moduleId)
    {
        ModuleInstance module = colony.ModuleById(moduleId);
        CrewMember member = colony.CrewById(crewId);
        if (module == null || member == null) return "That is not there any more.";
        if (!colony.CanDefend(member) && member.Assignment != AssignmentKind.Outpost) return member.Name + " is not free.";
        if (module.Definition.CrewSlots <= 0) return "Nobody needs to work in there.";
        if (module.AssignedCrewIds.Contains(crewId)) return "";
        if (module.AssignedCrewIds.Count >= module.Definition.CrewSlots) FreeFirstPlace(colony, module);
        return colony.AssignCrewToModule(crewId, moduleId) ? "" : member.Name + " cannot work there.";
    }

    /// <summary>Sends somebody to work at one of our mines, and keeps them on that job.</summary>
    public static string WorkAt(MarsColony colony, string crewId, string outpostId)
    {
        CrewMember member = colony.CrewById(crewId);
        if (member == null || !colony.CanDefend(member)) return "Nobody is free right now.";
        if (!colony.AssignCrewToOutpost(crewId, outpostId, fromAutopilot: true)) return "There is no room for anybody else.";
        member.SetStandingOrder(StandingOrder.OutpostDuty);
        return "";
    }

    /// <summary>Better gear or a hard week for one person.</summary>
    public static string Kit(MarsColony colony, string crewId, string what)
    {
        return Phrases.Sentence(what switch
        {
            "train" => colony.TrainPerson(crewId),
            "jet" => colony.BuyJetpack(crewId),
            "spy" => colony.TrainPerson(crewId, Field.Spying),
            _ when Enum.TryParse(what, out Talent talent) => colony.TeachTalent(crewId, talent),
            _ => colony.BuyKit(crewId),
        });
    }

    /// <summary>The new arrival takes over; whoever was there goes back on call.</summary>
    private static void FreeFirstPlace(MarsColony colony, ModuleInstance module)
    {
        CrewMember replaced = colony.CrewById(module.AssignedCrewIds[0]);
        colony.AssignCrew(replaced.Id, AssignmentKind.Maintenance);
        replaced.SetStandingOrder(StandingOrder.Operations);
    }
}
