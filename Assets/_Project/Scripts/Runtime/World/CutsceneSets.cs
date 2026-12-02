using RumoAoTopo.Core;
using RumoAoTopo.Data;
using UnityEngine;

namespace RumoAoTopo.World
{
    /// <summary>
    /// Cenários das cenas de história, montados por código longe do estádio:
    /// o campinho de terra do bairro (treino antes da peneira) e a sala de coletiva de imprensa.
    /// </summary>
    public static class CutsceneSets
    {
        public static readonly Vector3 Campinho = new Vector3(700f, 0f, 0f);
        public static readonly Vector3 PressRoom = new Vector3(-700f, 0f, 0f);
        /// <summary>Túnel do vestiário (os jogadores andam em +Z, rumo à luz do campo).</summary>
        public static readonly Vector3 Tunnel = new Vector3(0f, 0f, -700f);
        static GameObject _tunnel;

        /// <summary>
        /// Corredor de concreto com faixa nas cores do mandante, luminárias no teto, placas de patrocinadores
        /// e a saída para o gramado estourada de luz no fim.
        /// </summary>
        public static void EnsureTunnel(Color32 club)
        {
            if (_tunnel != null) Obj.Kill(_tunnel);
            _tunnel = new GameObject("Tunel");
            var t = _tunnel.transform;
            t.position = Tunnel;
            var mb = new MeshBuilder();
            const float half = 2.4f, h = 3.2f, len = 30f;
            var floor = new Color32(70, 74, 82, 255);
            var wall = new Color32(206, 208, 212, 255);
            var dark = new Color32(46, 50, 58, 255);
            mb.Box(new Vector3(0f, -0.05f, len * 0.5f - 4f), new Vector3(half * 2f + 0.4f, 0.1f, len), floor);
            mb.Box(new Vector3(0f, 0.004f, len * 0.5f - 4f), new Vector3(1.6f, 0.01f, len), new Color32(90, 140, 90, 255)); // passadeira de grama sintética
            foreach (float sx in new[] { -1f, 1f })
            {
                mb.Box(new Vector3(sx * half, h * 0.5f, len * 0.5f - 4f), new Vector3(0.2f, h, len), wall);
                mb.Box(new Vector3(sx * (half - 0.11f), 1.05f, len * 0.5f - 4f), new Vector3(0.02f, 0.34f, len), club); // faixa do clube
                mb.Box(new Vector3(sx * (half - 0.11f), 0.18f, len * 0.5f - 4f), new Vector3(0.02f, 0.36f, len), dark);  // rodapé
                for (int i = 0; i < 5; i++) // placas na parede
                    mb.Box(new Vector3(sx * (half - 0.12f), 1.9f, i * 5.5f - 1f), new Vector3(0.02f, 0.7f, 2.2f), i % 2 == 0 ? club : new Color32(30, 34, 44, 255));
            }
            mb.Box(new Vector3(0f, h, len * 0.5f - 4f), new Vector3(half * 2f + 0.4f, 0.2f, len), dark);
            for (int i = 0; i < 9; i++) // luminárias (alfa 0 = acesas)
                mb.Box(new Vector3(0f, h - 0.12f, i * 3.2f - 3f), new Vector3(1.3f, 0.04f, 0.35f), new Color32(255, 248, 225, 0));
            // saída: arco aceso no fim do corredor (luz do estádio)
            mb.Box(new Vector3(0f, h * 0.5f, len - 4.1f), new Vector3(half * 2f, h, 0.1f), new Color32(255, 252, 240, 0));
            mb.Box(new Vector3(0f, h * 0.5f, -4.1f), new Vector3(half * 2f, h, 0.1f), dark);
            mb.ToObject("Corredor", t, MaterialFactory.Crowd());
        }

        /// <summary>Boca do túnel na lateral do campo (saída dos times), para a cena de entrada.</summary>
        public static GameObject TunnelMouth(Transform parent, Color32 club)
        {
            var mb = new MeshBuilder();
            var c = new Vector3(-Pitch.HalfWidth - 3.6f, 0f, 0f);
            mb.Box(c + new Vector3(-0.4f, 1.6f, 0f), new Vector3(1.6f, 3.2f, 4.2f), new Color32(18, 20, 26, 255)); // interior escuro
            foreach (float sz in new[] { -1f, 1f })
                mb.Box(c + new Vector3(0.45f, 1.7f, sz * 2.25f), new Vector3(0.35f, 3.4f, 0.4f), club);
            mb.Box(c + new Vector3(0.45f, 3.5f, 0f), new Vector3(0.4f, 0.4f, 4.9f), club);
            // tunel inflável sanfonado saindo para o gramado
            for (int i = 0; i < 4; i++)
            {
                var col = i % 2 == 0 ? club : new Color32(245, 245, 245, 255);
                var sc = c + new Vector3(1.2f + i * 1.1f, 0f, 0f);
                foreach (float sz in new[] { -1f, 1f })
                    mb.Box(sc + new Vector3(0f, 1.4f, sz * 2.05f), new Vector3(1.0f, 2.8f, 0.3f), col);
                mb.Box(sc + new Vector3(0f, 2.85f, 0f), new Vector3(1.0f, 0.3f, 4.4f), col);
            }
            var g = mb.ToObject("BocaDoTunel", parent, MaterialFactory.Crowd());
            return g;
        }

