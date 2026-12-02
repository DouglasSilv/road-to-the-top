using System;
using System.Collections.Generic;
using RumoAoTopo.Core;
using RumoAoTopo.Data;
using RumoAoTopo.MatchFlow;
using UnityEngine;

namespace RumoAoTopo.CareerSim
{
    public enum SquadStatus { Titular, Reserva, Fora }
    public enum PlayerProfile { Finalizador, Armador, Completo }

    [Serializable]
    public sealed class LeagueMembership
    {
        public string leagueId;
        public List<string> clubIds = new List<string>();
    }

    [Serializable]
    public sealed class TransferOffer
    {
        public string clubId;
        public int reputation;
        public string reason;
    }

    /// <summary>Estado do mundo da carreira (vai no save junto com o jogador).</summary>
    [Serializable]
    public sealed class CareerWorld
    {
        public int worldSeed;
        public string clubId;
        public int year = 2026;
        public int roundCounter;
        public List<LeagueMembership> leagues = new List<LeagueMembership>();
        public SeasonState season;
        public List<string> history = new List<string>();
        public List<TransferOffer> offers = new List<TransferOffer>();
        /// <summary>Histórico estruturado (tela "Minha carreira").</summary>
        public List<SeasonRecord> seasons = new List<SeasonRecord>();
    }

    /// <summary>Uma temporada da carreira: onde jogou, como terminou e os números.</summary>
    [Serializable]
    public sealed class SeasonRecord
    {
        public int year;
        public string clubId, clubName, clubShort, leagueName;
        public int position, apps, goals, assists, overall;
        public float averageRating;
        public bool champion, promoted, relegated;
    }

    /// <summary>Títulos e números consolidados a partir do histórico.</summary>
    public static class CareerRecords
    {
        public struct Title
        {
            public string name, clubId, clubShort;
            public int year;
            public bool major; // campeonato (true) ou acesso (false)
        }

        public static List<Title> Titles(CareerWorld w)
        {
            var list = new List<Title>();
            if (w?.seasons == null) return list;
            foreach (var s in w.seasons)
            {
                if (s.champion) list.Add(new Title { name = "Campeão — " + s.leagueName, year = s.year, clubId = s.clubId, clubShort = s.clubShort, major = true });
                else if (s.promoted) list.Add(new Title { name = "Acesso — " + s.leagueName, year = s.year, clubId = s.clubId, clubShort = s.clubShort });
            }
            return list;
        }

        /// <summary>Clubes diferentes por onde passou (na ordem).</summary>
        public static List<string> Clubs(CareerWorld w, string current)
        {
            var list = new List<string>();
            if (w?.seasons != null)
                foreach (var s in w.seasons)
                    if (!list.Contains(s.clubId)) list.Add(s.clubId);
            if (!string.IsNullOrEmpty(current) && !list.Contains(current)) list.Add(current);
            return list;
        }
    }

    /// <summary>Acesso aos dados estáticos (injetável para testes sem o Unity).</summary>
    public sealed class CareerContext
    {
        public Func<string, CountryPack> Country = WorldRepository.LoadCountry;
        public Func<string, NameBank> Names = WorldRepository.LoadNames;
        public Func<string[]> CountryIds = WorldRepository.CountryIds;

        readonly Dictionary<string, float> _strength = new Dictionary<string, float>();

        public static string CountryOf(string clubId)
        {
            int i = clubId.IndexOf('_');
            return i > 0 ? clubId.Substring(0, i) : clubId;
        }

        public ClubDef Club(string clubId)
        {
            var pack = Country(CountryOf(clubId));
            return pack != null ? WorldRepository.FindClub(pack, clubId) : null;
        }

        public LeagueDef League(string leagueId)
        {
            var pack = Country(CountryOf(leagueId));
            if (pack == null) return null;
            foreach (var l in pack.country.leagues)
                if (l.id == leagueId) return l;
            return null;
        }

