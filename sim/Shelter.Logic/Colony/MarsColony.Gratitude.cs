using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Content;
using Shelter.Logic.Map;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// THANKS (asked for, 2026-12-23: "I keep sending these colonies things and I'm really not getting anything in
    /// return"). Whoever was helped sends something back some sols later. Not every leader does, and one who
    /// keeps taking can be told so to their face.
    /// </summary>
    public sealed partial class MarsColony
    {
        /// <summary>Times somebody can take without giving before you have a point.</summary>
        public const int EnoughFavours = 2;

        private const int SoonestThanks = 3, ThanksWithin = 5;
        private const double Thanks = 50.0, ThanksForLives = 60.0, OddsOfATip = .88;
        private const double OddsOfAParty = .15, OddsOfAnAward = .3, OddsOfALuxury = .7, OddsOfSmallKnowledge = .76;
        private const double OddsOfAPerson = .3, OddsOfKnowledge = .6;
        private const int Rarest = 3;

        /// <summary>How likely each character is to send something back. In the order of Character.</summary>
        private static readonly double[] Gratitude = { .6, .9, .95, .85, .35, .95 };

        public static bool OwesAFavour(Rival rival) { return rival.Unreturned >= EnoughFavours && !rival.AtWar; }

        /// <summary>You helped them. Whether they mean to give something back is up to who they are.</summary>
        private void Remember(Rival rival, bool savedLives)
        {
            rival.Unreturned++;
            if (!savedLives && _rng.NextDouble() >= Gratitude[(int)rival.Character]) return;
            rival.ThanksForLives |= savedLives;
            if (rival.ThanksSol == 0) rival.ThanksSol = Sol + SoonestThanks + _rng.NextInt(0, ThanksWithin);
        }

        private void AdvanceThanks(Rival rival, TickReport report)
        {
            if (rival.ThanksSol == 0 || Sol < rival.ThanksSol) return;
            bool savedLives = rival.ThanksForLives;
            rival.ThanksSol = 0;
            rival.ThanksForLives = false;
            if (rival.AtWar) return;
            rival.Unreturned = 0;
            report.AddNews("thanks", rival.Name + " " + (savedLives ? RewardForLives(rival) : SmallReward(rival)));
        }

        /// <summary>Somebody to live with you, what they know, or the best bottle they have. And always a medal.</summary>
        private string RewardForLives(Rival rival)
        {
            Awards++;
            Resources.Add(ResourceKind.Materials, ThanksForLives);
            string best = null;
            double roll = _rng.NextDouble();
            if (roll < OddsOfAPerson) best = SendsSomebody(rival);
            else if (roll < OddsOfKnowledge) best = TeachesYou();
            return (best ?? SendALuxury(rival, best: true)) + ", with a medal and " + ThanksForLives.ToString("F0") + " materials";
        }

        private string SmallReward(Rival rival)
        {
            double roll = _rng.NextDouble();
            if (roll < OddsOfAParty) return ThrowAParty(rival);
            if (roll < OddsOfAnAward) return GiveAnAward(rival);
            if (roll < OddsOfALuxury) return SendALuxury(rival, best: false);
            if (roll < OddsOfSmallKnowledge) return TeachesYou() ?? ThrowAParty(rival);
            MapSite secret = Map.Sites.Where(s => s.State == MapSiteState.Hidden).OrderBy(s => s.Ring).FirstOrDefault();
            if (secret != null && roll < OddsOfATip)
            {
                Chart(secret);
                return "told you where to find " + Plainly(secret.Kind);
            }
            Resources.Add(ResourceKind.Materials, Thanks);
            return "sent " + Thanks.ToString("F0") + " materials to thank you";
        }

        private static string ThrowAParty(Rival rival)
        {
            Warm(rival, 4.0);
            return "threw a party in your name";
        }

        private string GiveAnAward(Rival rival)
        {
            Awards++;
            Warm(rival, 4.0);
            return "gave you a medal: " + Medals[(Awards - 1) % Medals.Length];
        }

        private string SendALuxury(Rival rival, bool best)
        {
            IEnumerable<Luxury> theirs = LuxuryCatalog.From(rival.Id);
            Luxury gift = best
                ? theirs.Where(l => l.Rarity == Rarest).OrderBy(_ => _rng.NextDouble()).First()
                : theirs.OrderByDescending(l => _rng.NextDouble() / l.Rarity).First();
            Keep(gift.Id);
            return "sent you a present: " + gift.Name;
        }

        private static readonly string[] Medals =
        {
            "Friend of the Colony", "Good Neighbour of Mars", "Order of the Red Star", "Heart of the Valley", "Honorary Citizen",
        };

        /// <summary>What they give when you say it is their turn.</summary>
        private Reply ReturnTheFavour(Rival rival, Approach approach, double score)
        {
            if (approach == Approach.Threat && score < HalfLands) return CallYourBluff(rival);
            if (score < Insult)
            {
                Warm(rival, -WordsHurt);
                return new Reply { Reaction = Reaction.Offended };
            }
            if (score < Lands - .1) return new Reply { Reaction = Reaction.Denies };
            bool isGenerous = score >= Lands + .15;
            double amount = ToTens(Thanks * rival.Unreturned * (isGenerous ? 1.0 : .5));
            Resources.Add(ResourceKind.Materials, amount);
            rival.Unreturned = 0;
            return new Reply { Reaction = isGenerous ? Reaction.PaysAll : Reaction.PaysSome, Materials = amount };
        }
    }
}
