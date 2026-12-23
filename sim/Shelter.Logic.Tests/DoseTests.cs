using System;
using NUnit.Framework;
using Shelter.Logic.Crew;

namespace Shelter.Logic.Tests
{
    [TestFixture]
    public class DoseTests
    {
        private static CrewMember NewCrew() { return new CrewMember("c1", "Okonkwo", 3); }

        [Test]
        public void SurfaceWork_AccruesFarFasterThanShelteredWork()
        {
            // Curiosity RAD: ~0.7 mSv/sol on the surface. Shielding is structural,
            // which is why lava tubes are a real proposed habitat strategy.
            Assert.That(DoseModel.RateFor(AssignmentKind.Deployment),
                Is.GreaterThan(DoseModel.RateFor(AssignmentKind.Module) * 5));
            Assert.That(DoseModel.RateFor(AssignmentKind.Outpost),
                Is.GreaterThan(DoseModel.RateFor(AssignmentKind.Module)));
        }

        [Test]
        public void Dose_IsMonotonic_AndCannotBeReduced()
        {
            CrewMember crew = NewCrew();
            crew.AccrueDose(10.0);
            Assert.Throws<ArgumentOutOfRangeException>(() => crew.AccrueDose(-1.0),
                "Dose is a career, not a health bar. It never goes down.");
        }

        [Test]
        public void CrossingTheEvaThreshold_RestrictsAndPullsThemInside()
        {
            CrewMember crew = NewCrew();
            crew.AssignTo(AssignmentKind.Deployment);

            crew.AccrueDose(DoseModel.EvaRestrictedMSv);

            Assert.That(crew.Status, Is.EqualTo(CrewStatus.EvaRestricted));
            Assert.That(crew.CanEva, Is.False);
            Assert.That(crew.Assignment, Is.EqualTo(AssignmentKind.Idle),
                "A newly restricted person is pulled off outside work immediately.");
        }

        [Test]
        public void RestrictedCrew_CannotBeSentOutside()
        {
            CrewMember crew = NewCrew();
            crew.AccrueDose(DoseModel.EvaRestrictedMSv);

            Assert.Throws<InvalidOperationException>(() => crew.AssignTo(AssignmentKind.Deployment),
                "The dose ceiling is a hard rule, not something the UI must remember.");
            Assert.DoesNotThrow(() => crew.AssignTo(AssignmentKind.Maintenance),
                "Restricted crew still work inside — career-ending, not life-ending.");
        }

        [Test]
        public void GroundedCrew_StillLiveHere_ButCannotWork()
        {
            CrewMember crew = NewCrew();
            crew.AccrueDose(DoseModel.GroundedMSv);

            Assert.That(crew.Status, Is.EqualTo(CrewStatus.Grounded));
            Assert.That(crew.IsAvailable, Is.False);
            Assert.Throws<InvalidOperationException>(() => crew.AssignTo(AssignmentKind.Maintenance));
        }
    }
}
