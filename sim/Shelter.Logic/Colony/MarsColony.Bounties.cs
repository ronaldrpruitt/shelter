using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// A price on their heads. Whoever is robbed puts one up, and so can you. Then everybody's hunters are after them,
    /// and whoever brings them in is paid (asked for, 2026-12-23).
    /// </summary>
    public sealed partial class MarsColony
    {
        public const double BountyStep = 30.0, HighestReward = 240.0;
        private const double RobbedColonyPays = 20.0, OffersReward = .5;

        /// <summary>Chance per sol that a colony's hunters bring them in, for each material of reward.</summary>
        private const double HuntersPerMaterial = .0004;

        /// <summary>Raises the price on a gang, whether you know their camp or not. Null, or why not.</summary>
        public string PostBounty(string gangId)
        {
            Gang gang = GangById(gangId);
            if (gang == null || !gang.IsAround()) return "nobody is there any more";
            if (gang.Reward + BountyStep > HighestReward) return "nobody could want them more";
            if (!Affords(BountyStep)) return "needs " + BountyStep.ToString("F0") + " materials";
            Resources.Consume(ResourceKind.Materials, BountyStep);
            gang.Reward += BountyStep;
            gang.WantedBy = "you";
            return null;
        }

        /// <summary>They can only promise what they have to spare.</summary>
        private void WantRevenge(Rival victim, Gang gang, TickReport report)
        {
            bool canPay = victim.Stores >= TheyKeepBack && gang.Reward + RobbedColonyPays <= HighestReward;
            if (!canPay || _rng.NextDouble() >= OffersReward) return;
            Stock(victim, -RobbedColonyPays / 5.0);
            gang.Reward += RobbedColonyPays;
            gang.WantedBy = victim.Name;
            report.AddNews("bandits", victim.Name + " wants " + gang.Called() + ". Reward: " + gang.Reward.ToString("F0") + " materials");
        }

        /// <summary>The bigger the gang, the fewer dare. The bigger the reward, the more.</summary>
        private void SendOtherHunters(Gang gang, TickReport report)
        {
            if (_rng.NextDouble() >= gang.Reward * HuntersPerMaterial * 2.0 / (1.0 + gang.Men)) return;
            List<Rival> colonies = _rivals.Where(r => !r.Beaten && r.Strength > 1).ToList();
            if (colonies.Count == 0) return;
            Rival hunters = colonies[_rng.NextInt(0, colonies.Count)];
            Stock(hunters, gang.Reward / 5.0);
            Disband(gang, hunters.Name + " brought in " + gang.Called() + " and got the reward", report);
        }

        /// <summary>For bringing them in yourself.</summary>
        private double CollectReward(Gang gang)
        {
            double reward = gang.Reward;
            gang.Reward = 0.0;
            return reward;
        }
    }
}
