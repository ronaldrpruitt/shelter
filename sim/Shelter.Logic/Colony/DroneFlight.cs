namespace Shelter.Logic.Colony
{
    /// <summary>A drone in the air. TargetId is a map site or a rival.</summary>
    public sealed class DroneFlight
    {
        /// <summary>Stands in for a target while a drone flown by hand sits on its pad.</summary>
        internal const string Charging = "charging";

        /// <summary>Stands in for a target while the workshop replaces a lost drone.</summary>
        internal const string Rebuilding = "rebuilding";

        public string TargetId;
        public int BackSol;
    }
}
