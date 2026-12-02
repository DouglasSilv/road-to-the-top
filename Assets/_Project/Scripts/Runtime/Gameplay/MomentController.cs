using System;
using System.Collections;
using System.Collections.Generic;
using RumoAoTopo.Controls;
using RumoAoTopo.Core;
using RumoAoTopo.Data;
using RumoAoTopo.MatchFlow;
using RumoAoTopo.World;
using UnityEngine;

namespace RumoAoTopo.Gameplay
{
    /// <summary>
    /// Fases de um lance. Live = jogada correndo (a IA conduz e troca passes); Aiming = câmera lenta, o jogador
    /// desliza o dedo (direção + força); Contact = cena da bola chegando, toque nela para bater; Flight = bola viajando.
    /// </summary>
    public enum MomentPhase { Idle, Intro, Live, Aiming, Contact, Flight, Result }

    /// <summary>Como a bola chega para a batida: conduzindo, rolando de lado (passe para trás), pelo alto (cruzamento) ou parada.</summary>
    public enum ContactKind { Dribble, Cutback, Cross, SetPiece }

    /// <summary>
    /// Roda UM lance: recebe um MomentSpec e devolve um MomentResult (evento Finished).
    /// Jogo corrido: a jogada nasce em qualquer parte do campo, com a bola num companheiro ou no seu jogador; a IA
    /// conduz, desvia da marcação e troca passes até a bola chegar em você. Na hora de passar/chutar o tempo quase
    /// para: deslize o dedo (direção e força em %), depois toque na bola na cena da batida — se não tocar, fura.
    /// Bola parada (pênalti/falta): começa direto na mira.
    /// </summary>
    public sealed class MomentController : MonoBehaviour
    {
        const float IntroDuration = 0.9f;
        const float AimSlowMo = 0.07f;
        const float MaxLanceTime = 34f;
        const int MaxHeroActions = 3;

        // velocidades (m/s)
        const float DribbleSpeed = 6.0f, HeroDribbleSpeed = 6.4f, RunSpeed = 7.0f, JogSpeed = 5.6f;
        const float DefSpeed = 6.4f, PressVsMate = 5.4f, PressVsHero = 4.4f, KeeperSpeed = 4.4f;

        static readonly Color ShotColor = new Color(1f, 0.85f, 0.15f);
        static readonly Color PassColor = new Color(0.55f, 1f, 0.3f);
        static readonly Color WeakColor = new Color(0.86f, 0.93f, 1f);
        static readonly Color StrongColor = new Color(1f, 0.42f, 0.16f);
        static readonly Color InvalidColor = new Color(0.6f, 0.6f, 0.6f);
        static readonly Color CarrierRing = new Color(1f, 0.85f, 0.15f);

        static readonly PlayerAttributes MateAttributes = new PlayerAttributes { finishing = 64, passing = 66, shotPower = 62, composure = 60, dribbling = 60 };

        // Configuração (definida pelo jogo antes de cada partida)
        public float Assist;
        public float KeeperSkillOffset;
        public float DefenderSkillOffset;
        public CelebrationId Celebration = CelebrationId.DeslizeJoelhos;
        public PlayerAttributes HeroAttributes = new PlayerAttributes();
        /// <summary>Jeito de bater pênalti/falta do seu jogador (Vestiário).</summary>
        public PlayerStyle HeroStyle = new PlayerStyle();
        public bool TutorialActive;
        /// <summary>Faixa curta mostrada na abertura do lance (minuto, gol do adversário na simulação...).</summary>
        public string IntroBanner;

        /// <summary>Overall (estilo FIFA) do seu jogador e média dos times, definidos pelo jogo antes da partida.</summary>
        public int HeroOverall = 61, TeamOverall = 62, RivalOverall = 62;

        public event Action<MomentResult> Finished;

        enum Role { Striker, WingL, WingR, MidL, MidR, Anchor }

        PlayerAvatar _hero, _keeper;
        List<PlayerAvatar> _matePool, _defPool;
        readonly List<PlayerAvatar> _mates = new List<PlayerAvatar>();
        readonly List<PlayerAvatar> _defs = new List<PlayerAvatar>();
        readonly List<PlayerAvatar> _all = new List<PlayerAvatar>();
        readonly List<PlayerAvatar> _receiversAtKick = new List<PlayerAvatar>();
        readonly List<PlayerAvatar> _interceptorsAtKick = new List<PlayerAvatar>();
        readonly Dictionary<PlayerAvatar, Role> _roles = new Dictionary<PlayerAvatar, Role>();
        readonly Dictionary<PlayerAvatar, Vector2> _defSlot = new Dictionary<PlayerAvatar, Vector2>(); // x base, 0 = linha / 1 = meio
        /// <summary>Quem está sendo movido por animação neste instante (receptor, interceptador, goleiro mergulhando).</summary>
        readonly HashSet<PlayerAvatar> _scripted = new HashSet<PlayerAvatar>();
        BallController _ball;
        MomentCamera _cam;
        AimVisuals _vis;
        GameRng _rng;

        // ---- estado do lance ----
        PlayerAvatar _carrier, _lastPasser, _kicker, _receiver;
        Vector3 _receivePoint;
        float _receiveAt;
        float _lanceTime, _holdTime, _heroDribble, _touchPhase, _phaseTime, _inputBlockUntil, _toastUntil, _flashUntil, _resultAt;
        int _aiPasses, _aiPassCap, _heroActions, _passes;
        bool _afterHeroPass, _catch;
        float _heroLane;
        MomentResult _result;
        BallPlan _plan;
        Snapshot _snapshot;
        string _toast;

        // ---- dribles da IA (não acionáveis pelo jogador) ----
        DribbleMove _trick;
        float _trickCooldown, _beatenUntil, _trickLabelAt = -99f;
        int _tricksThisLance;
        PlayerAvatar _beaten;
        string _trickName;
        /// <summary>Nome do drible que acabou de acontecer ("PEDALADA!"), para a interface mostrar rapidinho.</summary>
        public string TrickLabel => _clock - _trickLabelAt < 1.4f ? _trickName : null;

        // ---- bola chegando para o seu jogador (cruzamento / passe para trás) ----
        bool _incoming;
        ContactKind _incomingKind;
        Vector3 _incomingFrom, _strike;

        // ---- deslize (direção + força) ----
        bool _swiping;
        Vector2 _swipeStart;
        Vector3 _swipeDir = Vector3.forward, _aimFwd = Vector3.forward, _aimRight = Vector3.right;
        float _power01, _idealPower, _shotX;
        PlayerAvatar _passTarget;

        // ---- cena da batida ----
        Vector3 _c0, _c1, _contactBall;
        float _cT, _cDur, _cIdeal;
        Vector3 _kickDir;

        // =================================================================================================
        // API para a interface
        // =================================================================================================

        public PlayerAvatar Hero => _hero;
        /// <summary>Uniforme que o seu time está usando (cores para cenários das cenas).</summary>
        public KitDef OurKit { get; private set; }
        public BallController Ball => _ball;
        public MomentCamera Camera => _cam;
        public MomentPhase Phase { get; private set; }
        public MomentSpec Spec { get; private set; }
        public AimAction CurrentAction { get; private set; }
        public MomentOutcome Outcome { get; private set; }
        public MomentResult Result => _result;
        public bool Celebrating { get; private set; }
        public bool CarrierIsHero => _carrier == _hero;
        /// <summary>O jogador já deslizou o dedo neste lance (usado pelo tutorial).</summary>
        public bool HasInteracted { get; private set; }
        public bool Swiping => _swiping;
        /// <summary>Força do deslize (0–100%).</summary>
        public int AimPercent => Mathf.RoundToInt(_power01 * 100f);
        public float Power01 => _power01;
        /// <summary>Centro da faixa de força ideal para o alvo atual (0–1) e meia largura dela.</summary>
        public float IdealPower01 => _idealPower;
        public float IdealWindow => CurrentAction == AimAction.Shot ? 0.1f : 0.12f;
        /// <summary>-1 = fraco, 0 = na medida, 1 = forte demais.</summary>
        public int PowerZone => _power01 < _idealPower - IdealWindow ? -1 : _power01 > _idealPower + IdealWindow ? 1 : 0;
        public Vector3 AimLabelWorld => _vis.LabelAnchor;
        public bool AimVisible => Phase == MomentPhase.Aiming && _swiping && _vis.Visible;
        /// <summary>A bola está vindo (cruzamento/passe) e o tempo parou esperando o seu deslize.</summary>
        public bool AwaitingIncoming => Phase == MomentPhase.Aiming && _incoming;
        public ContactKind ContactKindNow { get; private set; }
        public float ContactProgress => _cDur > 0f ? Mathf.Clamp01(_cT / _cDur) : 0f;
        /// <summary>Tempo (s) que falta para o instante ideal da batida (negativo = passou).</summary>
        public float ContactTimeToIdeal => _cIdeal - _cT;
        /// <summary>Centro da zona de batida (mundo): onde a bola estará no instante ideal.</summary>
        public Vector3 StrikeZoneWorld => _contactBall + Vector3.up * (Pitch.BallRadius * (BallController.VisualScale - 1f));
        /// <summary>"PERFEITO!", "BOA!", "ATRASADO", "FUROU!"... da última batida.</summary>
        public string ContactFeedback { get; private set; }
        public float ContactFeedbackAge => Time.unscaledTime - _feedbackAt;
        float _feedbackAt;
        /// <summary>Ponto de contato escolhido (círculo unitário) no toque; null antes do toque.</summary>
        public Vector2? ContactPoint { get; private set; }
        public Vector2 LastContact { get; private set; }
        public Vector3 BallVisualCenter => _ball.VisualCenter;
        public static float BallVisualRadius => BallController.VisualRadius;
        public bool CanUndo => Phase == MomentPhase.Result && Outcome != MomentOutcome.Goal && _snapshot != null;
        public string ToastText => Time.unscaledTime < _toastUntil ? _toast : null;
        public float FlashAlpha => Mathf.Clamp01((_flashUntil - Time.unscaledTime) / 0.35f);
        /// <summary>Segundos desde que o lance terminou.</summary>
        public float ResultAge => Phase == MomentPhase.Result ? Time.unscaledTime - _resultAt : 0f;
        /// <summary>Título do resultado ("GOL SEU!", "DESARMADO", "FUROU!"...).</summary>
        public string ResultLabel { get; private set; } = "";
        public int PassesLeft => MaxHeroActions - _heroActions;

        /// <summary>Companheiros em campo (para as setas de quem está fora da tela).</summary>
        public void Teammates(List<Transform> list)
        {
            list.Clear();
            foreach (var m in _mates) if (m.gameObject.activeInHierarchy) list.Add(m.transform);
        }

        /// <summary>Selos de overall (mantido para prévias e telas que ainda mostram).</summary>
        public void OverallTags(List<(Transform t, int ovr, bool ours)> list)
        {
            list.Clear();
            list.Add((_hero.transform, HeroOverall, true));
        }

        // =================================================================================================
        // Montagem
        // =================================================================================================

