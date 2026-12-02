using System;
using System.Collections.Generic;
using RumoAoTopo.Core;
using UnityEngine;

namespace RumoAoTopo.CareerSim
{
    /// <summary>Um jogo do calendário. Gols = -1 enquanto não foi jogado.</summary>
    [Serializable]
    public sealed class Fixture
    {
        public int round;
        public string home, away;
        public int homeGoals = -1, awayGoals = -1;

        public bool Played => homeGoals >= 0;
        public bool Involves(string clubId) => home == clubId || away == clubId;
        public string Opponent(string clubId) => home == clubId ? away : home;
    }

    /// <summary>Calendário de pontos corridos (turno e returno) pelo método do círculo.</summary>
    public static class FixtureGenerator
    {
        public static List<Fixture> DoubleRoundRobin(IList<string> clubIds, int seed)
        {
            var teams = new List<string>(clubIds);
            var rng = new GameRng(seed);
            for (int i = teams.Count - 1; i > 0; i--)
            {
                int j = rng.Range(0, i + 1);
                (teams[i], teams[j]) = (teams[j], teams[i]);
            }
            if (teams.Count % 2 == 1) teams.Add(null); // folga

            int n = teams.Count, rounds = n - 1, half = n / 2;
            var list = new List<Fixture>(n * (n - 1));
            for (int r = 0; r < rounds; r++)
            {
                for (int i = 0; i < half; i++)
                {
                    string a = teams[i], b = teams[n - 1 - i];
                    if (a == null || b == null) continue;
                    // alterna mando para ninguém jogar muitas vezes seguidas em casa
                    bool flip = i == 0 ? r % 2 == 1 : i % 2 == 1;
                    list.Add(new Fixture { round = r, home = flip ? b : a, away = flip ? a : b });
                }
                var last = teams[n - 1];
                teams.RemoveAt(n - 1);
                teams.Insert(1, last);
            }
            int firstLeg = list.Count;
            for (int k = 0; k < firstLeg; k++)
            {
                var f = list[k];
                list.Add(new Fixture { round = f.round + rounds, home = f.away, away = f.home });
            }
            return list;
        }

        public static int RoundCount(int clubs) => 2 * (clubs % 2 == 0 ? clubs - 1 : clubs);
    }

    [Serializable]
    public sealed class TableRow
    {
        public string clubId;
        public int played, won, drawn, lost, goalsFor, goalsAgainst;
        public int Points => won * 3 + drawn;
        public int GoalDiff => goalsFor - goalsAgainst;
    }

    /// <summary>Tabela calculada a partir dos jogos (fonte única de verdade: o calendário).</summary>
    public static class LeagueTable
    {
        public static List<TableRow> Build(IEnumerable<string> clubIds, IEnumerable<Fixture> fixtures)
        {
            var rows = new Dictionary<string, TableRow>();
            foreach (var id in clubIds) rows[id] = new TableRow { clubId = id };
            foreach (var f in fixtures)
            {
                if (!f.Played || !rows.TryGetValue(f.home, out var h) || !rows.TryGetValue(f.away, out var a)) continue;
                h.played++; a.played++;
                h.goalsFor += f.homeGoals; h.goalsAgainst += f.awayGoals;
                a.goalsFor += f.awayGoals; a.goalsAgainst += f.homeGoals;
                if (f.homeGoals > f.awayGoals) { h.won++; a.lost++; }
                else if (f.homeGoals < f.awayGoals) { a.won++; h.lost++; }
                else { h.drawn++; a.drawn++; }
            }
            var list = new List<TableRow>(rows.Values);
            list.Sort((x, y) =>
            {
                int c = y.Points.CompareTo(x.Points);
                if (c == 0) c = y.won.CompareTo(x.won);
                if (c == 0) c = y.GoalDiff.CompareTo(x.GoalDiff);
                if (c == 0) c = y.goalsFor.CompareTo(x.goalsFor);
                if (c == 0) c = string.CompareOrdinal(x.clubId, y.clubId);
                return c;
            });
            return list;
        }

        /// <summary>Posição (1 = líder).</summary>
        public static int PositionOf(List<TableRow> sorted, string clubId)
        {
            for (int i = 0; i < sorted.Count; i++)
                if (sorted[i].clubId == clubId) return i + 1;
            return -1;
        }
    }