        /// <summary>Força do clube = média dos 14 melhores do elenco gerado.</summary>
        public float Strength(string clubId, int worldSeed)
        {
            if (_strength.TryGetValue(clubId, out var s)) return s;
            var club = Club(clubId);
            var pack = Country(CountryOf(clubId));
            if (club == null || pack == null) return 60f;
            var squad = SquadGenerator.Generate(club, Names(pack.country.nameBankId), worldSeed);
            squad.Sort((a, b) => b.overall.CompareTo(a.overall));
            float sum = 0f;
            int n = Mathf.Min(14, squad.Count);
            for (int i = 0; i < n; i++) sum += squad[i].overall;
            s = n > 0 ? sum / n : 60f;
            _strength[clubId] = s;
            return s;
        }
    }

    public sealed class SeasonSummary
    {
        public int year;
        public string leagueName;
        public int position;
        public bool champion, promoted, relegated;
        public int apps, goals, assists;
        public float averageRating;
        public string line;
    }

    /// <summary>
    /// Regras da carreira: liga o calendário, os momentos-chave e a evolução do jogador.
    /// Não depende de UI; a tela só chama estes métodos.
    /// </summary>
    public sealed class CareerDirector
    {
        public const int StartYear = 2026;
        public readonly CareerState State;
        readonly CareerContext _ctx;

        public CareerDirector(CareerState state, CareerContext ctx = null)
        {
            State = state;
            _ctx = ctx ?? new CareerContext();
        }

        CareerWorld W => State.world;
        public ClubDef Club => _ctx.Club(W.clubId);
        public LeagueDef League => _ctx.League(W.season.leagueId);
        public SeasonState Season => W.season;
        public bool SeasonFinished => W.season.Finished;
        public Fixture NextFixture => W.season.Finished ? null : W.season.FixtureOf(W.clubId, W.season.currentRound);
        public float StrengthOf(string clubId) => _ctx.Strength(clubId, W.worldSeed);
        public string ClubName(string clubId) => _ctx.Club(clubId)?.name ?? clubId;
        public ClubDef ClubDef(string clubId) => _ctx.Club(clubId);

        // ---------------- Criação ----------------

        // ---------------- Peneira (introdução da carreira) ----------------

        /// <summary>Clubes da divisão mais baixa do país, do menor para o maior em reputação.</summary>
        public static List<string> LowestDivisionClubs(string countryId, CareerContext ctx = null)
        {
            ctx = ctx ?? new CareerContext();
            var pack = ctx.Country(countryId);
            var list = new List<string>();
            if (pack == null) return list;
            var lowest = LowestLeague(pack);
            list.AddRange(lowest.clubIds);
            list.Sort((a, b) =>
            {
                int ra = WorldRepository.FindClub(pack, a)?.reputation ?? 0, rb = WorldRepository.FindClub(pack, b)?.reputation ?? 0;
                return ra != rb ? ra.CompareTo(rb) : string.CompareOrdinal(a, b);
            });
            return list;
        }

        /// <summary>Quantas propostas a peneira rende: nota alta = mais opções.</summary>
        public static int TrialOfferCount(float rating) => rating >= 7.5f ? 3 : rating >= 6.5f ? 2 : 1;

        /// <summary>
        /// Propostas depois da peneira — SEMPRE de clubes da divisão mais baixa. Quanto melhor a nota, mais propostas
        /// e de clubes mais estruturados dessa divisão. Primeira da lista = a melhor.
        /// </summary>
        public static List<string> TrialOffers(string countryId, float rating, CareerContext ctx = null)
        {
            var clubs = LowestDivisionClubs(countryId, ctx);
            var offers = new List<string>();
            if (clubs.Count == 0) return offers;
            float t = Mathf.Clamp01((rating - 5f) / 4f);
            int top = Mathf.RoundToInt(t * (clubs.Count - 1) * 0.75f); // nem o craque da peneira vai direto ao melhor da divisão
            int n = Mathf.Min(TrialOfferCount(rating), clubs.Count);
            for (int i = 0; i < n; i++) offers.Add(clubs[Mathf.Clamp(top - i * 2, 0, clubs.Count - 1)]);
            // remove repetidos mantendo a ordem
            for (int i = offers.Count - 1; i > 0; i--)
                if (offers.IndexOf(offers[i]) != i) offers.RemoveAt(i);
            return offers;
        }

