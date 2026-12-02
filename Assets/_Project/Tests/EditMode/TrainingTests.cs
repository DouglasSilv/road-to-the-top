using System;
using NUnit.Framework;
using RumoAoTopo.CareerSim;

namespace RumoAoTopo.Tests
{
    public class TrainingTests
    {
        static readonly DateTime T0 = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

        [Test]
        public void ThreeSessions_ThenWait()
        {
            var c = new CareerState { hiddenPotential = 90 };
            int before = c.attributes.finishing;
            for (int i = 0; i < 3; i++) Assert.IsTrue(TrainingService.Train(c, TrainingFocus.Finalizacao, T0, out _));
            Assert.IsFalse(TrainingService.Train(c, TrainingFocus.Finalizacao, T0, out _));
            Assert.AreEqual(before + 3, c.attributes.finishing);
            Assert.AreEqual(TimeSpan.FromHours(4), TrainingService.NextIn(c, T0));
            Assert.IsTrue(TrainingService.Train(c, TrainingFocus.Passe, T0.AddHours(4.1), out _));
        }

        [Test]
        public void Recharge_CapsAtMax_AndIgnoresClockGoingBack()
        {
            var c = new CareerState();
            for (int i = 0; i < 3; i++) TrainingService.Train(c, TrainingFocus.Frieza, T0, out _);
            TrainingService.Refill(c, T0.AddDays(3));
            Assert.AreEqual(TrainingService.MaxCharges, c.trainingCharges);
            for (int i = 0; i < 3; i++) TrainingService.Train(c, TrainingFocus.Frieza, T0.AddDays(3), out _);
            TrainingService.Refill(c, T0.AddDays(-5));
            Assert.AreEqual(0, c.trainingCharges);
        }

        [Test]
        public void Training_StopsAtPotential()
        {
            var c = new CareerState { hiddenPotential = 60 };
            c.attributes.passing = 60;
            TrainingService.Train(c, TrainingFocus.Passe, T0, out int gain);
            Assert.AreEqual(0, gain);
            Assert.AreEqual(60, c.attributes.passing);
        }

        [Test]
        public void Scouts_RevealRangeContainingPotential()
        {
            var c = new CareerState { hiddenPotential = 81, world = new CareerWorld { worldSeed = 12345, year = 2026 } };
            Assert.IsNull(ScoutService.PotentialRange(c));
            c.matchesPlayed = 5;
            var r1 = ScoutService.PotentialRange(c).Value;
            Assert.That(81, Is.InRange(r1.x, r1.y));
            Assert.IsTrue(ScoutService.CanCallWithAd(c));
            ScoutService.CallWithAd(c);
            var r2 = ScoutService.PotentialRange(c).Value;
            Assert.That(81, Is.InRange(r2.x, r2.y));
            Assert.Less(r2.y - r2.x, r1.y - r1.x);
            Assert.IsFalse(ScoutService.CanCallWithAd(c));
        }
    }
}
