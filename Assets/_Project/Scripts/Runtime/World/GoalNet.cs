using System.Collections.Generic;
using RumoAoTopo.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace RumoAoTopo.World
{
    /// <summary>
    /// Rede do gol que reage à bola: fundo, teto e laterais são malhas (grade de ~0,22 m) cujos vértices se deslocam
    /// para fora quando a bola empurra (bojo em volta do ponto) e voltam como mola amortecida, com a ondulação
    /// passando para os vizinhos. Fica parada (sem custo) quando não há movimento.
    /// </summary>
    public sealed class GoalNet : MonoBehaviour
    {
        public static GoalNet Instance { get; private set; }

        const float Cell = 0.22f;
        const float Stiffness = 70f, Damping = 5.5f, Tension = 260f;
        const float BulgeSigma = 0.42f;

        sealed class Panel
        {
            public Vector3 origin, u, v, n;
            public float lu, lv;
            public int nu, nv, first;
            public float[] d, vel;
        }

        readonly List<Panel> _panels = new List<Panel>();
        Mesh _mesh;
        Vector3[] _base, _verts;
        bool _active;

        public static GoalNet Build(Transform parent, Material mat)
        {
            var go = new GameObject("RedeViva");
            go.transform.SetParent(parent, false);
            var net = go.AddComponent<GoalNet>();
            float gz = Pitch.GoalZ, gw = Pitch.GoalHalfWidth, gh = Pitch.CrossbarHeight, back = gz + Pitch.NetDepth;
            // fundo (normal para fora = +Z), teto (+Y), laterais (±X)
            net.AddPanel(new Vector3(-gw, 0f, back), Vector3.right, Vector3.up, Vector3.forward, 2f * gw, gh);
            net.AddPanel(new Vector3(-gw, gh, gz), Vector3.right, Vector3.forward, Vector3.up, 2f * gw, Pitch.NetDepth);
            net.AddPanel(new Vector3(-gw, 0f, gz), Vector3.forward, Vector3.up, Vector3.left, Pitch.NetDepth, gh);
            net.AddPanel(new Vector3(gw, 0f, gz), Vector3.forward, Vector3.up, Vector3.right, Pitch.NetDepth, gh);
            net.BuildMesh(mat);
            Instance = net;
            return net;
        }

        void AddPanel(Vector3 origin, Vector3 u, Vector3 v, Vector3 n, float lu, float lv)
        {
            var p = new Panel
            {
                origin = origin, u = u, v = v, n = n, lu = lu, lv = lv,
                nu = Mathf.Max(2, Mathf.CeilToInt(lu / Cell) + 1),
                nv = Mathf.Max(2, Mathf.CeilToInt(lv / Cell) + 1)
            };
            p.d = new float[p.nu * p.nv];
            p.vel = new float[p.nu * p.nv];
            _panels.Add(p);
        }

        void BuildMesh(Material mat)
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            const float reps = 5f; // repetições da textura de malha por metro
            foreach (var p in _panels)
            {
                p.first = verts.Count;
                for (int j = 0; j < p.nv; j++)
                for (int i = 0; i < p.nu; i++)
                {
                    float a = p.lu * i / (p.nu - 1), b = p.lv * j / (p.nv - 1);
                    verts.Add(p.origin + p.u * a + p.v * b);
                    normals.Add(-p.n);
                    uvs.Add(new Vector2(a * reps, b * reps));
                }
                for (int j = 0; j < p.nv - 1; j++)
                for (int i = 0; i < p.nu - 1; i++)
                {
                    int a = p.first + j * p.nu + i;
                    tris.Add(a); tris.Add(a + p.nu); tris.Add(a + 1);
                    tris.Add(a + 1); tris.Add(a + p.nu); tris.Add(a + p.nu + 1);
                }
            }
            _base = verts.ToArray();
            _verts = verts.ToArray();
            _mesh = new Mesh { name = "RedeViva" };
            _mesh.MarkDynamic();
            _mesh.SetVertices(verts);
            _mesh.SetNormals(normals);
            _mesh.SetUVs(0, uvs);
            _mesh.SetTriangles(tris, 0);
            var colors = new Color32[verts.Count];
            for (int i = 0; i < colors.Length; i++) colors[i] = new Color32(255, 255, 255, 255);
            _mesh.colors32 = colors;
            _mesh.RecalculateBounds();
            // folga nos limites: a rede estufa para fora sem sumir da câmera
            var b2 = _mesh.bounds;
            b2.Expand(2.5f);
            _mesh.bounds = b2;
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var r = gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>
        /// A bola empurra a rede em <paramref name="point"/> com <paramref name="depth"/> metros de afundamento:
        /// os vértices em volta assumem um bojo (gaussiano) e ganham velocidade para fora.
        /// </summary>
        public void Press(Vector3 point, float depth)
        {
            var best = Nearest(point);
            if (best == null || depth <= 0f) return;
            float a = Vector3.Dot(point - best.origin, best.u), b = Vector3.Dot(point - best.origin, best.v);
            float s2 = 2f * BulgeSigma * BulgeSigma;
            for (int j = 1; j < best.nv - 1; j++)
            for (int i = 1; i < best.nu - 1; i++)
            {
                float da = best.lu * i / (best.nu - 1) - a, db = best.lv * j / (best.nv - 1) - b;
                float w = Mathf.Exp(-(da * da + db * db) / s2);
                if (w < 0.02f) continue;
                int k = j * best.nu + i;
                float target = depth * w;
                if (best.d[k] < target)
                {
                    best.vel[k] = Mathf.Max(best.vel[k], (target - best.d[k]) * 25f);
                    best.d[k] = target;
                }
            }
            _active = true;
        }

        Panel Nearest(Vector3 p)
        {
            Panel best = null;
            float bestD = float.MaxValue;
            foreach (var pl in _panels)
            {
                float a = Vector3.Dot(p - pl.origin, pl.u), b = Vector3.Dot(p - pl.origin, pl.v);
                if (a < -0.3f || a > pl.lu + 0.3f || b < -0.3f || b > pl.lv + 0.3f) continue;
                float dist = Mathf.Abs(Vector3.Dot(p - pl.origin, pl.n));
                if (dist < bestD) { bestD = dist; best = pl; }
            }
            return best;
        }

        void Update()
        {
            if (!_active) return;
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            if (dt <= 0f) return;
            float energy = 0f;
            foreach (var p in _panels)
            {
                int nu = p.nu;
                // mola para a posição de repouso + tensão (média dos vizinhos) + amortecimento; borda presa
                for (int j = 1; j < p.nv - 1; j++)
                for (int i = 1; i < nu - 1; i++)
                {
                    int k = j * nu + i;
                    float lap = p.d[k - 1] + p.d[k + 1] + p.d[k - nu] + p.d[k + nu] - 4f * p.d[k];
                    float acc = -Stiffness * p.d[k] + Tension * 0.25f * lap - Damping * p.vel[k];
                    p.vel[k] += acc * dt;
                }
                for (int j = 1; j < p.nv - 1; j++)
                for (int i = 1; i < nu - 1; i++)
                {
                    int k = j * nu + i;
                    p.d[k] = Mathf.Clamp(p.d[k] + p.vel[k] * dt, -0.15f, 1.1f);
                    energy += Mathf.Abs(p.d[k]) + Mathf.Abs(p.vel[k]) * 0.1f;
                    _verts[p.first + k] = _base[p.first + k] + p.n * p.d[k];
                }
            }
            _mesh.SetVertices(_verts);
            if (energy < 0.002f)
            {
                foreach (var p in _panels)
                {
                    System.Array.Clear(p.d, 0, p.d.Length);
                    System.Array.Clear(p.vel, 0, p.vel.Length);
                }
                System.Array.Copy(_base, _verts, _base.Length);
                _mesh.SetVertices(_verts);
                _active = false;
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_mesh != null) Obj.Kill(_mesh);
        }
    }
}