        public void Init(PlayerAvatar hero, List<PlayerAvatar> mates, List<PlayerAvatar> defs, PlayerAvatar keeper,
            BallController ball, MomentCamera cam, AimVisuals vis, GameRng rng)
        {
            _hero = hero;
            _matePool = mates;
            _defPool = defs;
            _keeper = keeper;
            _ball = ball;
            _cam = cam;
            _vis = vis;
            _rng = rng;
            ShowIdle();
        }

        /// <summary>Veste o time do jogador e o adversário (troca para o uniforme reserva se as cores conflitarem).</summary>
        public void SetKits(KitDef ours, KitDef theirs, bool exact = false)
        {
            if (ours == null || theirs == null) return;
            if (!exact && KitDef.Clashes(ours.primary, theirs.primary)) theirs = theirs.Alternate(ours);
            OurKit = ours;
            _hero.ApplyKit(ours);
            foreach (var m in _matePool) m.ApplyKit(ours);
            foreach (var d in _defPool) d.ApplyKit(theirs);
        }

        /// <summary>Prepara uma cena de história: para tudo, esconde os jogadores da partida (o roteiro posiciona quem precisar).</summary>
        public void Stage()
        {
            StopAllCoroutines();
            Time.timeScale = 1f;
            Celebrating = false;
            Phase = MomentPhase.Idle;
            _vis.Hide();
            _ball.Stop();
            foreach (var m in _matePool) { m.ResetPose(); m.gameObject.SetActive(false); }
            foreach (var d in _defPool) { d.ResetPose(); d.gameObject.SetActive(false); }
            _keeper.ResetPose();
            _keeper.gameObject.SetActive(false);
            _hero.gameObject.SetActive(true);
            _hero.ResetPose();
            _hero.SetRing(null);
            _hero.SetVisible(true);
            _mates.Clear();
            _defs.Clear();
            _cam.Mode = CamMode.Cinematic;
        }

        /// <summary>Elenco da partida (para cenas de túnel e fim de jogo): companheiros, adversários e goleiro.</summary>
        public IReadOnlyList<PlayerAvatar> MatePool => _matePool;
        public IReadOnlyList<PlayerAvatar> RivalPool => _defPool;
        public PlayerAvatar Keeper => _keeper;

        /// <summary>Cena de fundo para menus: herói com a bola, câmera girando no estádio.</summary>
        public void ShowIdle()
        {
            Look.ShadowTint(false);
            StopAllCoroutines();
            Time.timeScale = 1f;
            Celebrating = false;
            Phase = MomentPhase.Idle;
            _vis.Hide();
            _ball.Stop();
            foreach (var m in _matePool) { m.ResetPose(); m.gameObject.SetActive(false); }
            foreach (var d in _defPool) { d.ResetPose(); d.gameObject.SetActive(false); }
            _mates.Clear();
            _defs.Clear();
            RebuildAll();
            _hero.gameObject.SetActive(true);
            _hero.Place(new Vector3(0f, 0f, 36f), Pitch.GoalCenter);
            _keeper.Place(new Vector3(0f, 0f, Pitch.GoalZ - 0.8f), _hero.transform.position);
            _carrier = _hero;
            PlaceBallAtCarrier();
            UpdateRings(null);
            _cam.Mode = CamMode.Stadium;
        }

        /// <summary>
        /// Palco dos menus: seu jogador (e, se houver, um adversário com o uniforme do próximo rival) em pé, de frente.
        /// </summary>
        public void ShowLineup(KitDef ours, KitDef theirs, bool exactKits = false)
        {
            StopAllCoroutines();
            Time.timeScale = 1f;
            Celebrating = false;
            Phase = MomentPhase.Idle;
            _vis.Hide();
            _ball.Stop();
            World.Showroom.Ensure();
            Look.ShadowTint(true);
            SetKits(ours, theirs ?? ours, exactKits);
            foreach (var m in _matePool) { m.ResetPose(); m.gameObject.SetActive(false); }
            foreach (var d in _defPool) { d.ResetPose(); d.gameObject.SetActive(false); }
            _mates.Clear();
            _defs.Clear();
            int count = theirs != null ? 2 : 1;
            var camPos = World.Showroom.CameraPos;
            _hero.gameObject.SetActive(true);
            _hero.Place(World.Showroom.Slot(0, count), camPos);
            _hero.SetRing(new Color(0.3f, 0.95f, 1f)); // "pad" neon do palco
            _hero.ShowroomIdle = true;
            if (count == 2) _hero.FaceTowards(camPos + Vector3.right * 2.6f); // leve 3/4 virado para o centro, como no FIFA
            if (theirs != null)
            {
                var rival = _defPool[0];
                rival.gameObject.SetActive(true);
                rival.Place(World.Showroom.Slot(1, count), camPos);
                rival.SetRing(new Color(1f, 0.36f, 0.72f));
                rival.ShowroomIdle = true;
                rival.FaceTowards(camPos - Vector3.right * 2.6f);
                _defs.Add(rival);
            }
            RebuildAll();
            _keeper.Place(new Vector3(0f, 0f, Pitch.GoalZ - 0.8f), Pitch.GoalCenter);
            _ball.Teleport(new Vector3(0f, Pitch.BallRadius, -900f)); // fora de vista
            _carrier = _hero;
            _cam.Mode = CamMode.Showroom;
            _cam.Snap();
        }

        /// <summary>Vestiário: o seu jogador comemora no palco (sem sair do lugar).</summary>
        public void PreviewCelebration(CelebrationId id, KitDef ours)
        {
            ShowLineup(ours, null);
            StartCoroutine(PreviewCelebrationRoutine(id, ours));
        }

        IEnumerator PreviewCelebrationRoutine(CelebrationId id, KitDef ours)
        {
            yield return CelebrationPlayer.Play(_hero, id, Vector3.zero);
            yield return new WaitForSeconds(0.3f);
            ShowLineup(ours, null);
        }

        // =================================================================================================
        // Início do lance
        // =================================================================================================

        public void Begin(MomentSpec spec)
        {
            Look.ShadowTint(false);
            StopAllCoroutines();
            Time.timeScale = 1f;
            Celebrating = false;
            Spec = spec;
            _result = new MomentResult { momentId = spec.id, minute = spec.minute };
            Outcome = MomentOutcome.None;
            ResultLabel = "";
            _snapshot = null;
            _ball.Stop();
            _scripted.Clear();
            _incoming = false;
            _swiping = false;
            _passTarget = null;
            _power01 = 0f;
            ContactPoint = null;
            ContactFeedback = null;
            HasInteracted = false;
            _lanceTime = 0f;
            _aiPasses = _heroActions = _passes = 0;
            _afterHeroPass = false;
            _catch = false;
            _lastPasser = _kicker = _receiver = null;
            _trick = null;
            _beaten = null;
            _trickCooldown = 0.6f;
            _tricksThisLance = 0;
            foreach (var a in _matePool) a.ResetPose();
            foreach (var a in _defPool) a.ResetPose();
            _hero.ResetPose();
            _keeper.ResetPose();

            if (spec.SetPiece) SetupSetPiece(spec);
            else SetupOpenPlay();

            _vis.Hide();
            UpdateRings(null);
            _cam.Ball = BallPos;
            _cam.Carrier = _carrier.transform.position;
            _cam.AimTarget = Pitch.GoalCenter;
            _cam.Mode = spec.SetPiece ? CamMode.Aim : CamMode.Follow;
            _cam.Snap();
            _phaseTime = 0f;
            Phase = MomentPhase.Intro;
        }

        void SetupSetPiece(MomentSpec spec)
        {
            var heroPos = MomentSpec.ToWorld(spec.hero);
            _hero.gameObject.SetActive(true);
            _hero.Place(heroPos, Pitch.GoalCenter);
            _mates.Clear();
            for (int i = 0; i < _matePool.Count; i++)
            {
                bool on = spec.teammates != null && i < spec.teammates.Length;
                _matePool[i].gameObject.SetActive(on);
                if (!on) continue;
                _matePool[i].Place(MomentSpec.ToWorld(spec.teammates[i]), Pitch.GoalCenter);
                _mates.Add(_matePool[i]);
            }
            _defs.Clear();
            for (int i = 0; i < _defPool.Count; i++)
            {
                bool on = spec.defenders != null && i < spec.defenders.Length;
                _defPool[i].gameObject.SetActive(on);
                if (!on) continue;
                _defPool[i].Place(MomentSpec.ToWorld(spec.defenders[i]), heroPos);
                _defs.Add(_defPool[i]);
            }
            RebuildAll();
            _carrier = _hero;
            PlaceBallAtCarrier();
            _keeper.Place(KeeperTarget(BallPos), BallPos);
            _keeper.KeeperSet = true;
            // o batedor se afasta para tomar distância (depende do estilo escolhido)
            _hero.transform.position -= _hero.transform.forward * RunUpDistance(SetPieceStyleNow);
        }

        /// <summary>
        /// Jogada construída: sorteia onde ela nasce (saída de bola, meio-campo, pelas pontas ou na intermediária),
        /// quem começa com a bola (às vezes você, quase sempre um companheiro) e arma os dois times em volta.
        /// </summary>
        void SetupOpenPlay()
        {
            int nm = Mathf.Min(5, _matePool.Count), nd = Mathf.Min(6, _defPool.Count);
            Role[] mateRoles = { Role.WingL, Role.WingR, Role.MidL, Role.MidR, Role.Anchor };
            _mates.Clear();
            _defs.Clear();
            _roles.Clear();
            _defSlot.Clear();
            _roles[_hero] = Role.Striker;
            for (int i = 0; i < _matePool.Count; i++)
            {
                bool on = i < nm;
                _matePool[i].gameObject.SetActive(on);
                if (!on) continue;
                _mates.Add(_matePool[i]);
                _roles[_matePool[i]] = mateRoles[i];
            }
            float[] slotX = { -15f, -5f, 5f, 15f, -6f, 6f };
            for (int i = 0; i < _defPool.Count; i++)
            {
                bool on = i < nd;
                _defPool[i].gameObject.SetActive(on);
                if (!on) continue;
                _defs.Add(_defPool[i]);
                _defSlot[_defPool[i]] = new Vector2(slotX[i], i < 4 ? 0f : 1f);
            }
            RebuildAll();

            float r = _rng.Value, bx, bz;
            int zone;
            if (r < 0.2f) { zone = 0; bz = _rng.Range(-14f, 2f); bx = _rng.Range(-12f, 12f); }
            else if (r < 0.55f) { zone = 1; bz = _rng.Range(4f, 18f); bx = _rng.Range(-14f, 14f); }
            else if (r < 0.8f) { zone = 2; bz = _rng.Range(14f, 32f); bx = (_rng.Chance(0.5f) ? -1f : 1f) * _rng.Range(18f, 26f); }
            else { zone = 3; bz = _rng.Range(20f, 30f); bx = _rng.Range(-10f, 10f); }
            _heroLane = (_rng.Chance(0.5f) ? -1f : 1f) * _rng.Range(2.5f, 6.5f);
            var ball = new Vector3(bx, 0f, bz);

            PlayerAvatar starter = null;
            if (_rng.Chance(0.3f) || _mates.Count == 0) starter = _hero;
            else
            {
                Role want = zone == 2 ? (bx < 0f ? Role.WingL : Role.WingR) : zone == 0 ? Role.Anchor : (bx < 0f ? Role.MidL : Role.MidR);
                foreach (var m in _mates) if (_roles[m] == want) starter = m;
                if (starter == null) starter = _mates[_rng.Range(0, _mates.Count)];
            }

            float line = DefLine(bz);
            foreach (var a in Attackers())
            {
                var p = a == starter ? ball : SupportTarget(a, ball, line) + Jitter(1.5f);
                a.Place(p, a == starter ? p + Vector3.forward * 5f : Pitch.GoalCenter);
            }
            _carrier = starter;
            foreach (var d in _defs) d.Place(DefTarget(d, ball, line, null) + Jitter(1f), ball);
            _keeper.Place(KeeperTarget(ball), ball);
            _keeper.KeeperSet = true;
            PlaceBallAtCarrier();
            _holdTime = _rng.Range(0.7f, 1.3f);
            _aiPassCap = _rng.Range(1, 3);
            _heroDribble = 0f;
        }

