using System.Collections;
using System.Collections.Generic;
using RumoAoTopo.Core;
using RumoAoTopo.Data;
using RumoAoTopo.MatchFlow;
using RumoAoTopo.World;
using UnityEngine;

namespace RumoAoTopo.Gameplay
{
    /// <summary>
    /// Cenas da partida, com legendas de transmissão (um toque pula tudo):
    /// entrada (túnel do vestiário, saída para o gramado, times perfilados) e fim de jogo conforme o que aconteceu
    /// (hat-trick com a bola do jogo, atuação de gala, vitória, empate, derrota, goleada sofrida, jogo ruim, peneira).
    /// </summary>
    public sealed partial class Cutscenes
    {
        static readonly KitDef RefereeKit = KitDef.FromHex("arbitro", "#161616", "#F2D21B", "#161616", "#161616", KitPattern.Solid);

        List<PlayerAvatar> Ours()
        {
            var l = new List<PlayerAvatar> { Hero };
            foreach (var m in Moment.MatePool) l.Add(m);
            return l;
        }

        List<PlayerAvatar> Theirs()
        {
            var l = new List<PlayerAvatar>();
            foreach (var d in Moment.RivalPool) l.Add(d);
            l.Add(Moment.Keeper);
            return l;
        }

        static void Show(PlayerAvatar a, Vector3 pos, Vector3 look)
        {
            a.gameObject.SetActive(true);
            a.SetVisible(true);
            a.SetRing(null);
            a.Place(pos, look);
        }

        PlayerAvatar Referee() => Npc("Arbitro", RefereeKit, new Color(0.78f, 0.58f, 0.42f), new Color(0.12f, 0.1f, 0.08f), HairStyle.Raspado, false);

        void Walk(PlayerAvatar a, Vector3 to, float seconds, Vector3? face = null)
        {
            if (FastForward) { a.transform.position = to; if (face.HasValue) a.FaceTowards(face.Value); return; }
            a.WalkTo(to, seconds, face);
        }

        // ======================= Entrada em campo =======================

