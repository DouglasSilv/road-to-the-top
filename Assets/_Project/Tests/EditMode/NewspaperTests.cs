using NUnit.Framework;
using RumoAoTopo.CareerSim;
using RumoAoTopo.MatchFlow;

namespace RumoAoTopo.Tests
{
    public class NewspaperTests
    {
        static MatchStory Story(float rating, int gf, int ga, int goals = 0, int assists = 0, int goalsBefore = 5, int matchesBefore = 10, int oppPos = 8) =>
            new MatchStory
            {
                report = new MatchReport { rating = rating, goalsFor = gf, goalsAgainst = ga, heroGoals = goals, heroAssists = assists },
                player = "Joaozinho", club = "Vila FC", opponent = "Porto SC",
                careerGoalsBefore = goalsBefore, careerMatchesBefore = matchesBefore, opponentPosition = oppPos
            };

        [TestCase(8f, 4, 1, 3, 0, "hat_trick")]
        [TestCase(7f, 2, 1, 1, 0, "winner")]
        [TestCase(7f, 2, 0, 0, 2, "playmaker")]
        [TestCase(8.7f, 1, 1, 0, 0, "gala")]
        [TestCase(6.8f, 5, 0, 0, 1, "rout")]
        [TestCase(5.5f, 0, 4, 0, 0, "heavy_loss")]
        [TestCase(4.8f, 1, 1, 0, 0, "bad_game")]
        public void PicksExpectedHeadline(float rating, int gf, int ga, int goals, int assists, string expected)
        {
            Assert.AreEqual(expected, Newspaper.Write(Story(rating, gf, ga, goals, assists)).id);
        }

        [Test]
        public void SpecialMoments()
        {
            Assert.AreEqual("first_goal", Newspaper.Write(Story(7f, 3, 0, 1, 0, goalsBefore: 0)).id);
            Assert.AreEqual("beat_leader", Newspaper.Write(Story(6.5f, 2, 1, 0, 0, oppPos: 1)).id);
            Assert.AreEqual("debut", Newspaper.Write(Story(6.2f, 1, 1, 0, 0, goalsBefore: 0, matchesBefore: 0)).id);
        }

        [Test]
        public void QuietGame_NoNews_AndTenScenarios()
        {
            Assert.IsNull(Newspaper.Write(Story(6.4f, 1, 1)));
            Assert.AreEqual(10, Newspaper.Count);
            var a = Newspaper.Write(Story(8f, 4, 1, 3));
            StringAssert.Contains("JOAOZINHO", a.headline);
            Assert.Greater(a.moraleBonus, 0f);
        }
    }
}
