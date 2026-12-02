using NUnit.Framework;
using RumoAoTopo.Core;
using RumoAoTopo.Gameplay;

namespace RumoAoTopo.Tests
{
    /// <summary>Drible x marcação: quem dribla melhor tenta mais e acerta mais; dribles difíceis são mais arriscados.</summary>
    public sealed class DribbleTests
    {
        [Test]
        public void BetterDribbler_TriesMore()
        {
            Assert.Greater(DribbleModel.AttemptChance(80, 60), DribbleModel.AttemptChance(60, 60));
            Assert.Greater(DribbleModel.AttemptChance(60, 50), DribbleModel.AttemptChance(60, 75));
        }

        [Test]
        public void SuccessGrowsWithDribbling_AndFallsWithMarking()
        {
            var k = DribbleKind.Pedalada;
            Assert.Greater(DribbleModel.SuccessChance(75, 60, k), DribbleModel.SuccessChance(60, 60, k));
            Assert.Less(DribbleModel.SuccessChance(60, 75, k), DribbleModel.SuccessChance(60, 60, k));
        }

        [Test]
        public void EqualPlayers_PedaladaAroundTwoThirds()
        {
            float p = DribbleModel.SuccessChance(60, 60, DribbleKind.Pedalada);
            Assert.That(p, Is.InRange(0.58f, 0.72f));
        }

        [Test]
        public void Caneta_IsRiskierThanCorte()
        {
            Assert.Less(DribbleModel.SuccessChance(65, 60, DribbleKind.Caneta), DribbleModel.SuccessChance(65, 60, DribbleKind.Corte));
        }

        [Test]
        public void ChancesStayWithinLimits()
        {
            Assert.LessOrEqual(DribbleModel.SuccessChance(99, 30, DribbleKind.Corte), DribbleModel.MaxSuccess);
            Assert.GreaterOrEqual(DribbleModel.SuccessChance(30, 99, DribbleKind.Chapeu), DribbleModel.MinSuccess);
        }

        [Test]
        public void WeakDribbler_OnlyKnowsSimpleMoves()
        {
            var rng = new GameRng(3);
            for (int i = 0; i < 200; i++)
            {
                var k = DribbleModel.Pick(rng, 48, true);
                Assert.That(k == DribbleKind.Corte || k == DribbleKind.Arrancada, k.ToString());
            }
        }

        [Test]
        public void Chapeu_NeedsDefenderInFront()
        {
            var rng = new GameRng(5);
            for (int i = 0; i < 200; i++)
            {
                var k = DribbleModel.Pick(rng, 90, false);
                Assert.AreNotEqual(DribbleKind.Chapeu, k);
                Assert.AreNotEqual(DribbleKind.Caneta, k);
            }
        }
    }
}