        Vector3 Jitter(float r)
        {
            var c = _rng.InsideUnitCircle() * r;
            return new Vector3(c.x, 0f, c.y);
        }

        IEnumerable<PlayerAvatar> Attackers()
        {
            yield return _hero;
            foreach (var m in _mates) yield return m;
        }

        // =================================================================================================
        // Laço principal
        // =================================================================================================

        float _clock;

        void Update() => Step(Time.deltaTime);

        /// <summary>Um passo do lance (o Update chama com o tempo do quadro; as prévias do editor chamam direto).</summary>
        public void Step(float dt)
        {
            if (_ball == null) return;
            _clock += dt;
            _cam.Ball = Phase == MomentPhase.Aiming && _incoming ? Geo.Flat(_strike) : BallPos;
            if (_carrier != null) _cam.Carrier = _carrier.transform.position;

            switch (Phase)
            {
                case MomentPhase.Intro:
                    _phaseTime += dt;
                    if (!Spec.SetPiece) TickWorld(dt);
                    if (_phaseTime >= IntroDuration)
                    {
                        if (Spec.SetPiece) EnterAiming(false);
                        else if (_carrier == _hero) { Phase = MomentPhase.Live; _heroDribble = 0f; }
                        else Phase = MomentPhase.Live;
                    }
                    break;
                case MomentPhase.Live:
                    TickLive(dt);
                    break;
                case MomentPhase.Aiming:
                    TickAiming(dt);
                    break;
                case MomentPhase.Contact:
                    TickContact();
                    break;
                case MomentPhase.Flight:
                    if (!Spec.SetPiece) TickWorld(dt);
                    TickFlightSlowMo();
                    break;
            }
        }

        void OnDisable() => Time.timeScale = 1f;

        void TickLive(float dt)
        {
            _lanceTime += dt;
            _trickCooldown -= dt;
            TickWorld(dt);
            if (_trick != null)
            {
                TickTrick(dt);
                return;
            }
            if (_lanceTime > MaxLanceTime && _carrier != null && _carrier != _hero)
            {
                // lance travado (raríssimo): a bola vai para você decidir
                PassToHero(_carrier);
                return;
            }
            if (_carrier == null) return;
            if (_carrier == _hero) TickHeroCarrier(dt);
            else TickMateCarrier(dt);
        }

        // ---------------- movimentação de todos (IA de posicionamento) ----------------

        /// <summary>Linha da defesa adversária: acompanha a bola, nunca mais perto do gol que ~7 m.</summary>
        static float DefLine(float ballZ) => Mathf.Clamp(ballZ + 15f, -10f, Pitch.GoalZ - 7f);

        void TickWorld(float dt)
        {
            if (dt <= 0f) return;
            var bp = _carrier != null ? Geo.Flat(_carrier.transform.position) : Geo.Flat(BallPos);
            float line = DefLine(bp.z);

            foreach (var a in Attackers())
            {
                if (a == _carrier || _scripted.Contains(a) || !a.gameObject.activeInHierarchy) continue;
                if (a == _receiver)
                {
                    float left = Mathf.Max(0.05f, _receiveAt - _clock);
                    float need = Geo.FlatDistance(a.transform.position, _receivePoint) / left;
                    a.Steer(_receivePoint, Mathf.Clamp(need + 0.5f, 2f, 8.5f), dt, BallPos);
                    continue;
                }
                var t = SupportTarget(a, bp, line);
                a.Steer(t, a == _hero ? RunSpeed : JogSpeed, dt);
            }

            if (_beaten != null)
            {
                // quem levou o drible demora para se recuperar
                if (_clock > _beatenUntil) { _scripted.Remove(_beaten); _beaten = null; }
                else if (_trick == null) _beaten.Steer(Vector3.Lerp(_beaten.transform.position, Pitch.GoalCenter, 0.05f), 2.2f, dt, BallPos);
            }

            PlayerAvatar presser = null;
            if (_carrier != null)
            {
                float best = float.MaxValue;
                foreach (var d in _defs)
                {
                    if (_scripted.Contains(d)) continue;
                    float dist = Geo.FlatDistance(d.transform.position, _carrier.transform.position);
                    if (dist < best) { best = dist; presser = d; }
                }
            }
            foreach (var d in _defs)
            {
                if (_scripted.Contains(d) || !d.gameObject.activeInHierarchy) continue;
                if (d == presser)
                {
                    var c = _carrier.transform.position;
                    var goalSide = c + Geo.FlatDir(c, Pitch.GoalCenter) * 1.0f;
                    d.Steer(goalSide, _carrier == _hero ? PressVsHero : PressVsMate, dt, c);
                }
                else d.Steer(DefTarget(d, bp, line, presser), DefSpeed, dt, BallPos);
            }

            if (!_scripted.Contains(_keeper) && !_keeper.PoseLocked)
            {
                _keeper.KeeperSet = true;
                var kt = Phase == MomentPhase.Aiming && _incoming ? Vector3.Lerp(KeeperTarget(BallPos), KeeperTarget(_strike), 0.6f) : KeeperTarget(BallPos);
                _keeper.Steer(kt, KeeperSpeed, dt, BallPos, 900f);
            }

            // bola no pé de quem conduz: toques curtos à frente, no ritmo da passada
            if (_carrier != null && _trick == null && (Phase == MomentPhase.Live || Phase == MomentPhase.Aiming || Phase == MomentPhase.Intro))
            {
                var c = _carrier.transform;
                _touchPhase += dt * (2f + _carrier.Speed * 1.3f);
                float run = Mathf.Clamp01(_carrier.Speed / 3f);
                float off = 0.45f + 0.38f * Mathf.Abs(Mathf.Sin(_touchPhase)) * run;
                _ball.FollowTo(Geo.Flat(c.position) + c.forward * off + Vector3.up * Pitch.BallRadius);
            }
        }

        /// <summary>Onde cada atacante quer estar (dá opções ao portador, ataca a área quando a bola chega perto).</summary>
        Vector3 SupportTarget(PlayerAvatar a, Vector3 bp, float line)
        {
            _roles.TryGetValue(a, out var role);
            float bx = bp.x, bz = bp.z, onside = line - 0.6f;
            float x, z;
            switch (role)
            {
                case Role.Striker:
                    if (bz > Pitch.GoalZ - 34f)
                    {
                        x = Mathf.Clamp(bx * 0.2f + _heroLane * 0.6f, -7f, 7f);
                        z = Mathf.Min(Pitch.GoalZ - 9.5f, onside);
                    }
                    else
                    {
                        x = _heroLane + bx * 0.25f;
                        z = Mathf.Min(bz + 12f, onside);
                    }
                    break;
                case Role.WingL: x = -21f + bx * 0.15f; z = Mathf.Min(bz + 5f, onside); break;
                case Role.WingR: x = 21f + bx * 0.15f; z = Mathf.Min(bz + 5f, onside); break;
                case Role.MidL: x = -8f + bx * 0.35f; z = bz - 3f; break;
                case Role.MidR: x = 8f + bx * 0.35f; z = bz - 1f; break;
                default: x = bx * 0.4f; z = bz - 9f; break;
            }
            var t = new Vector3(Mathf.Clamp(x, -Pitch.HalfWidth + 1.5f, Pitch.HalfWidth - 1.5f), 0f, Mathf.Clamp(z, -Pitch.GoalZ + 3f, Pitch.GoalZ - 3f));
            // não colar no portador da bola: abre espaço para o passe
            float dc = Geo.FlatDistance(t, bp);
            if (dc < 6f) t += Geo.FlatDir(bp, t) * (6f - dc);
            return t;
        }

        /// <summary>Zagueiros em linha (deslizando para o lado da bola e marcando quem entra na zona), volantes na frente.</summary>
        Vector3 DefTarget(PlayerAvatar d, Vector3 bp, float line, PlayerAvatar presser)
        {
            _defSlot.TryGetValue(d, out var slot);
            Vector3 t;
            if (slot.y < 0.5f)
            {
                t = new Vector3(slot.x * 0.8f + bp.x * 0.3f, 0f, line);
                // marca o atacante mais perto da sua zona (ficando entre ele e o gol)
                PlayerAvatar mark = null;
                float best = 9f;
                foreach (var a in Attackers())
                {
                    if (a == _carrier) continue;
                    float dist = Geo.FlatDistance(a.transform.position, t);
                    if (dist < best) { best = dist; mark = a; }
                }
                if (mark != null)
                {
                    var m = mark.transform.position;
                    var goalSide = m + Geo.FlatDir(m, Pitch.GoalCenter) * 1.6f;
                    t = Vector3.Lerp(t, goalSide, 0.55f);
                    t.z = Mathf.Max(t.z, line - 1.5f);
                }
            }
            else t = new Vector3(slot.x + bp.x * 0.5f, 0f, Mathf.Lerp(bp.z, line, 0.45f) + 1f);
            t.z = Mathf.Min(t.z, Pitch.GoalZ - 2.5f);
            t.x = Mathf.Clamp(t.x, -Pitch.HalfWidth + 1f, Pitch.HalfWidth - 1f);
            return t;
        }

        /// <summary>
        /// Goleiro: fica na bissetriz do ângulo da bola, saindo mais do gol quando a bola se aproxima (fecha o ângulo),
        /// sempre de frente para a jogada. Pênalti: na linha.
        /// </summary>
        Vector3 KeeperTarget(Vector3 ball)
        {
            if (Spec != null && Spec.penalty) return new Vector3(0f, 0f, Pitch.GoalZ - 0.15f);
            var g = Pitch.GoalCenter;
            float dist = Geo.FlatDistance(ball, g);
            float depth = Mathf.Lerp(0.6f, 3.0f, Mathf.InverseLerp(32f, 9f, dist));
            if (dist < 7f) depth = Mathf.Lerp(1.2f, 3.0f, (dist - 2f) / 5f);
            var p = g + Geo.FlatDir(g, ball) * depth;
            p.x = Mathf.Clamp(p.x, -2.9f, 2.9f);
            p.z = Mathf.Min(p.z, Pitch.GoalZ - 0.5f);
            return p;
        }

