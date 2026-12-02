using System;
using System.Collections;
using System.Collections.Generic;
using RumoAoTopo.Core;
using RumoAoTopo.Data;
using RumoAoTopo.World;
using UnityEngine;

namespace RumoAoTopo.Gameplay
{
    /// <summary>
    /// Cenas de história com falas: antes da peneira (treino no campinho + conversa com o Seu Zé), coletiva de imprensa
    /// humilde ao assinar com clube pequeno e apresentação no estádio lotado ao assinar com clube grande.
    /// Toque avança a fala; "Pular" encerra.
    /// </summary>
    public sealed partial class Cutscenes : MonoBehaviour
    {
        public MomentController Moment;

        /// <summary>Quem fala (null = narração).</summary>
        public string Speaker { get; private set; }
        public string Line { get; private set; }
        public int LineVersion { get; private set; }
        public bool Playing { get; private set; }
        /// <summary>Prévias do editor: falas não esperam toque e caminhadas viram teletransporte.</summary>
        public bool FastForward;
        /// <summary>Cena de partida (entrada/fim de jogo): legendas de transmissão e um toque pula tudo.</summary>
        public bool Broadcast { get; private set; }

        Action _done;
        bool _advance;
        readonly List<PlayerAvatar> _npcs = new List<PlayerAvatar>();
        readonly List<Coroutine> _loops = new List<Coroutine>();
        readonly List<GameObject> _props = new List<GameObject>();
        PlayerAvatar Hero => Moment.Hero;
        BallController Ball => Moment.Ball;
        MomentCamera Cam => Moment.Camera;

        public void Play(IEnumerator script, Action done)
        {
            StopAllCoroutines();
            Cleanup();
            _done = done;
            Broadcast = false;
            Playing = true;
            StartCoroutine(Run(script));
        }

        IEnumerator Run(IEnumerator script)
        {
            yield return script;
            Finish();
        }

        public void Advance() => _advance = true;

        public void Skip()
        {
            if (!Playing) return;
            StopAllCoroutines();
            Finish();
        }

        void Finish()
        {
            Cleanup();
            Playing = false;
            Broadcast = false;
            Speaker = Line = null;
            var d = _done;
            _done = null;
            d?.Invoke();
        }

        void Cleanup()
        {
            _loops.Clear();
            foreach (var n in _npcs) if (n != null) n.gameObject.SetActive(false);
            foreach (var p in _props) if (p != null) Obj.Kill(p);
            _props.Clear();
            Look.Excite(0f, 0f);
            if (Moment != null)
            {
                Hero.ResetPose();
                Ball.Stop();
            }
        }

        // ======================= Blocos do roteiro =======================

        IEnumerator Say(string speaker, string text, float auto = 9f)
        {
            Speaker = speaker;
            Line = text;
            LineVersion++;
            _advance = false;
            yield return null; // ignora o toque que iniciou a cena
            if (FastForward) yield break;
            _advance = false;
            float t = 0f;
            while (!_advance && t < auto)
            {
                t += Time.unscaledDeltaTime;
                Cam.CinePos += _drift * Time.unscaledDeltaTime; // aproximação lenta (respiro de cinema)
                yield return null;
            }
        }

        Vector3 _drift;

        void Shot(Vector3 pos, Vector3 look, float fov, float smooth = 0.9f, bool snap = false)
        {
            _drift = (look - pos).normalized * 0.09f;
            Cam.Mode = CamMode.Cinematic;
            Cam.CinePos = pos;
            Cam.CineLook = look;
            Cam.CineFov = fov;
            Cam.CineSmooth = smooth;
            if (snap) Cam.Snap();
        }

        void Loop(IEnumerator r) => _loops.Add(StartCoroutine(r));

        void StopLoops()
        {
            foreach (var c in _loops) if (c != null) StopCoroutine(c);
            _loops.Clear();
            Hero.ResetPose();
            foreach (var n in _npcs) if (n != null && n.gameObject.activeSelf) n.ResetPose();
        }

