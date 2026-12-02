using UnityEngine;

namespace RumoAoTopo.Core
{
    /// <summary>
    /// Pós-processamento próprio (Built-in): bloom, desfoque de fundo, vinheta, saturação e contraste.
    /// Shader em Resources (incluído no build). Se o aparelho não suportar, o efeito se desliga sozinho.
    /// </summary>
    [RequireComponent(typeof(Camera)), ExecuteAlways]
    public sealed class PostFx : MonoBehaviour
    {
        [Range(0f, 3f)] public float BloomIntensity = 0.55f;
        public float Threshold = 1.0f;
        [Range(0f, 1f)] public float Blur;
        [Range(0f, 1f)] public float Vignette = 0.32f;
        public float Saturation = 1.12f;
        public float Contrast = 1.04f;
        public float Exposure = 1.0f;
        public Color BloomTint = new Color(1f, 0.95f, 0.85f);

        const int Levels = 5;
        /// <summary>Níveis de brilho usados (gráficos: baixo = 0 / sem brilho, médio = 3, alto = 5).</summary>
        public static int QualityLevels = Levels;
        Material _mat;
        readonly RenderTexture[] _down = new RenderTexture[Levels];

        bool Ready()
        {
            if (_mat != null) return true;
            var s = Resources.Load<Shader>("RumoAoTopo/Shaders/PostFx");
            if (s == null) s = Shader.Find("Hidden/RumoAoTopo/PostFx");
            if (s == null || !s.isSupported) { enabled = false; return false; }
            _mat = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
            return true;
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (!Ready()) { Graphics.Blit(src, dst); return; }
            var fmt = src.format;
            int w = src.width / 2, h = src.height / 2;

            // ---- bloom: limiar + reduções + ampliações acumulando ----
            _mat.SetFloat("_Threshold", Threshold);
            _mat.SetFloat("_Knee", Threshold * 0.5f);
            int n = 0;
            RenderTexture prev = src;
            for (int i = 0; i < Mathf.Min(Levels, QualityLevels) && w >= 8 && h >= 8; i++, n++)
            {
                _down[i] = RenderTexture.GetTemporary(w, h, 0, fmt);
                _down[i].filterMode = FilterMode.Bilinear;
                Graphics.Blit(prev, _down[i], _mat, i == 0 ? 0 : 1);
                prev = _down[i];
                w /= 2;
                h /= 2;
            }
            RenderTexture bloom = n > 0 ? _down[n - 1] : null;
            var ups = new RenderTexture[Levels];
            for (int i = n - 2; i >= 0; i--)
            {
                ups[i] = RenderTexture.GetTemporary(_down[i].width, _down[i].height, 0, fmt);
                ups[i].filterMode = FilterMode.Bilinear;
                _mat.SetTexture("_HighTex", _down[i]);
                Graphics.Blit(bloom, ups[i], _mat, 2);
                bloom = ups[i];
            }

            // ---- desfoque de fundo: reduções sem limiar ----
            RenderTexture blur = null, b1 = null;
            if (Blur > 0.001f)
            {
                b1 = RenderTexture.GetTemporary(src.width / 2, src.height / 2, 0, fmt);
                var b2 = RenderTexture.GetTemporary(src.width / 4, src.height / 4, 0, fmt);
                blur = RenderTexture.GetTemporary(src.width / 8, src.height / 8, 0, fmt);
                b1.filterMode = b2.filterMode = blur.filterMode = FilterMode.Bilinear;
                Graphics.Blit(src, b1, _mat, 1);
                Graphics.Blit(b1, b2, _mat, 1);
                Graphics.Blit(b2, blur, _mat, 1);
                RenderTexture.ReleaseTemporary(b2);
            }

            _mat.SetTexture("_BloomTex", bloom != null ? (Texture)bloom : Texture2D.blackTexture);
            _mat.SetTexture("_BlurTex", blur != null ? (Texture)blur : src);
            _mat.SetFloat("_Intensity", BloomIntensity);
            _mat.SetFloat("_Blur", Blur);
            _mat.SetFloat("_Vignette", Vignette);
            _mat.SetFloat("_Saturation", Saturation);
            _mat.SetFloat("_Contrast", Contrast);
            _mat.SetFloat("_Exposure", Exposure);
            _mat.SetColor("_BloomTint", BloomTint);
            Graphics.Blit(src, dst, _mat, 3);

            for (int i = 0; i < Levels; i++)
            {
                if (_down[i] != null) RenderTexture.ReleaseTemporary(_down[i]);
                if (ups[i] != null) RenderTexture.ReleaseTemporary(ups[i]);
                _down[i] = null;
            }
            if (b1 != null) RenderTexture.ReleaseTemporary(b1);
            if (blur != null) RenderTexture.ReleaseTemporary(blur);
        }

        void OnDestroy()
        {
            if (_mat != null) Obj.Kill(_mat);
        }
    }
}
