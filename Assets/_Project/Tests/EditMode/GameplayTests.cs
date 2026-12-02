using NUnit.Framework;
using RumoAoTopo.Core;
using RumoAoTopo.Gameplay;
using RumoAoTopo.MatchFlow;
using UnityEngine;

namespace RumoAoTopo.Tests
{
    public class ShotResolverTests
    {
        static readonly Vector3 Ball = new Vector3(0f, Pitch.BallRadius, 36f);
        static readonly Vector3 Keeper = new Vector3(0f, 0f, 51.2f);

        static KickContext Shot(Vector3 aim, float keeperSkill = 0.5f) => new KickContext
        {
            ballPos = Ball, aimPoint = aim, power = 64,
            defenders = new Vector3[0], defenderSkill = 0.5f,
            keeperPos = Keeper, keeperSkill = keeperSkill,
            receivers = new Vector3[0]
        };

        [Test]
        public void ShotVelocity_TrajectoryPassesThroughTarget()
        {
            var target = new Vector3(2f, 1.5f, Pitch.GoalZ);
            var v = ShotResolver.ShotVelocity(Ball, target, 64, out float t);
            var plan = new BallPlan { start = Ball, velocity = v, gravity = true };
            Assert.That(Vector3.Distance(plan.PositionAt(t), target), Is.LessThan(0.01f));
        }

        [Test]
        public void CentralShot_IsSaved()
        {
            var p = ShotResolver.Shot(Shot(new Vector3(0f, 1f, Pitch.GoalZ)), new GameRng(1));
            Assert.AreEqual(MomentOutcome.Saved, p.outcome);
        }

        [Test]
        public void CornerShot_IsGoal()
        {
            var p = ShotResolver.Shot(Shot(new Vector3(3.2f, 0.5f, Pitch.GoalZ)), new GameRng(1));
            Assert.AreEqual(MomentOutcome.Goal, p.outcome);
        }

        [Test]
        public void WideShot_IsMiss()
        {
            var p = ShotResolver.Shot(Shot(new Vector3(6f, 1f, Pitch.GoalZ)), new GameRng(1));
            Assert.AreEqual(MomentOutcome.Missed, p.outcome);
        }

        [Test]
        public void PostShot_IsWoodwork()
        {
            var p = ShotResolver.Shot(Shot(new Vector3(3.7f, 1f, Pitch.GoalZ)), new GameRng(1));
            Assert.AreEqual(MomentOutcome.Woodwork, p.outcome);
        }

        [Test]
        public void BetterKeeper_ReachesFurther()
        {
            var aim = new Vector3(2.3f, 0.8f, Pitch.GoalZ);
            var weak = ShotResolver.Shot(Shot(aim, 0.1f), new GameRng(1));
            var strong = ShotResolver.Shot(Shot(aim, 1f), new GameRng(1));
            Assert.AreEqual(MomentOutcome.Goal, weak.outcome);
            Assert.AreEqual(MomentOutcome.Saved, strong.outcome);
        }

        [Test]
        public void DefenderInLine_BlocksLowShot()
        {
            var ctx = Shot(new Vector3(0.5f, 0.4f, Pitch.GoalZ));
            ctx.defenders = new[] { new Vector3(0.1f, 0f, 39f) };
            Assert.AreEqual(MomentOutcome.Blocked, ShotResolver.Shot(ctx, new GameRng(1)).outcome);
        }

        [Test]
        public void Penalty_IsDeterministicForSameSeed()
        {
            var ctx = Shot(new Vector3(2.5f, 0.6f, Pitch.GoalZ));
            ctx.penalty = true;
            ctx.ballPos = new Vector3(0f, Pitch.BallRadius, Pitch.GoalZ - 11f);
            ctx.keeperPos = new Vector3(0f, 0f, Pitch.GoalZ - 0.15f);
            for (int seed = 0; seed < 20; seed++)
                Assert.AreEqual(ShotResolver.Shot(ctx, new GameRng(seed)).outcome, ShotResolver.Shot(ctx, new GameRng(seed)).outcome);
        }

        [Test]
        public void OpenPass_Completes()
        {
            var ctx = Shot(new Vector3(10f, 0f, 30f));
            ctx.ballPos = new Vector3(0f, Pitch.BallRadius, 30f);
            ctx.receivers = new[] { new Vector3(10f, 0f, 30f) };
            var p = ShotResolver.Pass(ctx);
            Assert.AreEqual(MomentOutcome.None, p.outcome);
            Assert.AreEqual(0, p.receiverIndex);
        }

        [Test]
        public void PassThroughDefender_IsIntercepted()
        {
            var ctx = Shot(new Vector3(10f, 0f, 30f));
            ctx.ballPos = new Vector3(0f, Pitch.BallRadius, 30f);
            ctx.receivers = new[] { new Vector3(10f, 0f, 30f) };
            ctx.defenders = new[] { new Vector3(5f, 0f, 30.3f) };
            Assert.AreEqual(MomentOutcome.Intercepted, ShotResolver.Pass(ctx).outcome);
        }
    }

    public class AimModelTests
    {
        [Test]
        public void HigherAttribute_SmallerError()
        {
            Assert.Greater(AimModel.ErrorDegrees(30, 0f), AimModel.ErrorDegrees(90, 0f));
        }

        [Test]
        public void Assist_ReducesError()
        {
            Assert.Greater(AimModel.ErrorDegrees(60, 0f), AimModel.ErrorDegrees(60, 0.35f));
        }

        [Test]
        public void Pressure_OnlyWhenClose_AndComposureHelps()
        {
            Assert.AreEqual(1f, AimModel.PressureMultiplier(5f, 50));
            Assert.Greater(AimModel.PressureMultiplier(0.5f, 20), AimModel.PressureMultiplier(0.5f, 90));
        }
    }