    /// <summary>Placar de jogos entre times da IA (Poisson). Sem viés a favor ou contra o jogador.</summary>
    public static class ResultSimulator
    {
        public static void Simulate(Fixture f, float homeStrength, float awayStrength, GameRng rng)
        {
            ExpectedGoals(homeStrength, awayStrength, out float lh, out float la);
            f.homeGoals = Poisson(lh, rng);
            f.awayGoals = Poisson(la, rng);
        }

        /// <summary>Força ~ média do elenco (40..95). Iguais: ~1,45 x 1,15 gols (média real das ligas).</summary>
        public static void ExpectedGoals(float home, float away, out float lambdaHome, out float lambdaAway)
        {
            float diff = (home - away) / 10f;
            lambdaHome = Mathf.Clamp(1.45f * Mathf.Exp(0.25f * diff), 0.2f, 4.5f);
            lambdaAway = Mathf.Clamp(1.15f * Mathf.Exp(-0.25f * diff), 0.15f, 4f);
        }

        public static int Poisson(float lambda, GameRng rng)
        {
            float l = Mathf.Exp(-lambda), p = 1f;
            int k = 0;
            do { k++; p *= rng.Value; } while (p > l && k < 12);
            return k - 1;
        }
    }

    /// <summary>Estado salvo de uma temporada de uma liga.</summary>
    [Serializable]
    public sealed class SeasonState
    {
        public int year;
        public string leagueId;
        public string[] clubIds;
        public List<Fixture> fixtures = new List<Fixture>();
        public int currentRound;
        public int totalRounds;

        public bool Finished => currentRound >= totalRounds;

        public static SeasonState Create(string leagueId, IList<string> clubIds, int year, int worldSeed)
        {
            var ids = new string[clubIds.Count];
            clubIds.CopyTo(ids, 0);
            return new SeasonState
            {
                year = year,
                leagueId = leagueId,
                clubIds = ids,
                fixtures = FixtureGenerator.DoubleRoundRobin(ids, worldSeed ^ year ^ SquadGenerator.StableHash(leagueId)),
                currentRound = 0,
                totalRounds = FixtureGenerator.RoundCount(ids.Length)
            };
        }

        public Fixture FixtureOf(string clubId, int round)
        {
            foreach (var f in fixtures)
                if (f.round == round && f.Involves(clubId)) return f;
            return null;
        }

        public List<TableRow> Table() => LeagueTable.Build(clubIds, fixtures);

        /// <summary>Simula todos os jogos da rodada atual, exceto o do clube do jogador (se já tiver resultado, é mantido).</summary>
        public void SimulateRound(Func<string, float> strength, GameRng rng, string skipClubId = null)
        {
            foreach (var f in fixtures)
            {
                if (f.round != currentRound || f.Played) continue;
                if (skipClubId != null && f.Involves(skipClubId)) continue;
                ResultSimulator.Simulate(f, strength(f.home), strength(f.away), rng);
            }
        }

        public void AdvanceRound()
        {
            if (!Finished) currentRound++;
        }
    }

    /// <summary>Resultado final de uma temporada.</summary>
    public sealed class SeasonOutcome
    {
        public string champion;
        public readonly List<string> promoted = new List<string>();
        public readonly List<string> relegated = new List<string>();

        public static SeasonOutcome From(SeasonState s, int promotionSlots, int relegationSlots)
        {
            var table = s.Table();
            var o = new SeasonOutcome { champion = table.Count > 0 ? table[0].clubId : null };
            for (int i = 0; i < promotionSlots && i < table.Count; i++) o.promoted.Add(table[i].clubId);
            for (int i = 0; i < relegationSlots && i < table.Count; i++) o.relegated.Add(table[table.Count - 1 - i].clubId);
            return o;
        }

        /// <summary>Troca rebaixados da divisão de cima pelos promovidos da de baixo (mesma quantidade).</summary>
        public static void Swap(List<string> upper, List<string> lower, SeasonOutcome upperOutcome, SeasonOutcome lowerOutcome)
        {
            int n = Math.Min(upperOutcome.relegated.Count, lowerOutcome.promoted.Count);
            for (int i = 0; i < n; i++)
            {
                string down = upperOutcome.relegated[i], up = lowerOutcome.promoted[i];
                upper.Remove(down); lower.Remove(up);
                upper.Add(up); lower.Add(down);
            }
        }
    }
}