        static GameObject _campinho, _press;
        static string _pressClub;

        // ======================= Campinho =======================

        /// <summary>Campo de terra com golzinho, cones, muro pichado, casas e árvores. Gol fica em +Z.</summary>
        public static void EnsureCampinho()
        {
            if (_campinho != null) return;
            _campinho = new GameObject("Campinho");
            var t = _campinho.transform;
            t.position = Campinho;
            var mb = new MeshBuilder();
            var dirt = new Color32(176, 128, 82, 255);
            var dirtDark = new Color32(150, 104, 64, 255);
            var grass = new Color32(92, 150, 62, 255);
            var wall = new Color32(214, 206, 190, 255);
            var white = new Color32(245, 245, 245, 255);

            mb.Box(new Vector3(0f, -0.06f, 0f), new Vector3(260f, 0.1f, 260f), grass);
            mb.Box(new Vector3(0f, -0.005f, 4f), new Vector3(26f, 0.02f, 36f), dirt);
            var rnd = new System.Random(5);
            for (int i = 0; i < 40; i++) // manchas do terrão
                mb.Box(new Vector3((float)(rnd.NextDouble() * 22 - 11), 0.008f, (float)(rnd.NextDouble() * 32 - 12)),
                    new Vector3((float)(rnd.NextDouble() * 2 + 0.6), 0.01f, (float)(rnd.NextDouble() * 2 + 0.6)), dirtDark);
            // golzinho (traves de cano)
            float gz = 14f;
            mb.Box(new Vector3(-1.6f, 0.75f, gz), new Vector3(0.1f, 1.5f, 0.1f), white);
            mb.Box(new Vector3(1.6f, 0.75f, gz), new Vector3(0.1f, 1.5f, 0.1f), white);
            mb.Box(new Vector3(0f, 1.5f, gz), new Vector3(3.3f, 0.1f, 0.1f), white);
            // cones
            for (int i = 0; i < 6; i++)
            {
                var c = new Vector3(-4f + (i % 2) * 1.2f, 0f, -2f + i * 1.6f);
                mb.Box(c + new Vector3(0f, 0.18f, 0f), new Vector3(0.22f, 0.36f, 0.22f), new Color32(255, 120, 30, 255));
                mb.Box(c + new Vector3(0f, 0.02f, 0f), new Vector3(0.34f, 0.04f, 0.34f), new Color32(255, 120, 30, 255));
            }
            // muro com grafite colorido ao fundo
            mb.Box(new Vector3(0f, 1.3f, 24f), new Vector3(60f, 2.6f, 0.4f), wall);
            Color32[] graf = { new Color32(255, 70, 120, 255), new Color32(60, 200, 255, 255), new Color32(255, 210, 40, 255), new Color32(120, 220, 90, 255) };
            for (int i = 0; i < 9; i++)
                mb.Box(new Vector3(-24f + i * 6f, 1.2f + (i % 3) * 0.3f, 23.78f), new Vector3(3.6f, 1.1f + (i % 2) * 0.4f, 0.05f), graf[i % graf.Length]);
            // casinhas do bairro
            Color32[] houses = { new Color32(240, 160, 90, 255), new Color32(120, 180, 230, 255), new Color32(250, 220, 120, 255), new Color32(200, 120, 150, 255) };
            for (int i = 0; i < 10; i++)
            {
                float x = -36f + i * 8f, h = 4f + (i % 3) * 1.8f;
                mb.Box(new Vector3(x, h * 0.5f, 31f + (i % 2) * 2f), new Vector3(6.6f, h, 5f), houses[i % houses.Length]);
                mb.Box(new Vector3(x, h + 0.2f, 31f + (i % 2) * 2f), new Vector3(7f, 0.4f, 5.4f), new Color32(170, 80, 60, 255));
            }
            // árvores e postes
            for (int i = 0; i < 8; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                var p = new Vector3(side * (15f + (i % 3) * 3f), 0f, -6f + i * 4f);
                mb.Box(p + new Vector3(0f, 1.2f, 0f), new Vector3(0.35f, 2.4f, 0.35f), new Color32(110, 75, 45, 255));
                mb.Box(p + new Vector3(0f, 3.2f, 0f), new Vector3(2.4f, 2.2f, 2.4f), new Color32(70, 150, 60, 255));
            }
            var g = mb.ToObject("Cenario", t, MaterialFactory.Crowd());
            g.transform.localPosition = Vector3.zero;
            StaticBatchingUtility.Combine(_campinho);
        }