        PlayerAvatar Npc(string name, KitDef kit, Color skin, Color hair, HairStyle style, bool beard)
        {
            foreach (var n in _npcs)
                if (n != null && n.name == name) { n.gameObject.SetActive(true); n.ResetPose(); return n; }
            var look = PlayerLook.FromSeed(name, kit, skin, hair, new Color(0.15f, 0.15f, 0.18f), false, 0);
            look.hairStyle = style;
            look.beard = beard;
            var a = PlayerAvatar.Create(name, look, transform);
            _npcs.Add(a);
            return a;
        }

        // ======================= Animações =======================

        /// <summary>Embaixadinhas: pé direito, pé esquerdo... e de vez em quando de cabeça.</summary>
        IEnumerator Juggle(PlayerAvatar a)
        {
            a.PoseLocked = true;
            var up = Vector3.up;
            int i = 0;
            Vector3 Contact(int k)
            {
                var tr = a.transform;
                if (k % 6 == 5) return tr.position + tr.forward * 0.12f + up * 2.0f;
                return tr.position + tr.forward * 0.32f + tr.right * (k % 2 == 0 ? 0.1f : -0.1f) + up * 0.32f;
            }
            var from = Contact(0);
            while (true)
            {
                var to = Contact(i + 1);
                float T = 0.5f, apex = Mathf.Max(from.y, to.y) + 0.65f;
                var leg = (i + 1) % 2 == 0 ? a.LegR : a.LegL;
                bool header = (i + 1) % 6 == 5;
                for (float t = 0f; t < T; t += Time.deltaTime)
                {
                    float k = t / T;
                    var p = Vector3.Lerp(from, to, k);
                    p.y = Mathf.Lerp(from.y, to.y, k) + (apex - Mathf.Max(from.y, to.y)) * 4f * k * (1f - k);
                    Ball.Teleport(p);
                    float lift = k > 0.7f ? (k - 0.7f) / 0.3f : 0f;
                    if (!header)
                    {
                        leg.localRotation = Quaternion.Euler(-48f * lift, 0f, 0f);
                        (leg == a.LegR ? a.KneeR : a.KneeL).localRotation = Quaternion.Euler(Mathf.Lerp(10f, 55f, lift), 0f, 0f);
                    }
                    a.Upper.localRotation = Quaternion.Euler(6f + 4f * lift, 0f, (leg == a.LegR ? -3f : 3f) * lift);
                    a.ElbowL.localRotation = a.ElbowR.localRotation = Quaternion.Euler(-40f, 0f, 0f);
                    a.Head.localRotation = Quaternion.Euler(header ? -25f * lift : -18f, 0f, 0f);
                    a.ArmL.localRotation = Quaternion.Euler(0f, 0f, -25f);
                    a.ArmR.localRotation = Quaternion.Euler(0f, 0f, 25f);
                    yield return null;
                }
                a.LegL.localRotation = a.LegR.localRotation = Quaternion.identity;
                from = to;
                i++;
            }
        }

        /// <summary>Chutes seguidos no golzinho.</summary>
        IEnumerator ShootDrill(PlayerAvatar a, Vector3 goal)
        {
            while (true)
            {
                var start = a.transform.position + a.transform.forward * 0.45f + Vector3.up * Pitch.BallRadius;
                Ball.Teleport(start);
                yield return new WaitForSeconds(0.5f);
                a.PlayKick();
                yield return new WaitForSeconds(0.2f);
                var target = goal + new Vector3(UnityEngine.Random.Range(-1.2f, 1.2f), UnityEngine.Random.Range(0.3f, 1.2f), 0f);
                for (float t = 0f; t < 0.6f; t += Time.deltaTime)
                {
                    float k = t / 0.6f;
                    var p = Vector3.Lerp(start, target, k);
                    p.y += 4f * 0.8f * k * (1f - k);
                    Ball.Teleport(p);
                    yield return null;
                }
                yield return new WaitForSeconds(0.6f);
            }
        }