        /// <summary>Direção de condução desviando de quem está na frente.</summary>
        Vector3 Avoid(Vector3 pos, Vector3 dir)
        {
            var steer = dir;
            foreach (var d in _defs)
            {
                var rel = d.transform.position - pos;
                rel.y = 0f;
                float dist = rel.magnitude;
                if (dist > 6f || dist < 0.01f || Vector3.Dot(rel, dir) < 0f) continue;
                var side = Vector3.Cross(Vector3.up, dir);
                float s = Vector3.Dot(rel, side) >= 0f ? -1f : 1f;
                steer += side * s * (1f - dist / 6f) * 1.3f;
            }
            steer.y = 0f;
            if (steer.z < -0.2f) steer.z = -0.2f;
            return steer.sqrMagnitude > 1e-4f ? steer.normalized : dir;
        }

        float NearestDefenderDistance(Vector3 p)
        {
            float best = float.MaxValue;
            foreach (var d in _defs) best = Mathf.Min(best, Geo.FlatDistance(d.transform.position, p));
            return best;
        }

        PlayerAvatar NearestDefender(Vector3 p)
        {
            PlayerAvatar r = null;
            float best = float.MaxValue;
            foreach (var d in _defs)
            {
                float dist = Geo.FlatDistance(d.transform.position, p);
                if (dist < best) { best = dist; r = d; }
            }
            return r;
        }

        // ---------------- dribles ----------------

        /// <summary>
        /// Se um marcador chega de frente (1,6–3 m), às vezes quem conduz tenta um drible. Um sorteio por aproximação,
        /// no máximo dois dribles por lance. Devolve true se começou.
        /// </summary>
        bool TryStartTrick(PlayerAvatar c, Vector3 forward)
        {
            if (_trick != null || _trickCooldown > 0f || _tricksThisLance >= 2) return false;
            var pos = c.transform.position;
            PlayerAvatar target = null;
            float best = 3f;
            foreach (var d in _defs)
            {
                if (_scripted.Contains(d)) continue;
                var rel = d.transform.position - pos;
                rel.y = 0f;
                float dist = rel.magnitude;
                if (dist < 1.6f || dist > best || Vector3.Dot(rel / dist, forward) < 0.55f) continue;
                best = dist;
                target = d;
            }
            if (target == null) return false;
            _trickCooldown = 1.3f; // um sorteio por aproximação
            int drb = DribblingOf(c), mark = MarkingOf(target);
            if (!_rng.Chance(DribbleModel.AttemptChance(drb, mark))) return false;
            var r = Vector3.Cross(Vector3.up, forward).normalized;
            bool front = Mathf.Abs(Vector3.Dot(target.transform.position - pos, r)) < 0.7f && best > 1.9f;
            var kind = DribbleModel.Pick(_rng, drb, front);
            bool ok = _rng.Chance(DribbleModel.SuccessChance(drb, mark, kind));
            StartTrick(c, target, forward, kind, ok);
            return true;
        }

        /// <summary>Drible de quem conduz: o seu atributo; companheiros variam em volta da força do time.</summary>
        int DribblingOf(PlayerAvatar a)
        {
            if (a == _hero) return HeroAttributes.dribbling;
            int i = _mates.IndexOf(a);
            return Mathf.Clamp(TeamOverall + Spread(i + 2, 7), 30, 95);
        }

        /// <summary>Marcação do adversário: força do time rival, variação por jogador e qualidade da defesa no lance.</summary>
        int MarkingOf(PlayerAvatar d)
        {
            int i = _defs.IndexOf(d);
            return Mathf.Clamp(Mathf.RoundToInt(RivalOverall + Spread(i + 7, 5) + (DefenderSkill - 0.5f) * 16f), 30, 95);
        }

        static int Spread(int i, int range) => ((i * 7 + 3) % (2 * range + 1)) - range;

        void StartTrick(PlayerAvatar c, PlayerAvatar d, Vector3 forward, DribbleKind kind, bool succeed)
        {
            var pos = Geo.Flat(c.transform.position);
            var f = Geo.FlatDir(Vector3.zero, forward);
            var r = Vector3.Cross(Vector3.up, f).normalized;
            float lateral = Vector3.Dot(d.transform.position - pos, r);
            if (kind == DribbleKind.Caneta || kind == DribbleKind.Chapeu)
                kind = Mathf.Abs(lateral) < 0.7f ? kind : DribbleKind.Pedalada;
            float s = Mathf.Abs(lateral) > 0.3f ? -Mathf.Sign(lateral) : (_rng.Chance(0.5f) ? 1f : -1f);
            if (Mathf.Abs(pos.x) > Pitch.HalfWidth - 6f) s = -Mathf.Sign(pos.x) * Mathf.Sign(r.x == 0f ? 1f : r.x); // perto da lateral: sai para dentro
            _trick = new DribbleMove
            {
                kind = kind, carrier = c, defender = d, c0 = pos, d0 = Geo.Flat(d.transform.position),
                f = f, r = r, s = s, t = 0f, dur = Dribbles.Duration(kind), fails = !succeed
            };
            c.ResetPose();
            c.PoseLocked = true;
            c.FaceDirection(f);
            d.ResetPose();
            d.PoseLocked = true;
            _scripted.Add(d);
            _tricksThisLance++;
            _trickName = Dribbles.Names[(int)kind];
            _trickLabelAt = _clock;
        }

        void TickTrick(float dt)
        {
            var m = _trick;
            m.t += dt;
            Dribbles.Evaluate(m, out var cp, out var bp, out var face);
            m.carrier.transform.position = cp;
            if (face.sqrMagnitude > 1e-4f)
                m.carrier.transform.rotation = Quaternion.Slerp(m.carrier.transform.rotation, Quaternion.LookRotation(face), 1f - Mathf.Exp(-18f * dt));
            m.defender.transform.position = Dribbles.DefenderPos(m);
            m.defender.FaceTowards(bp);
            Dribbles.Pose(m);
            _ball.FollowTo(bp);
            if (m.fails && m.K >= DribbleMove.FailAt)
            {
                TrickFailed(m);
                return;
            }
            if (!m.Done) return;
            if (m.carrier == _hero) _result.heroEvents.Add(new HeroEvent(HeroEventType.DribbleWon, Spec.minute));

            // fim do drible: quem conduz segue a jogada; o marcador fica para trás por um instante
            _trick = null;
            var c = m.carrier;
            var fwd = c.transform.forward;
            c.ResetPose();
            c.FaceDirection(fwd);
            m.defender.ResetPose();
            _beaten = m.defender;
            _beatenUntil = _clock + 0.9f;
            if (c == _hero) _heroDribble = Mathf.Max(0f, _heroDribble - 0.8f);
            else _holdTime = Mathf.Max(_holdTime, 0.5f);
            _trickCooldown = 1.6f;
        }

        /// <summary>O marcador ganhou: toma a bola no meio do drible e o lance acaba.</summary>
        void TrickFailed(DribbleMove m)
        {
            _trick = null;
            var c = m.carrier;
            var d = m.defender;
            c.ResetPose();
            d.ResetPose();
            d.FaceDirection(Geo.FlatDir(d.transform.position, -Pitch.GoalCenter));
            // o marcador sai jogando (bola espirra para longe do gol dele)
            _ball.Release(Geo.FlatDir(Pitch.GoalCenter, d.transform.position) * 7f + Vector3.up * 1.2f);
            _carrier = null;
            _kicker = c;
            bool hero = c == _hero;
            if (hero) _result.heroEvents.Add(new HeroEvent(HeroEventType.DribbleLost, Spec.minute));
            ShowToast("Desarmado!", 1.3f);
            Sfx.Play(SfxId.Tackle);
            Haptics.Light();
            Phase = MomentPhase.Flight;
            _cam.Mode = CamMode.Follow;
            StartCoroutine(DelayThen(1.0f, () => EndMoment(MomentOutcome.Intercepted, hero ? "DESARMADO" : "PERDEU A BOLA", false)));
        }

#if UNITY_EDITOR
        /// <summary>Só para as prévias do editor: força um drible de um companheiro contra um marcador à frente.</summary>
        public void PreviewTrick(DribbleKind kind)
        {
            Phase = MomentPhase.Live;
            var c = _mates.Count > 0 ? _mates[0] : _hero;
            var d = _defs[0];
            c.Place(new Vector3(0f, 0f, 20f), new Vector3(0f, 0f, 40f));
            d.Place(new Vector3(0.2f, 0f, 22.4f), c.transform.position);
            _carrier = c;
            PlaceBallAtCarrier();
            StartTrick(c, d, Vector3.forward, kind, true);
            _cam.Mode = CamMode.Follow;
        }
#endif

        // ---------------- companheiro com a bola (IA) ----------------

        void TickMateCarrier(float dt)
        {
            var c = _carrier;
            var pos = c.transform.position;
            bool wide = Mathf.Abs(pos.x) > 14f;
            Vector3 attack = wide && pos.z > Pitch.GoalZ - 30f
                ? new Vector3(Mathf.Sign(pos.x) * Mathf.Clamp(Mathf.Abs(pos.x), 16f, 28f), 0f, Pitch.GoalZ - 3f) // desce pela ponta
                : new Vector3(pos.x * 0.85f, 0f, pos.z + 12f);
            var dir = Avoid(pos, Geo.FlatDir(pos, attack));
            if (TryStartTrick(c, Geo.FlatDir(pos, attack))) return;
            float pressure = NearestDefenderDistance(pos);
            c.Dribbling = true;
            c.Steer(pos + dir * 4f, DribbleSpeed * (pressure < 2f ? 0.85f : 1f), dt);
            _holdTime -= dt;
            bool byline = pos.z > Pitch.GoalZ - 6f;
            if (_holdTime <= 0f || pressure < 1.9f || byline) MateDecide();
        }

        void MateDecide()
        {
            var c = _carrier;
            var pos = c.transform.position;
            float distGoal = Geo.FlatDistance(pos, Pitch.GoalCenter);
            if (_afterHeroPass)
            {
                // a bola veio de você: chance de assistência (o companheiro finaliza) ou tabela
                bool lane = distGoal < 24f && Mathf.Abs(pos.x) < 16f;
                if (lane && (_heroActions >= MaxHeroActions || _rng.Chance(0.6f))) { AiShot(c); return; }
                if (_heroActions < MaxHeroActions) { PassToHero(c); return; }
                if (lane) { AiShot(c); return; }
                PassToHero(c);
                return;
            }
            if (_aiPasses >= _aiPassCap || HeroIsGoodOption(c)) { PassToHero(c); return; }
            var mate = BestMateOption(c);
            if (mate == null) { PassToHero(c); return; }
            AiPass(c, mate, null);
        }

        bool HeroIsGoodOption(PlayerAvatar c)
        {
            var h = _hero.transform.position;
            return h.z > c.transform.position.z - 3f && NearestDefenderDistance(h) > 3f && _rng.Chance(0.45f);
        }

        PlayerAvatar BestMateOption(PlayerAvatar c)
        {
            var cp = c.transform.position;
            PlayerAvatar best = null;
            float bestScore = float.MinValue;
            foreach (var m in _mates)
            {
                if (m == c) continue;
                var mp = m.transform.position;
                float dist = Geo.FlatDistance(cp, mp);
                if (dist < 7f || dist > 32f) continue;
                float score = (mp.z - cp.z) * 0.6f + Mathf.Min(NearestDefenderDistance(mp), 8f) - Mathf.Abs(dist - 15f) * 0.2f + _rng.Range(0f, 2f);
                if (score > bestScore) { bestScore = score; best = m; }
            }
            return best;
        }

