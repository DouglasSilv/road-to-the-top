using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RumoAoTopo.CareerSim;
using RumoAoTopo.Data;
using RumoAoTopo.MatchFlow;
using UnityEngine;

namespace RumoAoTopo.Tests
{
    public class CareerDirectorTests
    {
        // País falso em memória: 2 divisões de 6 clubes (sobem 2, caem 2) + 1 país estrangeiro de elite.
        static CareerContext FakeContext()
        {
            var names = new NameBank
            {
                id = "xx",
                firstNames = Enumerable.Range(0, 30).Select(i => "Nome" + i).ToArray(),
                lastNames = Enumerable.Range(0, 30).Select(i => "Sobrenome" + i).ToArray(),
                nicknames = new string[0]
            };
            CountryPack MakePack(string cc, int tiers, int baseRep)
            {
                var clubs = new List<ClubDef>();
                var leagues = new List<LeagueDef>();
                for (int t = 1; t <= tiers; t++)
                {
                    var ids = new List<string>();
                    for (int i = 0; i < 6; i++)
                    {
                        string id = $"{cc}_t{t}c{i}";
                        ids.Add(id);
                        clubs.Add(new ClubDef { id = id, name = id.ToUpper(), shortName = $"{t}{i}{cc[0]}", reputation = baseRep - t * 15 + i * 2 });
                    }
                    leagues.Add(new LeagueDef
                    {
                        id = $"{cc}_{t}", displayName = $"Liga {cc} {t}", tier = t,
                        promotionSlots = t > 1 ? 2 : 0, relegationSlots = t < tiers ? 2 : 0, clubIds = ids.ToArray()
                    });
                }
                return new CountryPack { country = new CountryDef { id = cc, displayName = cc, nameBankId = "xx", leagues = leagues.ToArray() }, clubs = clubs.ToArray() };
            }
            var packs = new Dictionary<string, CountryPack> { ["aa"] = MakePack("aa", 2, 80), ["bb"] = MakePack("bb", 1, 95) };
            return new CareerContext
            {
                Country = id => packs.TryGetValue(id, out var p) ? p : null,
                Names = _ => names,
                CountryIds = () => new[] { "aa", "bb" }
            };
        }

        static MatchReport Report(float rating, int gf, int ga, int goals = 0) =>
            new MatchReport { rating = rating, goalsFor = gf, goalsAgainst = ga, heroGoals = goals, shots = goals + 1 };

        [Test]
        public void Start_InWeakestClubOfLowestDivision()
        {
            var d = CareerDirector.Start("Teste", "aa", "ATA", PlayerProfile.Finalizador, 1234, FakeContext());
            Assert.AreEqual("aa_t2c0", d.State.world.clubId);
            Assert.AreEqual(16, d.State.age);
            Assert.AreEqual("aa_2", d.Season.leagueId);
            Assert.AreEqual(10, d.Season.totalRounds);
            Assert.IsNotNull(d.NextFixture);
            Assert.That(d.State.coachTrust, Is.InRange(15f, 70f));
        }

        [Test]
        public void TrialOffers_AlwaysFromLowestDivision()
        {
            foreach (float r in new[] { 3f, 5.5f, 6.8f, 8f, 10f })
            {
                var offers = CareerDirector.TrialOffers("aa", r, FakeContext());
                Assert.IsNotEmpty(offers);
                Assert.IsTrue(offers.All(id => id.StartsWith("aa_t2")), $"nota {r}: {string.Join(",", offers)}");
            }
        }

        [Test]
        public void BetterTrial_MoreAndBetterOffers()
        {
            var ctx = FakeContext();
            var bad = CareerDirector.TrialOffers("aa", 5f, ctx);
            var good = CareerDirector.TrialOffers("aa", 8.5f, ctx);
            Assert.AreEqual(1, bad.Count);
            Assert.AreEqual(3, good.Count);
            int Rep(string id) => ctx.Club(id).reputation;
            Assert.Greater(Rep(good[0]), Rep(bad[0]));
            Assert.AreEqual(good.Count, good.Distinct().Count());
        }

