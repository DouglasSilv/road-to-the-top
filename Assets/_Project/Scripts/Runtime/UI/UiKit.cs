using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RumoAoTopo.UI
{
    public enum Btn { Yellow, Blue, Green, Red, Dark, White, Purple, Orange }

    /// <summary>
    /// Kit de interface montado por código (uGUI) no estilo de jogos casuais de celular: fonte Lilita One, botões com
    /// contorno escuro grosso + "lábio" + brilho, quadrados de ícone, pílulas de moeda, faixas de título e barra de abas.
    /// Unidades de referência: tela retrato 1080 x 1920.
    /// </summary>
    public static class UiKit
    {
        // Identidade "várzea boa": creme, verde-tinta, verde-gramado, amarelo e laranja; contorno escuro com sombra "dura".
        public static readonly Color Cream = Hex(0xF6F8F1);
        public static readonly Color Ink = Hex(0x0C2B21);
        public static readonly Color InkSoft = Hex(0x17402F);
        public static readonly Color Grass = Hex(0x1E9E5A);
        public static readonly Color GrassDark = Hex(0x137A44);
        public static readonly Color Yellow = Hex(0xFFE14A);   // destaque principal
        public static readonly Color Orange = Hex(0xFF7A2F);
        public static readonly Color Navy = Cream;               // superfície padrão dos painéis (creme)
        public static readonly Color NavyLight = Hex(0xE4F2E6);  // creme esverdeado (destaque)
        public static readonly Color Gold = Hex(0xFFC93C);
        public static readonly Color Magenta = Orange;
        public static readonly Color Glass = new Color(1f, 1f, 1f, 0.08f);
        public static readonly Color Green = Hex(0x5BE38D);      // texto verde sobre superfície escura
        public static readonly Color Red = Hex(0xF0524A);
        public static readonly Color Cyan = Hex(0x9BF0B8);       // rótulos sobre superfície escura (menta)
        public static readonly Color Muted = Hex(0xCFE6D6);

        public static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        /// <summary>Contorno e sombra deslocada (em px de referência).</summary>
        public const float Line = 5f;
        static readonly Vector2 HardShadow = new Vector2(7f, -9f);

        /// <summary>Marca uma área como clara ou escura: textos claros dentro de áreas claras viram tinta escura sozinhos.</summary>
        public sealed class Surface : MonoBehaviour { public bool light; }

        static void Mark(Component c, bool light) => (c.GetComponent<Surface>() ?? c.gameObject.AddComponent<Surface>()).light = light;

        static bool IsLight(Color c) => c.a > 0.5f && c.r * 0.3f + c.g * 0.59f + c.b * 0.11f > 0.6f;

        static void HardDrop(Graphic g, float scale = 1f)
        {
            var sh = g.gameObject.AddComponent<Shadow>();
            sh.effectColor = Ink;
            sh.effectDistance = HardShadow * scale;
            sh.useGraphicAlpha = true;
        }

        static Font _font;
        static bool _gameFont;
        static Sprite _round, _roundFlat, _circle, _vgrad, _stripes, _gloss;

        /// <summary>Lilita One (OFL, Resources/RumoAoTopo/Fonts); reserva: fonte padrão do Unity.</summary>
        public static Font Font
        {
            get
            {
                if (_font != null) return _font;
                _font = Resources.Load<Font>("RumoAoTopo/Fonts/LilitaOne-Regular");
                _gameFont = _font != null;
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        public static Sprite Round => _round != null ? _round : (_round = MakeRound(128, 40, true));
        public static Sprite RoundFlat => _roundFlat != null ? _roundFlat : (_roundFlat = MakeRound(128, 40, false));
        public static Sprite Circle => _circle != null ? _circle : (_circle = MakeRound(128, 64, false, false));
        static Sprite _ringSprite;
        /// <summary>Anel (só o contorno, espessura ~9% do raio), suavizado.</summary>
        public static Sprite RingSprite
        {
            get
            {
                if (_ringSprite != null) return _ringSprite;
                const int n = 128;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x + 0.5f - n * 0.5f, dy = y + 0.5f - n * 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(d - n * 0.44f) + n * 0.04f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
                tex.SetPixels32(px);
                tex.Apply();
                return _ringSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            }
        }
        public static Sprite VGradient => _vgrad != null ? _vgrad : (_vgrad = MakeVGradient());
        public static Sprite Star => Icons.Get("star");
        public static Sprite Gloss => _gloss != null ? _gloss : (_gloss = MakeGloss());
        public static Sprite Stripes => _stripes != null ? _stripes : (_stripes = MakeStripes());

        // ======================= Sprites =======================

        static Sprite MakeRound(int s, int r, bool gradient, bool sliced = true)
        {
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, r, s - r), cy = Mathf.Clamp(y + 0.5f, r, s - r);
                float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                float a = Mathf.Clamp01(r - d + 0.5f);
                float v = gradient ? Mathf.Lerp(0.8f, 1f, y / (float)(s - 1)) : 1f;
                byte b = (byte)(v * 255f);
                px[y * s + x] = new Color32(b, b, b, (byte)(a * 255f));
            }
            t.SetPixels32(px);
            t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                sliced ? new Vector4(r, r, r, r) : Vector4.zero);
        }

        /// <summary>Faixa de brilho arredondada (metade de cima dos botões).</summary>
        static Sprite MakeGloss()
        {
            const int s = 128, r = 36;
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, r, s - r), cy = Mathf.Clamp(y + 0.5f, r, s - r);
                float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                float a = Mathf.Clamp01(r - d + 0.5f) * Mathf.Lerp(0.15f, 0.45f, y / (float)(s - 1));
                px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            t.SetPixels32(px);
            t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        }

        static Sprite MakeVGradient()
        {
            var t = new Texture2D(4, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[4 * 64];
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 4; x++)
                px[y * 4 + x] = new Color32(255, 255, 255, (byte)(255 * (1f - y / 63f)));
            t.SetPixels32(px);
            t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, 4, 64), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Listras diagonais suaves (fundo dos menus), para usar em modo "Tiled".</summary>
        static Sprite MakeStripes()
        {
            const int s = 64;
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float k = Mathf.Repeat(x + y, s) / s;
                float a = Mathf.Clamp01(Mathf.Abs(k - 0.5f) * 8f - 1.6f);
                px[y * s + x] = new Color32(255, 255, 255, (byte)(255 * a));
            }
            t.SetPixels32(px);
            t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        }

        // ======================= Layout =======================

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Preenche o pai com margens (esquerda, topo, direita, base).</summary>
        public static RectTransform Stretch(this RectTransform rt, float l = 0, float t = 0, float r = 0, float b = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        /// <summary>Faixa horizontal presa ao topo do pai: começa <paramref name="y"/> abaixo do topo, altura <paramref name="h"/>.</summary>
        public static RectTransform Top(this RectTransform rt, float y, float h, float l = 0, float r = 0)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(l, -y - h);
            rt.offsetMax = new Vector2(-r, -y);
            return rt;
        }

        /// <summary>Faixa horizontal presa à base do pai.</summary>
        public static RectTransform Bottom(this RectTransform rt, float y, float h, float l = 0, float r = 0)
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(l, y);
            rt.offsetMax = new Vector2(-r, y + h);
            return rt;
        }

        /// <summary>Retângulo de tamanho fixo num ponto de ancoragem (0..1) do pai, deslocado por <paramref name="pos"/>.</summary>
        public static RectTransform At(this RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Coluna i de n (fatia horizontal do pai), com espaçamento.</summary>
        public static RectTransform Column(this RectTransform rt, int i, int n, float gap = 0f)
        {
            rt.anchorMin = new Vector2(i / (float)n, 0f);
            rt.anchorMax = new Vector2((i + 1) / (float)n, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(i == 0 ? 0f : gap * 0.5f, 0f);
            rt.offsetMax = new Vector2(i == n - 1 ? 0f : -gap * 0.5f, 0f);
            return rt;
        }

        /// <summary>Fatia horizontal com frações [x0, x1] do pai.</summary>
        public static RectTransform Span(this RectTransform rt, float x0, float x1, float gapL = 0f, float gapR = 0f)
        {
            rt.anchorMin = new Vector2(x0, 0f);
            rt.anchorMax = new Vector2(x1, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(gapL, 0f);
            rt.offsetMax = new Vector2(-gapR, 0f);
            return rt;
        }

        // ======================= Elementos básicos =======================

        public static Image Image(Transform parent, Sprite sprite, Color color, string name = "Imagem")
        {
            var rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sprite != null && sprite.border != Vector4.zero) img.type = UnityEngine.UI.Image.Type.Sliced;
            // todo fundo sólido vira uma "superfície": o texto dentro dele escolhe a cor certa sozinho
            if (color.a > 0.9f && (sprite == null || sprite == RoundFlat || sprite == Round || sprite == Circle)) Mark(img, IsLight(color));
            return img;
        }

        public static Image Icon(Transform parent, string icon, float size, Vector2 anchor, Vector2 pos)
        {
            var img = Image(parent, Icons.Get(icon), Color.white, "Icone_" + icon);
            img.preserveAspect = true;
            img.rectTransform.At(anchor, pos, new Vector2(size, size));
            return img;
        }

        public static RawImage Raw(Transform parent, Texture tex, string name = "Imagem")
        {
            var rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<RawImage>();
            img.texture = tex;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Fundo de menu: verde-gramado com faixas de corte diagonais e degradê (cobre além da área segura).</summary>
        public static void Backdrop(Transform parent, Color? color = null)
        {
            var bg = Image(parent, null, color ?? Grass, "FundoMenu");
            bg.rectTransform.Stretch(-400f, -600f, -400f, -600f);
            bg.raycastTarget = true;
            Mark(bg, false);
            var st = Image(bg.transform, Stripes, new Color(1f, 1f, 1f, 0.1f), "Listras");
            st.type = UnityEngine.UI.Image.Type.Tiled;
            st.pixelsPerUnitMultiplier = 0.5f;
            st.rectTransform.Stretch();
            var top = Image(bg.transform, VGradient, new Color(Ink.r, Ink.g, Ink.b, 0.35f), "Escuro");
            top.rectTransform.Stretch(0f, 0f, 0f, 0f);
            top.rectTransform.anchorMin = new Vector2(0f, 0.65f);
            top.rectTransform.localScale = new Vector3(1f, -1f, 1f);
            var bottom = Image(bg.transform, VGradient, new Color(Ink.r, Ink.g, Ink.b, 0.45f), "Escuro");
            bottom.rectTransform.Stretch();
            bottom.rectTransform.anchorMax = new Vector2(1f, 0.35f);
        }

        /// <summary>Cartão: contorno de tinta, sombra deslocada "dura" e face creme (ou a cor dada).</summary>
        public static RectTransform Panel(Transform parent, Color? color = null, string name = "Painel")
        {
            var c = color ?? Navy;
            c.a = 1f;
            var outline = Image(parent, RoundFlat, Ink, name);
            HardDrop(outline);
            var face = Image(outline.transform, RoundFlat, c, "Face");
            face.rectTransform.Stretch(Line, Line, Line, Line);
            Mark(face, IsLight(c));
            return face.rectTransform;
        }

        public static Text Text(Transform parent, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter,
            FontStyle style = FontStyle.Bold, bool outline = true, string name = "Texto")
        {
            var rt = Node(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = L.T(text); // idioma escolhido nas opções

            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = _gameFont ? FontStyle.Normal : style; // a Lilita já é "gorda"; negrito/itálico sintéticos pioram
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            // em áreas claras: texto claro vira tinta, rótulos viram verde/laranja e não há contorno
            var surf = rt.GetComponentInParent<Surface>();
            bool light = surf != null && surf.light;
            if (light)
            {
                if (Same(color, Color.white) || Same(color, Muted)) t.color = Same(color, Muted) ? new Color(Ink.r, Ink.g, Ink.b, 0.7f) : Ink;
                else if (Same(color, Cyan) || Same(color, Green)) t.color = GrassDark;
                else if (Same(color, Yellow) || Same(color, Gold)) t.color = Hex(0xE0601A);
            }
            if (outline && !light) AddStroke(t.gameObject, Mathf.Clamp(size * 0.06f, 2f, 4f), 0.9f);
            return t;
        }

        static bool Same(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.02f && a.a > 0.5f;

        /// <summary>Contorno escuro ao redor do texto (4 direções) + sombra embaixo.</summary>
        static void AddStroke(GameObject go, float w, float alpha)
        {
            var c = new Color(Ink.r, Ink.g, Ink.b, alpha);
            var o1 = go.AddComponent<Outline>();
            o1.effectColor = c;
            o1.effectDistance = new Vector2(w, -w);
            var o2 = go.AddComponent<Outline>();
            o2.effectColor = c;
            o2.effectDistance = new Vector2(-w, w);
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0.6f);
            sh.effectDistance = new Vector2(0f, -w * 2f);
        }

        /// <summary>Título grande com contorno grosso (estilo jogo casual).</summary>
        public static Text Title(Transform parent, string text, int size, Color? color = null)
        {
            var t = Text(parent, text, size, color ?? Yellow, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic, false, "Titulo");
            t.color = color ?? Yellow; // título "adesivo": mantém a cor, contorno de tinta grosso
            AddStroke(t.gameObject, Mathf.Clamp(size * 0.055f, 3f, 7f), 1f);
            return t;
        }

        static void Palette(Btn s, out Color face, out Color lip)
        {
            switch (s)
            {
                case Btn.Yellow: face = Yellow; lip = Hex(0xE8C22A); break;
                case Btn.Green: face = Grass; lip = GrassDark; break;
                case Btn.Red: face = Red; lip = Hex(0xC23A33); break;
                case Btn.Dark: face = Hex(0xFFFFFF); lip = Hex(0xDDE6DA); break;     // botão neutro: branco com tinta
                case Btn.White: face = Hex(0xFFFFFF); lip = Hex(0xDDE6DA); break;
                case Btn.Purple: face = Grass; lip = GrassDark; break;
                case Btn.Orange: face = Orange; lip = Hex(0xD95A15); break;
                default: face = Hex(0x3FB4F0); lip = Hex(0x2490C8); break;          // azul céu
            }
        }

        /// <summary>Botão "de jogo": contorno escuro, lábio inferior, face em degradê e brilho; afunda quando tocado.</summary>
        public static Button Button(Transform parent, string label, Btn style, Action onClick, int fontSize = 50, string name = "Botao")
        {
            var face = ButtonBase(parent, style, onClick, name, out var b);
            bool darkText = style == Btn.White || style == Btn.Yellow || style == Btn.Dark;
            var textC = darkText ? Ink : Color.white;
            var t = Text(face, label, fontSize, textC, TextAnchor.MiddleCenter, FontStyle.Bold, !darkText);
            t.rectTransform.Stretch(18f, 4f, 18f, 8f);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 18;
            t.resizeTextMaxSize = fontSize;
            return b;
        }

        /// <summary>Estrutura comum de botão; devolve a face (para colocar texto/ícone).</summary>
        public static RectTransform ButtonBase(Transform parent, Btn style, Action onClick, string name, out Button button)
        {
            Palette(style, out var faceC, out var lipC);
            var outline = Image(parent, RoundFlat, Ink, name);
            outline.raycastTarget = true;
            HardDrop(outline, 0.75f);
            var lip = Image(outline.transform, RoundFlat, lipC, "Labio");
            lip.rectTransform.Stretch(Line, Line, Line, Line);
            var face = Image(outline.transform, RoundFlat, faceC, "Face");
            face.rectTransform.Stretch(Line, Line, Line, Line + 6f);
            Mark(face, style == Btn.Yellow || style == Btn.White || style == Btn.Dark);

            button = outline.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            var cb = button.colors;
            cb.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            cb.highlightedColor = Color.white;
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.55f, 0.55f, 0.6f, 0.8f);
            button.colors = cb;
            if (onClick != null) button.onClick.AddListener(() => onClick());
            var sink = outline.gameObject.AddComponent<PressSink>();
            sink.Face = face.rectTransform;
            return face.rectTransform;
        }

        /// <summary>Quadrado colorido com ícone grande e legenda embaixo (atalhos laterais da tela inicial).</summary>
        public static Button IconTile(Transform parent, string icon, string label, Btn style, Action onClick)
        {
            var face = ButtonBase(parent, style, onClick, "Atalho_" + icon, out var b);
            var img = Image(face, Icons.Get(icon), Color.white, "Icone");
            img.preserveAspect = true;
            img.rectTransform.Stretch(14f, 8f, 14f, 30f);
            var t = Text(b.transform, label, 30, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true, "Legenda");
            t.color = Color.white;
            t.rectTransform.Bottom(-34f, 50f, -20f, -20f);
            return b;
        }

        /// <summary>Pílula de moeda/recurso: barra escura com ícone sobreposto à esquerda (barra superior).</summary>
        public static Text Currency(Transform parent, string icon, string value, Color? barColor = null)
        {
            var row = Node("Recurso_" + icon, parent);
            var bar = Image(row, RoundFlat, Ink, "Barra");
            bar.rectTransform.Stretch(34f, 12f, 0f, 12f);
            Mark(bar, false);
            var inner = Image(bar.transform, RoundFlat, barColor ?? InkSoft, "Fundo");
            inner.rectTransform.Stretch(4f, 4f, 4f, 4f);
            var t = Text(bar.transform, value, 36, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            t.rectTransform.Stretch(44f, 0f, 10f, 2f);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 18;
            t.resizeTextMaxSize = 36;
            var ic = Image(row, Icons.Get(icon), Color.white, "Icone");
            ic.preserveAspect = true;
            ic.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            ic.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            ic.rectTransform.pivot = new Vector2(0f, 0.5f);
            ic.rectTransform.anchoredPosition = new Vector2(0f, 0f);
            ic.rectTransform.sizeDelta = new Vector2(86f, 86f);
            return t;
        }

        /// <summary>Caixa de estatística: rótulo ciano em cima, valor branco numa caixa escura.</summary>
        public static Text StatBox(Transform parent, string label, string value, bool star = false)
        {
            var l = Text(parent, label, 40, Cyan, TextAnchor.UpperCenter, FontStyle.Bold, true, "Rotulo");
            l.rectTransform.Top(0f, 52f, -30f, -30f);
            var box = Image(parent, RoundFlat, Ink, "Caixa");
            box.rectTransform.Top(54f, 92f, 20f, 20f);
            HardDrop(box, 0.6f);
            Mark(box, false);
            var inner = Image(box.transform, RoundFlat, InkSoft, "Fundo");
            inner.rectTransform.Stretch(4f, 4f, 4f, 4f);
            var v = Text(box.transform, value, 48, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true, "Valor");
            v.rectTransform.Stretch(6f, 0f, 6f, 4f);
            if (star)
            {
                var s = Image(box.transform, Star, Color.white, "Estrela");
                s.rectTransform.At(new Vector2(1f, 1f), new Vector2(18f, 18f), new Vector2(48f, 48f));
            }
            return v;
        }

        /// <summary>Faixa de título (fita laranja com pontas), como "OFERTAS DO DIA".</summary>
        public static RectTransform Ribbon(Transform parent, string text, Btn style = Btn.Orange)
        {
            Palette(style, out var faceC, out var lipC);
            var root = Node("Faixa", parent);
            var outline = Image(root, RoundFlat, Ink, "Contorno");
            outline.rectTransform.Stretch();
            outline.pixelsPerUnitMultiplier = 2f;
            HardDrop(outline);
            Mark(outline, false);
            var lip = Image(outline.transform, RoundFlat, lipC, "Labio");
            lip.rectTransform.Stretch(5f, 5f, 5f, 5f);
            lip.pixelsPerUnitMultiplier = 2f;
            var face = Image(outline.transform, RoundFlat, faceC, "Face");
            face.rectTransform.Stretch(5f, 5f, 5f, 11f);
            face.pixelsPerUnitMultiplier = 2f;
            var t = Text(face.transform, text, 50, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            t.rectTransform.Stretch(30f, 0f, 30f, 4f);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 20;
            t.resizeTextMaxSize = 50;
            root.localRotation = Quaternion.Euler(0f, 0f, 1.5f);
            return root;
        }

        /// <summary>Chip simples (compatibilidade): pílula escura com bolinha colorida e texto.</summary>
        public static Text Chip(Transform parent, string icon, Color iconColor, string text, string name = "Chip")
        {
            var bg = Image(parent, RoundFlat, Ink, name);
            Mark(bg, false);
            var inner = Image(bg.transform, RoundFlat, InkSoft, "Fundo");
            inner.rectTransform.Stretch(4f, 4f, 4f, 4f);
            var ic = Image(bg.transform, Circle, iconColor, "Icone");
            ic.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            ic.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            ic.rectTransform.pivot = new Vector2(0f, 0.5f);
            ic.rectTransform.anchoredPosition = new Vector2(10f, 0f);
            ic.rectTransform.sizeDelta = new Vector2(46f, 46f);
            var it = Text(ic.transform, icon, 28, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            it.rectTransform.Stretch();
            var t = Text(bg.transform, text, 34, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold, true);
            t.rectTransform.Stretch(68f, 0f, 14f, 0f);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 16;
            t.resizeTextMaxSize = 34;
            return t;
        }

        /// <summary>Fileira de estrelas (força do time), preenchidas até <paramref name="filled"/>.</summary>
        public static RectTransform Stars(Transform parent, int filled, int total = 5, float size = 40f)
        {
            var row = Node("Estrelas", parent);
            for (int i = 0; i < total; i++)
            {
                var s = Image(row, Star, i < filled ? Color.white : new Color(0.25f, 0.3f, 0.5f, 0.9f), "Estrela");
                s.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2((i - (total - 1) * 0.5f) * size * 1.02f, 0f), new Vector2(size * 1.15f, size * 1.15f));
            }
            return row;
        }

        /// <summary>Barra horizontal de atributo (0–99).</summary>
        public static void Bar(Transform parent, string label, int value, Color color)
        {
            var row = Node("Barra", parent);
            row.Stretch();
            var l = Text(row, label, 34, Muted, TextAnchor.MiddleLeft, FontStyle.Bold, true);
            l.rectTransform.Span(0f, 0.36f);
            var bg = Image(row, RoundFlat, Ink, "Fundo");
            bg.rectTransform.Span(0.36f, 0.86f);
            bg.rectTransform.offsetMin = new Vector2(0f, 10f);
            bg.rectTransform.offsetMax = new Vector2(0f, -10f);
            bg.pixelsPerUnitMultiplier = 3f;
            var fill = Image(bg.transform, Round, color, "Valor");
            fill.pixelsPerUnitMultiplier = 3f;
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(value / 99f), 1f);
            fill.rectTransform.offsetMin = new Vector2(4f, 4f);
            fill.rectTransform.offsetMax = new Vector2(-4f, -4f);
            var v = Text(row, value.ToString(), 40, Color.white, TextAnchor.MiddleRight, FontStyle.Bold, true);
            v.rectTransform.Span(0.86f, 1f);
        }

        /// <summary>Barra de abas inferior (Loja, Partidas, Início...). A aba ativa fica roxa e mais alta.</summary>
        public static RectTransform NavBar(Transform parent, (string icon, string label, Action onClick)[] tabs, int selected)
        {
            var bar = Node("Abas", parent);
            for (int i = 0; i < tabs.Length; i++)
            {
                var tab = tabs[i];
                bool on = i == selected;
                var face = ButtonBase(bar, on ? Btn.Purple : Btn.Dark, tab.onClick, "Aba", out var b);
                var rt = (RectTransform)b.transform;
                rt.Column(i, tabs.Length, 14f);
                if (on) rt.offsetMax = new Vector2(rt.offsetMax.x, 26f);
                var ic = Image(face, Icons.Get(tab.icon), Color.white, "Icone");
                ic.preserveAspect = true;
                ic.rectTransform.At(new Vector2(0.5f, 1f), new Vector2(0f, on ? 46f : 30f), new Vector2(on ? 124f : 104f, on ? 124f : 104f));
                var t = Text(face, tab.label, 34, Color.white, TextAnchor.LowerCenter, FontStyle.Bold, true);
                t.rectTransform.Stretch(4f, 0f, 4f, 10f);
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = 16;
                t.resizeTextMaxSize = 34;
            }
            return bar;
        }

        /// <summary>
        /// Barra de navegação flutuante em pílula (moderna): ícones redondos, a aba ativa ganha brilho limão e legenda.
        /// </summary>
        public static RectTransform PillNav(Transform parent, (string icon, string label, Action onClick)[] tabs, int selected)
        {
            var bar = Node("Navegacao", parent);
            var bg = Image(bar, RoundFlat, Ink, "Borda");
            bg.rectTransform.Stretch();
            bg.pixelsPerUnitMultiplier = 0.6f;
            HardDrop(bg);
            var face = Image(bg.transform, RoundFlat, Cream, "Fundo");
            face.rectTransform.Stretch(Line, Line, Line, Line);
            face.pixelsPerUnitMultiplier = 0.6f;
            for (int i = 0; i < tabs.Length; i++)
            {
                var tab = tabs[i];
                bool on = i == selected;
                var cell = Node("Aba", bar);
                cell.Column(i, tabs.Length, 8f);
                var hit = cell.gameObject.AddComponent<Image>();
                hit.color = new Color(0f, 0f, 0f, 0f);
                var b = cell.gameObject.AddComponent<Button>();
                b.targetGraphic = hit;
                if (tab.onClick != null) b.onClick.AddListener(() => tab.onClick());
                if (on)
                {
                    var ring = Image(cell, Circle, Ink, "Contorno");
                    ring.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(118f, 118f));
                    var glow = Image(ring.transform, Circle, Yellow, "Destaque");
                    glow.rectTransform.Stretch(Line, Line, Line, Line);
                }
                var ic = Image(cell, Icons.Get(tab.icon), Color.white, "Icone");
                ic.preserveAspect = true;
                ic.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0f, on ? 16f : 10f), new Vector2(on ? 90f : 84f, on ? 90f : 84f));
                if (!on) ic.color = new Color(1f, 1f, 1f, 0.85f);
                var t = Text(cell, tab.label, 26, Ink, TextAnchor.LowerCenter, FontStyle.Bold, false);
                t.color = on ? Ink : new Color(Ink.r, Ink.g, Ink.b, 0.6f);
                t.rectTransform.Stretch(0f, 0f, 0f, 10f);
            }
            return bar;
        }

        /// <summary>Bolha de "história" (estilo rede social): círculo com anel colorido, ícone e nome embaixo.</summary>
        public static Button Story(Transform parent, string icon, string label, Color ring, bool unread, Action onClick)
        {
            var root = Node("Historia", parent);
            var outer = Image(root, Circle, Ink, "Contorno");
            outer.rectTransform.At(new Vector2(0.5f, 1f), Vector2.zero, new Vector2(136f, 136f));
            HardDrop(outer, 0.6f);
            var ringImg = Image(outer.transform, Circle, unread ? ring : Hex(0xC9D6C8), "Anel");
            ringImg.raycastTarget = true;
            ringImg.rectTransform.Stretch(Line, Line, Line, Line);
            var inner = Image(ringImg.transform, Circle, Cream, "Fundo");
            inner.rectTransform.Stretch(7f, 7f, 7f, 7f);
            var ic = Image(inner.transform, Icons.Get(icon), Color.white, "Icone");
            ic.preserveAspect = true;
            ic.rectTransform.Stretch(18f, 18f, 18f, 18f);
            if (unread)
            {
                var dot = Image(ringImg.transform, Circle, Orange, "Novo");
                dot.rectTransform.At(new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(34f, 34f));
            }
            var t = Text(root, label, 28, Color.white, TextAnchor.UpperCenter, FontStyle.Bold, true);
            t.rectTransform.Top(138f, 40f, -10f, -10f);
            var b = ringImg.gameObject.AddComponent<Button>();
            b.targetGraphic = ringImg;
            if (onClick != null) b.onClick.AddListener(() => onClick());
            return b;
        }

        /// <summary>
        /// Carta de jogador estilo "card" de futebol: cor por nível (bronze &lt; 65, prata 65–74, ouro 75+), overall grande,
        /// posição, bandeira, escudo, nome e 4 atributos.
        /// </summary>
        public static RectTransform PlayerCard(Transform parent, int overall, string position, string name, Sprite flag, Texture crest,
            (string label, int value)[] stats, Texture portrait = null)
        {
            Color top, bottom, ink;
            if (overall >= 75) { top = new Color(1f, 0.9f, 0.5f); bottom = new Color(0.85f, 0.62f, 0.18f); ink = new Color(0.25f, 0.17f, 0.04f); }
            else if (overall >= 65) { top = new Color(0.93f, 0.95f, 0.98f); bottom = new Color(0.6f, 0.64f, 0.72f); ink = new Color(0.14f, 0.16f, 0.22f); }
            else { top = new Color(0.95f, 0.75f, 0.58f); bottom = new Color(0.62f, 0.38f, 0.22f); ink = new Color(0.22f, 0.11f, 0.05f); }
            var root = Node("Carta", parent);
            var border = Image(root, RoundFlat, Color.Lerp(bottom, Color.black, 0.35f), "Borda");
            border.rectTransform.Stretch();
            var face = Image(border.transform, Round, Color.white, "Face");
            face.rectTransform.Stretch(8f, 8f, 8f, 8f);
            var grad = Image(face.transform, VGradient, top, "Brilho");
            grad.rectTransform.Stretch();
            grad.rectTransform.localScale = new Vector3(1f, -1f, 1f);
            face.color = bottom;
            var gloss = Image(face.transform, Gloss, new Color(1f, 1f, 1f, 0.6f), "Reflexo");
            gloss.rectTransform.Top(6f, 90f, 10f, 10f);

            Text(face.transform, overall.ToString(), 110, ink, TextAnchor.MiddleCenter, FontStyle.Bold, false).rectTransform.At(new Vector2(0f, 1f), new Vector2(26f, -20f), new Vector2(170f, 120f));
            Text(face.transform, position, 44, ink, TextAnchor.MiddleCenter, FontStyle.Bold, false).rectTransform.At(new Vector2(0f, 1f), new Vector2(26f, -136f), new Vector2(170f, 50f));
            if (flag != null)
            {
                var f = Image(face.transform, flag, Color.white, "Bandeira");
                f.preserveAspect = true;
                f.rectTransform.At(new Vector2(0f, 1f), new Vector2(56f, -196f), new Vector2(110f, 74f));
            }
            if (crest != null) Raw(face.transform, crest, "Escudo").rectTransform.At(new Vector2(0f, 1f), new Vector2(64f, -282f), new Vector2(94f, 94f));
            if (portrait != null)
                Raw(face.transform, portrait, "Retrato").rectTransform.At(new Vector2(1f, 1f), new Vector2(-10f, -6f), new Vector2(330f, 372f));
            else
            {
                var shirt = Image(face.transform, Icons.Get("shirt"), new Color(1f, 1f, 1f, 0.9f), "Silhueta");
                shirt.preserveAspect = true;
                shirt.rectTransform.At(new Vector2(1f, 1f), new Vector2(-30f, -40f), new Vector2(300f, 300f));
            }
            var band = Image(face.transform, RoundFlat, new Color(ink.r, ink.g, ink.b, 0.12f), "Faixa");
            band.rectTransform.Top(380f, 80f, 24f, 24f);
            var n = Text(band.transform, name.ToUpperInvariant(), 46, ink, TextAnchor.MiddleCenter, FontStyle.Bold, false);
            n.rectTransform.Stretch(10f, 0f, 10f, 0f);
            n.resizeTextForBestFit = true;
            n.resizeTextMinSize = 20;
            n.resizeTextMaxSize = 46;
            // 4 atributos = 2 colunas; 5 ou 6 = 3 colunas
            int cols = stats.Length > 4 ? 3 : 2;
            float cw = 0.86f / cols;
            for (int i = 0; i < stats.Length && i < cols * 2; i++)
            {
                int col = i % cols, row = i / cols;
                var cell = Node("Atributo", face.transform);
                cell.anchorMin = new Vector2(0.07f + col * cw, 0f);
                cell.anchorMax = new Vector2(0.07f + (col + 1) * cw - 0.02f, 0f);
                cell.pivot = new Vector2(0.5f, 0f);
                cell.anchoredPosition = new Vector2(0f, row == 0 ? 100f : 30f);
                cell.sizeDelta = new Vector2(0f, 62f);
                int vs = cols == 3 ? 40 : 48, ls = cols == 3 ? 30 : 38;
                Text(cell, stats[i].value.ToString(), vs, ink, TextAnchor.MiddleLeft, FontStyle.Bold, false).rectTransform.Span(0f, 0.48f);
                Text(cell, stats[i].label, ls, new Color(ink.r, ink.g, ink.b, 0.8f), TextAnchor.MiddleLeft, FontStyle.Bold, false).rectTransform.Span(0.48f, 1f);
            }
            return root;
        }

        /// <summary>
        /// Mascote Bolota falando: o boneco + balão de fala creme com contorno e "rabinho".
        /// O balão fica à direita do mascote (ou à esquerda, se <paramref name="bubbleLeft"/>).
        /// </summary>
        public static RectTransform Mascot(Transform parent, string mood, string text, float size = 170f, float bubbleWidth = 620f, bool bubbleLeft = false)
        {
            var root = Node("Empresario", parent);
            var img = Image(root, Agent(mood), Color.white, "Mascote");
            img.preserveAspect = true;
            img.rectTransform.At(new Vector2(bubbleLeft ? 1f : 0f, 0f), Vector2.zero, new Vector2(size, size));
            img.gameObject.AddComponent<Bob>();
            if (string.IsNullOrEmpty(text)) return root;
            var bubble = Panel(root, Color.white, "Balao");
            var brt = (RectTransform)bubble.parent;
            brt.anchorMin = brt.anchorMax = new Vector2(bubbleLeft ? 1f : 0f, 0f);
            brt.pivot = new Vector2(bubbleLeft ? 1f : 0f, 0f);
            brt.anchoredPosition = new Vector2(bubbleLeft ? -(size + 6f) : size + 6f, size * 0.35f);
            var t = Text(bubble, text, 34, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            t.rectTransform.Stretch(26f, 12f, 22f, 12f);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            // altura do balão conforme o texto
            float h = Mathf.Max(96f, t.cachedTextGeneratorForLayout.GetPreferredHeight(text, t.GetGenerationSettings(new Vector2(bubbleWidth - 48f, 0f))) / t.pixelsPerUnit + 34f);
            brt.sizeDelta = new Vector2(bubbleWidth, h);
            // rabinho apontando para o mascote
            var tail = Image(brt, null, Ink, "Rabinho");
            tail.rectTransform.At(new Vector2(bubbleLeft ? 1f : 0f, 0f), new Vector2(bubbleLeft ? 10f : -10f, 22f), new Vector2(30f, 30f));
            tail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var tailIn = Image(tail.transform, null, Color.white, "Dentro");
            tailIn.rectTransform.Stretch(Line, Line, Line, Line);
            tail.transform.SetAsFirstSibling();
            return root;
        }

        static readonly System.Collections.Generic.Dictionary<string, Sprite> _agent = new System.Collections.Generic.Dictionary<string, Sprite>();

        /// <summary>
        /// Rosto do Marcão, o empresário do jogador (feliz, grita, pisca). Arte própria do jogo em
        /// Resources/RumoAoTopo/Agent; se faltar, usa o desenho antigo como reserva.
        /// </summary>
        public static Sprite Agent(string mood)
        {
            if (_agent.TryGetValue(mood, out var sp) && sp != null) return sp;
            var tex = Resources.Load<Texture2D>("RumoAoTopo/Agent/agente_" + mood);
            sp = tex != null
                ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f)
                : Icons.Get("bolota_" + mood);
            _agent[mood] = sp;
            return sp;
        }

        /// <summary>Animação leve de "respirar/quicar" (mascote).</summary>
        public sealed class Bob : MonoBehaviour
        {
            float _seed;
            void Awake() => _seed = UnityEngine.Random.value * 5f;
            void Update()
            {
                float t = Time.unscaledTime * 2.4f + _seed;
                transform.localScale = new Vector3(1f + Mathf.Sin(t * 2f) * 0.025f, 1f - Mathf.Sin(t * 2f) * 0.025f, 1f);
                transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t) * 4f);
            }
        }

        /// <summary>Lista rolável vertical. Devolve o "content": adicione filhos com LayoutElement (altura preferida).</summary>
        public static RectTransform ScrollList(Transform parent, float spacing = 12f)
        {
            var view = Node("Lista", parent);
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            var content = Node("Conteudo", view);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var vl = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = spacing;
            vl.childControlHeight = true;
            vl.childControlWidth = true;
            vl.childForceExpandHeight = false;
            vl.childForceExpandWidth = true;
            vl.padding = new RectOffset(4, 4, 6, 6);
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = content;
            sr.viewport = view;
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 40f;
            return content;
        }

        /// <summary>Linha para listas (altura fixa).</summary>
        public static RectTransform Row(Transform content, float height, string name = "Linha")
        {
            var rt = Node(name, content);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            return rt;
        }

        /// <summary>Campo de texto (nome do jogador).</summary>
        public static InputField Input(Transform parent, string value, int limit, Action<string> onChange)
        {
            var outline = Image(parent, RoundFlat, Ink, "Campo");
            outline.raycastTarget = true;
            var bg = Image(outline.transform, RoundFlat, Color.white, "Fundo");
            bg.rectTransform.Stretch(Line, Line, Line, Line);
            Mark(bg, true);
            var t = Text(bg.transform, value, 46, Ink, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            t.rectTransform.Stretch(30, 6, 30, 6);
            t.supportRichText = false;
            var f = outline.gameObject.AddComponent<InputField>();
            f.textComponent = t;
            f.text = value;
            f.characterLimit = limit;
            f.targetGraphic = bg;
            f.onValueChanged.AddListener(v => onChange?.Invoke(v));
            return f;
        }

        /// <summary>Fundo escurecido em degradê (para dar leitura ao texto sobre o 3D).</summary>
        public static Image Shade(Transform parent, bool fromBottom, float alpha)
        {
            var img = Image(parent, VGradient, new Color(0.01f, 0.03f, 0.12f, alpha), "Sombra");
            if (fromBottom) img.rectTransform.localScale = new Vector3(1f, -1f, 1f);
            return img;
        }
    }

    /// <summary>Afunda a face do botão enquanto o dedo está em cima (sensação de botão físico).</summary>
    public sealed class PressSink : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public RectTransform Face;
        Vector2 _min, _max;
        bool _stored, _down;
        const float Depth = 9f;

        public void OnPointerDown(PointerEventData e) => Set(true);
        public void OnPointerUp(PointerEventData e) => Set(false);
        public void OnPointerExit(PointerEventData e) => Set(false);

        void Set(bool down)
        {
            if (Face == null) return;
            var b = GetComponent<Button>();
            if (down && b != null && !b.interactable) return;
            if (!_stored)
            {
                _min = Face.offsetMin;
                _max = Face.offsetMax;
                _stored = true;
            }
            if (down == _down) return;
            _down = down;
            var shift = new Vector2(0f, down ? -Depth : 0f);
            Face.offsetMin = _min + shift;
            Face.offsetMax = _max + shift;
        }
    }
}
