using System.Collections.Generic;
using RumoAoTopo.CareerSim;
using RumoAoTopo.Core;
using RumoAoTopo.Data;
using RumoAoTopo.Gameplay;
using RumoAoTopo.MatchFlow;
using RumoAoTopo.Services;
using UnityEngine;

namespace RumoAoTopo
{
    public enum GameScreen { Title, PreMatch, Interlude, Moment, PostMatch, Clubs, CareerCreate, CareerHub, CareerTable, SeasonEnd, TrialIntro, TrialOffers, Locker, Training, Cutscene, CareerStats, Newspaper }

    /// <summary>
    /// Orquestra o protótipo: menu -> partida (momentos + simulação) -> nota -> impacto na carreira.
    /// Na Fase 1 isto vira o CareerLoop (calendário, rodadas, transferências).
    /// </summary>
    public sealed class PrototypeGame : MonoBehaviour
    {
        public const string HomeName = "Vila Serrana EC";
        public const string AwayName = "Porto Real FC";
        /// <summary>Sem seletor de dificuldade: o desafio vem do adversário e dos seus atributos.</summary>
        const float AimAssistAmount = 0.15f;
        public const string TrialHome = "Amigos da Várzea", TrialAway = "Combinado do Bairro";
        static readonly KitDef TrialKit = KitDef.FromHex("varzea", "#F28C1E", "#FFFFFF", "#1E1E28", "#F28C1E", KitPattern.Band);
        static readonly KitDef TrialRivalKit = KitDef.FromHex("combinado", "#7A7F8C", "#2B2E38", "#2B2E38", "#7A7F8C", KitPattern.Solid);
        const string TutorialKey = "rat.tutorial.done";
        /// <summary>Segundos em que "voltar lance" fica disponível antes de o jogo seguir sozinho.</summary>
        public const float UndoWindow = 3.2f;


        public GameScreen CurrentScreen { get; private set; }
        /// <summary>Muda a cada troca de tela (a interface usa para se remontar).</summary>
        public int ScreenVersion { get; private set; }
        public CareerState Career { get; private set; }
        public MatchSession Session { get; private set; }
        public MomentController Moment { get; private set; }
        public Cutscenes Cutscenes;
        public FakeRewardedAdService Ads { get; private set; }
        public MatchReport LastReport { get; private set; }
        public CareerDelta LastDelta { get; private set; }

        MomentSpec[] _moments;
        GameRng _rng;

        public void Init(MomentController moment, FakeRewardedAdService ads, GameRng rng)
        {
            Moment = moment;
            Ads = ads;
            _rng = rng;
            Career = CareerRepository.Load();
            _moments = MomentLibrary.LoadPrototype();
            Moment.Finished += OnMomentFinished;
            if (Career.style == null) Career.style = new PlayerStyle();
            Moment.Hero.ApplyStyle(Career.style);
            GameSettings.Load();
            SetScreen(GameScreen.Title);
        }

        // ---------- Menu principal: novo jogo, continuar, opções ----------

        /// <summary>Há carreira salva para "Continuar".</summary>
        public bool HasSave => Career != null && Career.HasCareer;

        public void ContinueGame()
        {
            if (!HasSave) { NewGame(); return; }
            Director = new CareerDirector(Career);
            Moment.HeroAttributes = Career.attributes;
            SetScreen(GameScreen.PreMatch);
        }

        /// <summary>Começa do zero (apaga a carreira salva, mantém o visual do jogador) e vai para a criação.</summary>
        public void NewGame()
        {
            ResetCareer();
            Notice = null;
            SetScreen(GameScreen.CareerCreate);
        }

        public void OpenTitle() => SetScreen(GameScreen.Title);

        /// <summary>Segue sozinho depois do lance (gol: ao fim da comemoração; erro: depois da janela de "voltar lance").</summary>
        void Update()
        {
            if (CurrentScreen != GameScreen.Moment || Moment == null || Moment.Phase != MomentPhase.Result) return;
            if (Ads != null && Ads.Showing) return;
            float wait = Moment.Outcome == MomentOutcome.Goal ? 1.2f : Moment.CanUndo ? UndoWindow : 1.8f;
            if (!Moment.Celebrating && Moment.ResultAge >= wait) ContinueAfterMoment();
        }

