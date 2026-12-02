using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RumoAoTopo.CareerSim;
using RumoAoTopo.Core;

namespace RumoAoTopo.Tests
{
    public class SeasonTests
    {
        static List<string> Clubs(int n) => Enumerable.Range(0, n).Select(i => "c" + i).ToList();

        [TestCase(20)]
        [TestCase(18)]
        [TestCase(7)]
        public void Fixtures_AreAValidDoubleRoundRobin(int n)
        {
            var clubs = Clubs(n);
            var fx = FixtureGenerator.DoubleRoundRobin(clubs, 123);
            Assert.AreEqual(n * (n - 1), fx.Count, "total de jogos");

            // cada par se enfrenta 2x, uma em cada mando
            foreach (var a in clubs)
            foreach (var b in clubs)
            {
                if (a == b) continue;
                Assert.AreEqual(1, fx.Count(f => f.home == a && f.away == b), $"{a} x {b}");
            }

            // ninguém joga duas vezes na mesma rodada
            foreach (var g in fx.GroupBy(f => f.round))
            {
                var seen = new HashSet<string>();
                foreach (var f in g)
                {
                    Assert.IsTrue(seen.Add(f.home));
                    Assert.IsTrue(seen.Add(f.away));
                }
            }
            Assert.AreEqual(FixtureGenerator.RoundCount(n), fx.Select(f => f.round).Distinct().Count());
        }

        [Test]
        public void HomeAndAway_AreBalanced()
        {
            var fx = FixtureGenerator.DoubleRoundRobin(Clubs(20), 9);
            foreach (var c in Clubs(20))
                Assert.AreEqual(19, fx.Count(f => f.home == c), c);
        }

        [Test]
        public void Table_SortsByPointsThenWinsThenGoalDifference()
        {
            var fx = new List<Fixture>
            {
                new Fixture { home = "a", away = "b", homeGoals = 3, awayGoals = 0 },
                new Fixture { home = "c", away = "a", homeGoals = 1, awayGoals = 1 },
                new Fixture { home = "b", away = "c", homeGoals = 2, awayGoals = 1 },
            };
            var t = LeagueTable.Build(new[] { "a", "b", "c" }, fx);
            Assert.AreEqual("a", t[0].clubId);
            Assert.AreEqual(4, t[0].Points);
            Assert.AreEqual("b", t[1].clubId);
            Assert.AreEqual(3, t[1].Points);
            Assert.AreEqual(1, t[2].Points);
            Assert.AreEqual(3, LeagueTable.PositionOf(t, "c"));
        }

        [Test]
        public void Simulator_AverageGoalsAreRealistic_AndStrongerWinsMore()
        {
            var rng = new GameRng(5);
            int goals = 0, strongWins = 0, weakWins = 0;
            const int N = 4000;
            for (int i = 0; i < N; i++)
            {
                var f = new Fixture { home = "x", away = "y" };
                ResultSimulator.Simulate(f, 70, 70, rng);
                goals += f.homeGoals + f.awayGoals;
                var g = new Fixture { home = "s", away = "w" };
                ResultSimulator.Simulate(g, 80, 60, rng);
                if (g.homeGoals > g.awayGoals) strongWins++;
                else if (g.homeGoals < g.awayGoals) weakWins++;
            }
            float avg = goals / (float)N;
            Assert.That(avg, Is.InRange(2.3f, 2.9f), "média de gols entre times iguais");
            Assert.Greater(strongWins, weakWins * 3);
        }

        [Test]
        public void FullSeason_IsDeterministic_AndEveryoneplaysAllGames()
        {
            var clubs = Clubs(20);
            SeasonState Run()
            {
                var s = SeasonState.Create("l1", clubs, 2026, 77);
                var rng = new GameRng(77);
                while (!s.Finished)
                {
                    s.SimulateRound(id => 50 + int.Parse(id.Substring(1)), rng);
                    s.AdvanceRound();
                }
                return s;
            }
            var a = Run();
            var b = Run();
            Assert.AreEqual(38, a.totalRounds);
            Assert.IsTrue(a.fixtures.All(f => f.Played));
            var ta = a.Table();
            var tb = b.Table();
            for (int i = 0; i < ta.Count; i++)
            {
                Assert.AreEqual(ta[i].clubId, tb[i].clubId);
                Assert.AreEqual(38, ta[i].played);
            }
            // o mais forte (c19) deve terminar na metade de cima
            Assert.LessOrEqual(LeagueTable.PositionOf(ta, "c19"), 10);
        }

        [Test]
        public void PlayerFixture_IsSkippedBySimulation()
        {
            var s = SeasonState.Create("l1", Clubs(4), 2026, 1);
            s.SimulateRound(_ => 60, new GameRng(1), "c0");
            var mine = s.FixtureOf("c0", 0);
            Assert.IsFalse(mine.Played);
            Assert.IsTrue(s.fixtures.Where(f => f.round == 0 && !f.Involves("c0")).All(f => f.Played));
        }

        [Test]
        public void PromotionAndRelegation_SwapClubs()
        {
            var up = new List<string> { "a1", "a2", "a3", "a4" };
            var low = new List<string> { "b1", "b2", "b3", "b4" };
            var o1 = new SeasonOutcome(); o1.relegated.Add("a4");
            var o2 = new SeasonOutcome(); o2.promoted.Add("b1");
            SeasonOutcome.Swap(up, low, o1, o2);
            CollectionAssert.Contains(up, "b1");
            CollectionAssert.DoesNotContain(up, "a4");
            CollectionAssert.Contains(low, "a4");
            Assert.AreEqual(4, up.Count);
            Assert.AreEqual(4, low.Count);
        }
    }
}
