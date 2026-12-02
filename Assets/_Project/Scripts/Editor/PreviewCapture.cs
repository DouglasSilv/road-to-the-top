using RumoAoTopo.UI;
using System.Collections.Generic;
using System.IO;
using RumoAoTopo.CareerSim;
using RumoAoTopo.Core;
using RumoAoTopo.Data;
using RumoAoTopo.Gameplay;
using RumoAoTopo.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RumoAoTopo.EditorTools
{
    /// <summary>
    /// Gera imagens de prévia do visual (sem dar Play): monta estádio, jogadores e mira numa cena temporária
    /// e renderiza em 720x1280 (retrato). Menu "Rumo ao Topo/Gerar prévias do visual" ou linha de comando:
    /// -executeMethod RumoAoTopo.EditorTools.PreviewCapture.CaptureCli
    /// </summary>
    public static class PreviewCapture
    {
        public const string OutDir = "Builds/Preview";

        [MenuItem("Rumo ao Topo/Gerar prévias do visual", priority = 60)]
        public static void CaptureMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Capture();
            CaptureScreens();
            EditorUtility.RevealInFinder(OutDir);
        }

        public static void CaptureCli()
        {
            bool ok = false;
            try { RenderLoadingImage(); Capture(); CaptureScreens(); ok = true; }
            catch (System.Exception e) { Debug.LogError("[Preview] " + e); }
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static void Capture()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Directory.CreateDirectory(OutDir);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 300f;
            Look.Apply(cam);
            PitchBuilder.EnsureLight();
            PitchBuilder.Build();

            var actors = new GameObject("Atores").transform;
            var skin = new[] { new Color(0.96f, 0.80f, 0.69f), new Color(0.87f, 0.67f, 0.52f), new Color(0.69f, 0.48f, 0.34f), new Color(0.45f, 0.30f, 0.20f) };
            var hair = new[] { new Color(0.10f, 0.07f, 0.05f), new Color(0.85f, 0.70f, 0.35f), new Color(0.30f, 0.18f, 0.08f), new Color(0.05f, 0.05f, 0.05f) };

            var hero = PlayerAvatar.Create("Voce", PrototypeKits.Home, skin[1], hair[1], new Color(1f, 0.85f, 0.1f), false, actors, 10);
            var mates = new List<PlayerAvatar>
            {
                PlayerAvatar.Create("Companheiro1", PrototypeKits.Home, skin[2], hair[0], Color.black, false, actors, 9),
                PlayerAvatar.Create("Companheiro2", PrototypeKits.Home, skin[0], hair[2], Color.white, false, actors, 7),
            };
            var defs = new List<PlayerAvatar>
            {
                PlayerAvatar.Create("Defensor1", PrototypeKits.Away, skin[3], hair[3], Color.white, false, actors, 4),
                PlayerAvatar.Create("Defensor2", PrototypeKits.Away, skin[0], hair[1], Color.black, false, actors, 3),
                PlayerAvatar.Create("Defensor3", PrototypeKits.Away, skin[2], hair[0], Color.white, false, actors, 5),
            };
            var keeper = PlayerAvatar.Create("Goleiro", PrototypeKits.AwayKeeper, skin[3], hair[3], Color.black, true, actors, 1);
            var ball = BallController.Create(actors);

            var goal = Pitch.GoalCenter;
            hero.Place(new Vector3(4f, 0f, 33f), goal);
            mates[0].Place(new Vector3(-7f, 0f, 39f), goal);
            mates[1].Place(new Vector3(11f, 0f, 41f), goal);
            defs[0].Place(new Vector3(2.5f, 0f, 37.5f), hero.transform.position);
            defs[1].Place(new Vector3(7.5f, 0f, 43f), hero.transform.position);
            defs[2].Place(new Vector3(-2.5f, 0f, 45f), hero.transform.position);
            keeper.Place(new Vector3(0.6f, 0f, Pitch.GoalZ - 1.2f), hero.transform.position);
            var ballPos = Geo.Flat(hero.transform.position) + hero.transform.forward * 0.45f + Vector3.up * Pitch.BallRadius;
            ball.Teleport(ballPos);
            hero.SetRing(new Color(1f, 0.85f, 0.15f));

            var vis = new GameObject("Mira").AddComponent<AimVisuals>();
            vis.Init();
            var target = new Vector3(-2.3f, 1.7f, Pitch.GoalZ);

            // 1) mira (terceira pessoa, retrato)
            var d = Geo.FlatDir(ballPos, target);
            float dist = Geo.FlatDistance(ballPos, target);
            Place(cam, Geo.Flat(ballPos) - d * 8.5f + Vector3.up * 10f, Geo.Flat(ballPos) + d * Mathf.Clamp(dist * 0.5f, 5f, 10f), 55f);
            var options = new List<Vector3> { mates[0].transform.position, mates[1].transform.position };
            vis.ShowShot(ballPos, target, 75, 0.55f, new Color(1f, 0.85f, 0.15f), options);
            Shot(cam, "1_mira_chute.png");

            // 2) passe
            var passTarget = mates[1].transform.position;
            var dp = Geo.FlatDir(ballPos, passTarget);
            Place(cam, Geo.Flat(ballPos) - dp * 8.5f + Vector3.up * 10f, Geo.Flat(ballPos) + dp * 6f, 55f);
            vis.ShowGround(ballPos, passTarget, 0.8f, new Color(0.55f, 1f, 0.3f), new List<Vector3> { mates[0].transform.position });
            Shot(cam, "2_mira_passe.png");
            vis.Hide();

            // 3) jogadores de perto
            Place(cam, hero.transform.position + new Vector3(-1.2f, 1.6f, 3.2f), hero.transform.position + Vector3.up * 1.1f, 45f);
            Shot(cam, "3_jogador_frente.png");
            Place(cam, hero.transform.position + new Vector3(0.8f, 1.7f, -3.2f), hero.transform.position + Vector3.up * 1.1f, 45f);
            Shot(cam, "4_jogador_costas.png");

            // 4) gol, goleiro e torcida
            Place(cam, new Vector3(5f, 3.2f, 38f), new Vector3(0f, 1.6f, 54f), 55f);
            Shot(cam, "5_gol_torcida.png");

            // 5) estádio (menu)
            Place(cam, new Vector3(0f, 10f, 26f), new Vector3(0f, 0.5f, 47f), 55f);
            Shot(cam, "6_estadio.png");

            Debug.Log("[Preview] Imagens em " + Path.GetFullPath(OutDir));
        }

        /// <summary>
        /// Monta o jogo de verdade (mesmo código do Play) e fotografa as telas com a interface.
        /// O save da carreira e a preferência do tutorial são guardados e restaurados no fim.
        /// </summary>
        static void CaptureScreens()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string save = CareerRepository.FilePath, backup = save + ".preview_bak";
            bool hadSave = File.Exists(save);
            if (hadSave) File.Copy(save, backup, true);
            if (hadSave) File.Delete(save);
            int tutorial = PlayerPrefs.GetInt("rat.tutorial.done", 0);
            try
            {
                var host = new GameObject("Jogo");
                var game = PrototypeBootstrap.Build(host, out var ui);
                var cam = Camera.main;
                ui.CaptureSize = new Vector2Int(720, 1280);
                ui.Canvas.renderMode = RenderMode.ScreenSpaceCamera;
                ui.Canvas.worldCamera = cam;
                ui.Canvas.planeDistance = 0.31f;
                var camCtl = cam.GetComponent<MomentCamera>();

                void Ui(string file)
                {
                    camCtl.Snap();
                    foreach (var av in Object.FindObjectsByType<PlayerAvatar>(FindObjectsSortMode.None))
                        if (av.ShowroomIdle && av.isActiveAndEnabled) av.PreviewIdle();
                    var rt = new RenderTexture(720, 1280, 24) { antiAliasing = 4 };
                    cam.targetTexture = rt;
                    cam.aspect = 720f / 1280f;
                    var scaler = ui.GetComponent<UnityEngine.UI.CanvasScaler>();
                    typeof(UnityEngine.UI.CanvasScaler).GetMethod("Handle", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                        ?.Invoke(scaler, null);
                    Canvas.ForceUpdateCanvases();
                    ui.ForceRebuild();
                    Canvas.ForceUpdateCanvases();
                    ui.ForceRebuild();
                    Canvas.ForceUpdateCanvases();
                    ui.TickForPreview();
                    Canvas.ForceUpdateCanvases();
                    cam.targetTexture = null;
                    Object.DestroyImmediate(rt);
                    Shot(cam, file);
                }

                var loading = LoadingScreen.Show(cam);
                loading.GetComponent<UnityEngine.UI.CanvasScaler>().matchWidthOrHeight = 0f;
                loading.GetComponent<Canvas>().planeDistance = 0.32f;
                loading.ShowNow(0.62f);
                ui.Canvas.enabled = false;
                Ui("00b_tela_carregamento.png");
                ui.Canvas.enabled = true;
                Object.DestroyImmediate(loading.gameObject);

                Ui("09_menu_principal.png");
                ui.OpenPanel("opcoes");
                Ui("11_opcoes.png");
                ui.OpenPanel(null);
                game.BackToMenu();
                Ui("10_inicio_sem_carreira.png");
                game.OpenLocker();
                Ui("12_vestiario.png");
                ui.SetLockerTab(3);
                Ui("12b_vestiario_estilo.png");
                ui.SetLockerTab(0);
                game.OpenCareer();
                Ui("13_nova_carreira.png");
                game.NewName = "Joaozinho";
                game.StartNewCareer();
                Ui("14_peneira.png");
                game.StartTrial();
                game.Cutscenes.Skip();
                game.SimulateRest();
                game.Cutscenes.Skip();
                Ui("15_propostas.png");
                game.AcceptTrialOffer(game.TrialOffers[0]);
                game.Cutscenes.Skip();
                Ui("16_inicio_carreira.png");
                game.OpenTraining();
                Ui("17_treino.png");
                game.OpenCareer();
                Ui("18_proximo_jogo.png");
                ui.OpenPanel("jogador");
                Ui("18b_carta_jogador.png");
                ui.OpenPanel("uniformes");
                Ui("18c_uniformes.png");
                ui.OpenPanel(null);
                game.PlayCareerMatch(false);
                if (game.Session == null) game.StartMatch(false);
                {
                    // entrada em campo (túnel, saída, perfilados)
                    var csi = game.Cutscenes;
                    csi.Skip();
                    csi.FastForward = true;
                    game.SetScreen(GameScreen.Cutscene);
                    Scene(csi, csi.MatchIntro(game.Session.State.homeName, game.Session.State.awayName, game.Moment, false), new[] { 1, 2, 3, 4 }, "19_entrada", Ui);
                    csi.FastForward = false;
                }
                // jogadas inteiras simuladas passo a passo (a IA conduz até a decisão do seu jogador)
                for (int play = 0; play < 3; play++)
                {
                    game.PlayMoment();
                    var mc = game.Moment;
                    mc.Begin(new MomentSpec { id = "sim" + play, minute = 30 + play * 20, keeperSkill = 0.5f, defenderSkill = 0.5f });
                    float t = 0f, nextShot = 0f;
                    int frame = 0;
                    while (t < 20f && frame < 10)
                    {
                        if (t >= nextShot)
                        {
                            Ui($"40_jogada{play + 1}_{frame++}.png");
                            nextShot += 0.9f;
                        }
                        mc.Step(0.04f);
                        mc.Ball.Step(0.04f);
                        t += 0.04f;
                        if (mc.Phase == RumoAoTopo.Gameplay.MomentPhase.Aiming || mc.Phase == RumoAoTopo.Gameplay.MomentPhase.Result) break;
                    }
                    Ui($"40_jogada{play + 1}_{frame}_decisao.png");
                    Debug.Log($"[Preview] Jogada {play + 1}: {t:0.0}s até {mc.Phase}");
                }
                // os dribles da IA, quadro a quadro
                foreach (RumoAoTopo.Gameplay.DribbleKind kind in System.Enum.GetValues(typeof(RumoAoTopo.Gameplay.DribbleKind)))
                {
                    game.PlayMoment();
                    var mc = game.Moment;
                    mc.Begin(new MomentSpec { id = "drible", minute = 40, keeperSkill = 0.5f, defenderSkill = 0.5f });
                    mc.PreviewTrick(kind);
                    float dur = RumoAoTopo.Gameplay.Dribbles.Duration(kind);
                    for (int f = 0; f < 4; f++)
                    {
                        Ui($"50_drible_{kind}_{f}.png");
                        for (float t = 0f; t < dur / 3.2f; t += 0.02f) { mc.Step(0.02f); mc.Ball.Step(0.02f); }
                    }
                }
                game.PlayMoment();
                Ui("20_lance_inicio.png");
                game.Moment.PreviewAim(new Vector3(-2.4f, 1.4f, Pitch.GoalZ));
                Ui("21_lance_deslize.png");
                game.Moment.PreviewContact(new Vector2(-0.35f, -0.25f));
                Ui("22_batida_conduzindo.png");
                game.PlayMoment();
                game.Moment.PreviewIncoming(ContactKind.Cross);
                Ui("21b_cruzamento_espera.png");
                game.Moment.PreviewAim(new Vector3(1.5f, 1.4f, Pitch.GoalZ));
                Ui("21c_cruzamento_deslize.png");
                game.Moment.PreviewContact(new Vector2(0.1f, 0.3f), 0.5f);
                Ui("22b_batida_cruzamento.png");
                game.SimulateRest();
                game.Cutscenes.Skip();
                Ui("23_fim_de_jogo.png");
                {
                    // cenas de fim de jogo: hat-trick e derrota
                    var csp = game.Cutscenes;
                    csp.FastForward = true;
                    game.SetScreen(GameScreen.Cutscene);
                    var ht = new RumoAoTopo.MatchFlow.MatchReport { goalsFor = 4, goalsAgainst = 1, heroGoals = 3, rating = 9.1f };
                    Scene(csp, csp.PostMatch(ht, game.Moment, "Joaozinho"), new[] { 1, 2 }, "27_fim_hattrick", Ui);
                    var loss = new RumoAoTopo.MatchFlow.MatchReport { goalsFor = 0, goalsAgainst = 1, rating = 5.9f };
                    Scene(csp, csp.PostMatch(loss, game.Moment, "Joaozinho"), new[] { 1, 2 }, "28_fim_derrota", Ui);
                    csp.FastForward = false;
                }
                game.ShowTable();
                Ui("24_tabela.png");

                // uma temporada inteira simulada, para a tela "Minha carreira" ter histórico e taça
                var dir = game.Director;
                while (!dir.SeasonFinished)
                {
                    if (dir.NextFixture != null)
                        dir.ApplyPlayedMatch(new RumoAoTopo.MatchFlow.MatchReport { rating = 7.8f, goalsFor = 3, goalsAgainst = 0, heroGoals = 1, heroAssists = 1, shots = 2 });
                    else dir.SkipMatch();
                }
                // um jogo com hat-trick para mostrar o jornal
                game.PlayCareerMatch(false);
                game.Session.SimulateRemaining(game.Career.attributes, 0f, 0f);
                var rep = game.Session.Finish();
                rep.heroGoals = 3; rep.rating = 8.9f; rep.goalsFor = 4; rep.goalsAgainst = 1;
                var nsStory = new MatchStory { report = rep, player = game.Career.playerName, club = game.Director.Club.name, opponent = "Porto Real FC",
                    careerGoalsBefore = 5, careerMatchesBefore = 10, opponentPosition = 5 };
                typeof(PrototypeGame).GetProperty("LastNews").SetValue(game, Newspaper.Write(nsStory));
                game.SetScreen(GameScreen.Newspaper);
                Ui("26_jornal.png");

                game.EndCareerSeason();
                game.StayAtClub();
                game.OpenCareerStats();
                Ui("25_minha_carreira.png");

                // cenas de história (roteiro avançado passo a passo, sem esperar toques)
                var cs = game.Cutscenes;
                cs.FastForward = true;
                game.SetScreen(GameScreen.Cutscene);
                var club = game.Director.Club;
                Scene(cs, cs.PreTrial("Joaozinho", game.Moment.Hero != null ? PrototypeKits.Home : null), new[] { 1, 4 }, "30_cena_treino", Ui);
                Scene(cs, cs.PressConference("Joaozinho", club), new[] { 1, 5 }, "31_cena_coletiva", Ui);
                Scene(cs, cs.StadiumPresentation("Joaozinho", club), new[] { 1, 3 }, "32_cena_estadio", Ui);
            }
            finally
            {
                if (File.Exists(save)) File.Delete(save);
                if (hadSave) { File.Copy(backup, save, true); File.Delete(backup); }
                PlayerPrefs.SetInt("rat.tutorial.done", tutorial);
                PlayerPrefs.Save();
            }
        }

        public const string LoadingImagePath = "Assets/_Project/Resources/RumoAoTopo/Loading/loading.png";

        /// <summary>
        /// Gera a arte fixa da tela de carregamento: três jogadores em blocos no estádio noturno (alusão a estilos de
        /// craques — cabelo, número, cores —, sem nomes, rostos reais ou escudos).
        /// </summary>
        [MenuItem("Rumo ao Topo/Gerar imagem da tela de carregamento", priority = 61)]
        public static void RenderLoadingCli()
        {
            bool ok = false;
            try { RenderLoadingImage(); ok = true; }
            catch (System.Exception e) { Debug.LogError("[Preview] " + e); }
            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static void RenderLoadingImage()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var host = new GameObject("Jogo");
            var game = PrototypeBootstrap.Build(host, out var ui);
            ui.Canvas.enabled = false;
            var cam = Camera.main;
            Showroom.Frame = Showroom.Framing.Group;
            game.Moment.ShowLineup(PrototypeKits.Home, null);
            game.Moment.Hero.gameObject.SetActive(false);

            var actors = new GameObject("Elenco").transform;
            PlayerAvatar Make(string n, KitDef kit, Color skin, Color hair, HairStyle style, int number, float x, float scale,
                Color? hairTop = null, bool headband = false, int mouth = 0)
            {
                var look = PlayerLook.FromSeed(n, kit, skin, hair, new Color(0.12f, 0.12f, 0.16f), false, number);
                look.hairStyle = style;
                look.beard = false;
                look.eyes = 0;
                look.mouth = mouth;
                look.hairTop = hairTop;
                look.headband = headband;
                var a = PlayerAvatar.Create(n, look, actors);
                a.Place(Showroom.Origin + new Vector3(x, 0f, Mathf.Abs(x) * 0.25f), Showroom.CameraPos);
                a.transform.localScale = Vector3.one * scale;
                a.SetRing(null);
                a.PoseLocked = true;
                return a;
            }
            // centroavante alto, loiro de coque, celeste 9 — braços cruzados de "chefão"
            var nine = Make("Nove", KitDef.FromHex("celeste", "#6CABDD", "#FFFFFF", "#FFFFFF", "#6CABDD", KitPattern.Solid),
                new Color(0.98f, 0.86f, 0.76f), new Color(0.93f, 0.8f, 0.45f), HairStyle.Coque, 9, -1.0f, 1.12f);
            // punho fechado para cima, comemorando
            nine.ArmL.localRotation = Quaternion.Euler(0f, 0f, -14f);
            nine.ElbowL.localRotation = Quaternion.Euler(-18f, 0f, 0f);
            nine.ArmR.localRotation = Quaternion.Euler(-20f, 0f, 112f);
            nine.ElbowR.localRotation = Quaternion.Euler(-70f, 0f, 0f);
            nine.Head.localRotation = Quaternion.Euler(-6f, 8f, 0f);
            nine.Upper.localRotation = Quaternion.Euler(-4f, 0f, 0f);
            nine.KneeL.localRotation = Quaternion.Euler(8f, 0f, 0f);
            nine.LegL.localRotation = Quaternion.Euler(0f, 0f, -6f);
            nine.LegR.localRotation = Quaternion.Euler(0f, 0f, 6f);
            // camisa 10 de branco: moicano escuro com pontas loiras, faixa na cabeça, sorriso — acenando
            var ten = Make("Dez", KitDef.FromHex("branco", "#F7F7F7", "#1A1A1A", "#F7F7F7", "#F7F7F7", KitPattern.Solid),
                new Color(0.86f, 0.64f, 0.47f), new Color(0.2f, 0.14f, 0.1f), HairStyle.Moicano, 10, 0f, 1f, new Color(0.95f, 0.82f, 0.45f), true, 1);
            ten.ArmR.localRotation = Quaternion.Euler(-10f, 0f, 135f);
            ten.ElbowR.localRotation = Quaternion.Euler(-40f, 0f, 0f);
            ten.ArmL.localRotation = Quaternion.Euler(10f, 0f, -12f);
            ten.ElbowL.localRotation = Quaternion.Euler(-30f, 0f, 0f);
            ten.Head.localRotation = Quaternion.Euler(-5f, -10f, 4f);
            ten.Upper.localRotation = Quaternion.Euler(0f, -6f, 3f);
            ten.KneeR.localRotation = Quaternion.Euler(14f, 0f, 0f);
            // ponta jovem e franzino, cacheado, listras azul e grená 19 — braços abertos comemorando
            var nineteen = Make("Dezenove", KitDef.FromHex("azulgrena", "#A50044", "#1B4A9C", "#1B3A7C", "#1B3A7C", KitPattern.Stripes),
                new Color(0.58f, 0.39f, 0.26f), new Color(0.08f, 0.06f, 0.05f), HairStyle.Cacheado, 19, 1.0f, 0.94f, null, false, 2);
            nineteen.ArmL.localRotation = Quaternion.Euler(14f, 0f, -55f);
            nineteen.ArmR.localRotation = Quaternion.Euler(14f, 0f, 55f);
            nineteen.ElbowL.localRotation = Quaternion.Euler(-25f, 0f, 0f);
            nineteen.ElbowR.localRotation = Quaternion.Euler(-25f, 0f, 0f);
            nineteen.Upper.localRotation = Quaternion.Euler(-8f, 0f, 0f);
            nineteen.Head.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            // confete nítido na frente (camada dos jogadores) e fogos ao fundo
            var confetti = Particles.Confetti(Showroom.Origin + new Vector3(0f, 5.5f, 1f), UiKit.Yellow, UiKit.Grass, actors);
            foreach (var t in confetti.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = PlayerAvatar.PlayersLayer;
            confetti.GetComponent<ParticleSystem>().Simulate(4f, true, true);
            foreach (var fx in new[] { new Vector3(-20f, 16f, 58f), new Vector3(18f, 19f, 62f) })
                Particles.Fireworks(fx, actors).GetComponent<ParticleSystem>().Simulate(0.55f, true, true);

            cam.GetComponent<MomentCamera>().Snap();
            Directory.CreateDirectory(Path.GetDirectoryName(LoadingImagePath));
            Directory.CreateDirectory(OutDir);
            RenderTo(cam, LoadingImagePath, 1080, 1920);
            File.Copy(LoadingImagePath, Path.Combine(OutDir, "00_carregamento_arte.png"), true);
            AssetDatabase.ImportAsset(LoadingImagePath);
            Showroom.Frame = Showroom.Framing.Home;
            Debug.Log("[Preview] Arte da tela de carregamento: " + LoadingImagePath);
        }

        /// <summary>Avança um roteiro (com sub-rotinas) e fotografa nas falas pedidas.</summary>
        static void Scene(Cutscenes cs, System.Collections.IEnumerator script, int[] lines, string prefix, System.Action<string> shot)
        {
            var stack = new Stack<System.Collections.IEnumerator>();
            stack.Push(script);
            int start = cs.LineVersion, next = 0, guard = 0;
            while (stack.Count > 0 && next < lines.Length && guard++ < 20000)
            {
                var top = stack.Peek();
                if (!top.MoveNext()) { stack.Pop(); continue; }
                if (top.Current is System.Collections.IEnumerator e) stack.Push(e);
                if (cs.LineVersion - start == lines[next])
                {
                    shot($"{prefix}_{lines[next]}.png");
                    next++;
                }
            }
        }

        static void Place(Camera cam, Vector3 pos, Vector3 look, float fov)
        {
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation(look - pos);
            cam.fieldOfView = fov;
        }

        static void Shot(Camera cam, string file) => RenderTo(cam, Path.Combine(OutDir, file), 720, 1280);

        static void RenderTo(Camera cam, string path, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            cam.aspect = w / (float)h;
            var rig = cam.GetComponent<CameraRig>();
            if (rig != null)
            {
                rig.Sync();
                if (rig.Background.enabled)
                {
                    rig.Background.aspect = cam.aspect;
                    rig.Background.targetTexture = rt;
                    rig.Background.Render();
                    rig.Background.targetTexture = null;
                }
            }
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
    }
}