        // ======================= Sala de coletiva =======================

        /// <summary>
        /// Sala simples: carpete, parede com painel de escudos do clube, mesa com toalha na cor do clube e microfones.
        /// A mesa fica em z = +1,2 (jogador atrás dela, olhando para -Z). Jornalistas sentam em -Z.
        /// </summary>
        public static void EnsurePressRoom(ClubDef club)
        {
            string id = club?.id ?? "";
            if (_press != null && _pressClub == id) return;
            if (_press != null) Obj.Kill(_press);
            _pressClub = id;
            _press = new GameObject("SalaColetiva");
            var t = _press.transform;
            t.position = PressRoom;
            var kit = club?.ToKit();
            Color32 clubC = kit != null ? (Color32)kit.primary : new Color32(40, 90, 200, 255);
            var mb = new MeshBuilder();
            mb.Box(new Vector3(0f, -0.05f, 0f), new Vector3(16f, 0.1f, 14f), new Color32(40, 44, 70, 255));      // carpete
            mb.Box(new Vector3(0f, 2.2f, 3.4f), new Vector3(16f, 4.4f, 0.3f), new Color32(225, 228, 236, 255));  // parede do fundo
            mb.Box(new Vector3(-7f, 2.2f, 0f), new Vector3(0.3f, 4.4f, 14f), new Color32(200, 204, 214, 255));
            mb.Box(new Vector3(7f, 2.2f, 0f), new Vector3(0.3f, 4.4f, 14f), new Color32(200, 204, 214, 255));
            mb.Box(new Vector3(0f, 4.4f, 0f), new Vector3(16f, 0.2f, 14f), new Color32(170, 174, 186, 255));     // teto
            mb.Box(new Vector3(0f, 0.38f, 1.2f), new Vector3(3.4f, 0.76f, 0.9f), clubC);                          // mesa (toalha)
            mb.Box(new Vector3(0f, 0.78f, 1.2f), new Vector3(3.5f, 0.05f, 1f), new Color32(240, 240, 245, 255));
            foreach (float x in new[] { -0.9f, 0f, 0.9f })                                                          // microfones
            {
                mb.Box(new Vector3(x, 0.86f, 0.95f), new Vector3(0.12f, 0.1f, 0.12f), new Color32(30, 30, 34, 255));
                mb.Box(new Vector3(x, 1.0f, 0.86f), new Vector3(0.05f, 0.25f, 0.05f), new Color32(30, 30, 34, 255), Quaternion.Euler(-25f, 0f, 0f));
                mb.Box(new Vector3(x, 1.12f, 0.8f), new Vector3(0.09f, 0.09f, 0.09f), new Color32(60, 60, 66, 255));
            }
            // holofotes em tripés (a lâmpada emite luz: alfa 0 no shader da torcida) e luzes de teto
            foreach (float sx in new[] { -1f, 1f })
            {
                var b = new Vector3(sx * 3.6f, 0f, -0.6f);
                mb.Box(b + new Vector3(0f, 1.1f, 0f), new Vector3(0.06f, 2.2f, 0.06f), new Color32(30, 30, 36, 255));
                mb.Box(b + new Vector3(sx * -0.25f, 0.05f, 0f), new Vector3(0.7f, 0.05f, 0.06f), new Color32(30, 30, 36, 255), Quaternion.Euler(0f, 30f, 0f));
                var rot = Quaternion.Euler(10f, -sx * 35f, 0f);
                mb.Box(b + new Vector3(0f, 2.35f, 0f), new Vector3(0.6f, 0.45f, 0.35f), new Color32(25, 25, 30, 255), rot);
                mb.Box(b + new Vector3(0f, 2.35f, 0f) + rot * new Vector3(0f, 0f, 0.18f), new Vector3(0.5f, 0.36f, 0.04f), new Color32(255, 246, 220, 0), rot);
            }
            for (int i = 0; i < 3; i++)
                mb.Box(new Vector3(-4f + i * 4f, 4.28f, -1f), new Vector3(2.2f, 0.05f, 0.6f), new Color32(255, 250, 235, 0));
            // câmera de TV no tripé
            var tv = new Vector3(-2.7f, 0f, -3.4f);
            mb.Box(tv + new Vector3(0f, 0.7f, 0f), new Vector3(0.06f, 1.4f, 0.06f), new Color32(30, 30, 36, 255));
            mb.Box(tv + new Vector3(0f, 1.55f, 0.05f), new Vector3(0.32f, 0.3f, 0.6f), new Color32(40, 42, 50, 255), Quaternion.Euler(0f, 18f, 0f));
            mb.Box(tv + new Vector3(0.08f, 1.55f, 0.38f), new Vector3(0.16f, 0.16f, 0.12f), new Color32(15, 15, 18, 255), Quaternion.Euler(0f, 18f, 0f));
            // plantas nos cantos
            foreach (float sx in new[] { -1f, 1f })
            {
                var pot = new Vector3(sx * 5.6f, 0f, 2.6f);
                mb.Box(pot + new Vector3(0f, 0.25f, 0f), new Vector3(0.5f, 0.5f, 0.5f), new Color32(200, 190, 175, 255));
                mb.Box(pot + new Vector3(0f, 0.9f, 0f), new Vector3(0.75f, 0.9f, 0.75f), new Color32(70, 150, 70, 255));
                mb.Box(pot + new Vector3(0.1f, 1.45f, -0.05f), new Vector3(0.5f, 0.5f, 0.5f), new Color32(90, 170, 80, 255));
            }
            // tablado da mesa (um degrau) na cor do clube
            mb.Box(new Vector3(0f, 0.08f, 2.2f), new Vector3(5.5f, 0.16f, 2.2f), clubC);
            for (int i = 0; i < 6; i++) // cadeiras dos jornalistas
            {
                var p = new Vector3(-2.5f + (i % 3) * 2.5f, 0f, -2f - (i / 3) * 1.6f);
                mb.Box(p + new Vector3(0f, 0.45f, 0f), new Vector3(0.55f, 0.08f, 0.55f), new Color32(50, 54, 80, 255));
                mb.Box(p + new Vector3(0f, 0.8f, -0.25f), new Vector3(0.55f, 0.7f, 0.08f), new Color32(50, 54, 80, 255));
            }
            mb.ToObject("Sala", t, MaterialFactory.Crowd());

            // painel "step and repeat": escudo do clube alternando com o patrocinador, como nas coletivas de verdade
            if (club != null)
            {
                var back = new MeshBuilder();
                back.Box(new Vector3(0f, 2.15f, 3.22f), new Vector3(9.6f, 3.6f, 0.06f), new Color32(250, 250, 252, 255));
                back.ToObject("PainelFundo", t, MaterialFactory.Crowd());
                var sponsorTex = UI.SponsorLogos.Get(UI.SponsorLogos.IndexFor(club.id));
                var sponsorMat = MaterialFactory.TransparentUnique(sponsorTex);
                var sp = new MeshBuilder();
                for (int y = 0; y < 3; y++)
                for (int x = 0; x < 4; x++)
                {
                    var c = new Vector3(-1.8f + x * 2.4f + (y % 2) * 1.2f, 1.4f + y * 1.0f, 3.18f);
                    if (Mathf.Abs(c.x) > 4.2f) continue;
                    sp.Quad(c + new Vector3(-0.5f, -0.17f, 0f), c + new Vector3(0.5f, -0.17f, 0f), c + new Vector3(0.5f, 0.17f, 0f),
                        c + new Vector3(-0.5f, 0.17f, 0f), Vector3.back, new Rect(0f, 0f, 1f, 1f), new Color32(255, 255, 255, 255));
                }
                sp.ToObject("PainelPatrocinio", t, sponsorMat);
                // faixa com o escudo na frente da mesa
                var crestMat0 = MaterialFactory.TransparentUnique(CrestGenerator.Get(club));
                var front = new MeshBuilder();
                var fc = new Vector3(0f, 0.42f, 0.73f);
                front.Quad(fc + new Vector3(-0.3f, -0.3f, 0f), fc + new Vector3(0.3f, -0.3f, 0f), fc + new Vector3(0.3f, 0.3f, 0f),
                    fc + new Vector3(-0.3f, 0.3f, 0f), Vector3.back, new Rect(0f, 0f, 1f, 1f), new Color32(255, 255, 255, 255));
                front.ToObject("EscudoMesa", t, crestMat0);
                var crestMat = MaterialFactory.TransparentUnique(CrestGenerator.Get(club));
                var panel = new MeshBuilder();
                for (int y = 0; y < 3; y++)
                for (int x = 0; x < 4; x++)
                {
                    var c = new Vector3(-3.0f + x * 2.4f + (y % 2) * 1.2f, 1.4f + y * 1.0f, 3.18f);
                    if (Mathf.Abs(c.x) > 4.2f) continue;
                    // vista de -Z: a direita de quem olha é +X
                    panel.Quad(c + new Vector3(-0.35f, -0.35f, 0f), c + new Vector3(0.35f, -0.35f, 0f), c + new Vector3(0.35f, 0.35f, 0f),
                        c + new Vector3(-0.35f, 0.35f, 0f), Vector3.back, new Rect(0f, 0f, 1f, 1f), new Color32(255, 255, 255, 255));
                }
                panel.ToObject("Painel", t, crestMat);
            }
        }
    }
}
