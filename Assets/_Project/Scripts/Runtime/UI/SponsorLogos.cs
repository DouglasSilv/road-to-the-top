using System.Collections.Generic;
using RumoAoTopo.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RumoAoTopo.UI
{
    /// <summary>
    /// Patrocinadores fictícios das camisas: cada logo (ícone + nome na fonte do jogo + faixa colorida) é desenhado uma
    /// vez com uma câmera fora de vista e vira textura. Versão clara (camisa escura) e escura (camisa clara).
    /// </summary>
    public static class SponsorLogos
    {
        public struct Sponsor
        {
            public string name, icon;
            public Color color;
            public Sponsor(string name, string icon, Color color) { this.name = name; this.icon = icon; this.color = color; }
        }

        public static readonly Sponsor[] All =
        {
            new Sponsor("Pipoca Já", "star", new Color(1f, 0.78f, 0.15f)),
            new Sponsor("Guaraná Bolha", "bolt", new Color(0.2f, 0.8f, 0.35f)),
            new Sponsor("Banco Bola", "coin", new Color(1f, 0.6f, 0.1f)),
            new Sponsor("Zap Frete", "bolt", new Color(0.25f, 0.65f, 1f)),
            new Sponsor("Café Golaço", "heart", new Color(0.72f, 0.42f, 0.22f)),
            new Sponsor("Kiko Cel", "tv", new Color(0.55f, 0.35f, 1f)),
            new Sponsor("Mega Pão", "plus", new Color(1f, 0.45f, 0.2f)),
            new Sponsor("Turbo Pneus", "gear", new Color(0.9f, 0.2f, 0.25f)),
            new Sponsor("Sabor da Vila", "heart", new Color(1f, 0.35f, 0.55f)),
            new Sponsor("Estrela Seguros", "star", new Color(0.2f, 0.45f, 0.95f)),
            new Sponsor("Aero Tchê", "back", new Color(0.3f, 0.85f, 0.85f)),
            new Sponsor("Bem Bom", "heart", new Color(0.95f, 0.3f, 0.3f)),
        };

        const int W = 384, H = 128;
        const int Layer = 31;
        static readonly Dictionary<int, Texture2D> Cache = new Dictionary<int, Texture2D>();

        /// <summary>Patrocinador estável para um uniforme/clube (mesmo id = mesmo patrocinador).</summary>
        public static int IndexFor(string key)
        {
            uint h = 2166136261;
            foreach (char c in key ?? "") h = (h ^ c) * 16777619;
            return (int)(h % (uint)All.Length);
        }

        /// <summary>Logo pronto (texto escuro em faixas claras, branco nas escuras).</summary>
        public static Texture2D Get(int index)
        {
            var c = All[index].color;
            return Get(index, c.r * 0.3f + c.g * 0.59f + c.b * 0.11f > 0.62f);
        }

        public static Texture2D Get(int index, bool darkText)
        {
            int key = index * 2 + (darkText ? 1 : 0);
            if (Cache.TryGetValue(key, out var t) && t != null) return t;
            t = Render(All[index], darkText);
            Cache[key] = t;
            return t;
        }

        static Texture2D Render(Sponsor s, bool darkText)
        {
            var root = new GameObject("LogoPatrocinio");
            root.transform.position = new Vector3(0f, -2000f, 0f);
            var camGo = new GameObject("Camera");
            camGo.transform.SetParent(root.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 1f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.cullingMask = 1 << Layer;
            cam.enabled = false;
            var rt = RenderTexture.GetTemporary(W, H, 16, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;

            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            canvasGo.layer = Layer;
            canvasGo.transform.SetParent(root.transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            var rootRt = (RectTransform)canvasGo.transform;

            var ink = darkText ? new Color(0.08f, 0.08f, 0.14f) : Color.white;
            // faixa de fundo arredondada na cor da marca + ícone num círculo + nome
            var band = UiKit.Image(rootRt, UiKit.RoundFlat, s.color, "Faixa");
            band.rectTransform.Stretch(4f, 22f, 4f, 22f);
            band.pixelsPerUnitMultiplier = 1.4f;
            var circle = UiKit.Image(rootRt, UiKit.Circle, Color.white, "Circulo");
            circle.rectTransform.At(new Vector2(0f, 0.5f), new Vector2(2f, 0f), new Vector2(122f, 122f));
            var ring = UiKit.Image(circle.transform, UiKit.Circle, s.color, "Anel");
            ring.rectTransform.Stretch(7f, 7f, 7f, 7f);
            var icon = UiKit.Image(ring.transform, Icons.Get(s.icon), Color.white, "Icone");
            icon.preserveAspect = true;
            icon.rectTransform.Stretch(12f, 12f, 12f, 12f);
            var text = UiKit.Text(band.transform, s.name.ToUpperInvariant(), 64, ink, TextAnchor.MiddleCenter, FontStyle.Bold, false);
            text.rectTransform.Stretch(120f, 0f, 10f, 4f);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 20;
            text.resizeTextMaxSize = 64;
            var sh = text.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, darkText ? 0.15f : 0.4f);
            sh.effectDistance = new Vector2(0f, -4f);
            foreach (var tr in root.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = Layer;

            Canvas.ForceUpdateCanvases();
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Patrocinio_" + s.name };
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply(true, false);
            RenderTexture.active = prev;
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            Obj.Kill(root);
            return tex;
        }
    }
}
