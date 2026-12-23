using System;
using System.Collections.Generic;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Deployments
{
    /// <summary>
    /// One option at an encounter. Every choice trades OXYGEN — the clock — against
    /// reward and risk, so the tension lives in the choosing rather than in waiting.
    /// See GAME-PLAN.md §3.
    /// </summary>
    public sealed class EncounterChoice
    {
        public EncounterChoice(
            string text,
            double oxygenCost,
            double successChance,
            double hoursCost = 0.0,
            IDictionary<ResourceKind, double> rewardOnSuccess = null,
            double doseOnFailure = 0.0,
            bool injuresOnFailure = false,
            bool endsDeployment = false)
        {
            if (successChance < 0.0 || successChance > 1.0)
                throw new ArgumentOutOfRangeException(nameof(successChance));

            Text = text;
            OxygenCost = oxygenCost;
            // Careful work takes LONGER. If a choice does not say how long it takes,
            // assume time roughly tracks the air you breathe doing it.
            HoursCost = hoursCost > 0.0 ? hoursCost : oxygenCost * 0.9;
            SuccessChance = successChance;
            RewardOnSuccess = new Dictionary<ResourceKind, double>(
                rewardOnSuccess ?? new Dictionary<ResourceKind, double>());
            DoseOnFailure = doseOnFailure;
            InjuresOnFailure = injuresOnFailure;
            EndsDeployment = endsDeployment;
        }

        public string Text { get; }

        /// <summary>Suit oxygen spent. Run out and the team is in real trouble.</summary>
        public double OxygenCost { get; }

        /// <summary>
        /// Daylight spent. THE SECOND CLOCK, and it pulls against the first.
        ///
        /// The cautious option costs less oxygen and MORE TIME — traversing the rim
        /// instead of descending the slope is safer and slower. So playing it safe all
        /// day is its own way of getting caught out after dark, which is what makes
        /// two clocks better than one.
        /// </summary>
        public double HoursCost { get; }

        /// <summary>
        /// Base odds before crew skill. Shown to the player BEFORE committing —
        /// borrowed from XCOM and Total War: a visible number you weigh is a
        /// decision; a hidden one is a slot machine.
        /// </summary>
        public double SuccessChance { get; }

        public Dictionary<ResourceKind, double> RewardOnSuccess { get; }

        /// <summary>Radiation taken when this goes wrong — a shielding breach, a delay outside.</summary>
        public double DoseOnFailure { get; }

        public bool InjuresOnFailure { get; }

        /// <summary>True for "turn back" — banks what you have and goes home safe.</summary>
        public bool EndsDeployment { get; }
    }
}