        /// <summary>A bola vai para você: cruzamento/passe para trás se você está na área (finalização de primeira) ou passe no pé.</summary>
        void PassToHero(PlayerAvatar c)
        {
            var hp = _hero.transform.position;
            var cp = c.transform.position;
            bool heroInBox = Mathf.Abs(hp.x) < 12f && hp.z > Pitch.GoalZ - 18f;
            bool wide = Mathf.Abs(cp.x) > 13f;
            if (heroInBox && wide && cp.z > Pitch.GoalZ - 26f)
            {
                StartIncoming(c, cp.z > Pitch.GoalZ - 10f && _rng.Chance(0.55f) ? ContactKind.Cutback : ContactKind.Cross);
                return;
            }
            // passe no espaço à frente do seu jogador (ele recebe correndo)
            var lead = Geo.FlatDir(hp, new Vector3(hp.x * 0.7f, 0f, Pitch.GoalZ - 10f));
            float room = Mathf.Clamp(Geo.FlatDistance(hp, Pitch.GoalCenter) - 12f, 0f, 3.5f);
            AiPass(c, _hero, hp + lead * room);
        }

        void AiPass(PlayerAvatar from, PlayerAvatar to, Vector3? point)
        {
            var start = BallPos;
            var tp = point ?? to.transform.position + Geo.FlatDir(to.transform.position, Pitch.GoalCenter) * 1.5f;
            tp = Geo.Flat(tp);
            float dist = Geo.FlatDistance(start, tp);
            float speed = Mathf.Clamp(11f + dist * 0.35f, 12f, 21f);
            float T = Mathf.Max(0.2f, dist / speed);
            var plan = new BallPlan
            {
                kind = KickKind.Pass, start = start, gravity = false,
                velocity = Geo.FlatDir(start, tp) * speed,
                eventTime = T, eventPoint = tp + Vector3.up * Pitch.BallRadius,
                afterVelocity = Vector3.zero, afterDuration = 0.01f
            };
            from.Dribbling = false;
            from.PlayKick();
            _lastPasser = from;
            _carrier = null;
            _receiver = to;
            _receivePoint = tp;
            _receiveAt = _clock + T;
            if (to != _hero) _aiPasses++;
            _ball.Play(plan, null, () => OnAiPassArrived(to));
            Sfx.Play(SfxId.Pass);
        }

        void OnAiPassArrived(PlayerAvatar to)
        {
            if (Phase != MomentPhase.Live) return;
            _receiver = null;
            _carrier = to;
            to.FaceDirection(Geo.FlatDir(to.transform.position, Pitch.GoalCenter));
            _holdTime = _rng.Range(0.6f, 1.3f);
            if (to == _hero) _heroDribble = 0f;
        }

        void AiShot(PlayerAvatar c)
        {
            var from = BallPos;
            var aim = new Vector3((_rng.Chance(0.5f) ? -1f : 1f) * _rng.Range(1.4f, 3.3f), _rng.Range(0.3f, 1.7f), Pitch.GoalZ);
            float dist = Geo.FlatDistance(from, aim);
            var e = _rng.InsideUnitCircle() * AimModel.RadiusAt(AimModel.ErrorDegrees(MateAttributes.finishing, 0f) * 1.4f, dist);
            aim.x += e.x;
            aim.y = Mathf.Max(0.1f, aim.y + e.y);
            var ctx = new KickContext
            {
                ballPos = from, aimPoint = aim, power = MateAttributes.shotPower,
                defenders = Positions(_defs), defenderSkill = DefenderSkill,
                keeperPos = _keeper.transform.position, keeperSkill = KeeperSkill, penalty = false,
                receivers = new Vector3[0], contact = Vector2.zero
            };
            _plan = ShotResolver.Shot(ctx, _rng);
            _kicker = c;
            c.Dribbling = false;
            _carrier = null;
            _interceptorsAtKick.Clear();
            _interceptorsAtKick.AddRange(_defs);
            _interceptorsAtKick.Add(_keeper);
            _receiversAtKick.Clear();
            c.FaceTowards(aim);
            c.PlayKick();
            _cam.FlightOrigin = from;
            _cam.FlightDir = Geo.FlatDir(from, aim);
            _cam.Mode = CamMode.ShotFlight;
            Phase = MomentPhase.Flight;
            StartCoroutine(Launch(0.15f));
        }

        // ---------------- seu jogador com a bola (IA conduz, você decide) ----------------

        void TickHeroCarrier(float dt)
        {
            var h = _hero;
            var pos = h.transform.position;
            var attack = pos.z > Pitch.GoalZ - 12f ? new Vector3(pos.x * 0.5f, 0f, Pitch.GoalZ - 4f) : new Vector3(pos.x * 0.55f, 0f, Pitch.GoalZ - 9f);
            var dir = Avoid(pos, Geo.FlatDir(pos, attack));
            if (TryStartTrick(h, Geo.FlatDir(pos, attack))) return;
            h.Dribbling = true;
            h.Steer(pos + dir * 4f, HeroDribbleSpeed, dt);
            _heroDribble += dt;
            float pressure = NearestDefenderDistance(pos);
            float dg = Geo.FlatDistance(pos, Pitch.GoalCenter);
            bool shooting = dg < 21f && Mathf.Abs(pos.x) < 14f;
            var p = PointerInput.Read();
            bool userWants = p.pressedThisFrame;
            if (userWants || (shooting && _heroDribble > 0.5f) || pressure < 2.2f || _heroDribble > 2.4f || pos.z > Pitch.GoalZ - 5f)
                EnterAiming(userWants);
        }

        void StartIncoming(PlayerAvatar passer, ContactKind kind)
        {
            var hp = _hero.transform.position;
            Vector3 arrival;
            float height;
            if (kind == ContactKind.Cross)
            {
                arrival = new Vector3(Mathf.Clamp(hp.x, -6f, 6f), 0f, Mathf.Clamp(hp.z, Pitch.GoalZ - 13f, Pitch.GoalZ - 6f));
                height = _rng.Range(0.8f, 1.85f);
            }
            else
            {
                arrival = new Vector3(Mathf.Clamp(hp.x, -8f, 8f), 0f, Mathf.Clamp(hp.z, Pitch.GoalZ - 15f, Pitch.GoalZ - 9f));
                height = Pitch.BallRadius;
            }
            _incoming = true;
            _incomingKind = kind;
            _incomingFrom = BallPos;
            _strike = arrival + Vector3.up * height;
            passer.Dribbling = false;
            passer.FaceTowards(arrival);
            passer.PlayKick();
            _lastPasser = passer;
            _carrier = null;
            EnterAiming(false);
        }

        // =================================================================================================
        // Mira: deslizar o dedo (direção + força)
        // =================================================================================================

        Vector3 AimFrom => _incoming ? _strike : BallPos;

        void EnterAiming(bool startSwipeNow)
        {
            Phase = MomentPhase.Aiming;
            _swiping = false;
            _power01 = 0f;
            _passTarget = null;
            CurrentAction = AimAction.Invalid;
            _snapshot = Capture();
            Time.timeScale = _incoming ? 0f : Spec.SetPiece ? 1f : AimSlowMo;
            var from = AimFrom;
            _cam.Ball = Geo.Flat(from);
            _aimFwd = Geo.FlatDir(from, Pitch.GoalCenter);
            if (Spec.SetPiece) _aimFwd = Geo.FlatDir(from, Pitch.GoalCenter);
            _aimRight = Vector3.Cross(Vector3.up, _aimFwd).normalized;
            _cam.AimTarget = Geo.Flat(from) + _aimFwd * 12f;
            _cam.Mode = CamMode.Aim;
            _inputBlockUntil = Time.unscaledTime + (startSwipeNow ? 0f : 0.15f);
            if (_incoming) _vis.ShowIncoming(_incomingFrom, _strike, _incomingKind == ContactKind.Cross);
            else _vis.Hide();
            if (_carrier != null) _carrier.Dribbling = false;
            UpdateRings(null);
            if (startSwipeNow) BeginSwipe(PointerInput.Read().position);
            Sfx.Play(SfxId.SlowMo);
        }

        void BeginSwipe(Vector2 screen)
        {
            _swiping = true;
            _swipeStart = screen;
            _swipeDir = _aimFwd;
            _power01 = 0f;
        }

        void TickAiming(float dt)
        {
            if (!_incoming && !Spec.SetPiece)
            {
                TickWorld(dt);
                // em câmera lenta a marcação continua chegando: demorar demais = desarme
                var d = NearestDefender(_hero.transform.position);
                if (d != null && Geo.FlatDistance(d.transform.position, _hero.transform.position) < 0.85f)
                {
                    Tackled(d);
                    return;
                }
            }

            var p = PointerInput.Read();
            if (Time.unscaledTime < _inputBlockUntil) return;
            if (!_swiping && p.pressedThisFrame) BeginSwipe(p.position);
            if (!_swiping) return;

            var v = p.position - _swipeStart;
            float full = Mathf.Max(200f, Screen.height * 0.3f);
            _power01 = Mathf.Clamp01(v.magnitude / full);
            if (v.magnitude > 8f) _swipeDir = (_aimRight * v.x + _aimFwd * v.y).normalized;
            HasInteracted = true;
            Classify();
            RefreshAimVisual();

            if (p.releasedThisFrame || !p.isDown)
            {
                _swiping = false;
                if (_power01 < 0.08f)
                {
                    RefreshIdleAim();
                    return;
                }
                if (CurrentAction == AimAction.Invalid)
                {
                    ShowToast(Spec.SetPiece ? "Mire no gol!" : "Mire no gol ou num companheiro", 1.2f);
                    RefreshIdleAim();
                    return;
                }
                EnterContact();
            }
        }

        void RefreshIdleAim()
        {
            if (_incoming) _vis.ShowIncoming(_incomingFrom, _strike, _incomingKind == ContactKind.Cross);
            else _vis.Hide();
            _power01 = 0f;
            UpdateRings(null);
        }

        /// <summary>Decide o que o deslize significa: chute (na direção do gol) ou passe (no companheiro mais alinhado).</summary>
        void Classify()
        {
            var from = AimFrom;
            _passTarget = null;
            CurrentAction = AimAction.Invalid;
            float bestAng = 999f;
            float dg = Geo.FlatDistance(from, Pitch.GoalCenter);
            if (_swipeDir.z > 0.05f && dg < 40f)
            {
                float t = (Pitch.GoalZ - from.z) / _swipeDir.z;
                float xg = from.x + _swipeDir.x * t;
                if (Mathf.Abs(xg) < Pitch.GoalHalfWidth + 3.5f)
                {
                    float post = Mathf.Clamp(xg, -Pitch.GoalHalfWidth, Pitch.GoalHalfWidth);
                    float ang = Mathf.Abs(xg) <= Pitch.GoalHalfWidth ? 0f
                        : Vector3.Angle(_swipeDir, Geo.FlatDir(from, new Vector3(post, 0f, Pitch.GoalZ)));
                    CurrentAction = AimAction.Shot;
                    _shotX = xg;
                    bestAng = ang - 3f; // leve preferência pelo chute quando está na direção do gol
                }
            }
            if (!Spec.SetPiece)
            {
                foreach (var m in _mates)
                {
                    var mp = m.transform.position;
                    float dist = Geo.FlatDistance(from, mp);
                    if (dist < 3f || dist > 48f) continue;
                    float ang = Vector3.Angle(_swipeDir, Geo.FlatDir(from, mp));
                    if (ang < 15f && ang < bestAng)
                    {
                        bestAng = ang;
                        _passTarget = m;
                        CurrentAction = AimAction.Pass;
                    }
                }
            }
            if (CurrentAction == AimAction.Shot)
                _idealPower = Mathf.Clamp(0.42f + dg * 0.013f, 0.5f, 0.9f);
            else if (CurrentAction == AimAction.Pass)
                _idealPower = Mathf.Clamp(0.22f + Geo.FlatDistance(from, _passTarget.transform.position) * 0.019f, 0.3f, 0.95f);
        }