        [Test]
        public void TrialProfile_FollowsPlayStyle()
        {
            Assert.AreEqual(PlayerProfile.Finalizador, CareerDirector.ProfileFromTrial(new MatchReport { heroGoals = 2, shots = 3 }));
            Assert.AreEqual(PlayerProfile.Armador, CareerDirector.ProfileFromTrial(new MatchReport { heroAssists = 1, passesCompleted = 4 }));
            Assert.AreEqual(PlayerProfile.Completo, CareerDirector.ProfileFromTrial(new MatchReport { heroGoals = 1, heroAssists = 1, shots = 1, passesCompleted = 1 }));
        }

        [Test]
        public void Start_AtTrialClub_WithTrialBonus()
        {
            var ctx = FakeContext();
            var club = CareerDirector.TrialOffers("aa", 8f, ctx)[0];
            var d = CareerDirector.Start("T", "aa", "ATA", PlayerProfile.Completo, 7, ctx, club, 8f);
            Assert.AreEqual(club, d.State.world.clubId);
            var baseline = CareerDirector.Start("T", "aa", "ATA", PlayerProfile.Completo, 7, FakeContext(), club);
            Assert.Greater(d.State.coachTrust, baseline.State.coachTrust);
            // clube fora da divisão mais baixa é ignorado
            var wrong = CareerDirector.Start("T", "aa", "ATA", PlayerProfile.Completo, 7, FakeContext(), "aa_t1c5");
            StringAssert.StartsWith("aa_t2", wrong.State.world.clubId);
        }

        [Test]
        public void NewCareer_CanPlayFirstMatch()
        {
            foreach (var profile in new[] { PlayerProfile.Finalizador, PlayerProfile.Armador, PlayerProfile.Completo })
            {
                var d = CareerDirector.Start("Teste", "aa", "ATA", profile, 99, FakeContext());
                Assert.AreNotEqual(SquadStatus.Fora, d.Status, profile.ToString());
                Assert.Greater(d.MomentCountFor(d.Status), 0);
            }
        }

        [Test]
        public void Status_FollowsCoachTrust()
        {
            var d = CareerDirector.Start("T", "aa", "ATA", PlayerProfile.Completo, 1, FakeContext());
            d.State.coachTrust = 70; Assert.AreEqual(SquadStatus.Titular, d.Status);
            d.State.coachTrust = 50; Assert.AreEqual(SquadStatus.Reserva, d.Status);
            d.State.coachTrust = 10; Assert.AreEqual(SquadStatus.Fora, d.Status);
            Assert.AreEqual(6, d.MomentCountFor(SquadStatus.Titular));
            Assert.AreEqual(0, d.MomentCountFor(SquadStatus.Fora));
        }

        [Test]
        public void BuildMoments_RespectsCountAndSubstituteWindow()
        {
            var d = CareerDirector.Start("T", "aa", "ATA", PlayerProfile.Completo, 5, FakeContext());
            var templates = Enumerable.Range(0, 6).Select(i => new MomentSpec { id = "m" + i, minute = 0, hero = new Vector2(0, 30) }).ToArray();
            var full = d.BuildMoments(templates, 6);
            Assert.AreEqual(6, full.Length);
            for (int i = 1; i < full.Length; i++) Assert.Greater(full[i].minute, full[i - 1].minute);
            var sub = d.BuildMoments(templates, 3);
            Assert.AreEqual(3, sub.Length);
            Assert.IsTrue(sub.All(m => m.minute >= 58));
            Assert.AreEqual(0, templates[0].minute, "os modelos originais não podem ser alterados");
        }

        [Test]
        public void PlayedMatch_WritesResultFromClubPerspective()
        {
            var d = CareerDirector.Start("T", "aa", "ATA", PlayerProfile.Completo, 9, FakeContext());
            var f = d.NextFixture;
            bool home = d.IsHome(f);
            d.ApplyPlayedMatch(Report(7.5f, 3, 1, 2));
            Assert.AreEqual(home ? 3 : 1, f.homeGoals);
            Assert.AreEqual(home ? 1 : 3, f.awayGoals);
            Assert.AreEqual(1, d.Season.currentRound);
            Assert.AreEqual(2, d.State.seasonGoals);
            Assert.IsTrue(d.Season.fixtures.Where(x => x.round == 0).All(x => x.Played), "o resto da rodada é simulado");
        }