        public IEnumerator MatchIntro(string home, string away, MomentController moment, bool trial)
        {
            Broadcast = true;
            Moment.Stage();
            var ours = Ours();
            var theirs = Theirs();
            Color32 ourColor = Moment.OurKit != null ? (Color32)Moment.OurKit.primary : new Color32(30, 140, 80, 255);
            Sfx.Crowd(0.6f);

            if (!trial)
            {
                // 1) túnel: duas filas andando para a luz, árbitro na frente
                CutsceneSets.EnsureTunnel(ourColor);
                var t = CutsceneSets.Tunnel;
                var refe = Referee();
                Show(refe, t + new Vector3(0f, 0f, 1.5f), t + new Vector3(0f, 0f, 30f));
                for (int i = 0; i < ours.Count; i++)
                    Show(ours[i], t + new Vector3(-0.75f, 0f, -0.2f - i * 1.5f), t + new Vector3(-0.75f, 0f, 30f));
                for (int i = 0; i < theirs.Count; i++)
                    Show(theirs[i], t + new Vector3(0.75f, 0f, -0.2f - i * 1.5f), t + new Vector3(0.75f, 0f, 30f));
                Walk(refe, refe.transform.position + Vector3.forward * 5f, 7f);
                foreach (var a in ours) Walk(a, a.transform.position + Vector3.forward * 5f, 7f);
                foreach (var a in theirs) Walk(a, a.transform.position + Vector3.forward * 5f, 7f);
                Shot(t + new Vector3(0.3f, 1.5f, 7.5f), t + new Vector3(-0.3f, 1.3f, -1f), 50f, 1.6f, true);
                _drift = Vector3.forward * 0.8f; // a câmera recua junto com as filas
                yield return Say(null, $"{home.ToUpperInvariant()}  x  {away.ToUpperInvariant()}", 2.8f);

                // 2) rosto do seu jogador: concentração
                Shot(Hero.transform.position + new Vector3(0.5f, 1.6f, 1.6f), Hero.transform.position + Vector3.up * 1.45f, 34f, 0.3f, true);
                Loop(Follow(Hero, new Vector3(0.45f, 1.6f, 1.5f), Vector3.up * 1.45f));
                yield return Say(null, "Respira fundo. A torcida já está cantando lá fora.", 2.6f);
                StopLoops();
            }

            // 3) saída para o gramado: as filas surgem da boca do túnel, flashes e torcida
            var mouth = CutsceneSets.TunnelMouth(transform, ourColor);
            _props.Add(mouth);
            var start = new Vector3(-Pitch.HalfWidth - 2f, 0f, 0f);
            var refe2 = Referee();
            Show(refe2, start + new Vector3(4f, 0f, 0f), new Vector3(0f, 0f, 0f));
            Walk(refe2, new Vector3(-2.5f, 0f, 0f), 8f, new Vector3(-2.5f, 0f, -20f));
            for (int i = 0; i < ours.Count; i++)
            {
                Show(ours[i], start + new Vector3(2.5f - i * 1.6f, 0f, -1f), Vector3.zero);
                Walk(ours[i], new Vector3(-1f + i * 1.3f - 3f, 0f, -1.2f), 8.5f + i * 0.2f, new Vector3(-1f + i * 1.3f - 3f, 0f, -20f));
            }
            for (int i = 0; i < theirs.Count; i++)
            {
                Show(theirs[i], start + new Vector3(2.5f - i * 1.6f, 0f, 1f), Vector3.zero);
                Walk(theirs[i], new Vector3(-1f + i * 1.3f - 3f, 0f, 1.4f), 8.5f + i * 0.2f, new Vector3(-1f + i * 1.3f - 3f, 0f, -20f));
            }
            Look.Excite(0.4f, 12f);
            Sfx.Play(SfxId.Cheer);
            Loop(Flashes(new[] { new Vector3(-30f, 2.5f, -9f), new Vector3(-26f, 3f, -10f), new Vector3(-33f, 4f, -11f), new Vector3(-22f, 2.5f, -10f) }, 3f));
            Shot(new Vector3(-24f, 1.4f, -9f), new Vector3(-31f, 1.3f, 0f), 46f, 0.8f, true);
            _drift = Vector3.right * 0.6f;
            yield return Say(null, trial ? "Peneira no Amigos da Várzea. Olheiros na arquibancada." : "Os times entram em campo. A torcida explode!", 3.2f);

            // 4) perfilados: travelling lateral pelos rostos, termina no seu jogador
            StopLoops();
            for (int i = 0; i < ours.Count; i++) Show(ours[i], new Vector3(-6.5f + i * 1.25f, 0f, -1.2f), new Vector3(-6.5f + i * 1.25f, 0f, -20f));
            for (int i = 0; i < theirs.Count; i++) Show(theirs[i], new Vector3(-6.5f + i * 1.25f, 0f, 1.4f), new Vector3(-6.5f + i * 1.25f, 0f, -20f));
            Show(refe2, new Vector3(-8.2f, 0f, 0f), new Vector3(-8.2f, 0f, -20f));
            Loop(Pan(new Vector3(-7f, 1.65f, -5.2f), new Vector3(1.5f, 1.65f, -5.2f), Vector3.forward * 4f + Vector3.down * 0.25f, 4.5f));
            yield return Say(null, "Perfilados. Hora do hino.", 3f);
            StopLoops();
            var hp = Hero.transform.position;
            Shot(hp + new Vector3(0.25f, 1.6f, -1.7f), hp + Vector3.up * 1.5f, 32f, 0.5f, true);
            yield return Say(null, "Agora é com você.", 1.8f);
            Sfx.Play(SfxId.Whistle);
            Look.Excite(0f, 0f);
        }

        IEnumerator Follow(PlayerAvatar a, Vector3 offset, Vector3 lookOffset)
        {
            Cam.Mode = CamMode.Cinematic;
            while (true)
            {
                var p = a.transform.position;
                Cam.CinePos = p + offset;
                Cam.CineLook = p + lookOffset;
                yield return null;
            }
        }

