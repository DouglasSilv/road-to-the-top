using System.Collections.Generic;
using NUnit.Framework;
using RumoAoTopo.CareerSim;
using RumoAoTopo.Core;
using RumoAoTopo.Data;
using RumoAoTopo.MatchFlow;

namespace RumoAoTopo.Tests
{
    public class RatingAndCareerTests
    {
        [Test]
        public void NoParticipation_DrawGivesBelowSix()
        {
            Assert.AreEqual(5.7f, MatchRating.Compute(new List<HeroEvent>(), 0, 0), 0.001f);
        }

        [Test]
        public void GoalInWin_RaisesRating()
        {
            var ev = new List<HeroEvent> { new HeroEvent(HeroEventType.Goal, 10) };
            Assert.AreEqual(7.6f, MatchRating.Compute(ev, 1, 0), 0.001f);
        }

        [Test]
        public void Rating_IsClampedToTen()
        {
            var ev = new List<HeroEvent>();
            for (int i = 0; i < 10; i++) ev.Add(new HeroEvent(HeroEventType.Goal, i));
            Assert.AreEqual(10f, MatchRating.Compute(ev, 10, 0), 0.001f);
        }

        [Test]
        public void GoodMatch_ImprovesCareer()
        {
            var c = new CareerState();
            var report = new MatchReport { rating = 8.5f, goalsFor = 2, goalsAgainst = 0, heroGoals = 2, shots = 3 };
            int oldValue = c.marketValue;
            float oldMorale = c.morale;
            var d = CareerService.ApplyMatch(c, report);
            Assert.Greater(c.marketValue, oldValue);
            Assert.Greater(c.morale, oldMorale);
            Assert.Greater(d.coachTrust, 0f);
            Assert.AreEqual(1, c.matchesPlayed);
        }

        [Test]
        public void Attributes_NeverExceedHiddenPotential()
        {
            var c = new CareerState { hiddenPotential = 63 };
            c.attributes.finishing = 62;
            var report = new MatchReport { rating = 9f, heroGoals = 50, shots = 50 };
            CareerService.ApplyMatch(c, report);
            Assert.AreEqual(63, c.attributes.finishing);
        }
    }

    public class WorldDataTests
    {
        [Test]
        public void BrazilData_LoadsAndValidates()
        {
            var pack = WorldRepository.LoadCountry("br");
            var names = WorldRepository.LoadNames("br");
            Assert.IsNotNull(pack);
            Assert.IsNotNull(names);
            var errors = WorldRepository.Validate(pack, names);
            Assert.IsEmpty(errors, string.Join("\n", errors));
            Assert.AreEqual(2, pack.country.leagues.Length);
            foreach (var l in pack.country.leagues) Assert.AreEqual(20, l.clubIds.Length);
        }

        [Test]
        public void AllCountries_LoadAndValidate()
        {
            var ids = WorldRepository.CountryIds();
            Assert.AreEqual(13, ids.Length, "esperados 13 países");
            var allClubIds = new HashSet<string>();
            int total = 0;
            foreach (var id in ids)
            {
                var pack = WorldRepository.LoadCountry(id);
                Assert.IsNotNull(pack, id);
                var names = WorldRepository.LoadNames(pack.country.nameBankId);
                var errors = WorldRepository.Validate(pack, names);
                Assert.IsEmpty(errors, id + ":\n" + string.Join("\n", errors));
                foreach (var c in pack.clubs)
                {
                    Assert.IsTrue(allClubIds.Add(c.id), "id repetido entre países: " + c.id);
                    Assert.AreEqual(23, SquadGenerator.Generate(c, names, 7).Count, c.id);
                    Assert.IsNotNull(CrestGenerator.Get(c), c.id);
                }
                total += pack.clubs.Length;
            }
            Assert.That(total, Is.InRange(240, 280), "total de clubes");
        }

        [Test]
        public void Squad_IsDeterministicAndComplete()
        {
            var pack = WorldRepository.LoadCountry("br");
            var names = WorldRepository.LoadNames("br");
            var club = pack.clubs[0];
            var a = SquadGenerator.Generate(club, names, 42);
            var b = SquadGenerator.Generate(club, names, 42);
            Assert.AreEqual(23, a.Count);
            var numbers = new HashSet<int>();
            int keepers = 0;
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].displayName, b[i].displayName);
                Assert.AreEqual(a[i].overall, b[i].overall);
                Assert.IsTrue(numbers.Add(a[i].shirtNumber), "camisa repetida");
                Assert.LessOrEqual(a[i].overall, a[i].potential);
                if (a[i].role == PlayerRole.GOL) keepers++;
            }
            Assert.AreEqual(3, keepers);
        }

        [Test]
        public void StrongerClub_HasStrongerSquad()
        {
            var pack = WorldRepository.LoadCountry("br");
            var names = WorldRepository.LoadNames("br");
            ClubDef best = pack.clubs[0], worst = pack.clubs[0];
            foreach (var c in pack.clubs)
            {
                if (c.reputation > best.reputation) best = c;
                if (c.reputation < worst.reputation) worst = c;
            }
            Assert.Greater(Average(SquadGenerator.Generate(best, names, 1)), Average(SquadGenerator.Generate(worst, names, 1)));
        }

        [Test]
        public void EveryClub_GetsACrest()
        {
            var pack = WorldRepository.LoadCountry("br");
            foreach (var c in pack.clubs)
            {
                var tex = CrestGenerator.Generate(c);
                Assert.IsNotNull(tex, c.id);
                Assert.AreEqual(CrestGenerator.Size, tex.width);
            }
        }

        static float Average(List<GeneratedPlayer> squad)
        {
            float s = 0f;
            foreach (var p in squad) s += p.overall;
            return s / squad.Count;
        }
    }
}