        /// <summary>O jeito que você jogou a peneira define o perfil: gols/chutes = finalizador, passes = armador.</summary>
        public static PlayerProfile ProfileFromTrial(MatchReport r)
        {
            float shooter = r.heroGoals * 2f + r.shots;
            float playmaker = r.heroAssists * 2f + r.passesCompleted * 0.8f;
            if (shooter >= playmaker * 1.5f && shooter > 0f) return PlayerProfile.Finalizador;
            if (playmaker >= shooter * 1.5f && playmaker > 0f) return PlayerProfile.Armador;
            return PlayerProfile.Completo;
        }

        static LeagueDef LowestLeague(CountryPack pack)
        {
            var lowest = pack.country.leagues[0];
            foreach (var l in pack.country.leagues)
                if (l.tier > lowest.tier) lowest = l;
            return lowest;
        }

        /// <summary>
        /// Começa aos 16 anos na divisão mais baixa do país escolhido: no clube aceito na peneira
        /// (<paramref name="startClubId"/>) ou, sem peneira, no de menor reputação.
        /// <paramref name="trialRating"/> (0 = sem peneira) melhora a confiança inicial do técnico.
        /// </summary>
        public static CareerDirector Start(string playerName, string countryId, string position, PlayerProfile profile,
            int worldSeed, CareerContext ctx = null, string startClubId = null, float trialRating = 0f)
        {
            ctx = ctx ?? new CareerContext();
            var pack = ctx.Country(countryId);
            var c = new CareerState
            {
                playerName = string.IsNullOrWhiteSpace(playerName) ? "Novo Talento" : playerName.Trim(),
                countryId = countryId,
                position = position,
                profile = profile.ToString(),
                age = 16,
                attributes = StartingAttributes(profile),
                hiddenPotential = 70 + (int)((uint)worldSeed % 25u), // 70..94, revelado por olheiros
                morale = 60f,
                marketValue = 25000,
                world = new CareerWorld { worldSeed = worldSeed, year = StartYear }
            };
            foreach (var l in pack.country.leagues)
                c.world.leagues.Add(new LeagueMembership { leagueId = l.id, clubIds = new List<string>(l.clubIds) });

            var lowest = LowestLeague(pack);
            string start = startClubId != null && System.Array.IndexOf(lowest.clubIds, startClubId) >= 0 ? startClubId : null;
            int minRep = int.MaxValue;
            if (start == null)
                foreach (var id in lowest.clubIds)
                {
                    var club = WorldRepository.FindClub(pack, id);
                    if (club != null && club.reputation < minRep) { minRep = club.reputation; start = id; }
                }

            var d = new CareerDirector(c, ctx);
            d.JoinClub(start);
            if (trialRating > 0f)
            {
                c.coachTrust = Mathf.Clamp(c.coachTrust + (trialRating - 6.5f) * 10f, 38f, 75f);
                c.morale = Mathf.Clamp(55f + (trialRating - 6f) * 8f, 40f, 85f);
                c.world.history.Add($"Peneira: nota {trialRating:0.0}");
            }
            d.NewSeason();
            return d;
        }

        static PlayerAttributes StartingAttributes(PlayerProfile p)
        {
            switch (p)
            {
                case PlayerProfile.Finalizador: return new PlayerAttributes { finishing = 66, passing = 57, shotPower = 64, composure = 58, dribbling = 60 };
                case PlayerProfile.Armador: return new PlayerAttributes { finishing = 57, passing = 67, shotPower = 57, composure = 62, dribbling = 61 };
                default: return new PlayerAttributes { finishing = 62, passing = 62, shotPower = 61, composure = 60, dribbling = 63 };
            }
        }