        void RefreshAimVisual()
        {
            var from = AimFrom;
            Color col;
            if (CurrentAction == AimAction.Invalid) col = InvalidColor;
            else if (PowerZone < 0) col = WeakColor;
            else if (PowerZone > 0) col = StrongColor;
            else col = CurrentAction == AimAction.Shot ? ShotColor : PassColor;
            var dir = _swipeDir;
            if (CurrentAction == AimAction.Pass) dir = Geo.FlatDir(from, _passTarget.transform.position);
            _vis.ShowPower(from, dir, _power01, col, _incoming ? _incomingFrom : (Vector3?)null, _incomingKind == ContactKind.Cross && _incoming ? _strike : (Vector3?)null);
            UpdateRings(_passTarget);
        }

#if UNITY_EDITOR
        /// <summary>Só para as prévias do editor: põe o lance na fase de mira com um deslize pronto.</summary>
        public void PreviewAim(Vector3 target)
        {
            if (Phase != MomentPhase.Aiming)
            {
                if (!_incoming && _carrier != _hero && !Spec.SetPiece)
                {
                    // a prévia mostra o seu jogador conduzindo na intermediária
                    _hero.transform.position = new Vector3(3f, 0f, Pitch.GoalZ - 20f);
                    _hero.FaceDirection(Vector3.forward);
                    _carrier = _hero;
                    PlaceBallAtCarrier();
                }
                EnterAiming(false);
            }
            var from = AimFrom;
            _swipeDir = Geo.FlatDir(from, target);
            _swiping = true;
            _power01 = 0.72f;
            Classify();
            RefreshAimVisual();
            _cam.Snap();
        }

        /// <summary>Só para as prévias do editor: força um lance de cruzamento parado na mira.</summary>
        public void PreviewIncoming(ContactKind kind)
        {
            PlayerAvatar wide = null;
            foreach (var m in _mates) if (wide == null || Mathf.Abs(m.transform.position.x) > Mathf.Abs(wide.transform.position.x)) wide = m;
            if (wide == null) return;
            wide.transform.position = new Vector3(22f, 0f, Pitch.GoalZ - 12f);
            _hero.transform.position = new Vector3(-1.5f, 0f, Pitch.GoalZ - 10f);
            _carrier = wide;
            PlaceBallAtCarrier();
            StartIncoming(wide, kind);
            _cam.Snap();
        }

        /// <summary>Só para as prévias do editor: abre a cena da batida e avança até perto do instante ideal.</summary>
        public void PreviewContact(Vector2 contact, float progress = 0.45f)
        {
            if (Phase != MomentPhase.Aiming) EnterAiming(false);
            if (CurrentAction == AimAction.Invalid)
            {
                _swipeDir = _aimFwd;
                _power01 = 0.7f;
                Classify();
            }
            EnterContact();
            _cT = _cDur * progress;
            var pos = ContactPosAt(ContactProgress);
            _ball.FollowTo(pos);
            _cam.Snap();
        }
#endif

        // =================================================================================================
        // Cena da batida: a bola chega (rolando, pelo alto ou parada) e você toca nela
        // =================================================================================================

        void EnterContact()
        {
            Phase = MomentPhase.Contact;
            Time.timeScale = 0f;
            _vis.Hide();
            UpdateRings(null);
            var from = AimFrom;
            _kickDir = CurrentAction == AimAction.Pass
                ? Geo.FlatDir(from, _passTarget.transform.position)
                : Geo.FlatDir(from, new Vector3(_shotX, 0f, Pitch.GoalZ));
            var kind = _incoming ? _incomingKind : Spec.SetPiece ? ContactKind.SetPiece : ContactKind.Dribble;
            ContactKindNow = kind;
            var S = _incoming ? _strike : BallPos;
            _contactBall = S;
            var side = Vector3.Cross(Vector3.up, _kickDir).normalized;
            var up = Vector3.up;
            switch (kind)
            {
                case ContactKind.Dribble:
                    _c0 = S - _kickDir * 0.65f - side * 0.18f;
                    _c1 = S + _kickDir * 0.5f + side * 0.08f;
                    _cDur = 1.35f; _cIdeal = 0.75f;
                    _cam.CloseupBack = 1.7f; _cam.CloseupLift = 0.35f; _cam.CloseupFov = 42f; _cam.CloseupShift = Vector3.zero;
                    break;
                case ContactKind.Cutback:
                {
                    var u = Geo.FlatDir(_incomingFrom, S);
                    _c0 = S - u * 1.5f;
                    _c1 = S + u * 0.9f;
                    _cDur = 1.5f; _cIdeal = 0.94f;
                    _cam.CloseupBack = 2.2f; _cam.CloseupLift = 0.3f; _cam.CloseupFov = 46f; _cam.CloseupShift = -u * 0.45f;
                    break;
                }
                case ContactKind.Cross:
                {
                    var u = Geo.FlatDir(_incomingFrom, S);
                    _c0 = S - u * 1.6f + up * 0.6f;
                    _c1 = S + u * 0.9f - up * Mathf.Min(0.45f, S.y - 0.15f);
                    _cDur = 1.5f; _cIdeal = 0.96f;
                    _cam.CloseupBack = 2.3f; _cam.CloseupLift = 0.15f; _cam.CloseupFov = 46f; _cam.CloseupShift = -u * 0.5f;
                    break;
                }
                default:
                    _c0 = _c1 = S;
                    _cDur = 1.8f; _cIdeal = 1.0f;
                    _cam.CloseupBack = 1.5f; _cam.CloseupLift = 0.3f; _cam.CloseupFov = 40f; _cam.CloseupShift = Vector3.zero;
                    break;
            }
            _cT = 0f;
            // a câmera fica no lugar do corpo de quem bate: esconde quem estiver em cima da bola
            _hero.SetVisible(false);
            foreach (var a in _all)
                if (a != _hero && Geo.FlatDistance(a.transform.position, S) < 1.6f) a.SetVisible(false);
            ContactPoint = null;
            ContactFeedback = null;
            _ball.Teleport(_c0);
            _cam.CloseupBall = StrikeZoneWorld;
            _cam.CloseupDir = _kickDir;
            _cam.Mode = CamMode.BallCloseup;
            _cam.Snap();
            _inputBlockUntil = Time.unscaledTime + 0.12f;
            Sfx.Play(SfxId.Whoosh);
        }

        Vector3 ContactPosAt(float k)
        {
            if (ContactKindNow == ContactKind.SetPiece) return _c0;
            var p = Vector3.Lerp(_c0, _c1, k);
            if (ContactKindNow == ContactKind.Cross) p.y += 0.25f * Mathf.Sin(Mathf.PI * k); // leve curva do cruzamento
            return p;
        }

        void TickContact()
        {
            _cT += Time.unscaledDeltaTime;
            var pos = ContactPosAt(ContactProgress);
            _ball.FollowTo(pos);
            var p = PointerInput.Read();
            if (Time.unscaledTime >= _inputBlockUntil && p.pressedThisFrame)
            {
                TapContact(p.position);
                return;
            }
            if (_cT >= _cDur) Whiff();
        }

        void TapContact(Vector2 screen)
        {
            var cam = _cam.Cam;
            var center = cam.WorldToScreenPoint(_ball.VisualCenter);
            var edge = cam.WorldToScreenPoint(_ball.VisualCenter + cam.transform.up * BallController.VisualRadius);
            float r = Mathf.Max(8f, Vector2.Distance(center, edge));
            var rel = (screen - (Vector2)center) / r;
            if (rel.magnitude > 1.75f)
            {
                Whiff();
                return;
            }
            var c = ShotStyle.Clamp(rel);
            float timing = (_cT - _cIdeal) / 0.32f;
            float err = Mathf.Abs(timing);
            ContactFeedback = err < 0.25f ? "PERFEITO!" : err < 0.6f ? "BOA!" : timing < 0f ? "ADIANTADO" : "ATRASADO";
            _feedbackAt = Time.unscaledTime;
            ContactPoint = c;
            LastContact = c;
            Strike(c, Mathf.Min(err, 1.6f));
        }

        /// <summary>Não tocou na bola a tempo (ou errou o toque): o jogador fura.</summary>
        void Whiff()
        {
            ContactFeedback = "FUROU!";
            _feedbackAt = Time.unscaledTime;
            bool shot = CurrentAction == AimAction.Shot;
            ResumeAfterContact();
            _kicker = _hero;
            if (ContactKindNow == ContactKind.Cross && _strike.y > 1.2f) _hero.PlayHeader();
            else _hero.PlayKick();
            // a bola passa direto (ou escapa do pé) e sobra para a defesa
            var loose = ContactKindNow == ContactKind.Dribble || ContactKindNow == ContactKind.SetPiece
                ? _kickDir * 2.5f + Vector3.up * 0.5f
                : Geo.FlatDir(_incomingFrom, _strike) * 7f;
            _ball.Release(loose);
            var d = NearestDefender(_hero.transform.position);
            if (d != null) { _scripted.Add(d); d.MoveTo(Geo.Flat(_contactBall) + loose * 0.25f, 0.7f, BallPos); }
            ShowToast("FUROU!", 1.3f);
            Sfx.Play(SfxId.Miss);
            _cam.Mode = CamMode.Follow;
            Phase = MomentPhase.Flight;
            StartCoroutine(DelayThen(1.1f, () => EndMoment(shot ? MomentOutcome.Missed : MomentOutcome.PassMisplaced, "FUROU!")));
        }

        /// <summary>Volta o tempo e põe o seu jogador na bola (a cena da batida "congelou" o resto do campo).</summary>
        void ResumeAfterContact()
        {
            Time.timeScale = 1f;
            if (_incoming)
            {
                // avança o resto do campo pelo tempo que a bola levou para chegar (sem desenhar)
                float travel = Geo.FlatDistance(_incomingFrom, _strike) / (_incomingKind == ContactKind.Cross ? 17f : 15f);
                _scripted.Add(_hero);
                for (float t = 0f; t < travel; t += 0.05f) TickWorld(0.05f);
                _scripted.Remove(_hero);
                var stand = Geo.Flat(_strike) - _kickDir * (_incomingKind == ContactKind.Cross ? 0.25f : 0.45f);
                _hero.ResetPose();
                _hero.transform.position = stand;
                _hero.FaceDirection(_kickDir);
                _incoming = false;
                _ball.Teleport(_strike);
            }
            else
            {
                _ball.Teleport(_contactBall);
                if (!Spec.SetPiece) _hero.FaceDirection(_kickDir);
            }
            _carrier = _hero;
            _hero.Dribbling = false;
            _hero.Halt();
            _hero.SetVisible(true);
            ShowAllPlayers();
        }