        IEnumerator Pan(Vector3 from, Vector3 to, Vector3 look, float seconds)
        {
            Cam.Mode = CamMode.Cinematic;
            Cam.CineFov = 34f;
            Cam.CineSmooth = 0.25f;
            Cam.CinePos = from;
            Cam.CineLook = from + look;
            Cam.Snap();
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = t / seconds;
                k = k * k * (3f - 2f * k);
                Cam.CinePos = Vector3.Lerp(from, to, k);
                Cam.CineLook = Cam.CinePos + look;
                yield return null;
            }
        }

        // ======================= Fim de jogo =======================

        public enum Ending { HatTrick, Gala, Win, Draw, Loss, Thrashed, BadGame, Trial }

        /// <summary>Qual cena de fim de jogo combina com a partida (a primeira regra que bate).</summary>
        public static Ending Pick(MatchReport r, bool trial)
        {
            if (trial) return Ending.Trial;
            if (r.heroGoals >= 3) return Ending.HatTrick;
            if (r.goalsAgainst - r.goalsFor >= 3) return Ending.Thrashed;
            if (r.Lost) return Ending.Loss;
            if (r.Won && r.rating < 5.5f) return Ending.BadGame;
            if (r.Won && (r.rating >= 8f || r.heroGoals >= 2)) return Ending.Gala;
            if (r.Won) return Ending.Win;
            return Ending.Draw;
        }