        [Test]
        public void FullSeason_EndsWithPromotionRelegationGrowthAndOffers()
        {
            var ctx = FakeContext();
            var d = CareerDirector.Start("T", "aa", "ATA", PlayerProfile.Finalizador, 77, ctx);
            int startFinishing = d.State.attributes.finishing;
            while (!d.SeasonFinished)
            {
                // vence todos os jogos com nota alta: garante o acesso
                if (d.NextFixture != null) d.ApplyPlayedMatch(Report(8.2f, 4, 0, 2));
                else d.SkipMatch();
            }
            var s = d.EndSeason();

            Assert.AreEqual(1, s.position);
            Assert.IsTrue(s.champion);
            Assert.IsTrue(s.promoted, "campeão da 2ª divisão sobe");
            Assert.AreEqual(17, d.State.age);
            Assert.GreaterOrEqual(d.State.attributes.finishing, startFinishing + 3);
            Assert.AreEqual("aa_1", d.Season.leagueId, "nova temporada já na 1ª divisão");
            Assert.AreEqual(2027, d.Season.year);
            Assert.AreEqual(1, d.State.world.history.Count);
            // histórico estruturado e títulos
            Assert.AreEqual(1, d.State.world.seasons.Count);
            var rec = d.State.world.seasons[0];
            Assert.AreEqual(2026, rec.year);
            Assert.IsTrue(rec.champion && rec.promoted);
            Assert.Greater(rec.goals, 0);
            var titles = CareerRecords.Titles(d.State.world);
            Assert.AreEqual(1, titles.Count);
            Assert.IsTrue(titles[0].major);
            Assert.AreEqual(1, CareerRecords.Clubs(d.State.world, d.State.world.clubId).Count);
            Assert.Greater(d.State.bestRating, 8f);
            Assert.That(d.State.world.offers.Count, Is.InRange(1, 3), "boa temporada gera propostas");

            // cada divisão continua com 6 clubes, sem clube duplicado
            var all = d.State.world.leagues.SelectMany(l => l.clubIds).ToList();
            Assert.AreEqual(12, all.Count);
            Assert.AreEqual(12, all.Distinct().Count());
        }

        [Test]
        public void BadSeason_GivesNoOffers()
        {
            var d = CareerDirector.Start("T", "aa", "ATA", PlayerProfile.Completo, 3, FakeContext());
            while (!d.SeasonFinished)
            {
                if (d.NextFixture != null) d.ApplyPlayedMatch(Report(5.5f, 0, 2));
                else d.SkipMatch();
            }
            d.EndSeason();
            Assert.AreEqual(0, d.State.world.offers.Count);
        }

        [Test]
        public void AcceptOffer_AbroadMovesLeagueAndCountry()
        {
            var d = CareerDirector.Start("T", "aa", "ATA", PlayerProfile.Completo, 4, FakeContext());
            var offer = new TransferOffer { clubId = "bb_t1c0", reputation = 80 };
            d.State.world.offers.Add(offer);
            d.AcceptOffer(offer);
            Assert.AreEqual("bb_t1c0", d.State.world.clubId);
            Assert.AreEqual("bb_1", d.Season.leagueId);
            Assert.IsTrue(d.Season.clubIds.Contains("bb_t1c0"));
            Assert.AreEqual(0, d.State.world.offers.Count);
        }

        [Test]
        public void Development_NeverExceedsPotential_AndVeteransDecline()
        {
            var d = CareerDirector.Start("T", "aa", "ATA", PlayerProfile.Completo, 8, FakeContext());
            d.State.hiddenPotential = 60;
            d.State.age = 33;
            d.State.attributes = new PlayerAttributes { finishing = 60, passing = 60, shotPower = 60, composure = 60 };
            while (!d.SeasonFinished) d.SkipMatch();
            d.EndSeason();
            Assert.LessOrEqual(d.State.attributes.finishing, 60);
            Assert.Less(d.State.Overall, 60);
        }
    }
}
