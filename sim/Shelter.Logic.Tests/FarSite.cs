using Shelter.Logic.Colony;
using Shelter.Logic.Map;

namespace Shelter.Logic.Tests
{
    /// <summary>A place that is too far to walk to, and near enough for the rover.</summary>
    internal static class FarSite
    {
        public static string AddTo(MarsColony colony, string id)
        {
            MapSite site = new MapSite(id, id, 3, MapSiteKind.OreDeposit, 1.0, 45, 3);
            colony.Map.Add(site);
            site.Detect();
            return id;
        }
    }
}