        /// <summary>Partida rápida (protótipo): não afeta a carreira se houver uma em andamento.</summary>
        public void StartMatch(bool simulateAll)
        {
            if (_moments.Length == 0) return;
            IsCareerMatch = false;
            Moment.SetKits(PrototypeKits.Home, PrototypeKits.Away);
            BeginSession(HomeName, AwayName, _moments, new MatchSimulator(_rng, 1f, 1f), simulateAll);
        }

        void BeginSession(string home, string away, MomentSpec[] moments, MatchSimulator sim, bool simulateAll)
        {
            Session = new MatchSession(home, away, moments, sim);
            Moment.Assist = AimAssistAmount; // fixa para todos: sem ajuste de dificuldade
            Moment.KeeperSkillOffset = 0f;
            Moment.DefenderSkillOffset = 0f;
            Moment.Celebration = Career.style.celebration;
            Moment.HeroStyle = Career.style;
            Moment.HeroOverall = Career.Overall;
            Moment.TeamOverall = Moment.RivalOverall = 62;
            Moment.HeroAttributes = Career.attributes;

            if (simulateAll) { SimulateRest(); return; }
            // entrada em campo (túnel, torcida, perfilados) — pulável com um toque
            PlayCutscene(Cutscenes != null ? Cutscenes.MatchIntro(home, away, Moment, IsTrialMatch) : null, NextInterlude);
        }

        void NextInterlude()
        {
            if (!Session.HasNext)
            {
                FinishMatch();
                return;
            }
            int againstBefore = Session.State.goalsAgainst, forBefore = Session.State.goalsFor;
            Session.AdvanceToNext();
            // sem tela entre lances: só uma faixa rápida com o minuto (e o que aconteceu na simulação)
            string banner = $"{Session.State.minute}'";
            if (Session.State.goalsAgainst > againstBefore) banner += $"  ·  GOL DELES {Session.State.goalsFor}x{Session.State.goalsAgainst}";
            else if (Session.State.goalsFor > forBefore) banner += $"  ·  GOL NOSSO {Session.State.goalsFor}x{Session.State.goalsAgainst}";
            Moment.IntroBanner = banner;
            PlayMoment();
        }

        public void PlayMoment()
        {
            Sfx.Play(SfxId.Whistle);
            Moment.TutorialActive = PlayerPrefs.GetInt(TutorialKey, 0) == 0;
            SetScreen(GameScreen.Moment);
            Moment.Begin(Session.Current);
        }

        void OnMomentFinished(MomentResult r)
        {
            if (Moment.TutorialActive)
            {
                PlayerPrefs.SetInt(TutorialKey, 1);
                PlayerPrefs.Save();
            }
            Session.Record(r);
            NextInterlude();
        }

        public void SimulateRest()
        {
            Session.SimulateRemaining(Career.attributes, 0f, 0f);
            FinishMatch();
        }

        public void RequestUndo()
        {
            if (!Moment.CanUndo || Ads.Showing) return;
            if (Session.TryUseFreeUndo())
            {
                Moment.Undo();
                return;
            }
            if (!Session.CanUseAdUndo) return;
            ShowRewarded("voltar_lance", ok =>
            {
                if (!ok || !Moment.CanUndo) return;
                Session.RegisterAdUndo();
                Moment.Undo();
            });
        }

        public void ContinueAfterMoment() => Moment.Continue();

        void FinishMatch()
        {
            LastReport = Session.Finish();
            if (IsTrialMatch)
            {
                FinishTrial();
                return;
            }
            LastNews = null;
            if (IsCareerMatch)
            {
                // o jornal olha o "antes" (gols na carreira, posição do rival) e o resultado do jogo
                var f = Director.NextFixture;
                var story = new MatchStory
                {
                    report = LastReport, player = Career.playerName, club = Director.Club?.name ?? "",
                    opponent = f != null ? Director.ClubName(Director.OpponentOf(f)) : "",
                    home = f != null && Director.IsHome(f),
                    careerGoalsBefore = Career.goals, careerMatchesBefore = Career.matchesPlayed,
                    opponentPosition = f != null ? LeagueTable.PositionOf(Director.Table(), Director.OpponentOf(f)) : 0,
                    ourPosition = Director.Position, substitute = Director.Status != SquadStatus.Titular
                };
                LastDelta = Director.ApplyPlayedMatch(LastReport);
                LastNews = global::RumoAoTopo.CareerSim.Newspaper.Write(story);
                if (LastNews != null) Career.morale = Mathf.Clamp(Career.morale + LastNews.moraleBonus, 0f, 100f);
            }
            else if (!Career.HasCareer) LastDelta = CareerService.ApplyMatch(Career, LastReport);
            else LastDelta = null; // amistoso: não mexe na carreira
            CareerRepository.Save(Career);
            PlayCutscene(Cutscenes != null ? Cutscenes.PostMatch(LastReport, Moment, Career.playerName) : null, () => SetScreen(GameScreen.PostMatch));
        }

