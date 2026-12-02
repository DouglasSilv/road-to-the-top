using UnityEngine;
using UnityEngine.Rendering;

namespace RumoAoTopo.Core
{
    /// <summary>
    /// Direção de arte global: céu, sol e luz ambiente usados pelos shaders RumoAoTopo/*,
    /// mais a "empolgação" da torcida (pulo animado na GPU).
    /// </summary>
    public static class Look
    {
        public static readonly Color Sky = new Color(0.56f, 0.80f, 0.98f);
        // sol quente e forte + ambiente frio: lado iluminado amarelado, lado na sombra levemente azulado
        static readonly Color SunColor = new Color(0.74f, 0.66f, 0.52f);
        static readonly Color SkyAmbient = new Color(0.52f, 0.58f, 0.70f);
        static readonly Color GroundAmbient = new Color(0.36f, 0.40f, 0.40f);
        static readonly Color ShadowColor = new Color(0.05f, 0.16f, 0.12f, 0.34f);
        static readonly Color Haze = new Color(0.70f, 0.84f, 0.96f, 0.45f);

        /// <summary>Direção PARA o sol: alto, atrás e à esquerda da câmera de ataque (ilumina as costas e os números).</summary>
        public static readonly Vector3 SunDir = new Vector3(-0.48f, 0.68f, -0.55f).normalized;

        public static bool Night { get; private set; }
        static Camera _cam;
        /// <summary>Luz direcional que projeta as sombras reais (segue a direção do sol/refletor).</summary>
        public static Light ShadowLight;
        /// <summary>Tipo de sombra conforme a qualidade gráfica (baixo = sem sombra real, médio = dura, alto = suave).</summary>
        public static LightShadows Shadows = LightShadows.Soft;
        static bool _applied;
        static float _excite, _exciteTime;

        /// <summary>Direção atual da luz principal (sol de dia, refletores à noite).</summary>
        public static Vector3 LightDir { get; private set; } = SunDir;

        static readonly Vector3 NightDir = new Vector3(0.28f, 0.72f, -0.64f).normalized; // refletor atrás da câmera dos menus
        public static readonly Color NightSky = new Color(0.02f, 0.03f, 0.1f);

        /// <summary>Dia (partida) ou noite de estádio (menus): troca luz, ambiente, névoa, contorno e fundo.</summary>
        public static void SetNight(bool night)
        {
            if (_applied && night == Night) return;
            Night = night;
            Apply(_cam);
        }

        public static void Apply(Camera cam = null)
        {
            _applied = true;
            if (cam != null) _cam = cam;
            LightDir = Night ? NightDir : SunDir;
            Shader.SetGlobalVector("_RatSunDir", LightDir);
            Shader.SetGlobalColor("_RatSunColor", Night ? new Color(0.82f, 0.78f, 0.72f) : SunColor);
            Shader.SetGlobalColor("_RatSkyColor", Night ? new Color(0.2f, 0.24f, 0.42f) : SkyAmbient);
            Shader.SetGlobalColor("_RatGroundColor", Night ? new Color(0.09f, 0.1f, 0.16f) : GroundAmbient);
            Shader.SetGlobalFloat("_RatCrowdJump", 0f);
            // de dia as sombras vêm do mapa de sombras real; a sombra "achatada" fica só no palco noturno dos menus
            Shader.SetGlobalColor("_RatShadowColor", Night ? new Color(0.01f, 0.02f, 0.06f, 0.5f) : new Color(0f, 0f, 0f, 0f));
            if (ShadowLight != null)
            {
                ShadowLight.transform.rotation = Quaternion.LookRotation(-LightDir);
                ShadowLight.shadows = Shadows; // definido pela qualidade gráfica (Opções)
                ShadowLight.shadowStrength = 1f;
                ShadowLight.shadowBias = 0.14f;
                ShadowLight.shadowNormalBias = 1.1f;
            }
            Shader.SetGlobalColor("_RatHaze", Night ? new Color(0.03f, 0.05f, 0.14f, 1f) : Haze);
            Shader.SetGlobalColor("_RatRimColor", Night ? new Color(0.4f, 0.7f, 1f, 0.75f) : new Color(1f, 1f, 1f, 0.05f));

            // para materiais de reserva (Standard/URP Lit), caso os shaders próprios não estejam disponíveis
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = SkyAmbient;
            RenderSettings.ambientEquatorColor = Color.Lerp(SkyAmbient, GroundAmbient, 0.5f);
            RenderSettings.ambientGroundColor = GroundAmbient;
            RenderSettings.fog = false;

            if (_cam != null)
            {
                // o modo de limpeza fica com o CameraRig (no palco a câmera principal só limpa a profundidade)
                if (_cam.GetComponent<CameraRig>() == null) _cam.clearFlags = CameraClearFlags.SolidColor;
                _cam.backgroundColor = Night ? NightSky : Sky;
            }
        }

        public static void EnsureApplied()
        {
            if (!_applied) Apply();
        }

        /// <summary>Sombra esverdeada no gramado; azulada no palco dos menus.</summary>
        public static void ShadowTint(bool showroom) => SetNight(showroom);

        /// <summary>Torcida pula por alguns segundos (gol, grande defesa...).</summary>
        public static void Excite(float amount, float seconds)
        {
            _excite = Mathf.Max(_excite, amount);
            _exciteTime = Mathf.Max(_exciteTime, seconds);
        }

        /// <summary>Chamado a cada quadro pelo estádio.</summary>
        public static void Tick(float dt)
        {
            if (_exciteTime > 0f) _exciteTime -= dt;
            else _excite = Mathf.MoveTowards(_excite, 0f, dt * 0.4f);
            Shader.SetGlobalFloat("_RatCrowdJump", _excite);
        }
    }
}