        /// <summary>Gestos de quem está falando (mão e cabeça).</summary>
        /// <summary>Fala com gestos: mão que acompanha o ritmo, cabeça acenando, peso trocando de perna, respiração.</summary>
        static IEnumerator Talk(PlayerAvatar a)
        {
            a.PoseLocked = true;
            float t = UnityEngine.Random.value * 3f;
            float seed = UnityEngine.Random.value * 10f;
            while (true)
            {
                t += Time.deltaTime;
                // gesto em "batidas" irregulares (soma de senos), não um vaivém mecânico
                float g = Mathf.Clamp01(0.5f + 0.35f * Mathf.Sin(t * 2.3f + seed) + 0.25f * Mathf.Sin(t * 5.1f));
                float g2 = Mathf.Clamp01(0.5f + 0.4f * Mathf.Sin(t * 1.7f + seed * 2f));
                a.ArmR.localRotation = Quaternion.Euler(-18f - 30f * g, -10f, 14f + 8f * g);
                a.ElbowR.localRotation = Quaternion.Euler(-55f - 35f * g, 0f, 0f);
                a.ArmL.localRotation = Quaternion.Euler(-8f - 18f * g2, 8f, -10f);
                a.ElbowL.localRotation = Quaternion.Euler(-25f - 40f * g2, 0f, 0f);
                a.Head.localRotation = Quaternion.Euler(Mathf.Sin(t * 3.4f) * 4f + 2f, Mathf.Sin(t * 0.9f + seed) * 8f, Mathf.Sin(t * 1.3f) * 2f);
                float sway = Mathf.Sin(t * 0.8f + seed);
                a.Upper.localRotation = Quaternion.Euler(2f, Mathf.Sin(t * 0.6f) * 4f, sway * 2.5f);
                a.Upper.localPosition = PlayerAvatar.UpperRest + Vector3.up * (Mathf.Sin(t * 2.2f) * 0.008f);
                a.KneeL.localRotation = Quaternion.Euler(4f + Mathf.Max(0f, sway) * 9f, 0f, 0f);
                a.KneeR.localRotation = Quaternion.Euler(4f + Mathf.Max(0f, -sway) * 9f, 0f, 0f);
                yield return null;
            }
        }

        static IEnumerator Wave(PlayerAvatar a)
        {
            a.PoseLocked = true;
            float t = 0f;
            while (true)
            {
                t += Time.deltaTime;
                a.ArmR.localRotation = Quaternion.Euler(-10f, 0f, 145f + Mathf.Sin(t * 7f) * 12f);
                a.ElbowR.localRotation = Quaternion.Euler(-25f + Mathf.Sin(t * 7f + 1f) * 18f, 0f, 0f);
                a.ArmL.localRotation = Quaternion.Euler(0f, 0f, -8f);
                a.Head.localRotation = Quaternion.Euler(-8f, Mathf.Sin(t * 0.7f) * 18f, 0f);
                a.Upper.localRotation = Quaternion.Euler(-3f, Mathf.Sin(t * 0.7f) * 8f, 0f);
                yield return null;
            }
        }

        /// <summary>Segura a camisa (com o número nas costas) na frente do peito, braços estendidos.</summary>
        void HoldShirt(PlayerAvatar a)
        {
            a.PoseLocked = true;
            a.ArmL.localRotation = Quaternion.Euler(-40f, 0f, -16f);
            a.ArmR.localRotation = Quaternion.Euler(-40f, 0f, 16f);
            a.ElbowL.localRotation = a.ElbowR.localRotation = Quaternion.Euler(-55f, 0f, 0f);
            a.Head.localRotation = Quaternion.Euler(-4f, 0f, 0f);
            var mb = new MeshBuilder();
            float w = 0.3f, h = 0.32f;
            mb.Quad(new Vector3(w, -h, 0f), new Vector3(-w, -h, 0f), new Vector3(-w, h, 0f), new Vector3(w, h, 0f), Vector3.forward,
                PlayerLook.ShirtBack, new Color32(255, 255, 255, 255));
            var prop = mb.ToObject("CamisaErguida", a.Upper, a.AtlasMaterial);
            prop.transform.localPosition = new Vector3(0f, 0.16f, 0.44f); // na altura do peito: o rosto fica à mostra
            prop.layer = PlayerAvatar.PlayersLayer;
            _props.Add(prop);
        }