        public void BackToMenu() => SetScreen(GameScreen.PreMatch);

        /// <summary>Troca de tela e arruma o fundo 3D: palco com os jogadores nos menus, estádio nas pausas da partida.</summary>
        public void SetScreen(GameScreen screen)
        {
            CurrentScreen = screen;
            ScreenVersion++;
            // salvamento automático e silencioso a cada troca de tela (fora do meio da partida)
            if (Career != null && screen != GameScreen.Moment && screen != GameScreen.Cutscene) CareerRepository.Save(Career);
            Sfx.Crowd(screen == GameScreen.Moment || screen == GameScreen.Cutscene ? 1f : 0f);
            if (Moment == null) return;
            World.Showroom.Frame = screen == GameScreen.Locker ? World.Showroom.Framing.Top
                : screen == GameScreen.CareerHub ? World.Showroom.Framing.Center : World.Showroom.Framing.Home;
            switch (screen)
            {
                case GameScreen.Moment:
                case GameScreen.Cutscene:
                    break;
                case GameScreen.Interlude:
                case GameScreen.Clubs:
                case GameScreen.CareerTable:
                case GameScreen.CareerStats:
                case GameScreen.Newspaper:
                    Moment.ShowIdle();
                    break;
                case GameScreen.Title:
                    Moment.ShowLineup(OurKit(), null);
                    break;
                case GameScreen.TrialIntro:
                case GameScreen.TrialOffers:
                    Moment.ShowLineup(TrialKit, null);
                    break;
                case GameScreen.Locker:
                {
                    Moment.ShowLineup(OurKit(), null);
                    // de lado (3/4), mãos na cintura, olhando para a câmera — pose de "card" de jogador
                    var hero = Moment.Hero;
                    hero.transform.rotation = Quaternion.LookRotation(World.Showroom.CameraPos - hero.transform.position) * Quaternion.Euler(0f, -38f, 0f);
                    hero.FaceDirection(hero.transform.forward);
                    hero.FixedPose = 1; // braços soltos, à vontade
                    hero.HeadTurn = 26f;
                    break;
                }
                case GameScreen.CareerHub:
                    DefaultKitsForFixture();
                    Moment.ShowLineup(OurKit(), OpponentKit(), true);
                    break;
                default:
                    Moment.ShowLineup(OurKit(), null);
                    break;
            }
        }

        /// <summary>Uniforme do seu time: o do clube da carreira (1 ou 2, conforme a escolha para o próximo jogo).</summary>
        public KitDef OurKit()
        {
            if (Director == null && Career != null && Career.HasCareer) Director = new CareerDirector(Career);
            var k = Director?.Club?.ToKit() ?? PrototypeKits.Home;
            return OurAltKit ? k.SecondKit() : k;
        }

        // ---------- Escolha de uniformes antes do jogo ----------

        public bool OurAltKit, OppAltKit;
        string _kitFixtureKey;

        public KitDef OpponentKit()
        {
            var f = Director?.NextFixture;
            var opp = f != null ? Director.ClubDef(Director.OpponentOf(f)) : null;
            if (opp == null) return null;
            var k = opp.ToKit();
            return OppAltKit ? k.SecondKit() : k;
        }

        /// <summary>Por padrão: mandante de uniforme 1; visitante troca para o 2 se as cores forem parecidas.</summary>
        void DefaultKitsForFixture()
        {
            var f = Director?.NextFixture;
            string key = f == null ? "" : $"{Director.Season.year}:{Director.Season.currentRound}:{Director.OpponentOf(f)}";
            if (key == _kitFixtureKey) return;
            _kitFixtureKey = key;
            OurAltKit = OppAltKit = false;
            var opp = OpponentKit();
            if (f != null && opp != null && KitDef.Clashes(OurKit().primary, opp.primary))
            {
                if (Director.IsHome(f)) OppAltKit = true;
                else OurAltKit = true;
            }
        }

