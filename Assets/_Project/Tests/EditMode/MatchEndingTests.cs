using NUnit.Framework;
using RumoAoTopo.Gameplay;
using RumoAoTopo.MatchFlow;

namespace RumoAoTopo.Tests
{
    /// <summary>Qual cena de fim de jogo aparece para cada partida.</summary>
    public sealed class MatchEndingTests
    {
        static MatchReport R(int gf, int ga, int goals = 0, float rating = 6.5f) =>
            new MatchReport { goalsFor = gf, goalsAgainst = ga, heroGoals = goals, rating = rating };

        [Test] public void HatTrick_WinsOverEverything() => Assert.AreEqual(Cutscenes.Ending.HatTrick, Cutscenes.Pick(R(3, 4, 3), false));
        [Test] public void Thrashing() => Assert.AreEqual(Cutscenes.Ending.Thrashed, Cutscenes.Pick(R(0, 4), false));
        [Test] public void Loss() => Assert.AreEqual(Cutscenes.Ending.Loss, Cutscenes.Pick(R(1, 2), false));
        [Test] public void Draw() => Assert.AreEqual(Cutscenes.Ending.Draw, Cutscenes.Pick(R(1, 1), false));
        [Test] public void Gala_TwoGoals() => Assert.AreEqual(Cutscenes.Ending.Gala, Cutscenes.Pick(R(2, 0, 2, 7.6f), false));
        [Test] public void Win_Normal() => Assert.AreEqual(Cutscenes.Ending.Win, Cutscenes.Pick(R(1, 0, 0, 6.8f), false));
        [Test] public void BadGame_EvenWhenWinning() => Assert.AreEqual(Cutscenes.Ending.BadGame, Cutscenes.Pick(R(2, 1, 0, 5.1f), false));
        [Test] public void Trial_AlwaysTrial() => Assert.AreEqual(Cutscenes.Ending.Trial, Cutscenes.Pick(R(5, 0, 4, 9f), true));
    }
}