        // =================================================================================================
        // Execução
        // =================================================================================================

        void Strike(Vector2 contact, float timingErr)
        {
            bool shot = CurrentAction == AimAction.Shot;
            var kind = ContactKindNow;
            float heightAtStrike = _incoming ? _strike.y : Pitch.BallRadius;
            ResumeAfterContact();
            var from = BallPos;
            var attr = HeroAttributes;
            float pressure = AimModel.PressureMultiplier(NearestDefenderDistance(_hero.transform.position), attr.composure);
            bool header = kind == ContactKind.Cross && heightAtStrike > 1.25f;
            _heroActions++;

            _receiversAtKick.Clear();
            _interceptorsAtKick.Clear();
            _interceptorsAtKick.AddRange(_defs);
            _interceptorsAtKick.Add(_keeper);

            if (shot)
            {
                float dg = Geo.FlatDistance(from, Pitch.GoalCenter);
                float over = _power01 - _idealPower;
                float errDeg = AimModel.ErrorDegrees(attr.finishing, Assist) * pressure * ShotStyle.ErrorFactor(contact)
                               * (1f + timingErr * 1.1f) * (kind == ContactKind.Cross ? 1.25f : 1f);
                float radius = AimModel.RadiusAt(errDeg, dg);
                float height = header
                    ? 0.35f + Mathf.Max(0f, -contact.y) * 1.3f + Mathf.Max(0f, over) * 5f
                    : 0.45f + Mathf.Max(0f, over - 0.04f) * 7.5f + Mathf.Max(0f, -contact.y) * 0.6f + (kind == ContactKind.Cross ? 0.3f : 0f);
                var aim = new Vector3(_shotX, height, Pitch.GoalZ);
                var e = _rng.InsideUnitCircle() * radius;
                aim.x += e.x;
                aim.y = Mathf.Max(0.08f, aim.y + e.y * 0.6f);
                int power = Mathf.Clamp(Mathf.RoundToInt(attr.shotPower * Mathf.Lerp(0.45f, 1.12f, _power01) * (header ? 0.72f : 1f)), 1, 99);
                var ctx = new KickContext
                {
                    ballPos = from, aimPoint = aim, power = power,
                    defenders = Positions(_defs), defenderSkill = DefenderSkill,
                    keeperPos = _keeper.transform.position, keeperSkill = KeeperSkill,
                    penalty = Spec.penalty, receivers = new Vector3[0], contact = contact
                };
                _plan = ShotResolver.Shot(ctx, _rng);
                // bola fraca e perto do corpo do goleiro: ele encaixa em vez de espalmar
                _catch = _plan.outcome == MomentOutcome.Saved && Mathf.Abs(_plan.keeperDivePoint.x - _keeper.transform.position.x) < 1.1f
                         && _plan.velocity.magnitude < 24f;
                _cam.FlightOrigin = from;
                _cam.FlightDir = Geo.FlatDir(from, aim);
                _cam.Mode = CamMode.ShotFlight;
            }
            else
            {
                var target = _passTarget;
                var tp = target.transform.position + Geo.FlatDir(target.transform.position, Pitch.GoalCenter) * 1.2f;
                float dist = Geo.FlatDistance(from, tp);
                float ratio = _power01 / Mathf.Max(0.05f, _idealPower);
                float errDeg = AimModel.ErrorDegrees(attr.passing, Assist) * pressure * (1f + timingErr * 1.2f);
                var dir = Quaternion.Euler(0f, _rng.Range(-1f, 1f) * errDeg * 1.6f, 0f) * Geo.FlatDir(from, tp);
                bool lofted = contact.y < -0.45f;
                float eff = dist * Mathf.Clamp(ratio, 0.55f, 1.12f);
                var defs = new List<Vector3>();
                foreach (var d in _defs)
                    if (!lofted || Geo.FlatDistance(d.transform.position, tp) < 3f) defs.Add(d.transform.position);
                _receiversAtKick.Add(target);
                var ctx = new KickContext
                {
                    ballPos = from, aimPoint = from + dir * eff, power = attr.shotPower,
                    defenders = defs.ToArray(), defenderSkill = DefenderSkill,
                    keeperPos = _keeper.transform.position, keeperSkill = KeeperSkill,
                    receivers = new[] { tp }, contact = Vector2.zero
                };
                _plan = ShotResolver.Pass(ctx);
                if (_plan.interceptorIndex >= 0 && lofted)
                {
                    // índice veio da lista filtrada: traduz para a lista de interceptadores
                    var pos = defs[Mathf.Min(_plan.interceptorIndex, defs.Count - 1)];
                    int idx = 0;
                    for (int i = 0; i < _defs.Count; i++) if (_defs[i].transform.position == pos) idx = i;
                    _plan.interceptorIndex = _plan.interceptorIndex >= defs.Count ? _interceptorsAtKick.Count - 1 : idx;
                }
                if (ratio > 1.4f && _plan.outcome == MomentOutcome.None)
                {
                    // forte demais: o companheiro não domina
                    _plan.outcome = MomentOutcome.PassMisplaced;
                    _plan.receiverIndex = -1;
                    _plan.afterVelocity = _plan.velocity * 0.6f;
                    _plan.afterDuration = 0.8f;
                }
                if (lofted)
                {
                    // passe por cima: arco (sai e volta ao chão no mesmo ponto do plano)
                    _plan.gravity = true;
                    _plan.velocity.y = -0.5f * ShotResolver.Gravity * _plan.eventTime;
                }
                _cam.FlightOrigin = from;
                _cam.FlightDir = dir;
                _cam.Mode = CamMode.PassFlight;
            }

            _kicker = _hero;
            Phase = MomentPhase.Flight;
            if (shot && Spec.SetPiece)
            {
                StartCoroutine(SetPieceRun(SetPieceStyleNow, new Vector3(_plan.PositionAt(_plan.eventTime).x, 0f, Pitch.GoalZ)));
                return;
            }
            _hero.FaceDirection(_kickDir);
            if (header) _hero.PlayHeader();
            else _hero.PlayKick();
            StartCoroutine(Launch(0.12f));
        }

        void Tackled(PlayerAvatar d)
        {
            Time.timeScale = 1f;
            _vis.Hide();
            _kicker = _hero;
            _carrier = null;
            _hero.Dribbling = false;
            _ball.Release(Geo.FlatDir(_hero.transform.position, d.transform.position) * -1.5f + d.transform.forward * 4f);
            _result.heroEvents.Add(new HeroEvent(HeroEventType.PassLost, Spec.minute));
            ShowToast("Desarmado!", 1.3f);
            Sfx.Play(SfxId.Tackle);
            Phase = MomentPhase.Flight;
            _cam.Mode = CamMode.Follow;
            StartCoroutine(DelayThen(0.9f, () => EndMoment(MomentOutcome.Intercepted, "DESARMADO", false)));
        }

        SetPieceStyle SetPieceStyleNow => Spec != null && Spec.penalty ? HeroStyle.penalty : HeroStyle.freeKick;

        static float RunUpDistance(SetPieceStyle s)
        {
            switch (s)
            {
                case SetPieceStyle.CorridaLonga: return 3.4f;
                case SetPieceStyle.Paradinha: return 2.0f;
                case SetPieceStyle.Passinhos: return 1.6f;
                default: return 1.3f;
            }
        }

        /// <summary>Corrida até a bola no estilo escolhido, chute e lançamento (o plano já foi decidido antes).</summary>
        IEnumerator SetPieceRun(SetPieceStyle style, Vector3 aim)
        {
            var hero = _hero;
            var strike = Geo.Flat(BallPos) - Geo.FlatDir(BallPos, aim) * 0.45f;
            var start = hero.transform.position;
            float dist = Geo.FlatDistance(start, strike);
            _cam.Mode = CamMode.Aim;
            switch (style)
            {
                case SetPieceStyle.Paradinha:
                {
                    var mid = Vector3.Lerp(start, strike, 0.65f);
                    hero.MoveTo(mid, dist * 0.65f / 5f, strike);
                    yield return new WaitForSeconds(dist * 0.65f / 5f + 0.05f);
                    yield return new WaitForSeconds(0.45f); // a paradinha
                    hero.MoveTo(strike, dist * 0.35f / 6f, aim);
                    yield return new WaitForSeconds(dist * 0.35f / 6f);
                    break;
                }
                case SetPieceStyle.Passinhos:
                    for (int i = 1; i <= 4; i++)
                    {
                        hero.MoveTo(Vector3.Lerp(start, strike, i / 4f), 0.14f, strike);
                        yield return new WaitForSeconds(0.2f);
                    }
                    break;
                case SetPieceStyle.CorridaLonga:
                    hero.MoveTo(strike, dist / 7.5f, aim);
                    yield return new WaitForSeconds(dist / 7.5f);
                    break;
                default:
                    hero.MoveTo(strike, dist / 5.5f, aim);
                    yield return new WaitForSeconds(dist / 5.5f);
                    break;
            }
            hero.FaceTowards(aim);
            hero.PlayKick();
            _cam.Mode = CamMode.ShotFlight;
            yield return Launch(0.15f);
        }

        IEnumerator Launch(float delay)
        {
            yield return new WaitForSeconds(delay);
            Sfx.Play(_plan.kind == KickKind.Shot ? SfxId.Kick : SfxId.Pass);
            Haptics.Light();
            if (_plan.kind == KickKind.Shot)
            {
                _scripted.Add(_keeper);
                _keeper.Dive(_plan.keeperDivePoint, Mathf.Max(0.25f, _plan.keeperDiveTime));
            }
            else
            {
                if (_plan.interceptorIndex >= 0 && _plan.interceptorIndex < _interceptorsAtKick.Count)
                {
                    var it = _interceptorsAtKick[_plan.interceptorIndex];
                    _scripted.Add(it);
                    it.MoveTo(_plan.eventPoint, Mathf.Max(0.25f, _plan.eventTime));
                }
                if (_kicker == _hero) _carrier = null; // depois de passar, você volta a se movimentar (tabela)
                if (_plan.receiverIndex >= 0 && _plan.receiverIndex < _receiversAtKick.Count)
                {
                    var rc = _receiversAtKick[_plan.receiverIndex];
                    _scripted.Add(rc);
                    rc.MoveTo(_plan.eventPoint, Mathf.Max(0.2f, _plan.eventTime));
                }
            }
            _ball.Play(_plan, OnBallEvent, OnBallDone);
        }

        void TickFlightSlowMo()
        {
            // câmera lenta nos últimos instantes de um chute que vai entrar
            if (_plan == null || _plan.kind != KickKind.Shot || _plan.outcome != MomentOutcome.Goal || !_ball.IsPlaying || _ball.PastEvent)
                return;
            Time.timeScale = _plan.eventTime - _ball.FlightTime < 0.3f ? 0.35f : 1f;
        }