        /// <summary>Flashes de câmera fotográfica piscando nas posições dadas.</summary>
        IEnumerator Flashes(Vector3[] spots, float rate)
        {
            var mat = MaterialFactory.Transparent("blob", ProceduralTextures.Blob);
            var quads = new List<GameObject>();
            foreach (var s in spots)
            {
                var mb = new MeshBuilder();
                mb.Quad(new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f),
                    Vector3.back, new Rect(0f, 0f, 1f, 1f), new Color32(255, 255, 255, 255));
                var g = mb.ToObject("Flash", transform, mat);
                g.transform.position = s;
                g.SetActive(false);
                quads.Add(g);
                _props.Add(g);
            }
            while (true)
            {
                var q = quads[UnityEngine.Random.Range(0, quads.Count)];
                q.transform.rotation = Quaternion.LookRotation(q.transform.position - Cam.transform.position);
                q.transform.localScale = Vector3.one * UnityEngine.Random.Range(0.6f, 1.1f);
                q.SetActive(true);
                yield return new WaitForSeconds(0.07f);
                q.SetActive(false);
                yield return new WaitForSeconds(UnityEngine.Random.Range(0.1f, 1f) / rate);
            }
        }

        // ======================= Roteiros =======================

        static readonly KitDef Tracksuit = KitDef.FromHex("agasalho", "#24305E", "#FFFFFF", "#24305E", "#24305E", KitPattern.Band);
        static readonly KitDef Suit = KitDef.FromHex("terno", "#2E3138", "#F2F2F2", "#2E3138", "#1A1A1A", KitPattern.Solid);
        static readonly KitDef[] Casual =
        {
            KitDef.FromHex("casual1", "#5E7FB8", "#FFFFFF", "#3A3F52", "#222222", KitPattern.Solid),
            KitDef.FromHex("casual2", "#B8655E", "#FFFFFF", "#3A3F52", "#222222", KitPattern.Solid),
            KitDef.FromHex("casual3", "#6EA868", "#FFFFFF", "#2A2E3A", "#222222", KitPattern.Solid),
            KitDef.FromHex("casual4", "#D9D9D9", "#333333", "#2A2E3A", "#222222", KitPattern.Solid),
        };

        /// <summary>Antes da peneira: treino de madrugada no campinho e a conversa com o Seu Zé.</summary>
        public IEnumerator PreTrial(string playerName, KitDef kit)
        {
            Look.SetNight(false);
            CutsceneSets.EnsureCampinho();
            Moment.Stage();
            Moment.SetKits(kit, kit);
            var c = CutsceneSets.Campinho;

            // 1. embaixadinhas
            Hero.Place(c + new Vector3(0f, 0f, 1f), c + new Vector3(2f, 0f, -4f));
            Shot(c + new Vector3(1.9f, 1.25f, -2.4f), c + new Vector3(0.2f, 1.05f, 1f), 42f, 0.9f, true);
            Loop(Juggle(Hero));
            yield return Say(null, "Seis da manhã. O bairro ainda dorme... e você já está no campinho.");

            // 2. chutes no golzinho
            StopLoops();
            Hero.Place(c + new Vector3(0f, 0f, 5f), c + new Vector3(0f, 0f, 14f));
            Shot(c + new Vector3(-5f, 2.6f, 0f), c + new Vector3(0f, 0.8f, 10f), 50f);
            Loop(ShootDrill(Hero, c + new Vector3(0f, 0f, 14f)));
            yield return Say(null, "Mil chutes por semana. Todo santo dia, faça chuva ou faça sol.");

            // 3. chega o Seu Zé
            StopLoops();
            Ball.Teleport(c + new Vector3(0.6f, Pitch.BallRadius, 3.6f));
            var ze = Npc("SeuZe", Tracksuit, new Color(0.55f, 0.37f, 0.25f), new Color(0.82f, 0.82f, 0.85f), HairStyle.Raspado, true);
            ze.Place(c + new Vector3(-7f, 0f, 3.2f), c);
            Hero.Place(c + new Vector3(0.7f, 0f, 3.4f), c + new Vector3(-3f, 0f, 3.4f));
            if (FastForward) ze.Place(c + new Vector3(-1.1f, 0f, 3.2f), Hero.transform.position);
            else ze.WalkTo(c + new Vector3(-1.1f, 0f, 3.2f), 3.2f, Hero.transform.position);
            Shot(c + new Vector3(-0.2f, 1.55f, -1.9f), c + new Vector3(-0.2f, 1.25f, 3.3f), 40f);
            yield return Say("SEU ZÉ", "Ô, moleque! Chega aqui um minutinho.");
            Loop(Talk(ze));
            Shot(c + new Vector3(1.9f, 1.75f, 2.2f), c + new Vector3(-1.1f, 1.5f, 3.3f), 40f); // por cima do ombro do jogador
            yield return Say("SEU ZÉ", "Domingo tem peneira no campo do Amigos da Várzea. Vai ter olheiro de clube profissional na arquibancada.");
            StopLoops();
            Loop(Talk(Hero));
            Shot(c + new Vector3(-2.3f, 1.75f, 2.3f), c + new Vector3(0.7f, 1.5f, 3.4f), 40f); // por cima do ombro do Seu Zé
            yield return Say(playerName.ToUpperInvariant(), "Eu vou estar lá, Seu Zé. Pode apostar.");
            StopLoops();
            Loop(Talk(ze));
            Shot(c + new Vector3(-0.2f, 1.55f, -1.9f), c + new Vector3(-0.2f, 1.25f, 3.3f), 40f);
            yield return Say("SEU ZÉ", "Joga simples e chuta com vontade. E lembra: bate embaixo da bola que ela sobe por cima da barreira.");
            StopLoops();
        }