        public IEnumerator PostMatch(MatchReport r, MomentController moment, string playerName, bool trial = false)
        {
            Broadcast = true;
            Moment.Stage();
            var ours = Ours();
            var theirs = Theirs();
            var c = new Vector3(4f, 0f, 6f); // perto do círculo central
            string who = string.IsNullOrEmpty(playerName) ? "Você" : playerName;
            Sfx.Play(SfxId.WhistleEnd);
            var ending = Pick(r, trial);
            switch (ending)
            {
                case Ending.HatTrick:
                {
                    Sfx.Crowd(1f);
                    var refe = Referee();
                    Show(Hero, c, c + Vector3.back * 5f);
                    Show(refe, c + new Vector3(-4f, 0f, 1.5f), c);
                    for (int i = 1; i < 4 && i < ours.Count; i++) Show(ours[i], c + new Vector3(2f + i * 0.9f, 0f, 1.2f + (i % 2) * 0.8f), c);
                    Ball.Hold(() => refe.HandsPoint);
                    Walk(refe, c + new Vector3(-0.9f, 0f, 0.2f), 2.2f, c);
                    Shot(c + new Vector3(1.6f, 1.5f, -3.4f), c + new Vector3(-0.4f, 1.2f, 0.2f), 42f, 0.8f, true);
                    yield return Say(null, $"Fim de jogo: {r.goalsFor} x {r.goalsAgainst}. O árbitro guarda a bola para o dono da noite...", 2.8f);
                    Ball.Hold(() => Hero.HandsPoint);
                    Loop(RaiseBall(Hero));
                    for (int i = 1; i < 4 && i < ours.Count; i++) Loop(Clap(ours[i]));
                    Look.Excite(0.5f, 6f);
                    _props.Add(Particles.Confetti(c + Vector3.up * 8f, new Color(1f, 0.85f, 0.2f), Color.white, transform));
                    Sfx.Play(SfxId.Roar);
                    Shot(c + new Vector3(0.2f, 1.4f, -3f), c + Vector3.up * 1.9f, 44f, 0.6f);
                    yield return Say(null, $"HAT-TRICK! {r.heroGoals} gols e a bola do jogo é de {who}.", 3.4f);
                    break;
                }
                case Ending.Gala:
                {
                    Sfx.Crowd(1f);
                    Show(Hero, new Vector3(-Pitch.HalfWidth + 3f, 0f, 8f), new Vector3(-Pitch.HalfWidth - 6f, 3f, 8f));
                    Loop(ArmsUp(Hero));
                    Look.Excite(0.55f, 6f);
                    Sfx.Play(SfxId.Roar);
                    _props.Add(Particles.Confetti(new Vector3(-Pitch.HalfWidth + 3f, 8f, 8f), new Color(1f, 0.85f, 0.2f), Color.white, transform));
                    var hp = Hero.transform.position;
                    Shot(hp + new Vector3(3.2f, 1.2f, -2.2f), hp + new Vector3(-2f, 1.8f, 0f), 46f, 0.8f, true);
                    yield return Say(null, $"Atuação de gala! Nota {r.rating:0.0} e a torcida grita o nome de {who}.", 3.4f);
                    break;
                }
                case Ending.Win:
                {
                    Sfx.Crowd(0.8f);
                    Show(Hero, c, c + Vector3.back * 5f);
                    for (int i = 1; i < 3 && i < ours.Count; i++) Show(ours[i], c + new Vector3(i == 1 ? -1.1f : 1.1f, 0f, 0.4f), c + Vector3.back * 5f);
                    Loop(Jump(Hero, 0f));
                    for (int i = 1; i < 3 && i < ours.Count; i++) Loop(Jump(ours[i], i * 0.2f));
                    Look.Excite(0.3f, 4f);
                    Sfx.Play(SfxId.Cheer);
                    Shot(c + new Vector3(0.3f, 1.5f, -4.6f), c + Vector3.up * 1.4f, 44f, 0.8f, true);
                    yield return Say(null, $"Vitória por {r.goalsFor} x {r.goalsAgainst}! Três pontos na conta.", 3f);
                    break;
                }
                case Ending.Draw:
                {
                    Sfx.Crowd(0.4f);
                    var rival = theirs[0];
                    Show(Hero, c, c + Vector3.right);
                    Show(rival, c + new Vector3(0.95f, 0f, 0f), c);
                    Loop(Handshake(Hero));
                    Loop(Handshake(rival));
                    Shot(c + new Vector3(0.5f, 1.45f, -2.6f), c + new Vector3(0.48f, 1.25f, 0f), 40f, 0.8f, true);
                    yield return Say(null, $"Empate em {r.goalsFor} x {r.goalsAgainst}. Cumprimento ao adversário e foco no próximo jogo.", 3.2f);
                    break;
                }
                case Ending.Loss:
                {
                    Sfx.Crowd(0.3f);
                    Show(Hero, c, c + Vector3.back * 5f);
                    var mate = ours.Count > 1 ? ours[1] : null;
                    if (mate != null) Show(mate, c + new Vector3(-3f, 0f, 1.5f), c);
                    Loop(Kneel(Hero));
                    Shot(c + new Vector3(1.2f, 0.9f, -2.6f), c + Vector3.up * 0.8f, 40f, 0.8f, true);
                    Sfx.Play(SfxId.Groan);
                    yield return Say(null, $"Derrota por {r.goalsFor} x {r.goalsAgainst}. Dói...", 2.6f);
                    if (mate != null)
                    {
                        Walk(mate, c + new Vector3(-0.75f, 0f, 0.25f), 1.6f, c);
                        yield return new WaitForSeconds(FastForward ? 0f : 1.6f);
                        Loop(Console(mate));
                    }
                    Shot(c + new Vector3(-0.2f, 1.3f, -2.8f), c + new Vector3(-0.3f, 0.9f, 0f), 42f);
                    yield return Say(null, "Cabeça erguida. O próximo jogo vem aí.", 2.6f);
                    break;
                }
                case Ending.Thrashed:
                {
                    Sfx.Crowd(0.15f);
                    Show(Hero, c, c + Vector3.back * 5f);
                    Loop(SitDown(Hero));
                    for (int i = 0; i < 2 && i < theirs.Count; i++)
                    {
                        Show(theirs[i], c + new Vector3(6f + i * 1.2f, 0f, 4f), c + new Vector3(30f, 0f, 4f));
                        Loop(Jump(theirs[i], i * 0.3f));
                    }
                    Shot(c + new Vector3(2.2f, 1.1f, -3.2f), c + Vector3.up * 0.6f, 44f, 0.8f, true);
                    Sfx.Play(SfxId.Groan);
                    yield return Say(null, $"{r.goalsFor} x {r.goalsAgainst}. Uma noite para esquecer... ou para lembrar e dar a volta por cima.", 3.6f);
                    break;
                }
                case Ending.BadGame:
                {
                    Sfx.Crowd(0.6f);
                    Show(Hero, c + new Vector3(0f, 0f, -2f), c + new Vector3(-30f, 0f, -2f));
                    Walk(Hero, c + new Vector3(-6f, 0f, -2f), 6f);
                    for (int i = 1; i < 3 && i < ours.Count; i++)
                    {
                        Show(ours[i], c + new Vector3(3f + i, 0f, 3f), c + Vector3.back * 10f);
                        Loop(Jump(ours[i], i * 0.25f));
                    }
                    Shot(c + new Vector3(-4f, 1.5f, -6.5f), c + new Vector3(-1f, 1.2f, -1f), 44f, 0.8f, true);
                    yield return Say(null, $"O time venceu, mas {who} sabe que pode jogar muito mais.", 3.4f);
                    break;
                }
                default: // peneira
                {
                    Sfx.Crowd(0.3f);
                    var scout = Npc("Olheiro", Suit, new Color(0.92f, 0.75f, 0.6f), new Color(0.6f, 0.6f, 0.62f), HairStyle.Curto, true);
                    Show(scout, new Vector3(-Pitch.HalfWidth - 1.5f, 0f, 4f), c);
                    Loop(Talk(scout));
                    Show(Hero, c, new Vector3(-Pitch.HalfWidth, 0f, 4f));
                    Shot(new Vector3(-Pitch.HalfWidth + 1.6f, 1.6f, 1.2f), new Vector3(-Pitch.HalfWidth - 1.5f, 1.4f, 4f), 40f, 0.8f, true);
                    yield return Say(null, $"Fim da peneira. Os olheiros anotaram tudo: nota {r.rating:0.0}.", 3.2f);
                    break;
                }
            }
            StopLoops();
        }