        /// <summary>Troca entre uniforme 1 e 2 (seu time ou o adversário) e mostra no palco.</summary>
        public void ToggleKit(bool ours)
        {
            if (ours) OurAltKit = !OurAltKit;
            else OppAltKit = !OppAltKit;
            Moment.ShowLineup(OurKit(), OpponentKit(), true);
        }

        /// <summary>Escolhe o uniforme 1 (alt = false) ou 2 de um time.</summary>
        public void SetKit(bool ours, bool alt)
        {
            if (ours) OurAltKit = alt;
            else OppAltKit = alt;
            Moment.ShowLineup(OurKit(), OpponentKit(), true);
        }

        public bool KitsClash
        {
            get
            {
                var o = OpponentKit();
                return o != null && KitDef.Clashes(OurKit().primary, o.primary);
            }
        }

        /// <summary>Depois do fim de jogo: volta ao painel da carreira ou ao menu.</summary>
        /// <summary>Depois do resumo: o jornal (se o jogo rendeu manchete) e então a tela inicial.</summary>
        public void LeavePostMatch() => SetScreen(LastNews != null && CurrentScreen != GameScreen.Newspaper ? GameScreen.Newspaper : GameScreen.PreMatch);

        public NewsArticle LastNews { get; private set; }

        public void CloseNewspaper()
        {
            LastNews = null;
            SetScreen(GameScreen.PreMatch);
        }

        // ---------- Modo carreira ----------

        public bool IsCareerMatch { get; private set; }
        public CareerDirector Director { get; private set; }
        public SeasonSummary LastSummary { get; private set; }
        public string Notice { get; private set; }

        // campos da tela de criação
        public string NewName = "Novo Talento";
        public int NewCountry;
        public string NewNationality = "br";

        /// <summary>Ao escolher a nacionalidade, sugere começar no mesmo país (se ele tiver liga no jogo).</summary>
        public void SetNationality(string code)
        {
            NewNationality = code;
            var ids = WorldRepository.CountryIds();
            int i = System.Array.IndexOf(ids, code);
            if (i >= 0) NewCountry = i;
        }
        public string NewPosition = "ATA";
        public PlayerProfile NewProfile = PlayerProfile.Finalizador;

        public void OpenCareer()
        {
            Notice = null;
            if (Career.HasCareer)
            {
                Director = new CareerDirector(Career);
                Moment.HeroAttributes = Career.attributes;
                SetScreen(GameScreen.CareerHub);
            }
            else SetScreen(GameScreen.CareerCreate);
        }

        /// <summary>País escolhido na criação.</summary>
        public string NewCountryId
        {
            get
            {
                var ids = WorldRepository.CountryIds();
                return ids[((NewCountry % ids.Length) + ids.Length) % ids.Length];
            }
        }

        /// <summary>Criação confirmada (nome + país): vai para a apresentação da peneira.</summary>
        public void StartNewCareer()
        {
            PlayerPrefs.DeleteKey(TutorialKey);
            PlayCutscene(Cutscenes != null ? Cutscenes.PreTrial(NewName, TrialKit) : null, () => SetScreen(GameScreen.TrialIntro));
        }

        /// <summary>Roda uma cena de história e depois chama <paramref name="then"/>.</summary>
        public void PlayCutscene(System.Collections.IEnumerator script, System.Action then)
        {
            if (Cutscenes == null || script == null) { then(); return; }
            SetScreen(GameScreen.Cutscene);
            Cutscenes.Play(script, then);
        }

        /// <summary>Apresentação ao assinar: clube grande = estádio lotado; clube pequeno = coletiva humilde.</summary>
        void Presentation(ClubDef club, System.Action then)
        {
            if (Cutscenes == null) { then(); return; }
            bool big = club != null && club.reputation >= 75;
            PlayCutscene(big ? Cutscenes.StadiumPresentation(Career.playerName, club) : Cutscenes.PressConference(Career.playerName, club), then);
        }

        // ---------- Peneira: partida amadora que define as propostas iniciais ----------

        public bool IsTrialMatch { get; private set; }
        public List<string> TrialOffers { get; private set; } = new List<string>();
        public PlayerProfile TrialProfile { get; private set; }
        public float TrialRating { get; private set; }

