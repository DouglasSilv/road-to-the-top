using RumoAoTopo.Gameplay;
using UnityEngine;

namespace RumoAoTopo.Core
{
    /// <summary>
    /// Duas câmeras no palco dos menus: a de fundo desenha o estádio desfocado (com bloom e vinheta) e a principal
    /// desenha só os jogadores, nítidos, por cima. Na partida, só a principal (com bloom leve).
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class CameraRig : MonoBehaviour
    {
        public Camera Main, Background;
        public PostFx MainFx, BackFx;
        public MomentCamera Moment;
        bool? _showroom;

        public static CameraRig Create(Camera main, MomentCamera moment)
        {
            var rig = main.gameObject.AddComponent<CameraRig>();
            rig.Main = main;
            rig.Moment = moment;
            main.allowHDR = true;
            main.allowMSAA = true;
            rig.MainFx = main.gameObject.AddComponent<PostFx>();
            rig.MainFx.BloomIntensity = 0.35f;
            rig.MainFx.Threshold = 1.05f;
            rig.MainFx.Vignette = 0.22f;

            var go = new GameObject("CameraFundo");
            go.transform.SetParent(main.transform, false);
            rig.Background = go.AddComponent<Camera>();
            rig.Background.CopyFrom(main);
            rig.Background.depth = main.depth - 1;
            rig.Background.cullingMask = ~(1 << World.PlayerAvatar.PlayersLayer);
            rig.Background.allowHDR = true;
            rig.BackFx = go.AddComponent<PostFx>();
            rig.BackFx.Blur = 0.9f;
            rig.BackFx.BloomIntensity = 1.3f;
            rig.BackFx.Threshold = 1.15f;
            rig.BackFx.Vignette = 0.5f;
            rig.BackFx.Saturation = 1.15f;
            rig.Background.enabled = false;
            return rig;
        }

        void LateUpdate() => Sync();

        /// <summary>Liga/desliga o modo palco conforme o modo da câmera e copia o enquadramento.</summary>
        public void Sync()
        {
            bool showroom = Moment != null && Moment.Mode == CamMode.Showroom;
            Main.clearFlags = showroom ? CameraClearFlags.Depth : CameraClearFlags.SolidColor;
            if (_showroom != showroom)
            {
                _showroom = showroom;
                Background.enabled = showroom;
                BackFx.enabled = showroom;
                MainFx.enabled = !showroom;
                // camada dos jogadores + interface (5). Sem HDR no palco: com HDR o Unity desenharia num buffer
                // próprio e perderia o fundo já pintado pela câmera de trás.
                Main.cullingMask = showroom ? (1 << World.PlayerAvatar.PlayersLayer) | (1 << 5) : ~0;
                Main.allowHDR = !showroom;
                Main.allowMSAA = !showroom;
            }
            Background.fieldOfView = Main.fieldOfView;
            Background.aspect = Main.aspect;
            Background.backgroundColor = Look.Night ? Look.NightSky : Look.Sky;
            Background.clearFlags = CameraClearFlags.SolidColor;
        }
    }
}