        // ======================= Gestos =======================

        static IEnumerator RaiseBall(PlayerAvatar a)
        {
            a.PoseLocked = true;
            float t = 0f;
            while (true)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 0.5f);
                var up = Quaternion.Euler(-10f, 0f, 0f);
                a.ArmL.localRotation = Quaternion.Slerp(Quaternion.identity, up * Quaternion.Euler(0f, 0f, -165f), k);
                a.ArmR.localRotation = Quaternion.Slerp(Quaternion.identity, up * Quaternion.Euler(0f, 0f, 165f), k);
                a.ElbowL.localRotation = a.ElbowR.localRotation = Quaternion.Euler(-25f, 0f, 0f);
                a.Head.localRotation = Quaternion.Euler(-14f, Mathf.Sin(t * 0.8f) * 10f, 0f);
                var p = a.transform.position;
                p.y = Mathf.Max(0f, Mathf.Sin(t * 6f)) * 0.06f;
                a.transform.position = p;
                yield return null;
            }
        }

        static IEnumerator Clap(PlayerAvatar a)
        {
            a.PoseLocked = true;
            float t = Random.value;
            while (true)
            {
                t += Time.deltaTime;
                float s = Mathf.Abs(Mathf.Sin(t * 7f));
                a.ArmL.localRotation = Quaternion.Euler(-60f, 0f, -10f - 18f * s);
                a.ArmR.localRotation = Quaternion.Euler(-60f, 0f, 10f + 18f * s);
                a.ElbowL.localRotation = a.ElbowR.localRotation = Quaternion.Euler(-55f, 0f, 0f);
                yield return null;
            }
        }

        static IEnumerator ArmsUp(PlayerAvatar a)
        {
            a.PoseLocked = true;
            float t = 0f;
            while (true)
            {
                t += Time.deltaTime;
                float pump = Mathf.Abs(Mathf.Sin(t * 4f));
                a.ArmL.localRotation = Quaternion.Euler(-10f, 0f, -150f - 15f * pump);
                a.ArmR.localRotation = Quaternion.Euler(-10f, 0f, 150f + 15f * pump);
                a.ElbowL.localRotation = a.ElbowR.localRotation = Quaternion.Euler(-30f * pump, 0f, 0f);
                a.Head.localRotation = Quaternion.Euler(-18f, 0f, 0f);
                a.Upper.localRotation = Quaternion.Euler(-8f, 0f, 0f);
                yield return null;
            }
        }

        static IEnumerator Jump(PlayerAvatar a, float delay)
        {
            a.PoseLocked = true;
            float t = -delay;
            while (true)
            {
                t += Time.deltaTime;
                float j = Mathf.Max(0f, Mathf.Sin(t * 5.5f));
                var p = a.transform.position;
                p.y = j * 0.35f;
                a.transform.position = p;
                a.ArmL.localRotation = Quaternion.Euler(-10f, 0f, -120f - 40f * j);
                a.ArmR.localRotation = Quaternion.Euler(-10f, 0f, 120f + 40f * j);
                a.KneeL.localRotation = a.KneeR.localRotation = Quaternion.Euler(30f * (1f - j), 0f, 0f);
                yield return null;
            }
        }

        static IEnumerator Handshake(PlayerAvatar a)
        {
            a.PoseLocked = true;
            float t = 0f;
            while (true)
            {
                t += Time.deltaTime;
                a.ArmR.localRotation = Quaternion.Euler(-62f + Mathf.Sin(t * 9f) * 6f, 12f, 4f);
                a.ElbowR.localRotation = Quaternion.Euler(-20f, 0f, 0f);
                a.Head.localRotation = Quaternion.Euler(Mathf.Sin(t * 2f) * 4f, 0f, 0f);
                yield return null;
            }
        }

        /// <summary>De joelhos, mãos na cabeça (lamento).</summary>
        static IEnumerator Kneel(PlayerAvatar a)
        {
            a.PoseLocked = true;
            float t = 0f;
            var basePos = a.transform.position;
            while (true)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 0.6f);
                a.transform.position = basePos + Vector3.down * (0.42f * k);
                a.LegL.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(-5f, 0f, 0f), k);
                a.LegR.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(-5f, 0f, 0f), k);
                a.KneeL.localRotation = a.KneeR.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(95f, 0f, 0f), k);
                a.Upper.localRotation = Quaternion.Euler(18f * k + Mathf.Sin(t * 1.5f) * 2f, 0f, 0f);
                a.ArmL.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(-150f, 0f, -35f), k);
                a.ArmR.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(-150f, 0f, 35f), k);
                a.ElbowL.localRotation = a.ElbowR.localRotation = Quaternion.Euler(-120f * k, 0f, 0f);
                a.Head.localRotation = Quaternion.Euler(24f * k, Mathf.Sin(t * 0.9f) * 8f, 0f);
                yield return null;
            }
        }

        /// <summary>Sentado no gramado, cabeça baixa, braços nos joelhos.</summary>
        static IEnumerator SitDown(PlayerAvatar a)
        {
            a.PoseLocked = true;
            float t = 0f;
            var basePos = a.transform.position;
            while (true)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 0.7f);
                a.transform.position = basePos + Vector3.down * (0.62f * k);
                a.LegL.localRotation = a.LegR.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(-70f, 0f, 0f), k);
                a.KneeL.localRotation = a.KneeR.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(60f, 0f, 0f), k);
                a.Upper.localRotation = Quaternion.Euler(28f * k, 0f, 0f);
                a.ArmL.localRotation = Quaternion.Euler(-45f * k, 0f, -12f);
                a.ArmR.localRotation = Quaternion.Euler(-45f * k, 0f, 12f);
                a.ElbowL.localRotation = a.ElbowR.localRotation = Quaternion.Euler(-30f * k, 0f, 0f);
                a.Head.localRotation = Quaternion.Euler(30f * k + Mathf.Sin(t) * 2f, 0f, 0f);
                yield return null;
            }
        }

        /// <summary>Mão no ombro de quem está ao lado (consolo).</summary>
        static IEnumerator Console(PlayerAvatar a)
        {
            a.PoseLocked = true;
            float t = 0f;
            while (true)
            {
                t += Time.deltaTime;
                a.ArmR.localRotation = Quaternion.Euler(-95f, 20f, 10f);
                a.ElbowR.localRotation = Quaternion.Euler(-35f + Mathf.Sin(t * 2f) * 6f, 0f, 0f);
                a.Head.localRotation = Quaternion.Euler(20f, 0f, 0f);
                a.Upper.localRotation = Quaternion.Euler(14f, 0f, 0f);
                yield return null;
            }
        }
    }
}