        /// <summary>Clube pequeno: coletiva de imprensa humilde na salinha do clube.</summary>
        public IEnumerator PressConference(string playerName, ClubDef club)
        {
            Look.SetNight(false);
            CutsceneSets.EnsurePressRoom(club);
            Moment.Stage();
            var kit = club?.ToKit() ?? PrototypeKits.Home;
            Moment.SetKits(kit, kit);
            var p = CutsceneSets.PressRoom;
            string clubName = club?.name ?? "clube";

            Hero.Place(p + new Vector3(0.55f, 0f, 2.0f), p + new Vector3(0.55f, 0f, -5f));
            var boss = Npc("Dirigente", Suit, new Color(0.93f, 0.76f, 0.62f), new Color(0.15f, 0.12f, 0.1f), HairStyle.Curto, false);
            boss.Place(p + new Vector3(-0.85f, 0f, 2.0f), p + new Vector3(-0.85f, 0f, -5f));
            var press = new List<PlayerAvatar>();
            Vector3[] spots = { new Vector3(-2.5f, 0f, -2.0f), new Vector3(0f, 0f, -2.1f), new Vector3(2.5f, 0f, -2.0f), new Vector3(-1.3f, 0f, -3.6f) };
            Color[] skins = { new Color(0.96f, 0.8f, 0.68f), new Color(0.6f, 0.4f, 0.27f), new Color(0.85f, 0.65f, 0.5f), new Color(0.4f, 0.27f, 0.18f) };
            for (int i = 0; i < spots.Length; i++)
            {
                var j = Npc("Jornalista" + i, Casual[i], skins[i], new Color(0.12f, 0.1f, 0.08f), (HairStyle)(i * 2 % 7), i == 3);
                j.Place(p + spots[i], p + new Vector3(0f, 0f, 2f));
                press.Add(j);
            }
            var flashSpots = new Vector3[spots.Length];
            for (int i = 0; i < spots.Length; i++) flashSpots[i] = p + spots[i] + new Vector3(0.1f, 1.75f, 0.35f);
            Loop(Flashes(flashSpots, 1.2f));

            Shot(p + new Vector3(3.6f, 2.5f, -4.6f), p + new Vector3(-0.2f, 1.2f, 1.6f), 46f, 0.9f, true); // de lado, por cima dos jornalistas
            yield return Say(null, $"Uma sala pequena, quatro jornalistas e muita expectativa: o {clubName} apresenta seu novo reforço.");

            Loop(Talk(boss));
            Shot(p + new Vector3(-0.7f, 1.55f, -1.0f), p + new Vector3(-0.85f, 1.45f, 2f), 32f);
            yield return Say("DIRIGENTE", $"É um garoto de 16 anos, com muita vontade. Aqui no {clubName} ele vai ter a primeira chance.");

            StopLoops();
            Loop(Flashes(flashSpots, 1.2f));
            Loop(Talk(press[1]));
            Shot(p + new Vector3(0.9f, 1.7f, -4.2f), p + new Vector3(0.45f, 1.35f, 2f), 40f);
            yield return Say("JORNALISTA", $"{playerName}, qual é o seu sonho no futebol?");

            Loop(Talk(Hero));
            Shot(p + new Vector3(0.4f, 1.55f, -0.8f), p + new Vector3(0.55f, 1.45f, 2f), 32f);
            yield return Say(playerName.ToUpperInvariant(), $"Ajudar o {clubName} a crescer. E um dia... chegar à seleção.");

            StopLoops();
            Loop(Flashes(flashSpots, 4f));
            HoldShirt(Hero);
            Shot(p + new Vector3(0.4f, 1.6f, -3.0f), p + new Vector3(0.5f, 1.4f, 2f), 46f);
            yield return Say(null, "Camisa na mão, flashes e um sorriso tímido. A caminhada começa agora.");
            StopLoops();
        }