        void JoinClub(string clubId)
        {
            W.clubId = clubId;
            // confiança inicial depende de quão bom você é em relação ao elenco;
            // quem chega a um clube entra pelo menos como reserva (ninguém contrata para deixar fora da lista)
            float gap = State.Overall - StrengthOf(clubId);
            State.coachTrust = Mathf.Clamp(42f + gap * 1.5f, 38f, 70f);
        }

        LeagueMembership MembershipOf(string clubId)
        {
            foreach (var m in W.leagues)
                if (m.clubIds.Contains(clubId)) return m;
            return null;
        }

        void NewSeason()
        {
            var m = MembershipOf(W.clubId);
            W.season = SeasonState.Create(m.leagueId, m.clubIds, W.year, W.worldSeed);
            State.seasonApps = State.seasonGoals = State.seasonAssists = 0;
            State.seasonRatingSum = 0f;
            W.offers.Clear();
        }

        // ---------------- Rodada ----------------

        public SquadStatus Status =>
            State.coachTrust >= 60f ? SquadStatus.Titular : State.coachTrust >= 35f ? SquadStatus.Reserva : SquadStatus.Fora;

        public int MomentCountFor(SquadStatus s) => s == SquadStatus.Titular ? 6 : s == SquadStatus.Reserva ? 3 : 0;

        GameRng RoundRng(int salt) => new GameRng(W.worldSeed ^ (W.year * 977) ^ (W.roundCounter * 7919) ^ salt);

        public bool IsHome(Fixture f) => f.home == W.clubId;
        public string OpponentOf(Fixture f) => f.Opponent(W.clubId);

        /// <summary>Monta os momentos-chave da próxima partida a partir dos modelos, ajustados ao adversário.</summary>
        public MomentSpec[] BuildMoments(MomentSpec[] templates, int count)
        {
            var f = NextFixture;
            if (f == null || count <= 0 || templates == null || templates.Length == 0) return new MomentSpec[0];
            var rng = RoundRng(11);
            float opp = StrengthOf(OpponentOf(f));
            float skill = Mathf.Clamp01((opp - 45f) / 45f);

            var pool = new List<MomentSpec>();
            foreach (var t in templates)
                if (!t.penalty || rng.Chance(0.35f)) pool.Add(t);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Range(0, i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }

            int n = Mathf.Min(count, pool.Count);
            bool sub = count < MomentCountFor(SquadStatus.Titular);
            int from = sub ? 58 : 6, to = 89;
            var minutes = new List<int>();
            while (minutes.Count < n)
            {
                int m = rng.Range(from, to + 1);
                if (!minutes.Contains(m)) minutes.Add(m);
            }
            minutes.Sort();

            var result = new MomentSpec[n];
            for (int i = 0; i < n; i++)
            {
                var s = pool[i].Clone();
                s.minute = minutes[i];
                s.keeperSkill = Mathf.Clamp01(skill * 0.8f + 0.1f);
                s.defenderSkill = Mathf.Clamp01(skill * 0.8f + 0.1f);
                result[i] = s;
            }
            return result;
        }

        /// <summary>Simulador dos minutos não jogados, com a força real dos dois times e vantagem de mando.</summary>
        public MatchSimulator CreateMatchSimulator(GameRng rng)
        {
            var f = NextFixture;
            float us = StrengthOf(W.clubId), them = StrengthOf(OpponentOf(f));
            bool home = IsHome(f);
            return new MatchSimulator(rng, us * (home ? 1.06f : 1f), them * (home ? 1f : 1.06f));
        }

        public GameRng MatchRng() => RoundRng(23);

        /// <summary>Partida em que o jogador entrou em campo (jogada ou "simular tudo").</summary>
        public CareerDelta ApplyPlayedMatch(MatchReport r)
        {
            var f = NextFixture;
            if (f == null) return null;
            if (IsHome(f)) { f.homeGoals = r.goalsFor; f.awayGoals = r.goalsAgainst; }
            else { f.homeGoals = r.goalsAgainst; f.awayGoals = r.goalsFor; }

            var delta = CareerService.ApplyMatch(State, r);
            State.seasonApps++;
            State.seasonGoals += r.heroGoals;
            State.seasonAssists += r.heroAssists;
            State.seasonRatingSum += r.rating;
            FinishRound();
            return delta;
        }