        void OnBallEvent()
        {
            Time.timeScale = 1f;
            switch (_plan.outcome)
            {
                case MomentOutcome.Goal:
                    _flashUntil = Time.unscaledTime + 0.35f;
                    _cam.Shake(1f);
                    Look.Excite(0.45f, 3.5f);
                    ShowToast("GOOOL!", 1.6f);
                    Sfx.Play(SfxId.Net);
                    Sfx.Play(SfxId.Roar);
                    Haptics.Strong();
                    break;
                case MomentOutcome.Saved:
                    ShowToast(_catch ? "Encaixou!" : "Defendeu!", 1.2f);
                    _cam.Shake(0.3f);
                    Look.Excite(0.15f, 1f);
                    Sfx.Play(SfxId.Save);
                    if (_catch)
                    {
                        _ball.Hold(() => _keeper.HandsPoint);
                        StartCoroutine(DelayThen(0.9f, OnBallDone));
                    }
                    break;
                case MomentOutcome.Woodwork: ShowToast("Na trave!", 1.2f); _cam.Shake(0.6f); Sfx.Play(SfxId.Post); Haptics.Light(); break;
                case MomentOutcome.Missed: ShowToast("Pra fora!", 1.2f); Sfx.Play(SfxId.Groan); break;
                case MomentOutcome.Blocked: ShowToast("Bloqueado!", 1.2f); Sfx.Play(SfxId.Tackle); break;
                case MomentOutcome.Intercepted: ShowToast("Interceptado!", 1.2f); break;
                case MomentOutcome.PassMisplaced: ShowToast("Passe errado", 1.2f); break;
                default: ShowToast("Passe certo!", 0.8f); break;
            }
        }

        void OnBallDone()
        {
            if (Phase != MomentPhase.Flight) return;
            if (_plan.kind == KickKind.Pass && _plan.outcome == MomentOutcome.None) CompletePass();
            else EndMoment(_plan.outcome);
        }

        /// <summary>Seu passe chegou: o companheiro segue a jogada (finaliza para a assistência ou devolve).</summary>
        void CompletePass()
        {
            var receiver = _receiversAtKick[_plan.receiverIndex];
            if (_kicker == _hero)
            {
                _result.heroEvents.Add(new HeroEvent(HeroEventType.PassCompleted, Spec.minute));
                _afterHeroPass = true;
            }
            _scripted.Clear();
            _lastPasser = _kicker;
            _carrier = receiver;
            _passes++;
            receiver.ResetPose();
            receiver.transform.position = Geo.Flat(_plan.eventPoint);
            receiver.FaceDirection(Geo.FlatDir(receiver.transform.position, Pitch.GoalCenter));
            _keeper.ResetPose();
            _holdTime = _rng.Range(0.35f, 0.8f);
            _cam.Mode = CamMode.Follow;
            Phase = MomentPhase.Live;
        }

        void EndMoment(MomentOutcome o, string label = null, bool addEvents = true)
        {
            if (Phase == MomentPhase.Result) return;
            Time.timeScale = 1f;
            Outcome = o;
            _result.outcome = o;
            bool heroKick = _kicker == _hero;
            int min = Spec.minute;
            if (addEvents)
            {
                switch (o)
                {
                    case MomentOutcome.Goal:
                        _result.teamScored = true;
                        if (heroKick)
                        {
                            _result.heroScored = true;
                            _result.heroEvents.Add(new HeroEvent(HeroEventType.Goal, min));
                        }
                        else if (_lastPasser == _hero)
                        {
                            _result.heroAssisted = true;
                            _result.heroEvents.Add(new HeroEvent(HeroEventType.Assist, min));
                        }
                        break;
                    case MomentOutcome.Saved:
                        if (heroKick) _result.heroEvents.Add(new HeroEvent(HeroEventType.ShotOnTarget, min));
                        break;
                    case MomentOutcome.Missed:
                        if (heroKick) _result.heroEvents.Add(new HeroEvent(HeroEventType.ShotMissed, min));
                        break;
                    case MomentOutcome.Woodwork:
                        if (heroKick) _result.heroEvents.Add(new HeroEvent(HeroEventType.ShotWoodwork, min));
                        break;
                    case MomentOutcome.Blocked:
                        if (heroKick) _result.heroEvents.Add(new HeroEvent(HeroEventType.ShotBlocked, min));
                        break;
                    case MomentOutcome.Intercepted:
                    case MomentOutcome.PassMisplaced:
                        if (heroKick) _result.heroEvents.Add(new HeroEvent(HeroEventType.PassLost, min));
                        break;
                }
            }
            ResultLabel = label ?? DefaultLabel(o, heroKick);
            Phase = MomentPhase.Result;
            _resultAt = Time.unscaledTime;
            _cam.Mode = CamMode.Hold;
            if (o == MomentOutcome.Goal) StartCoroutine(CelebrateRoutine(_kicker));
        }

        string DefaultLabel(MomentOutcome o, bool heroKick)
        {
            switch (o)
            {
                case MomentOutcome.Goal:
                    return heroKick ? "GOL SEU!" : _lastPasser == _hero ? "GOL! ASSISTÊNCIA SUA!" : "GOL DO TIME!";
                case MomentOutcome.Saved: return _catch ? "O GOLEIRO ENCAIXOU" : "DEFESA DO GOLEIRO";
                case MomentOutcome.Missed: return "PRA FORA!";
                case MomentOutcome.Woodwork: return "NA TRAVE!";
                case MomentOutcome.Blocked: return "CHUTE BLOQUEADO";
                case MomentOutcome.Intercepted: return "PASSE INTERCEPTADO";
                case MomentOutcome.PassMisplaced: return "PASSE SEM DESTINO";
                default: return "LANCE PERDIDO";
            }
        }

        IEnumerator CelebrateRoutine(PlayerAvatar scorer)
        {
            Celebrating = true;
            yield return new WaitForSeconds(0.6f);
            _cam.CelebrateTarget = scorer.transform;
            _cam.Mode = CamMode.Celebrate;
            var pos = scorer.transform.position;
            var corner = new Vector3(pos.x >= 0f ? Pitch.HalfWidth : -Pitch.HalfWidth, 0f, Pitch.GoalZ);
            var dir = Geo.FlatDir(pos, corner);
            scorer.ResetPose();
            if (scorer == _hero) yield return CelebrationPlayer.Play(scorer, Celebration, dir);
            else yield return CelebrationPlayer.Generic(scorer, dir);
            Celebrating = false;
        }

        IEnumerator DelayThen(float seconds, Action a)
        {
            yield return new WaitForSeconds(seconds);
            a();
        }

        // =================================================================================================
        // Ações da interface
        // =================================================================================================

        public void Continue()
        {
            if (Phase != MomentPhase.Result) return;
            StopAllCoroutines();
            Time.timeScale = 1f;
            Celebrating = false;
            Phase = MomentPhase.Idle;
            _vis.Hide();
            Finished?.Invoke(_result);
        }

        /// <summary>Volta ao instante da sua decisão (o custo é decidido pelo jogo).</summary>
        public void Undo()
        {
            if (!CanUndo) return;
            StopAllCoroutines();
            Time.timeScale = 1f;
            Celebrating = false;
            var s = _snapshot;
            Restore(s);
            Outcome = MomentOutcome.None;
            ResultLabel = "";
            EnterAiming(false);
            ShowToast("Lance voltou!", 1f);
        }

        // ---------------- Snapshot (voltar lance) ----------------

        sealed class Snapshot
        {
            public readonly List<(PlayerAvatar avatar, Vector3 pos, Quaternion rot)> poses =
                new List<(PlayerAvatar avatar, Vector3 pos, Quaternion rot)>();
            public PlayerAvatar carrier, lastPasser;
            public int passes, events, heroActions, aiPasses;
            public bool afterHeroPass, incoming;
            public ContactKind incomingKind;
            public Vector3 incomingFrom, strike, ball;
            public float lanceTime;
        }

        Snapshot Capture()
        {
            var s = new Snapshot
            {
                carrier = _carrier, lastPasser = _lastPasser, passes = _passes,
                events = _result.heroEvents.Count, heroActions = _heroActions, aiPasses = _aiPasses,
                afterHeroPass = _afterHeroPass, incoming = _incoming, incomingKind = _incomingKind,
                incomingFrom = _incomingFrom, strike = _strike, ball = BallPos, lanceTime = _lanceTime
            };
            foreach (var a in _all) s.poses.Add((a, a.transform.position, a.transform.rotation));
            return s;
        }

        void Restore(Snapshot s)
        {
            _scripted.Clear();
            foreach (var p in s.poses)
            {
                p.avatar.ResetPose();
                p.avatar.transform.position = p.pos;
                p.avatar.FaceDirection(p.rot * Vector3.forward);
                p.avatar.SetVisible(true);
            }
            _keeper.KeeperSet = true;
            _carrier = s.carrier;
            _lastPasser = s.lastPasser;
            _passes = s.passes;
            _heroActions = s.heroActions;
            _aiPasses = s.aiPasses;
            _afterHeroPass = s.afterHeroPass;
            _incoming = s.incoming;
            _incomingKind = s.incomingKind;
            _incomingFrom = s.incomingFrom;
            _strike = s.strike;
            _lanceTime = s.lanceTime;
            _catch = false;
            _result.heroEvents.RemoveRange(s.events, _result.heroEvents.Count - s.events);
            _result.teamScored = _result.heroScored = _result.heroAssisted = false;
            _result.outcome = MomentOutcome.None;
            _ball.Stop();
            _ball.Teleport(s.ball);
        }

        // ---------------- Auxiliares ----------------

        Vector3 BallPos => _ball.transform.position;
        float KeeperSkill => Mathf.Clamp01(Spec.keeperSkill + KeeperSkillOffset);
        float DefenderSkill => Mathf.Clamp01(Spec.defenderSkill + DefenderSkillOffset);

        void ShowAllPlayers()
        {
            _hero.SetVisible(true);
            _keeper.SetVisible(true);
            foreach (var m in _matePool) m.SetVisible(true);
            foreach (var d in _defPool) d.SetVisible(true);
        }

        void RebuildAll()
        {
            _keeper.gameObject.SetActive(true);
            ShowAllPlayers();
            _all.Clear();
            _all.Add(_hero);
            _all.AddRange(_mates);
            _all.AddRange(_defs);
            _all.Add(_keeper);
        }

        void PlaceBallAtCarrier()
        {
            var c = _carrier.transform;
            _ball.Teleport(Geo.Flat(c.position) + c.forward * 0.45f + Vector3.up * Pitch.BallRadius);
        }

        void UpdateRings(PlayerAvatar passTarget)
        {
            foreach (var a in _all) a.SetRing(null);
            if (passTarget != null) passTarget.SetRing(PassColor);
            if (_carrier != null && _carrier != _hero) _carrier.SetRing(CarrierRing);
        }

        void ShowToast(string text, float seconds)
        {
            _toast = text;
            _toastUntil = Time.unscaledTime + seconds;
        }

        static Vector3[] Positions(List<PlayerAvatar> list)
        {
            var arr = new Vector3[list.Count];
            for (int i = 0; i < list.Count; i++) arr[i] = list[i].transform.position;
            return arr;
        }
    }
}
