using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace RumoAoTopo.UI
{
    /// <summary>
    /// Tela de carregamento: imagem fixa (renderizada pelo próprio jogo, em Resources/RumoAoTopo/Loading/loading),
    /// título e barra de progresso. Fica por cima de tudo e some com um esmaecimento.
    /// </summary>
    public sealed class LoadingScreen : MonoBehaviour
    {
        RectTransform _fill;
        Text _label, _percent;
        CanvasGroup _group;
        float _shownAt, _progress, _shown;
        /// <summary>Tempo mínimo na tela (a barra enche ao longo dele, mesmo que o mundo monte antes).</summary>
        public const float MinSeconds = 3f;

        public static LoadingScreen Show(Camera captureCamera = null)
        {
            var go = new GameObject("Carregamento", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            go.layer = 5; // UI
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = captureCamera != null ? RenderMode.ScreenSpaceCamera : RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = captureCamera;
            canvas.planeDistance = 0.31f;
            canvas.sortingOrder = 1000;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = Screen.width > Screen.height ? 1f : 0f;
            var ls = go.AddComponent<LoadingScreen>();
            ls._group = go.GetComponent<CanvasGroup>();
            ls._shownAt = Time.realtimeSinceStartup;
            var root = (RectTransform)go.transform;

            var bg = UiKit.Image(root, null, new Color(0.03f, 0.03f, 0.1f), "Fundo");
            bg.rectTransform.Stretch();
            bg.raycastTarget = true;
            var tex = Resources.Load<Texture2D>("RumoAoTopo/Loading/loading");
            if (tex != null)
            {
                var img = UiKit.Raw(root, tex, "Arte");
                img.rectTransform.Stretch();
                var fit = img.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = tex.width / (float)tex.height;
            }
            UiKit.Shade(root, true, 0.6f).rectTransform.Top(0f, 520f);     // escuro no topo, some para baixo
            UiKit.Shade(root, false, 0.8f).rectTransform.Bottom(0f, 560f); // escuro embaixo, some para cima
            UiKit.Title(root, "RUMO AO TOPO", 128).rectTransform.Top(150f, 190f, 20f, 20f);
            UiKit.Text(root, "DA VÁRZEA À SELEÇÃO", 40, Color.white).rectTransform.Top(330f, 60f);

            // "CARREGANDO..." + porcentagem + barra no estilo do jogo (contorno de tinta, fundo creme, progresso amarelo)
            ls._label = UiKit.Title(root, "CARREGANDO", 64, Color.white);
            ls._label.alignment = TextAnchor.MiddleLeft;
            ls._label.rectTransform.Bottom(236f, 90f, 120f, 300f);
            ls._percent = UiKit.Title(root, "0%", 64, UiKit.Yellow);
            ls._percent.alignment = TextAnchor.MiddleRight;
            ls._percent.rectTransform.Bottom(236f, 90f, 600f, 120f);
            var bar = UiKit.Image(root, UiKit.RoundFlat, UiKit.Ink, "Barra");
            bar.rectTransform.Bottom(160f, 64f, 110f, 110f);
            bar.pixelsPerUnitMultiplier = 2f;
            var bs = bar.gameObject.AddComponent<Shadow>();
            bs.effectColor = UiKit.Ink;
            bs.effectDistance = new Vector2(6f, -8f);
            var track = UiKit.Image(bar.transform, UiKit.RoundFlat, UiKit.Cream, "Trilho");
            track.rectTransform.Stretch(UiKit.Line, UiKit.Line, UiKit.Line, UiKit.Line);
            track.pixelsPerUnitMultiplier = 2f;
            var fill = UiKit.Image(track.transform, UiKit.RoundFlat, UiKit.Yellow, "Progresso");
            fill.pixelsPerUnitMultiplier = 2f;
            ls._fill = fill.rectTransform;
            ls._fill.anchorMin = Vector2.zero;
            ls._fill.anchorMax = new Vector2(0.05f, 1f);
            ls._fill.offsetMin = new Vector2(3f, 3f);
            ls._fill.offsetMax = new Vector2(-3f, -3f);
            UiKit.Mascot(root, "grita", "Aquecendo... já já é a boa!", 140f, 500f).At(new Vector2(0f, 0f), new Vector2(110f, 340f), new Vector2(140f, 140f));
            return ls;
        }

        public void SetProgress(float p) => _progress = Mathf.Clamp01(p);

        /// <summary>Prévias: mostra um progresso fixo sem esperar quadros.</summary>
        public void ShowNow(float p)
        {
            _progress = _shown = Mathf.Clamp01(p);
            Refresh();
        }

        void Update()
        {
            float cap = Mathf.Clamp01((Time.realtimeSinceStartup - _shownAt) / MinSeconds);
            _shown = Mathf.MoveTowards(_shown, Mathf.Min(_progress, cap), Time.unscaledDeltaTime * 1.5f);
            Refresh();
        }

        void Refresh()
        {
            if (_fill != null) _fill.anchorMax = new Vector2(Mathf.Max(0.05f, _shown), 1f);
            if (_percent != null) _percent.text = Mathf.RoundToInt(_shown * 100f) + "%";
            if (_label != null) _label.text = L.T("CARREGANDO") + new string('.', 1 + (int)(Time.realtimeSinceStartup * 3f) % 3);
        }

        /// <summary>Espera um tempo mínimo de exibição e some com esmaecimento.</summary>
        public IEnumerator Hide(float minSeconds)
        {
            minSeconds = Mathf.Max(minSeconds, MinSeconds);
            while (Time.realtimeSinceStartup - _shownAt < minSeconds || _shown < 0.99f) yield return null;
            for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime)
            {
                _group.alpha = 1f - t / 0.4f;
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