    public class AimChanceTests
    {
        [Test]
        public void CenterOfGoal_SmallError_IsCertain()
        {
            Assert.AreEqual(100, AimModel.ShotOnTargetChance(new Vector3(0f, 1.2f, Pitch.GoalZ), 0.3f));
        }

        [Test]
        public void AimOnPost_IsAboutHalf()
        {
            int c = AimModel.ShotOnTargetChance(new Vector3(Pitch.GoalHalfWidth - Pitch.BallRadius, 1.2f, Pitch.GoalZ), 0.5f);
            Assert.That(c, Is.InRange(40, 60));
        }

        [Test]
        public void BiggerError_LowersChance()
        {
            var aim = new Vector3(2.8f, 2f, Pitch.GoalZ);
            Assert.Greater(AimModel.ShotOnTargetChance(aim, 0.4f), AimModel.ShotOnTargetChance(aim, 1.5f));
        }

        [Test]
        public void FarOutside_IsZero()
        {
            Assert.AreEqual(0, AimModel.ShotOnTargetChance(new Vector3(8f, 1f, Pitch.GoalZ), 0.5f));
        }

        [Test]
        public void PassOnReceiver_IsCertain()
        {
            var r = new Vector3(5f, 0f, 30f);
            Assert.AreEqual(100, AimModel.PassChance(r, 1f, r, ShotResolver.ReceiveRadius));
        }
    }

    public class PixelFontTests
    {
        [Test]
        public void DrawsInsideBuffer_AndCentered()
        {
            var px = new Color32[64 * 16];
            PixelFont.DrawCentered(px, 64, 16, "10", 0, 64, 2, 1, new Color32(255, 0, 0, 255));
            int painted = 0, minX = 64, maxX = 0;
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 64; x++)
                if (px[y * 64 + x].r == 255) { painted++; minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); }
            Assert.Greater(painted, 10);
            Assert.That((minX + maxX) / 2, Is.InRange(29, 34));
            Assert.AreEqual(11, PixelFont.Width("10", 1));
        }
    }

    public class ShotStyleTests
    {
        static readonly Vector3 Ball = new Vector3(0f, Pitch.BallRadius, 36f);
        static readonly Vector3 Keeper = new Vector3(0f, 0f, 51.2f);

        static KickContext Ctx(Vector3 aim, Vector2 contact, params Vector3[] defenders) => new KickContext
        {
            ballPos = Ball, aimPoint = aim, power = 64,
            defenders = defenders, defenderSkill = 0.5f,
            keeperPos = Keeper, keeperSkill = 0.5f,
            receivers = new Vector3[0], contact = contact
        };

        [Test]
        public void Center_IsBaseline()
        {
            Assert.AreEqual(1f, ShotStyle.SpeedFactor(Vector2.zero));
            Assert.AreEqual(0f, ShotStyle.Curve(Vector2.zero, 20f));
            Assert.AreEqual(1f, ShotStyle.KeeperReachFactor(Vector2.zero));
        }

        [TestCase(0f, 0f)]
        [TestCase(-0.9f, 0f)]
        [TestCase(0.9f, 0f)]
        [TestCase(0f, -0.9f)]
        [TestCase(0f, 0.9f)]
        public void EveryStyle_StillEndsAtAimPoint(float cx, float cy)
        {
            var aim = new Vector3(2.5f, 1.2f, Pitch.GoalZ);
            var p = ShotResolver.Shot(Ctx(aim, new Vector2(cx, cy)), new GameRng(3));
            Assert.That(Vector3.Distance(p.PositionAt(p.curveTime), aim), Is.LessThan(0.02f));
        }

        [Test]
        public void Chip_GoesOverDefender_ThatBlocksDrivenShot()
        {
            var aim = new Vector3(0f, 2f, Pitch.GoalZ);
            var wall = new Vector3(0f, 0f, 40f);
            var normal = ShotResolver.Shot(Ctx(aim, Vector2.zero, wall), new GameRng(5));
            var chip = ShotResolver.Shot(Ctx(aim, new Vector2(0f, -1f), wall), new GameRng(5));
            Assert.AreEqual(MomentOutcome.Blocked, normal.outcome);
            Assert.AreNotEqual(MomentOutcome.Blocked, chip.outcome);
        }

        [Test]
        public void Curl_BendsAroundDefender()
        {
            var aim = new Vector3(0f, 0.6f, Pitch.GoalZ);
            var defender = new Vector3(0f, 0f, 43f);
            var straight = ShotResolver.Shot(Ctx(aim, Vector2.zero, defender), new GameRng(5));
            var curl = ShotResolver.Shot(Ctx(aim, new Vector2(-1f, 0f), defender), new GameRng(5));
            Assert.AreEqual(MomentOutcome.Blocked, straight.outcome);
            Assert.AreNotEqual(MomentOutcome.Blocked, curl.outcome);
            // batida no lado esquerdo da bola => curva para a direita (x positivo no meio do caminho)
            Assert.Greater(curl.PositionAt(curl.curveTime * 0.5f).x, 0.5f);
        }

        [Test]
        public void TopSpin_IsFaster_ChipIsSlower()
        {
            Assert.Greater(ShotStyle.SpeedFactor(new Vector2(0f, 1f)), 1f);
            Assert.Less(ShotStyle.SpeedFactor(new Vector2(0f, -1f)), 1f);
            Assert.Greater(ShotStyle.ErrorFactor(new Vector2(1f, 0f)), ShotStyle.ErrorFactor(Vector2.zero));
        }
    }
}