        /// <summary>Partida sem o jogador (fora da lista) ou rodada de folga.</summary>
        public void SkipMatch()
        {
            var f = NextFixture;
            if (f != null && !f.Played)
            {
                var rng = RoundRng(31);
                ResultSimulator.Simulate(f, StrengthOf(f.home) * 1.06f, StrengthOf(f.away), rng);
            }
            // treinar bem fora da lista recupera um pouco a confiança; o moral cai
            State.coachTrust = Mathf.Clamp(State.coachTrust + 1.5f, 0f, 100f);
            State.morale = Mathf.Clamp(State.morale - 1f, 0f, 100f);
            FinishRound();
        }

        void FinishRound()
        {
            W.season.SimulateRound(id => StrengthOf(id) * 1.0f, RoundRng(47));
            W.season.AdvanceRound();
            W.roundCounter++;
        }

        public List<TableRow> Table() => W.season.Table();
        public int Position => LeagueTable.PositionOf(Table(), W.clubId);

        // ---------------- Fim de temporada ----------------

        public SeasonSummary EndSeason()
        {
            if (!W.season.Finished) throw new InvalidOperationException("A temporada ainda não terminou.");
            var league = League;
            var table = Table();
            var summary = new SeasonSummary
            {
                year = W.year,
                leagueName = league?.displayName ?? W.season.leagueId,
                position = LeagueTable.PositionOf(table, W.clubId),
                apps = State.seasonApps,
                goals = State.seasonGoals,
                assists = State.seasonAssists,
                averageRating = State.SeasonAverage
            };
            summary.champion = summary.position == 1;
            var clubDef = Club;

            ResolvePromotionAndRelegation(summary);
            DevelopPlayer(summary.averageRating);
            if (W.seasons == null) W.seasons = new List<SeasonRecord>();
            W.seasons.Add(new SeasonRecord
            {
                year = summary.year, clubId = W.clubId, clubName = clubDef?.name ?? W.clubId, clubShort = clubDef?.shortName ?? "",
                leagueName = summary.leagueName, position = summary.position, apps = summary.apps, goals = summary.goals,
                assists = summary.assists, averageRating = summary.averageRating, overall = State.Overall,
                champion = summary.champion, promoted = summary.promoted, relegated = summary.relegated
            });
            GenerateOffers(summary);

            summary.line = $"{summary.year}: {summary.leagueName}, {summary.position}º lugar" +
                           (summary.champion ? " (CAMPEÃO)" : "") + (summary.promoted ? " (acesso)" : "") +
                           (summary.relegated ? " (rebaixado)" : "") +
                           $" · {summary.apps} jogos, {summary.goals} gols, {summary.assists} assist., nota {summary.averageRating:0.0}";
            W.history.Add(summary.line);
            W.year++;
            NewSeasonKeepingOffers();
            return summary;
        }

        void NewSeasonKeepingOffers()
        {
            var keep = new List<TransferOffer>(W.offers);
            NewSeason();
            W.offers.AddRange(keep);
        }

        void ResolvePromotionAndRelegation(SeasonSummary summary)
        {
            var pack = _ctx.Country(CareerContext.CountryOf(W.clubId));
            if (pack == null) return;
            var defs = new List<LeagueDef>(pack.country.leagues);
            defs.Sort((a, b) => a.tier.CompareTo(b.tier));
            var outcomes = new Dictionary<string, SeasonOutcome>();
            foreach (var def in defs)
            {
                var m = W.leagues.Find(x => x.leagueId == def.id);
                if (m == null) continue;
                SeasonState s;
                if (def.id == W.season.leagueId) s = W.season;
                else
                {
                    // as outras divisões do país são simuladas inteiras no fim da temporada
                    s = SeasonState.Create(def.id, m.clubIds, W.year, W.worldSeed);
                    var rng = new GameRng(W.worldSeed ^ W.year ^ SquadGenerator.StableHash(def.id));
                    while (!s.Finished) { s.SimulateRound(id => StrengthOf(id), rng); s.AdvanceRound(); }
                }
                outcomes[def.id] = SeasonOutcome.From(s, def.promotionSlots, def.relegationSlots);
            }
            for (int i = 0; i + 1 < defs.Count; i++)
            {
                var upper = W.leagues.Find(x => x.leagueId == defs[i].id);
                var lower = W.leagues.Find(x => x.leagueId == defs[i + 1].id);
                if (upper == null || lower == null) continue;
                var ou = outcomes[defs[i].id];
                var ol = outcomes[defs[i + 1].id];
                if (ou.relegated.Contains(W.clubId)) summary.relegated = true;
                if (ol.promoted.Contains(W.clubId)) summary.promoted = true;
                SeasonOutcome.Swap(upper.clubIds, lower.clubIds, ou, ol);
            }
        }

