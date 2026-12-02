using RumoAoTopo.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace RumoAoTopo.World
{
    /// <summary>
    /// Monta o estádio inteiro por código: gramado listrado, linhas, gol com rede, placas de publicidade,
    /// arquibancadas em degraus lotadas de torcedores em blocos, cobertura, refletores e fotógrafos.
    /// Tudo junto com static batching (poucas draw calls em celulares de entrada).
    /// </summary>
    public static class PitchBuilder
    {
        const int StandRows = 10;
        const float RowRise = 0.42f, RowDepth = 0.85f, FrontWall = 1.6f;
        static float StandDepth => 0.4f + StandRows * RowDepth;

        static readonly Color32[] ShirtPalette =
        {
            new Color32(220, 40, 46, 255), new Color32(30, 90, 210, 255), new Color32(245, 245, 245, 255),
            new Color32(255, 205, 20, 255), new Color32(20, 150, 80, 255), new Color32(40, 40, 48, 255),
            new Color32(250, 130, 30, 255), new Color32(140, 60, 180, 255), new Color32(90, 190, 240, 255),
            new Color32(220, 40, 46, 255), new Color32(30, 90, 210, 255), new Color32(255, 205, 20, 255)
        };

        static readonly Color32[] SkinPalette =
        {
            new Color32(245, 205, 175, 255), new Color32(222, 170, 132, 255), new Color32(176, 122, 86, 255),
            new Color32(115, 76, 51, 255), new Color32(80, 52, 34, 255)
        };

        public static void EnsureLight()
        {
            // os shaders do jogo usam a luz definida em Look; esta luz só atende materiais de reserva
            var light = Object.FindFirstObjectByType<Light>();
            if (light == null)
            {
                light = new GameObject("Sol").AddComponent<Light>();
                light.type = LightType.Directional;
            }
            light.transform.rotation = Quaternion.LookRotation(-Look.SunDir);
            light.intensity = 1.0f;
            Look.ShadowLight = light;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.Medium;
            QualitySettings.shadowDistance = 55f;
            QualitySettings.shadowCascades = 2;
            QualitySettings.shadowProjection = ShadowProjection.StableFit;
            Look.Apply(Camera.main);
        }

        public static GameObject Build()
        {
            var rootGo = new GameObject("Estadio");
            rootGo.AddComponent<StadiumFx>();
            var root = rootGo.transform;
            float gz = Pitch.GoalZ, hw = Pitch.HalfWidth;

            // ---------- chão e gramado ----------
            var outer = MaterialFactory.Lit(new Color(0.28f, 0.42f, 0.19f));
            QuadObj(root, "Entorno", new Vector3(-150f, -0.03f, -120f), new Vector3(150f, -0.03f, 180f), outer, 1f);

            var grassMat = MaterialFactory.LitTextured("grass2",
                () => ProceduralTextures.Grass(new Color(0.41f, 0.59f, 0.235f), new Color(0.355f, 0.525f, 0.205f)), Vector2.one);
            // listras de 5,5 m paralelas à linha de fundo (1 repetição da textura = 11 m)
            QuadObj(root, "Gramado", new Vector3(-hw - 4.5f, 0f, -gz - 3.3f), new Vector3(hw + 4.5f, 0f, gz + 3.3f), grassMat, 11f);

            // ---------- linhas ----------
            var white = MaterialFactory.Lit(new Color(1f, 1f, 1f));
            Line(root, new Vector3(-hw, 0f, 0f), new Vector3(hw, 0f, 0f), white);
            Line(root, new Vector3(-hw, 0f, -gz), new Vector3(-hw, 0f, gz), white);
            Line(root, new Vector3(hw, 0f, -gz), new Vector3(hw, 0f, gz), white);
            Line(root, new Vector3(-hw, 0f, -gz), new Vector3(hw, 0f, -gz), white);
            Arc(root, Vector3.zero, 9.15f, 90f, 270f, 24, white);
            // área do outro lado (o lance quase nunca chega lá, mas o campo é inteiro)
            var farBox = new GameObject("AreaOposta").transform;
            farBox.SetParent(root, false);
            farBox.rotation = Quaternion.Euler(0f, 180f, 0f);
            Rect(farBox, 20.16f, 16.5f, white);
            Rect(farBox, 9.16f, 5.5f, white);
            Line(root, new Vector3(-hw, 0f, gz), new Vector3(hw, 0f, gz), white);
            Rect(root, 20.16f, 16.5f, white);
            Rect(root, 9.16f, 5.5f, white);
            Disc(root, new Vector3(0f, 0f, gz - 11f), 0.24f, white);
            Arc(root, new Vector3(0f, 0f, gz - 11f), 9.15f, 180f - 53.1f, 180f + 53.1f, 14, white);
            Arc(root, Vector3.zero, 9.15f, -90f, 90f, 24, white);
            Disc(root, Vector3.zero, 0.26f, white);
            Arc(root, new Vector3(-hw, 0f, gz), 1f, 90f, 180f, 5, white);
            Arc(root, new Vector3(hw, 0f, gz), 1f, 180f, 270f, 5, white);

            BuildGoal(root);
            BuildBoards(root);

            // ---------- arquibancadas, torcida, figurantes ----------
            var crowdMat = MaterialFactory.Crowd();
            float behindLen = 2f * (hw + 5.5f + StandDepth);
            Stand(root, new Vector3(0f, 0f, gz + 5.5f), behindLen, 0f, crowdMat, 101);
            float sideZ0 = -gz - 5.5f, sideZ1 = gz + 5.5f;
            float sideLen = sideZ1 - sideZ0, sideMid = (sideZ0 + sideZ1) * 0.5f;
            Stand(root, new Vector3(-hw - 5.5f, 0f, sideMid), sideLen, -90f, crowdMat, 202);
            Stand(root, new Vector3(hw + 5.5f, 0f, sideMid), sideLen, 90f, crowdMat, 303);
            Extras(root, crowdMat);

            // ---------- bandeirinhas de escanteio ----------
            var flag = MaterialFactory.Lit(new Color(1f, 0.82f, 0.08f));
            foreach (float sx in new[] { -1f, 1f })
            {
                var m1 = Box(root, "Mastro", new Vector3(sx * hw, 0.75f, gz), new Vector3(0.05f, 1.5f, 0.05f), white);
                var m2 = Box(root, "Bandeira", new Vector3(sx * hw - sx * 0.22f, 1.32f, gz), new Vector3(0.42f, 0.3f, 0.03f), flag);
                MaterialFactory.AddPlanarShadow(m1.GetComponent<Renderer>(), m2.GetComponent<Renderer>());
            }

            BuildNightProps(root);
            StaticBatchingUtility.Combine(rootGo);
            GoalNet.Build(root, MaterialFactory.Transparent("net", ProceduralTextures.Net)); // depois do batching: os vértices se mexem
            return rootGo;
        }

        // ================= Gol =================

        static void BuildGoal(Transform root)
        {
            float gz = Pitch.GoalZ, gw = Pitch.GoalHalfWidth, gh = Pitch.CrossbarHeight;
            float back = gz + Pitch.NetDepth;
            var post = MaterialFactory.Lit(Color.white);
            float px = gw + Pitch.PostRadius, t = Pitch.PostRadius * 2f;
            float barTop = gh + t;
            var p1 = Box(root, "Trave", new Vector3(-px, barTop * 0.5f, gz), new Vector3(t, barTop, t), post);
            var p2 = Box(root, "Trave", new Vector3(px, barTop * 0.5f, gz), new Vector3(t, barTop, t), post);
            var p3 = Box(root, "Travessao", new Vector3(0f, gh + Pitch.PostRadius, gz), new Vector3(2f * px + t, t, t), post);
            MaterialFactory.AddPlanarShadow(p1.GetComponent<Renderer>(), p2.GetComponent<Renderer>(), p3.GetComponent<Renderer>());

            // estrutura de trás (fina)
            var frame = MaterialFactory.Lit(new Color(0.9f, 0.9f, 0.92f));
            const float f = 0.05f;
            foreach (float sx in new[] { -1f, 1f })
            {
                Box(root, "Suporte", new Vector3(sx * gw, gh * 0.5f, back), new Vector3(f, gh, f), frame);
                Box(root, "Suporte", new Vector3(sx * gw, gh, (gz + back) * 0.5f), new Vector3(f, f, back - gz), frame);
                Box(root, "Suporte", new Vector3(sx * gw, 0.02f, (gz + back) * 0.5f), new Vector3(f, f, back - gz), frame);
            }
            Box(root, "Suporte", new Vector3(0f, gh, back), new Vector3(2f * gw, f, f), frame);
            Box(root, "Suporte", new Vector3(0f, 0.02f, back), new Vector3(2f * gw, f, f), frame);

            // a rede (malha que reage à bola) é montada fora do static batching: ver GoalNet

        }

        // ================= Placas =================

        static void BuildBoards(Transform root)
        {
            float gz = Pitch.GoalZ, hw = Pitch.HalfWidth;
            const float h = 0.95f, th = 0.14f, off = 3.4f;
            var ads = MaterialFactory.LitTextured("ads2", ProceduralTextures.AdBoards, Vector2.one);
            var body = MaterialFactory.Lit(new Color(0.14f, 0.15f, 0.2f));

            float z = gz + off, x0 = -hw - off, x1 = hw + off;
            Box(root, "PlacasFundo", new Vector3(0f, h * 0.5f, z + th * 0.5f), new Vector3(x1 - x0, h, th), body);
            BoardFace(root, new Vector3(x0, 0f, z), new Vector3(x1, 0f, z), h, Vector3.back, ads, 0f);

            foreach (float sx in new[] { -1f, 1f })
            {
                float x = sx * (hw + off);
                const float za = -26f;
                Box(root, "PlacasLado", new Vector3(x + sx * th * 0.5f, h * 0.5f, (za + z) * 0.5f), new Vector3(th, h, z - za), body);
                // vista de dentro do campo: na lateral esquerda o lado esquerdo da placa é o do meio-campo; na direita, o do fundo
                var a = sx < 0f ? new Vector3(x, 0f, za) : new Vector3(x, 0f, z);
                var b = sx < 0f ? new Vector3(x, 0f, z) : new Vector3(x, 0f, za);
                BoardFace(root, a, b, h, new Vector3(-sx, 0f, 0f), ads, sx < 0f ? 0.25f : 0.5f);
            }
        }

        /// <summary>Face estampada da placa, de <paramref name="left"/> a <paramref name="right"/> (vista do campo).</summary>
        static void BoardFace(Transform root, Vector3 left, Vector3 right, float h, Vector3 normal, Material m, float uOffset)
        {
            var mb = new MeshBuilder();
            float len = Vector3.Distance(left, right);
            var n = normal * 0.002f;
            mb.Quad(left + n, right + n, right + n + Vector3.up * h, left + n + Vector3.up * h, normal,
                new Rect(uOffset, 0f, len / 16f, 1f), new Color32(255, 255, 255, 255));
            mb.ToObject("Publicidade", root, m);
        }

        // ================= Arquibancadas =================

        /// <summary>Arquibancada em degraus: frente em z=0 local, sobe para +z (longe do campo). Torcida voltada para -z.</summary>
        static void Stand(Transform root, Vector3 pos, float length, float yaw, Material mat, int seed)
        {
            var s = new GameObject("Arquibancada").transform;
            s.SetParent(root, false);
            s.localPosition = pos;
            s.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var rnd = new System.Random(seed);
            var mb = new MeshBuilder();

            var wall = new Color32(28, 44, 92, 255);
            var stepA = new Color32(186, 190, 200, 255);
            var stepB = new Color32(170, 174, 186, 255);
            var seat = seed % 2 == 0 ? new Color32(36, 92, 200, 255) : new Color32(210, 46, 52, 255);
            var roof = new Color32(225, 228, 235, 255);

            mb.Box(new Vector3(0f, FrontWall * 0.5f, 0.2f), new Vector3(length, FrontWall, 0.4f), wall);
            for (int i = 0; i < StandRows; i++)
            {
                float top = FrontWall + (i + 1) * RowRise;
                float z0 = 0.4f + i * RowDepth;
                mb.Box(new Vector3(0f, top - RowRise * 0.5f - 0.6f, z0 + RowDepth * 0.5f), new Vector3(length, RowRise + 1.2f, RowDepth),
                    i % 2 == 0 ? stepA : stepB, null, default, 0x3F & ~(1 << (int)BoxFace.Bottom));
                mb.Box(new Vector3(0f, top + 0.14f, z0 + RowDepth - 0.12f), new Vector3(length, 0.28f, 0.12f), seat);

                // torcedores
                for (float x = -length * 0.5f + 0.5f; x < length * 0.5f - 0.4f; x += 0.78f)
                {
                    if (rnd.NextDouble() < 0.1) continue;
                    float jx = x + (float)(rnd.NextDouble() - 0.5) * 0.18f;
                    Fan(mb, rnd, new Vector3(jx, top, z0 + RowDepth * 0.55f));
                }
            }
            float topY = FrontWall + StandRows * RowRise;
            float backZ = 0.4f + StandRows * RowDepth;
            mb.Box(new Vector3(0f, topY + 1.6f, backZ + 0.25f), new Vector3(length, 3.2f, 0.5f), wall);
            mb.Box(new Vector3(0f, (topY - 0.5f) * 0.5f, backZ + 0.25f), new Vector3(length, topY - 0.5f, 0.5f), wall);
            // cobertura com pilares
            mb.Box(new Vector3(0f, topY + 4.6f, backZ - 3.2f), new Vector3(length + 1f, 0.35f, 7.4f), roof,
                Quaternion.Euler(-6f, 0f, 0f));
            mb.Box(new Vector3(0f, topY + 4.1f, backZ - 6.85f), new Vector3(length + 1f, 0.7f, 0.25f), wall);
            for (float x = -length * 0.5f + 4f; x < length * 0.5f; x += 16f)
                mb.Box(new Vector3(x, topY + 2.3f, backZ - 0.2f), new Vector3(0.35f, 4.6f, 0.35f), wall);

            mb.ToObject("Torcida", s, mat);
        }

        /// <summary>Torcedor em blocos (corpo + cabeça, às vezes braços para cima). Base em <paramref name="seatPos"/>.</summary>
        static void Fan(MeshBuilder mb, System.Random rnd, Vector3 seatPos)
        {
            var shirt = ShirtPalette[rnd.Next(ShirtPalette.Length)];
            var skin = SkinPalette[rnd.Next(SkinPalette.Length)];
            float hgt = 0.48f + (float)rnd.NextDouble() * 0.1f;
            var uv2 = new Vector2((float)rnd.NextDouble() * 6.28f, 1f);
            // só as faces viradas para o campo (trás, topo e laterais)
            int mask = (1 << (int)BoxFace.Back) | (1 << (int)BoxFace.Top) | (1 << (int)BoxFace.Left) | (1 << (int)BoxFace.Right);
            mb.Box(seatPos + new Vector3(0f, hgt * 0.5f, 0f), new Vector3(0.44f, hgt, 0.3f), shirt, null, uv2, mask);
            mb.Box(seatPos + new Vector3(0f, hgt + 0.17f, 0f), new Vector3(0.3f, 0.3f, 0.28f), skin, null, uv2, mask);
            if (rnd.NextDouble() < 0.22)
            {
                mb.Box(seatPos + new Vector3(-0.27f, hgt + 0.2f, 0f), new Vector3(0.1f, 0.38f, 0.1f), shirt, null, uv2, mask);
                mb.Box(seatPos + new Vector3(0.27f, hgt + 0.2f, 0f), new Vector3(0.1f, 0.38f, 0.1f), shirt, null, uv2, mask);
            }
            else if (rnd.NextDouble() < 0.12)
            {
                // cachecol / bandeirinha
                var flag = ShirtPalette[rnd.Next(ShirtPalette.Length)];
                mb.Box(seatPos + new Vector3(0.25f, hgt + 0.45f, 0f), new Vector3(0.04f, 0.7f, 0.04f), new Color32(60, 60, 60, 255), null, uv2, mask);
                mb.Box(seatPos + new Vector3(0.46f, hgt + 0.66f, 0f), new Vector3(0.4f, 0.26f, 0.03f), flag, null, uv2, mask);
            }
        }

        /// <summary>Refletores e fotógrafos atrás do gol.</summary>
        static void Extras(Transform root, Material mat)
        {
            float gz = Pitch.GoalZ, hw = Pitch.HalfWidth;
            var mb = new MeshBuilder();
            var pole = new Color32(70, 76, 90, 255);
            var lamp = new Color32(255, 246, 220, 0); // alfa 0 = emite luz (shader da torcida)
            foreach (var p in new[]
                     {
                         new Vector3(-hw - 17f, 0f, gz + 17f), new Vector3(hw + 17f, 0f, gz + 17f),
                         new Vector3(-hw - 17f, 0f, -24f), new Vector3(hw + 17f, 0f, -24f)
                     })
            {
                mb.Box(p + new Vector3(0f, 15f, 0f), new Vector3(0.7f, 30f, 0.7f), pole);
                var face = Quaternion.LookRotation(Geo.FlatDir(p, new Vector3(0f, 0f, gz * 0.5f)));
                var tilt = face * Quaternion.Euler(20f, 0f, 0f);
                mb.Box(p + new Vector3(0f, 30.5f, 0f), new Vector3(6.5f, 3.6f, 0.6f), pole, tilt);
                for (int r = 0; r < 3; r++)
                for (int c = 0; c < 5; c++)
                {
                    var local = new Vector3(-2.4f + c * 1.2f, -1.1f + r * 1.1f, 0.35f);
                    mb.Box(p + new Vector3(0f, 30.5f, 0f) + tilt * local, new Vector3(0.95f, 0.85f, 0.1f), lamp, tilt);
                }
            }

            // fotógrafos agachados entre o gol e as placas, olhando para o campo
            var clothes = new[] { new Color32(40, 44, 56, 255), new Color32(220, 120, 30, 255), new Color32(40, 44, 56, 255), new Color32(30, 110, 60, 255) };
            float[] xs = { -8.2f, -6.1f, 6.0f, 8.4f };
            for (int i = 0; i < xs.Length; i++)
            {
                var b = new Vector3(xs[i], 0f, gz + 2.3f);
                var rot = Quaternion.Euler(0f, 180f + (xs[i] < 0f ? -15f : 15f), 0f);
                var skin = SkinPalette[(i * 2 + 1) % SkinPalette.Length];
                mb.Box(b + rot * new Vector3(0f, 0.32f, 0f), new Vector3(0.5f, 0.5f, 0.45f), clothes[i], rot);
                mb.Box(b + rot * new Vector3(0f, 0.75f, 0.03f), new Vector3(0.4f, 0.4f, 0.38f), skin, rot);
                mb.Box(b + rot * new Vector3(0f, 0.72f, 0.3f), new Vector3(0.26f, 0.2f, 0.22f), new Color32(25, 25, 28, 255), rot);
                mb.Box(b + rot * new Vector3(0f, 0.72f, 0.48f), new Vector3(0.12f, 0.12f, 0.2f), new Color32(50, 50, 55, 255), rot);
                mb.Box(b + rot * new Vector3(0f, 0.97f, -0.02f), new Vector3(0.42f, 0.08f, 0.4f), new Color32(30, 30, 34, 255), rot);
            }
            mb.ToObject("Extras", root, mat);
        }

        // ================= Noite (menus) =================

        /// <summary>
        /// Halos dos refletores e pontos de luz ("bokeh") na arquibancada do fundo: só aparecem à noite, e com o
        /// desfoque do palco viram as bolinhas de luz típicas de foto de estádio.
        /// </summary>
        static void BuildNightProps(Transform root)
        {
            float gz = Pitch.GoalZ, hw = Pitch.HalfWidth;
            var night = new GameObject("Noite").transform;
            night.SetParent(root, false);
            var mat = MaterialFactory.Transparent("blob", ProceduralTextures.Blob);
            var mb = new MeshBuilder();
            var rnd = new System.Random(77);
            void Glow(Vector3 c, float size, Color32 col)
            {
                float h = size * 0.5f;
                mb.Quad(c + new Vector3(h, -h, 0f), c + new Vector3(-h, -h, 0f), c + new Vector3(-h, h, 0f), c + new Vector3(h, h, 0f),
                    Vector3.back, new Rect(0f, 0f, 1f, 1f), col);
            }
            foreach (float sx in new[] { -1f, 1f })
            {
                var head = new Vector3(sx * (hw + 17f), 30.5f, gz + 17f - 1.5f);
                Glow(head, 22f, new Color32(255, 240, 200, 90));
                Glow(head, 9f, new Color32(255, 250, 230, 200));
            }
            for (int i = 0; i < 170; i++)
            {
                var p = new Vector3((float)(rnd.NextDouble() * 130 - 65), (float)(rnd.NextDouble() * 24 + 3), (float)(rnd.NextDouble() * 16 + gz + 6));
                bool cool = rnd.NextDouble() < 0.35;
                byte a = (byte)(60 + rnd.Next(120));
                Glow(p, (float)(0.6 + rnd.NextDouble() * 1.4), cool ? new Color32(150, 210, 255, a) : new Color32(255, 225, 170, a));
            }
            mb.ToObject("LuzesNoturnas", night, mat);
            night.gameObject.SetActive(Look.Night);
        }

        // ================= Auxiliares =================

        static void QuadObj(Transform root, string name, Vector3 min, Vector3 max, Material m, float uvMeters)
        {
            var mb = new MeshBuilder();
            mb.Quad(new Vector3(min.x, min.y, min.z), new Vector3(max.x, min.y, min.z), new Vector3(max.x, min.y, max.z),
                new Vector3(min.x, min.y, max.z), Vector3.up,
                new Rect(min.x / uvMeters, min.z / uvMeters, (max.x - min.x) / uvMeters, (max.z - min.z) / uvMeters),
                new Color32(255, 255, 255, 255));
            mb.ToObject(name, root, m);
        }

        static void Rect(Transform root, float halfWidth, float depth, Material m)
        {
            float gz = Pitch.GoalZ, z = gz - depth;
            Line(root, new Vector3(-halfWidth, 0f, z), new Vector3(halfWidth, 0f, z), m);
            Line(root, new Vector3(-halfWidth, 0f, z), new Vector3(-halfWidth, 0f, gz), m);
            Line(root, new Vector3(halfWidth, 0f, z), new Vector3(halfWidth, 0f, gz), m);
        }

        static void Arc(Transform root, Vector3 c, float r, float fromDeg, float toDeg, int segments, Material m)
        {
            Vector3 prev = default;
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.Lerp(fromDeg, toDeg, i / (float)segments) * Mathf.Deg2Rad;
                var p = c + new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
                if (i > 0) Line(root, prev, p, m);
                prev = p;
            }
        }

        static void Disc(Transform root, Vector3 c, float r, Material m) =>
            Prim(PrimitiveType.Cylinder, root, "Marca", c + Vector3.up * 0.008f, new Vector3(r * 2f, 0.008f, r * 2f), Quaternion.identity, m);

        static void Line(Transform root, Vector3 a, Vector3 b, Material m, float w = 0.13f)
        {
            var d = b - a;
            d.y = 0f;
            var mid = (a + b) * 0.5f;
            mid.y = 0.004f;
            Box(root, "Linha", mid, new Vector3(w, 0.008f, d.magnitude + w * 0.5f), m, Quaternion.LookRotation(d.normalized, Vector3.up));
        }

        static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 scale, Material m, Quaternion? rot = null) =>
            Prim(PrimitiveType.Cube, parent, name, pos, scale, rot ?? Quaternion.identity, m);

        static GameObject Prim(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 scale, Quaternion rot, Material m)
        {
            var g = GameObject.CreatePrimitive(type);
            g.name = name;
            Obj.Kill(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = rot;
            g.transform.localScale = scale;
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = scale.y < 0.05f ? ShadowCastingMode.Off : ShadowCastingMode.On; // linhas do campo não projetam
            r.receiveShadows = true;
            return g;
        }
    }

    /// <summary>Atualiza efeitos globais do estádio (pulo da torcida).</summary>
    public sealed class StadiumFx : MonoBehaviour
    {
        Transform _night;

        void Update()
        {
            Look.Tick(Time.unscaledDeltaTime);
            if (_night == null) _night = transform.Find("Noite");
            if (_night != null && _night.gameObject.activeSelf != Look.Night) _night.gameObject.SetActive(Look.Night);
        }
    }
}
