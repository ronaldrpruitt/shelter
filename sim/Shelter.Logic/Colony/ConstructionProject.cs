using System;

namespace Shelter.Logic.Colony
{
    /// <summary>What a construction project produces.</summary>
    public enum ProjectKind
    {
        /// <summary>A new module appears when the work is done.</summary>
        NewModule = 0,

        /// <summary>
        /// An existing module is rebuilt to a higher tier.
        ///
        /// The old one keeps running until the new one is ready.
        /// </summary>
        Upgrade = 1,

        /// <summary>A remote outpost is established at a surveyed site.</summary>
        Outpost = 2,

        /// <summary>A vehicle assembled in the bay. Nothing is added to the base; the transport changes.</summary>
        Vehicle = 3,

        /// <summary>A humanoid. It joins the crew when it is finished.</summary>
        Humanoid = 4
    }

    /// <summary>
    /// Something being built, over time, by machines.
    ///
    /// YOU DO NOT BUILD MARS BY HAND. A handful of people cannot erect habitats and
    /// assemble solar farms in their spare time while also running a greenhouse —
    /// and no serious mission study assumes they would. Construction is robotic:
    /// autonomous rigs, sintered regolith, prefabricated sections landed and mated.
    /// Crew SUPERVISE; they do not carry.
    ///
    /// So build rate is gated by FABRICATION CAPACITY, not headcount. That is both
    /// accurate and a better constraint: it paces expansion without taxing the
    /// allocation puzzle, and it means a colony cannot sprawl the instant it has
    /// materials.
    /// </summary>
    public sealed class ConstructionProject
    {
        public ConstructionProject(string id, string what, double workRequired,
            ProjectKind kind = ProjectKind.NewModule)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Id required.", nameof(id));
            if (workRequired <= 0.0) throw new ArgumentOutOfRangeException(nameof(workRequired));
            Id = id;
            What = what;
            WorkRequired = workRequired;
            WorkDone = 0.0;
            Kind = kind;
        }

        /// <summary>What this project does when it finishes.</summary>
        public ProjectKind Kind { get; }

        public string Id { get; }

        /// <summary>Where an outpost is going up. Null for work at the base.</summary>
        public string SiteId { get; internal set; }

        /// <summary>Human-readable label — "Habitat Ring", "Solar Array".</summary>
        public string What { get; }

        /// <summary>Fabrication-hours needed. Bigger structures take longer.</summary>
        public double WorkRequired { get; }

        public double WorkDone { get; private set; }

        /// <summary>Somebody paid extra to have it done in two sols.</summary>
        public bool IsRushed { get; internal set; }

        public bool IsComplete { get { return WorkDone >= WorkRequired; } }

        /// <summary>Progress 0..1, for a build bar the player can watch tick.</summary>
        public double Progress
        {
            get { return WorkRequired <= 0.0 ? 1.0 : Math.Min(1.0, WorkDone / WorkRequired); }
        }

        /// <summary>Sols remaining at the given fabrication rate.</summary>
        public int SolsRemainingAt(double ratePerSol)
        {
            if (ratePerSol <= 0.0) return int.MaxValue;
            return (int)Math.Ceiling((WorkRequired - WorkDone) / ratePerSol);
        }

        internal void ApplyWork(double amount)
        {
            if (amount <= 0.0) return;
            WorkDone += amount;
        }

        public override string ToString()
        {
            return What + "  " + (Progress * 100).ToString("F0") + "%";
        }
    }
}
