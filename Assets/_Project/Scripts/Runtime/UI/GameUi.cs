using System;
using System.Globalization;
using RumoAoTopo.Gameplay;
using RumoAoTopo.MatchFlow;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RumoAoTopo.UI
{
    /// <summary>
    /// Interface do jogo (uGUI montada por código), pensada para retrato 1080x1920.
    /// Cada tela é remontada quando muda (tela, fase do lance, anúncio...) e partes vivas são atualizadas por quadro.
    /// </summary>
    public sealed partial class GameUi : MonoBehaviour
    {
        public PrototypeGame Game;
        public Canvas Canvas { get; private set; }

        /// <summary>Tamanho de tela simulado (prévias do editor). Null = tela real.</summary>
        public Vector2Int? CaptureSize;

        CanvasScaler _scaler;
        RectTransform _canvasRt, _column;
        bool _dirty = true;
        int _builtVersion = -1;
        bool _builtAd;
        MomentPhase _builtPhase;
        bool _builtCelebrating, _builtCanUndo;
        Text _adCountdown;
        int _builtLine = -1;

        public static GameUi Create(PrototypeGame game)
        {
            var go = new GameObject("Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = 5;
            var ui = go.AddComponent<GameUi>();
            ui.Game = game;
            ui.Canvas = go.GetComponent<Canvas>();
            ui.Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            ui.Canvas.sortingOrder = 10;
            ui._scaler = go.GetComponent<CanvasScaler>();
            ui._scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            ui._scaler.referenceResolution = new Vector2(1080f, 1920f);
            ui._scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            ui._scaler.referencePixelsPerUnit = 100f;
            ui._canvasRt = (RectTransform)go.transform;
            ui._column = UiKit.Node("Coluna", go.transform);

            if (FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            return ui;
        }

        /// <summary>Pede para remontar a tela atual (depois de uma ação que muda dados).</summary>
        public void Refresh() => _dirty = true;

        /// <summary>Executa uma ação de botão e remonta a tela.</summary>
        Action Act(Action a) => () =>
        {
            a();
            Refresh();
        };

        void LateUpdate()
        {
            if (Game == null) return;
            UpdateLayout();

            var m = Game.Moment;
            bool inMoment = Game.CurrentScreen == GameScreen.Moment;
            if (_dirty || _builtVersion != Game.ScreenVersion || _builtAd != Game.Ads.Showing ||
                (inMoment && (m.Phase != _builtPhase || m.Celebrating != _builtCelebrating || m.CanUndo != _builtCanUndo)))
                Rebuild();

            if (inMoment) TickMoment();
            if (Game.CurrentScreen == GameScreen.Cutscene && Game.Cutscenes != null && Game.Cutscenes.LineVersion != _builtLine) Refresh();
            TickNotice();
            if (_adCountdown != null) _adCountdown.text = Mathf.CeilToInt(Game.Ads.Remaining).ToString();
        }

        /// <summary>
        /// Coluna central: em retrato ocupa a largura toda; em paisagem (editor) vira uma faixa de 1080 no meio.
        /// Respeita a área segura (entalhe/notch e barra de gestos).
        /// </summary>
        void UpdateLayout()
        {
            int sw = CaptureSize?.x ?? Screen.width, sh = CaptureSize?.y ?? Screen.height;
            bool landscape = sw > sh;
            _scaler.matchWidthOrHeight = landscape ? 1f : 0f;
            var size = _canvasRt.rect.size;
            if (size.x <= 0f || sw <= 0 || sh <= 0) return;

            var safe = CaptureSize.HasValue ? new Rect(0f, 0f, sw, sh) : Screen.safeArea;
            float sx = size.x / sw, sy = size.y / sh;
            float left = safe.xMin * sx, right = (sw - safe.xMax) * sx;
            float bottom = safe.yMin * sy, top = (sh - safe.yMax) * sy;
            float width = Mathf.Min(1080f, size.x - left - right);

            _column.anchorMin = new Vector2(0.5f, 0f);
            _column.anchorMax = new Vector2(0.5f, 1f);
            _column.pivot = new Vector2(0.5f, 0.5f);
            _column.sizeDelta = new Vector2(width, -(top + bottom));
            _column.anchoredPosition = new Vector2((left - right) * 0.5f, (bottom - top) * 0.5f);
        }

        void Rebuild()
        {
            _dirty = false;
            _builtVersion = Game.ScreenVersion;
            _builtAd = Game.Ads.Showing;
            var m = Game.Moment;
            _builtPhase = m.Phase;
            _builtCelebrating = m.Celebrating;
            _builtCanUndo = m.CanUndo;
            ClearMomentRefs();
            _adCountdown = null;
            _trainTimer = null;

            if (_worldLayer != null) Core.Obj.Kill(_worldLayer.gameObject);
            _worldLayer = null;
            for (int i = _column.childCount - 1; i >= 0; i--)
            {
                var c = _column.GetChild(i).gameObject;
                c.SetActive(false);
                Core.Obj.Kill(c);
            }

            switch (Game.CurrentScreen)
            {
                case GameScreen.Title: BuildTitle(); break;
                case GameScreen.PreMatch: BuildMainMenu(); break;
                case GameScreen.Interlude: BuildInterlude(); break;
                case GameScreen.Moment: BuildMoment(); break;
                case GameScreen.PostMatch: BuildPostMatch(); break;
                case GameScreen.Clubs: BuildClubs(); break;
                case GameScreen.CareerCreate: BuildCareerCreate(); break;
                case GameScreen.CareerHub: BuildCareerHub(); break;
                case GameScreen.CareerTable: BuildCareerTable(); break;
                case GameScreen.SeasonEnd: BuildSeasonEnd(); break;
                case GameScreen.TrialIntro: BuildTrialIntro(); break;
                case GameScreen.TrialOffers: BuildTrialOffers(); break;
                case GameScreen.Locker: BuildLocker(); break;
                case GameScreen.Training: BuildTraining(); break;
                case GameScreen.Cutscene: BuildCutscene(); break;
                case GameScreen.CareerStats: BuildCareerStats(); break;
                case GameScreen.Newspaper: BuildNewspaper(); break;
            }
            if (Game.Ads.Showing) BuildAd();
        }

        /// <summary>Abre um painel sobreposto (usado pelas prévias do editor): "opcoes" ou "jogador".</summary>
        public void OpenPanel(string panel)
        {
            _showOptions = panel == "opcoes";
            _showPlayer = panel == "jogador";
            _showKits = panel == "uniformes";
            Refresh();
        }

        /// <summary>Atualiza as partes vivas (posições projetadas do 3D etc.) sem esperar o próximo quadro.</summary>
        public void TickForPreview()
        {
            if (Game.CurrentScreen == GameScreen.Moment) TickMoment();
        }

        /// <summary>Prévias do editor: escolhe a aba do vestiário.</summary>
        public void SetLockerTab(int tab)
        {
            _lockerTab = tab;
            Refresh();
        }

        /// <summary>Monta a tela agora (usado pelas prévias geradas no editor).</summary>
        public void ForceRebuild()
        {
            UpdateLayout();
            Rebuild();
            Canvas.ForceUpdateCanvases();
        }

        RectTransform Screen0(string name)
        {
            var rt = UiKit.Node(name, _column);
            rt.Stretch();
            return rt;
        }

        // ======================= Peças comuns =======================

        /// <summary>Placar compacto: casa | gols x gols | fora.</summary>
        RectTransform Scoreboard(Transform parent, MatchState s, out Text score)
        {
            var p = UiKit.Panel(parent);
            var home = UiKit.Text(p, s.homeName.ToUpperInvariant(), 36, Color.white, TextAnchor.MiddleRight, FontStyle.Bold);
            home.rectTransform.Span(0f, 0.38f, 20f, 10f);
            FitText(home, 22);
            var box = UiKit.Image(p, UiKit.RoundFlat, new Color(1f, 1f, 1f, 0.95f), "Gols");
            box.rectTransform.Span(0.38f, 0.62f, 6f, 6f);
            box.rectTransform.offsetMin = new Vector2(6f, 12f);
            box.rectTransform.offsetMax = new Vector2(-6f, -12f);
            score = UiKit.Text(box.transform, $"{s.goalsFor}  x  {s.goalsAgainst}", 58, UiKit.Ink, TextAnchor.MiddleCenter, FontStyle.Bold, false);
            score.rectTransform.Stretch();
            var away = UiKit.Text(p, s.awayName.ToUpperInvariant(), 36, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            away.rectTransform.Span(0.62f, 1f, 10f, 20f);
            FitText(away, 22);
            return (RectTransform)p.parent;
        }

        static void FitText(Text t, int min)
        {
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = min;
            t.resizeTextMaxSize = t.fontSize;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
        }

        /// <summary>Janela modal: escurece o fundo, painel central com faixa de título e devolve o painel.</summary>
        RectTransform Modal(RectTransform root, float height, string title = null)
        {
            var dim = UiKit.Image(root, null, new Color(0f, 0.02f, 0.1f, 0.78f), "Escurecer");
            dim.rectTransform.Stretch(-400f, -600f, -400f, -600f);
            dim.raycastTarget = true;
            var p = UiKit.Panel(root);
            ((RectTransform)p.parent).At(new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(1010f, height));
            if (title != null)
            {
                var r = UiKit.Ribbon(p.parent, title);
                r.At(new Vector2(0.5f, 1f), new Vector2(0f, 50f), new Vector2(620f, 120f));
            }
            return p;
        }

        // ======================= Formatação =======================

        static string F1(float v) => v.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',');
        static string Signed(float v) => (v >= 0f ? "+" : "") + v.ToString("0", CultureInfo.InvariantCulture);

        static string Money(int v)
        {
            if (v >= 1_000_000) return "R$ " + (v / 1_000_000f).ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',') + " mi";
            if (v >= 1_000) return "R$ " + (v / 1_000f).ToString("0", CultureInfo.InvariantCulture) + " mil";
            return "R$ " + v;
        }

        static Color RatingColor(float r) =>
            r >= 7f ? new Color(0.3f, 0.85f, 0.35f) : r >= 6f ? new Color(1f, 0.75f, 0.1f) : new Color(0.95f, 0.3f, 0.25f);
    }
}
