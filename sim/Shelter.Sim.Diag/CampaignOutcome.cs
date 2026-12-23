using Shelter.Logic.Map;

namespace Shelter.Sim.Diag
{
    /// <summary>
    /// What happened in one campaign. Exists so several landing sites can be compared
    /// side by side instead of by reading four hundred lines of log each — the question
    /// "is every site genuinely a different game, none of them simply better" cannot be
    /// answered by looking at one run at a time.
    /// </summary>
    public sealed class CampaignOutcome
    {
        public LandingSite Site { get; set; }
        public int Seed { get; set; }
        public int SolsPlayed { get; set; }

        /// <summary>Sol the last crew member died, or 0 if the colony survived.</summary>
        public int LostAtSol { get; set; }

        public int CrewAlive { get; set; }
        public int CrewLost { get; set; }
        public int Injuries { get; set; }
        public int Deployments { get; set; }
        public int DeploymentsLost { get; set; }
        public int Outposts { get; set; }
        public double ExploredPercent { get; set; }
        public int LostToRival { get; set; }
        public double Water { get; set; }
        public double Food { get; set; }
        public double Materials { get; set; }
        public double Dust { get; set; }
        public int StormSols { get; set; }
        public int ModuleFailures { get; set; }
        public int ContactSol { get; set; }
        public double MeanDoseMSv { get; set; }

        public bool Survived { get { return LostAtSol == 0; } }
    }
}
