using RumoAoTopo.Core;
using UnityEngine;

namespace RumoAoTopo
{
    public enum Language { Pt, En, Es }
    public enum GraphicsQuality { Baixo, Medio, Alto }

    /// <summary>
    /// Opções do jogador (idioma, gráficos, som, vibração), guardadas no aparelho e aplicadas na hora.
    /// </summary>
    public static class GameSettings
    {
        const string KLang = "rat.opt.lang", KGfx = "rat.opt.gfx", KSound = "rat.opt.sound", KVib = "rat.opt.vib";

        public static Language Language { get; private set; } = Language.Pt;
        public static GraphicsQuality Graphics { get; private set; } = GraphicsQuality.Alto;
        public static bool Sound { get; private set; } = true;
        public static bool Vibration { get; private set; } = true;
        static bool _loaded;

        public static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            Language = (Language)Mathf.Clamp(PlayerPrefs.GetInt(KLang, DefaultLanguage()), 0, 2);
            Graphics = (GraphicsQuality)Mathf.Clamp(PlayerPrefs.GetInt(KGfx, DefaultGraphics()), 0, 2);
            Sound = PlayerPrefs.GetInt(KSound, 1) == 1;
            Vibration = PlayerPrefs.GetInt(KVib, 1) == 1;
            Apply();
        }

        static int DefaultLanguage()
        {
            switch (Application.systemLanguage)
            {
                case SystemLanguage.English: return (int)Language.En;
                case SystemLanguage.Spanish: return (int)Language.Es;
                default: return (int)Language.Pt;
            }
        }

        /// <summary>Aparelhos fracos começam no médio (pouca memória ou poucos núcleos).</summary>
        static int DefaultGraphics() =>
            SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize < 3000 || SystemInfo.processorCount <= 4
                ? (int)GraphicsQuality.Medio : (int)GraphicsQuality.Alto;

        public static void SetLanguage(Language l) { Language = l; PlayerPrefs.SetInt(KLang, (int)l); Save(); }
        public static void SetGraphics(GraphicsQuality q) { Graphics = q; PlayerPrefs.SetInt(KGfx, (int)q); Save(); Apply(); }
        public static void SetSound(bool on) { Sound = on; PlayerPrefs.SetInt(KSound, on ? 1 : 0); Save(); Apply(); }
        public static void SetVibration(bool on) { Vibration = on; PlayerPrefs.SetInt(KVib, on ? 1 : 0); Save(); }

        static void Save() => PlayerPrefs.Save();

        /// <summary>Aplica gráficos e som. Baixo: sem sombras reais, sem brilho, sem antisserrilhado, 30 fps.</summary>
        public static void Apply()
        {
            AudioListener.volume = Sound ? 1f : 0f;
            switch (Graphics)
            {
                case GraphicsQuality.Baixo:
                    Look.Shadows = LightShadows.None;
                    QualitySettings.antiAliasing = 0;
                    PostFx.QualityLevels = 0;
                    Application.targetFrameRate = 30;
                    break;
                case GraphicsQuality.Medio:
                    Look.Shadows = LightShadows.Hard;
                    QualitySettings.antiAliasing = 2;
                    QualitySettings.shadowResolution = ShadowResolution.Medium;
                    PostFx.QualityLevels = 3;
                    Application.targetFrameRate = 60;
                    break;
                default:
                    Look.Shadows = LightShadows.Soft;
                    QualitySettings.antiAliasing = 4;
                    QualitySettings.shadowResolution = ShadowResolution.High;
                    PostFx.QualityLevels = 5;
                    Application.targetFrameRate = 60;
                    break;
            }
            if (Look.ShadowLight != null) Look.ShadowLight.shadows = Look.Shadows;
        }
    }

    /// <summary>Vibração curta (respeita a opção do jogador).</summary>
    public static class Haptics
    {
        static float _last;

        public static void Light() => Buzz(0.15f);
        public static void Strong() => Buzz(0f);

        static void Buzz(float minGap)
        {
            if (!GameSettings.Vibration || Time.unscaledTime - _last < minGap) return;
            _last = Time.unscaledTime;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