        public void StartTrial()
        {
            IsCareerMatch = false;
            IsTrialMatch = true;
            // atributos de quem ainda não tem perfil: equilibrados e modestos
            Career.attributes = new PlayerAttributes { finishing = 61, passing = 61, shotPower = 60, composure = 58, dribbling = 60 };
            var picks = new List<MomentSpec>();
            foreach (var m in _moments)
                if (m.id == "m01_mano_a_mano" || m.id == "m03_contra_ataque" || m.id == "m07_falta" || m.id == "m04_pela_direita")
                    picks.Add(m.Clone());
            if (picks.Count == 0) picks.AddRange(_moments);
            for (int i = 0; i < picks.Count; i++) picks[i].minute = 15 + i * 20;
            Moment.SetKits(TrialKit, TrialRivalKit);
            BeginSession(TrialHome, TrialAway, picks.ToArray(), new MatchSimulator(_rng, 0.9f, 0.9f), false);
            Moment.TeamOverall = 49;
            Moment.RivalOverall = 51;
        }

        void FinishTrial()
        {
            IsTrialMatch = false;
            TrialRating = LastReport.rating;
            TrialProfile = CareerDirector.ProfileFromTrial(LastReport);
            TrialOffers = CareerDirector.TrialOffers(NewCountryId, TrialRating);
            LastDelta = null;
            PlayCutscene(Cutscenes != null ? Cutscenes.PostMatch(LastReport, Moment, NewName, true) : null, () => SetScreen(GameScreen.TrialOffers));
        }

        /// <summary>Aceita uma proposta da peneira: a carreira começa nesse clube (sempre da divisão mais baixa).</summary>
        public void AcceptTrialOffer(string clubId)
        {
            int seed = System.Environment.TickCount & 0x7fffffff;
            var style = Career.style ?? new PlayerStyle();
            Director = CareerDirector.Start(NewName, NewCountryId, NewPosition, TrialProfile, seed, null, clubId, TrialRating);
            Career = Director.State;
            Career.style = style;
            Career.nationality = NewNationality;
            Moment.HeroAttributes = Career.attributes;
            CareerRepository.Save(Career);
            Notice = $"Contrato assinado com o {Director.ClubName(clubId)}!";
            Presentation(Director.Club, () => SetScreen(GameScreen.PreMatch));
        }

        // ---------- Vestiário (visual, comemoração, jeito de bater) ----------

        public void OpenLocker() => SetScreen(GameScreen.Locker);
        public void OpenCareerStats() => SetScreen(Career.HasCareer ? GameScreen.CareerStats : GameScreen.PreMatch);

        public void OpenTraining() => SetScreen(GameScreen.Training);

        /// <summary>Uma sessão de treino (limite diário por recarga de tempo).</summary>
        public void Train(TrainingFocus focus)
        {
            if (!Career.HasCareer) return;
            if (TrainingService.Train(Career, focus, System.DateTime.UtcNow, out int gain))
            {
                Moment.HeroAttributes = Career.attributes;
                Notice = gain > 0 ? $"+1 {TrainingService.FocusNames[(int)focus]}!" : "Você já está no seu limite nesse atributo";
                CareerRepository.Save(Career);
            }
        }

        public void SaveCareer() => CareerRepository.Save(Career);

        // ---------- Monetização (MVP): só anúncios recompensados + compra "sem anúncios" ----------

        const string NoAdsKey = "rat.noads";

        /// <summary>Comprou "Sem anúncios": recebe as recompensas direto, sem assistir.</summary>
        public bool NoAds => PlayerPrefs.GetInt(NoAdsKey, 0) == 1;

        /// <summary>Recompensa por anúncio (ou imediata para quem comprou "Sem anúncios").</summary>
        public void ShowRewarded(string placement, System.Action<bool> onDone)
        {
            if (NoAds) { onDone?.Invoke(true); return; }
            Ads.Show(placement, onDone);
        }

        /// <summary>Compra simulada. Na versão da loja entra o Google Play Billing (Unity IAP) no lugar.</summary>
        public void BuyNoAds()
        {
            PlayerPrefs.SetInt(NoAdsKey, 1);
            PlayerPrefs.Save();
            Notice = "Obrigado! Recompensas sem anúncios liberadas";
        }
        public void ClearNotice() => Notice = null;

        /// <summary>Aplica o visual no boneco e salva.</summary>
        public void ApplyStyle()
        {
            Moment.Hero.ApplyStyle(Career.style);
            CareerRepository.Save(Career);
        }

