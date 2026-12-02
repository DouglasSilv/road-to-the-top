using System.Collections.Generic;
using RumoAoTopo.Core;
using RumoAoTopo.Data;
using RumoAoTopo.Gameplay;
using RumoAoTopo.Services;
using RumoAoTopo.UI;
using RumoAoTopo.World;
using UnityEngine;

namespace RumoAoTopo
{
    /// <summary>Monta a cena inteira do protótipo por código. Basta este componente numa cena vazia.</summary>
    public sealed class PrototypeBootstrap : MonoBehaviour
    {
        static readonly Color[] Skins =
        {
            new Color(0.96f, 0.80f, 0.69f), new Color(0.87f, 0.67f, 0.52f), new Color(0.69f, 0.48f, 0.34f),
            new Color(0.45f, 0.30f, 0.20f), new Color(0.30f, 0.20f, 0.13f)
        };

        static readonly Color[] Hairs =
        {
            new Color(0.10f, 0.07f, 0.05f), new Color(0.30f, 0.18f, 0.08f), new Color(0.85f, 0.70f, 0.35f),
            new Color(0.05f, 0.05f, 0.05f)
        };

        static readonly int[] MateNumbers = { 11, 7, 8, 6, 5 };
        static readonly int[] DefNumbers = { 2, 4, 3, 6, 8, 5 };
        static readonly Color[] MateBoots = { new Color(0.1f, 0.1f, 0.12f), new Color(0.95f, 0.35f, 0.1f), new Color(0.2f, 0.6f, 1f) };
        static readonly Color[] DefBoots = { Color.white, new Color(0.1f, 0.1f, 0.12f), new Color(1f, 0.85f, 0.1f), new Color(0.9f, 0.2f, 0.4f) };

        System.Collections.IEnumerator Start()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.Portrait;

            GameSettings.Load(); // idioma e qualidade antes de qualquer tela
            // tela de carregamento aparece antes de montar o mundo (que leva alguns instantes no celular)
            var loading = LoadingScreen.Show();
            yield return null;
            yield return null;
            loading.SetProgress(0.3f);
            Build(gameObject, out _);
            loading.SetProgress(1f);
            yield return loading.Hide(LoadingScreen.MinSeconds);
        }

        /// <summary>Monta câmera, estádio, jogadores, momento, jogo e interface. Também usado pelas prévias do editor.</summary>
        public static PrototypeGame Build(GameObject host, out GameUi ui)
        {
            var rng = new GameRng(System.Environment.TickCount);

            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.allowMSAA = true;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 300f;
            Look.Apply(cam);

            PitchBuilder.EnsureLight();
            PitchBuilder.Build();

            var actors = new GameObject("Atores").transform;
            var hero = PlayerAvatar.Create("Voce", PrototypeKits.Home, Skins[1], Hairs[0], new Color(1f, 0.85f, 0.1f), false, actors, 10);

            var mates = new List<PlayerAvatar>();
            for (int i = 0; i < MateNumbers.Length; i++)
                mates.Add(PlayerAvatar.Create($"Companheiro{i + 1}", PrototypeKits.Home,
                    Skins[(i * 2 + 2) % Skins.Length], Hairs[(i + 1) % Hairs.Length], MateBoots[i % MateBoots.Length], false, actors, MateNumbers[i]));

            var defs = new List<PlayerAvatar>();
            for (int i = 0; i < DefNumbers.Length; i++)
                defs.Add(PlayerAvatar.Create($"Defensor{i + 1}", PrototypeKits.Away,
                    Skins[(i * 3) % Skins.Length], Hairs[i % Hairs.Length], DefBoots[i % DefBoots.Length], false, actors, DefNumbers[i]));

            var keeper = PlayerAvatar.Create("Goleiro", PrototypeKits.AwayKeeper, Skins[3], Hairs[3], new Color(0.15f, 0.15f, 0.18f), true, actors, 1);
            var ball = BallController.Create(actors);

            var camCtl = cam.gameObject.AddComponent<MomentCamera>();
            camCtl.Cam = cam;
            CameraRig.Create(cam, camCtl);

            var vis = new GameObject("Mira").AddComponent<AimVisuals>();
            vis.Init();

            var moment = new GameObject("Momento").AddComponent<MomentController>();
            moment.Init(hero, mates, defs, keeper, ball, camCtl, vis, rng);
            camCtl.Snap();

            var ads = new GameObject("AnunciosSimulados").AddComponent<FakeRewardedAdService>();

            var game = host.AddComponent<PrototypeGame>();
            var cutscenes = new GameObject("CenasDeHistoria").AddComponent<Cutscenes>();
            cutscenes.Moment = moment;
            game.Cutscenes = cutscenes;
            game.Init(moment, ads, rng);
            ui = GameUi.Create(game);
            return game;
        }
    }
}