        /// <summary>Curva de idade: cresce rápido até ~24, estabiliza, cai depois dos 31. Nunca passa do potencial.</summary>
        void DevelopPlayer(float avgRating)
        {
            var rng = new GameRng(W.worldSeed ^ (W.year * 31));
            State.age++;
            int Grow(int v)
            {
                int delta;
                if (State.age <= 21) delta = rng.Range(2, 5);
                else if (State.age <= 24) delta = rng.Range(1, 4);
                else if (State.age <= 29) delta = rng.Range(0, 2);
                else if (State.age <= 31) delta = rng.Range(-1, 1);
                else delta = rng.Range(-3, 0);
                if (avgRating >= 7f && delta >= 0) delta++;
                return Mathf.Clamp(v + delta, 30, State.hiddenPotential);
            }
            var a = State.attributes;
            a.finishing = Grow(a.finishing);
            a.passing = Grow(a.passing);
            a.shotPower = Grow(a.shotPower);
            a.composure = Grow(a.composure);
            a.dribbling = Grow(a.dribbling);
        }

        /// <summary>Boas temporadas atraem clubes de reputação maior (do país ou do exterior).</summary>
        void GenerateOffers(SeasonSummary s)
        {
            W.offers.Clear();
            if (s.apps < 8 || s.averageRating < 6.6f) return;
            var current = Club;
            int baseRep = current != null ? current.reputation : 50;
            int maxJump = s.averageRating >= 7.5f ? 18 : s.averageRating >= 7f ? 12 : 7;
            var rng = new GameRng(W.worldSeed ^ (W.year * 131));

            var candidates = new List<ClubDef>();
            foreach (var cid in _ctx.CountryIds())
            {
                var pack = _ctx.Country(cid);
                if (pack == null) continue;
                foreach (var c in pack.clubs)
                    if (c.id != W.clubId && c.reputation > baseRep && c.reputation <= baseRep + maxJump)
                        candidates.Add(c);
            }
            for (int i = 0; i < 3 && candidates.Count > 0; i++)
            {
                int k = rng.Range(0, candidates.Count);
                var c = candidates[k];
                candidates.RemoveAt(k);
                W.offers.Add(new TransferOffer
                {
                    clubId = c.id,
                    reputation = c.reputation,
                    reason = s.averageRating >= 7.5f ? "Temporada excelente" : "Boa temporada"
                });
            }
        }

        public void AcceptOffer(TransferOffer offer)
        {
            if (offer == null || !W.offers.Contains(offer)) return;
            JoinClub(offer.clubId);
            W.offers.Clear();
            // trocar de país muda o calendário: começa a temporada já na liga do novo clube
            var country = CareerContext.CountryOf(offer.clubId);
            var pack = _ctx.Country(country);
            if (MembershipOf(offer.clubId) == null && pack != null)
            {
                W.leagues.Clear();
                foreach (var l in pack.country.leagues)
                    W.leagues.Add(new LeagueMembership { leagueId = l.id, clubIds = new List<string>(l.clubIds) });
            }
            State.marketValue = Mathf.Max(State.marketValue, offer.reputation * 4000);
            NewSeason();
        }

        public void DeclineOffers() => W.offers.Clear();
    }
}