        public void PreviewCelebration() => Moment.PreviewCelebration(Career.style.celebration, OurKit());

        public void PlayCareerMatch(bool simulateAll)
        {
            var d = Director;
            var f = d?.NextFixture;
            if (f == null) return;
            int n = d.MomentCountFor(d.Status);
            if (n == 0) return;
            var ours = d.Club;
            var opp = d.ClubDef(d.OpponentOf(f));
            IsCareerMatch = true;
            Moment.HeroAttributes = Career.attributes;
            DefaultKitsForFixture();
            Moment.SetKits(OurKit(), OpponentKit(), true);
            BeginSession(ours.name, opp.name, d.BuildMoments(_moments, n), d.CreateMatchSimulator(d.MatchRng()), simulateAll);
            Moment.TeamOverall = Mathf.RoundToInt(d.StrengthOf(ours.id));
            Moment.RivalOverall = Mathf.RoundToInt(d.StrengthOf(opp.id));
        }

        /// <summary>Rodada sem jogar: fora da lista ou folga.</summary>
        public void SkipCareerRound()
        {
            var f = Director.NextFixture;
            string opp = f != null ? Director.ClubName(Director.OpponentOf(f)) : null;
            Director.SkipMatch();
            Notice = f == null ? "Rodada de folga." : $"Você ficou fora contra {opp}. Treine para voltar a ser relacionado.";
            CareerRepository.Save(Career);
        }

        public void EndCareerSeason()
        {
            LastSummary = Director.EndSeason();
            CareerRepository.Save(Career);
            SetScreen(GameScreen.SeasonEnd);
        }

        public void AcceptOffer(TransferOffer o)
        {
            string name = Director.ClubName(o.clubId);
            Director.AcceptOffer(o);
            Notice = $"Bem-vindo ao {name}!";
            CareerRepository.Save(Career);
            Presentation(Director.Club, () => SetScreen(GameScreen.PreMatch));
        }

        public void StayAtClub()
        {
            Director.DeclineOffers();
            Notice = null;
            CareerRepository.Save(Career);
            SetScreen(GameScreen.CareerHub);
        }

        public void ShowTable() => SetScreen(GameScreen.CareerTable);
        public void ShowCareerHub() => SetScreen(GameScreen.CareerHub);

        // ---------- Prévia de dados da Fase 1 (clubes, escudos, elencos) ----------

        public const int PreviewWorldSeed = 20261130;
        public CountryPack Country { get; private set; }
        public NameBank CountryNames { get; private set; }
        public List<string> DataErrors { get; private set; } = new List<string>();
        public int SelectedLeague;
        public ClubDef SelectedClub { get; private set; }
        public List<GeneratedPlayer> SelectedSquad { get; private set; }

        public int CountryIndex { get; private set; }
        public int CountryCount => WorldRepository.CountryIds().Length;

        public void OpenClubs()
        {
            if (Country == null) LoadCountryAt(0);
            SelectedClub = null;
            SetScreen(GameScreen.Clubs);
        }

        /// <summary>Avança/volta entre os países do índice (com volta circular).</summary>
        public void ChangeCountry(int delta)
        {
            int n = CountryCount;
            LoadCountryAt(((CountryIndex + delta) % n + n) % n);
        }

        void LoadCountryAt(int index)
        {
            CountryIndex = index;
            Country = WorldRepository.LoadCountry(WorldRepository.CountryIds()[index]);
            CountryNames = Country != null ? WorldRepository.LoadNames(Country.country.nameBankId) : null;
            DataErrors = WorldRepository.Validate(Country, CountryNames);
            foreach (var e in DataErrors) Debug.LogWarning("[Dados] " + e);
            SelectedLeague = 0;
            SelectedClub = null;
        }

        public void SelectClub(ClubDef club)
        {
            SelectedClub = club;
            SelectedSquad = club != null && CountryNames != null
                ? SquadGenerator.Generate(club, CountryNames, PreviewWorldSeed)
                : null;
        }

        public void ResetCareer()
        {
            Director = null;
            var style = Career?.style ?? new PlayerStyle();
            Career = new CareerState { style = style };
            CareerRepository.Save(Career);
            PlayerPrefs.DeleteKey(TutorialKey);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && Career != null) CareerRepository.Save(Career);
        }

        void OnApplicationQuit()
        {
            if (Career != null) CareerRepository.Save(Career);
        }
    }
}
