using System;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// FACE TO FACE WITH THEIR LEADER (asked for, 2026-12-23). Kind words, plain words or a threat: what works depends
    /// on who they are, how they feel about you, how strong you look, and luck. Words alone do not make friends, so
    /// trust won this way has a ceiling and nobody has time for you every sol.
    /// </summary>
    public sealed partial class MarsColony
    {
        public const int SolsBetweenAudiences = 12;
        private const double WordsWarm = 6.0, WordsHurt = 6.0, ThreatHurts = 10.0, MostFromWords = 12.0;
        private const double ThreatensBelow = -25.0;
        private const double ComesUpToYou = .5, Lands = .5, HalfLands = .3, Insult = .05, Luck = .25;
        private const double PerSoldier = .06, MostFromSoldiers = .4;
        private const double Tribute = 30.0;
        private const double HearsYouOut = .25;
        private const int ListensFor = 15;
        private const double CallOdds = .03;

        /// <summary>What each way of speaking is worth with each character: kind, plain, threat.</summary>
        private static readonly double[][] Taste =
        {
            new[] { .35, -.05, -.25 }, // vain: tell them how great they are
            new[] { .0, .15, -.45 }, // proud: do not push them
            new[] { -.2, .35, -.15 }, // honest: no sweet talk
            new[] { .15, .0, .35 }, // nervous: easily scared
            new[] { -.15, .2, .05 }, // shrewd: get to the point
            new[] { .3, .25, -.3 }, // admirer: wants to be liked by you
        };

        public Subject SubjectWith(Rival rival)
        {
            if (rival.AtWar) return Subject.War;
            if (TheyOweYou(rival)) return Subject.TheyRobbedYou;
            if (YouOweThem(rival)) return Subject.YouWrongedThem;
            if (OwesAFavour(rival)) return Subject.TheyOweAFavour;
            return rival.Relation <= ThreatensBelow ? Subject.TheyThreaten : Subject.Nothing;
        }

        /// <summary>Why their leader will not see you, or null.</summary>
        public string WhyNoAudience(Rival rival)
        {
            if (rival == null || rival.Beaten) return "they are gone";
            if (Sol < rival.RevoltUntilSol) return "they are busy with a revolt";
            if (PendingRaid != null) return "the base is under attack";
            return Sol < rival.NextTalkSol ? "you just spoke. Again in " + (rival.NextTalkSol - Sol) + " sols" : null;
        }

        public Reply Speak(string rivalId, Approach approach)
        {
            Rival rival = RivalById(rivalId);
            string refusal = WhyNoAudience(rival);
            if (refusal != null) return new Reply { Refusal = refusal };
            double score = HowItLands(rival, approach);
            Subject subject = SubjectWith(rival);
            rival.NextTalkSol = Sol + (Testing ? 0 : SolsBetweenAudiences);
            if (subject == Subject.TheyRobbedYou) return Confront(rival, approach, score);
            if (subject == Subject.TheyOweAFavour) return ReturnTheFavour(rival, approach, score);
            return approach == Approach.Threat ? Threaten(rival, subject, score) : Talk(rival, subject, approach, score);
        }

        /// <summary>From the depth of an insult, below 0, to exactly the right words, above 1.</summary>
        private double HowItLands(Rival rival, Approach approach)
        {
            double score = ComesUpToYou + Taste[(int)rival.Character][(int)approach];
            score += rival.Relation / 250.0;
            if (approach == Approach.Threat)
            {
                double stronger = (Guards.Count() - rival.Strength) * PerSoldier;
                score += Math.Max(-MostFromSoldiers, Math.Min(MostFromSoldiers, stronger));
            }
            return score + Luck * (2.0 * _rng.NextDouble() - 1.0);
        }

        /// <summary>They robbed or attacked you. They own up and pay, meet you halfway, or never heard of it.</summary>
        private Reply Confront(Rival rival, Approach approach, double score)
        {
            if (score >= Lands + .15) return PayBack(rival, Reaction.PaysAll, 1.0);
            if (score >= Lands - .1) return PayBack(rival, Reaction.PaysSome, .5);
            if (approach == Approach.Threat && score < HalfLands) return CallYourBluff(rival);
            if (score >= Insult) return new Reply { Reaction = Reaction.Denies };
            Warm(rival, -WordsHurt);
            return new Reply { Reaction = Reaction.Offended };
        }

        private Reply PayBack(Rival rival, Reaction reaction, double share)
        {
            double amount = ToTens(Price(rival) * share);
            Resources.Add(ResourceKind.Materials, amount);
            rival.Blame = 0.0;
            return new Reply { Reaction = reaction, Materials = amount };
        }

        /// <summary>It works, it does nothing, or it is the last thing you say to them in peace.</summary>
        private Reply Threaten(Rival rival, Subject subject, double score)
        {
            if (subject == Subject.War)
            {
                if (score < Lands) return new Reply { Reaction = Reaction.Unmoved };
                return Listen(rival, Reaction.BacksDown);
            }
            if (score < HalfLands) return CallYourBluff(rival);
            Warm(rival, -ThreatHurts);
            if (score < Lands + .1) return new Reply { Reaction = Reaction.Unmoved };
            if (subject == Subject.TheyThreaten)
            {
                rival.NextRaidSol = Math.Max(rival.NextRaidSol, Sol + ListensFor);
                return new Reply { Reaction = Reaction.BacksDown };
            }
            rival.Blame += CaughtWrong; // squeezing somebody is a wrong like any other
            Resources.Add(ResourceKind.Materials, Tribute);
            return new Reply { Reaction = Reaction.BacksDown, Materials = Tribute };
        }

        private Reply CallYourBluff(Rival rival)
        {
            rival.Relation = Math.Min(rival.Relation, TrustInWar);
            GoToWar(rival);
            return new Reply { Reaction = Reaction.GoesToWar };
        }

        /// <summary>Kind words win a little trust. Plain ones make them hear your diplomat out.</summary>
        private Reply Talk(Rival rival, Subject subject, Approach approach, double score)
        {
            if (score < HalfLands)
            {
                Warm(rival, -WordsHurt);
                return new Reply { Reaction = Reaction.Offended };
            }
            if (score < Lands) return new Reply { Reaction = Reaction.Unmoved };
            bool isAboutBusiness = approach == Approach.Plain && subject != Subject.Nothing;
            if (isAboutBusiness) return Listen(rival, Reaction.WillListen);
            if (rival.Relation < MostFromWords) Warm(rival, Math.Min(WordsWarm, MostFromWords - rival.Relation));
            return new Reply { Reaction = Reaction.Pleased };
        }

        /// <summary>The next diplomat has a better chance, and is not turned away at the door.</summary>
        private Reply Listen(Rival rival, Reaction reaction)
        {
            rival.NextOfferSol = Math.Min(rival.NextOfferSol, Sol);
            rival.ListensUntilSol = Sol + ListensFor;
            return new Reply { Reaction = reaction };
        }

        /// <summary>You answer a threat with war. They threatened first, so nobody blames you.</summary>
        public string TakeThemAtTheirWord(string rivalId)
        {
            Rival rival = RivalById(rivalId);
            if (rival == null || WhyNoAudience(rival) != null) return "they are not talking to you";
            if (SubjectWith(rival) != Subject.TheyThreaten) return "they did not threaten you";
            CallYourBluff(rival);
            return null;
        }

        // ------------------------------------------------------- who they are ---

        private static Character AnyCharacter(IRandomSource rng)
        {
            return (Character)rng.NextInt(0, Enum.GetValues(typeof(Character)).Length);
        }

        /// <summary>Somebody else is in charge now, and is not like the last one.</summary>
        private static void NewLeader(Rival rival, IRandomSource rng)
        {
            rival.Leader++;
            rival.Character = AnyCharacter(rng);
            rival.NextTalkSol = 0;
        }

        /// <summary>Gives every colony somebody to talk to. Those who have a leader keep them.</summary>
        private void ElectLeaders(IRandomSource rng)
        {
            foreach (Rival rival in _rivals.Concat(_strangers).Where(r => r.Leader == 0)) NewLeader(rival, rng);
        }

        /// <summary>Somebody who means you harm may call to say so.</summary>
        private void AdvanceThreats(Rival rival, TickReport report)
        {
            if (SubjectWith(rival) != Subject.TheyThreaten || WhyNoAudience(rival) != null) return;
            if (_rng.NextDouble() < CallOdds) report.AddNews("call", rival.Name + " has something to say to you");
        }

        private string CheatCall(Rival foe)
        {
            if (foe.AtWar) return null;
            foe.Blame = 0.0;
            foe.Relation = Math.Min(foe.Relation, ThreatensBelow - 5.0);
            return foe.Name + " wants you gone. Talk to them";
        }

        private string CheatRobbery(Rival foe)
        {
            foe.Blame = -RobberyWrong;
            return foe.Name + " robbed you. Talk to them about it";
        }
    }
}