        /// <summary>Clube grande: apresentação no estádio lotado, embaixadinhas e camisa erguida para a torcida.</summary>
        public IEnumerator StadiumPresentation(string playerName, ClubDef club)
        {
            Look.SetNight(true);
            Moment.Stage();
            var kit = club?.ToKit() ?? PrototypeKits.Home;
            Moment.SetKits(kit, kit);
            string clubName = club?.name ?? "clube";
            int fans = 30 + (club != null ? club.reputation / 3 : 20);
            Hero.Place(new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, -10f));
            Look.Excite(0.45f, 60f);
            // palco redondo com anel de luz, confete nas cores do clube e fogos na arquibancada
            var stage = new MeshBuilder();
            stage.Box(new Vector3(0f, -0.07f, 0f), new Vector3(3.2f, 0.16f, 3.2f), kit.primary);
            stage.Box(new Vector3(0f, 0.004f, 0f), new Vector3(2.7f, 0.01f, 2.7f), new Color32(255, 255, 255, 0));
            stage.Box(new Vector3(0f, 0.008f, 0f), new Vector3(2.4f, 0.01f, 2.4f), kit.primary);
            var st = stage.ToObject("Palco", transform, MaterialFactory.Crowd());
            _props.Add(st);
            _props.Add(Particles.Confetti(new Vector3(0f, 9f, 0f), kit.primary, kit.secondary, transform));
            foreach (var fx in new[] { new Vector3(-22f, 18f, 60f), new Vector3(0f, 22f, 64f), new Vector3(22f, 18f, 60f) })
                _props.Add(Particles.Fireworks(fx, transform));

            Loop(Wave(Hero));
            Loop(Orbit(new Vector3(0f, 1.2f, 0f), 10f, 5f, 18f));
            yield return Say(null, $"{fans} mil torcedores no estádio só para ver a chegada de {playerName}.");

            StopLoops();
            Loop(Juggle(Hero));
            Shot(new Vector3(1.8f, 1.2f, -3.2f), new Vector3(0f, 1.1f, 0f), 42f);
            yield return Say(null, "Embaixadinhas para a torcida. A arquibancada canta o seu nome.");

            StopLoops();
            Ball.Teleport(new Vector3(0f, Pitch.BallRadius, -900f));
            HoldShirt(Hero);
            Shot(new Vector3(0f, 1.5f, -4.0f), new Vector3(0f, 1.3f, 0f), 44f);
            yield return Say(clubName.ToUpperInvariant(), $"Bem-vindo, {playerName}! A camisa agora é sua.");
            StopLoops();
            Look.Excite(0f, 0f);
        }

        IEnumerator Orbit(Vector3 center, float radius, float height, float degPerSec)
        {
            float a = 200f;
            Cam.Mode = CamMode.Cinematic;
            Cam.CineFov = 50f;
            Cam.CineSmooth = 0.4f;
            while (true)
            {
                a += degPerSec * Time.unscaledDeltaTime;
                Cam.CinePos = center + Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, radius) + Vector3.up * height;
                Cam.CineLook = center;
                yield return null;
            }
        }
    }
}
