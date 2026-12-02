using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RumoAoTopo.Core
{
    /// <summary>Faces de uma caixa, na ordem usada por <see cref="MeshBuilder.Box"/>.</summary>
    public enum BoxFace { Right = 0, Left = 1, Top = 2, Bottom = 3, Front = 4, Back = 5 }

    /// <summary>
    /// Monta malhas low-poly por código: caixas com UV por face (rosto só na frente da cabeça, número só nas costas),
    /// quads, cor por vértice e uv2 (fase da torcida). Normais por face = sombreado chapado, visual "de blocos".
    /// </summary>
    public sealed class MeshBuilder
    {
        public const int AllFaces = 0x3F;

        readonly List<Vector3> _v = new List<Vector3>();
        readonly List<Vector3> _n = new List<Vector3>();
        readonly List<Vector2> _uv = new List<Vector2>();
        readonly List<Vector2> _uv2 = new List<Vector2>();
        readonly List<Vector3> _uv3 = new List<Vector3>(); // direção do canto (contorno contínuo nas quinas)
        readonly List<Color32> _c = new List<Color32>();
        readonly List<int> _t = new List<int>();

        public int VertexCount => _v.Count;

        public void Clear()
        {
            _v.Clear(); _n.Clear(); _uv.Clear(); _uv2.Clear(); _uv3.Clear(); _c.Clear(); _t.Clear();
        }

        /// <summary>Retângulo UV igual para as 6 faces.</summary>
        public static Rect[] Same(Rect r) => new[] { r, r, r, r, r, r };

        /// <summary>
        /// Caixa centrada em <paramref name="center"/>. <paramref name="uvs"/> = 6 retângulos (Right, Left, Top, Bottom, Front, Back);
        /// cada textura aparece "de pé" e sem espelhar quando vista de fora.
        /// </summary>
        public void Box(Vector3 center, Vector3 size, Rect[] uvs, Color32 color, Quaternion? rotation = null,
            Vector2 uv2 = default, int faceMask = AllFaces)
        {
            var q = rotation ?? Quaternion.identity;
            var h = size * 0.5f;
            for (int f = 0; f < 6; f++)
            {
                if ((faceMask & (1 << f)) == 0) continue;
                Corners((BoxFace)f, h, out var bl, out var br, out var tr, out var tl, out var n);
                var r = uvs != null ? uvs[f] : new Rect(0f, 0f, 1f, 1f);
                Quad(center + q * bl, center + q * br, center + q * tr, center + q * tl, q * n, r, color, uv2);
                int k = _uv3.Count - 4;
                _uv3[k] = q * Corner(bl); _uv3[k + 1] = q * Corner(br); _uv3[k + 2] = q * Corner(tr); _uv3[k + 3] = q * Corner(tl);
            }
        }

        public void Box(Vector3 center, Vector3 size, Color32 color, Quaternion? rotation = null, Vector2 uv2 = default,
            int faceMask = AllFaces) => Box(center, size, null, color, rotation, uv2, faceMask);

        /// <summary>Quad com cantos vistos de frente (inferior esquerdo, inferior direito, superior direito, superior esquerdo).</summary>
        public void Quad(Vector3 bl, Vector3 br, Vector3 tr, Vector3 tl, Vector3 normal, Rect uv, Color32 color, Vector2 uv2 = default)
        {
            int i = _v.Count;
            _v.Add(bl); _v.Add(br); _v.Add(tr); _v.Add(tl);
            for (int k = 0; k < 4; k++) { _n.Add(normal); _c.Add(color); _uv2.Add(uv2); _uv3.Add(normal); }
            _uv.Add(new Vector2(uv.xMin, uv.yMin));
            _uv.Add(new Vector2(uv.xMax, uv.yMin));
            _uv.Add(new Vector2(uv.xMax, uv.yMax));
            _uv.Add(new Vector2(uv.xMin, uv.yMax));
            // sentido horário visto de frente (convenção do Unity)
            _t.Add(i); _t.Add(i + 3); _t.Add(i + 2);
            _t.Add(i); _t.Add(i + 2); _t.Add(i + 1);
        }

        /// <summary>Quad com cor por canto (gradientes da seta).</summary>
        public void Quad(Vector3 bl, Vector3 br, Vector3 tr, Vector3 tl, Vector3 normal, Rect uv,
            Color32 cbl, Color32 cbr, Color32 ctr, Color32 ctl)
        {
            Quad(bl, br, tr, tl, normal, uv, cbl);
            int i = _c.Count - 4;
            _c[i + 1] = cbr; _c[i + 2] = ctr; _c[i + 3] = ctl;
        }

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 normal, Color32 ca, Color32 cb, Color32 cc)
        {
            int i = _v.Count;
            _v.Add(a); _v.Add(b); _v.Add(c);
            _n.Add(normal); _n.Add(normal); _n.Add(normal);
            _uv.Add(new Vector2(0.5f, 0.5f)); _uv.Add(new Vector2(0.5f, 0.5f)); _uv.Add(new Vector2(0.5f, 0.5f));
            _uv2.Add(Vector2.zero); _uv2.Add(Vector2.zero); _uv2.Add(Vector2.zero);
            _uv3.Add(normal); _uv3.Add(normal); _uv3.Add(normal);
            _c.Add(ca); _c.Add(cb); _c.Add(cc);
            _t.Add(i); _t.Add(i + 1); _t.Add(i + 2);
        }

        static Vector3 Corner(Vector3 v) => new Vector3(Mathf.Sign(v.x), Mathf.Sign(v.y), Mathf.Sign(v.z)).normalized;

        static void Corners(BoxFace f, Vector3 h, out Vector3 bl, out Vector3 br, out Vector3 tr, out Vector3 tl, out Vector3 n)
        {
            float x = h.x, y = h.y, z = h.z;
            switch (f)
            {
                case BoxFace.Right:
                    bl = new Vector3(x, -y, -z); br = new Vector3(x, -y, z); tr = new Vector3(x, y, z); tl = new Vector3(x, y, -z);
                    n = Vector3.right; break;
                case BoxFace.Left:
                    bl = new Vector3(-x, -y, z); br = new Vector3(-x, -y, -z); tr = new Vector3(-x, y, -z); tl = new Vector3(-x, y, z);
                    n = Vector3.left; break;
                case BoxFace.Top:
                    bl = new Vector3(-x, y, -z); br = new Vector3(x, y, -z); tr = new Vector3(x, y, z); tl = new Vector3(-x, y, z);
                    n = Vector3.up; break;
                case BoxFace.Bottom:
                    bl = new Vector3(x, -y, -z); br = new Vector3(-x, -y, -z); tr = new Vector3(-x, -y, z); tl = new Vector3(x, -y, z);
                    n = Vector3.down; break;
                case BoxFace.Front: // +Z, quem olha de frente vê o +X à esquerda
                    bl = new Vector3(x, -y, z); br = new Vector3(-x, -y, z); tr = new Vector3(-x, y, z); tl = new Vector3(x, y, z);
                    n = Vector3.forward; break;
                default: // Back, -Z
                    bl = new Vector3(-x, -y, -z); br = new Vector3(x, -y, -z); tr = new Vector3(x, y, -z); tl = new Vector3(-x, y, -z);
                    n = Vector3.back; break;
            }
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            ApplyTo(m);
            return m;
        }

        /// <summary>Reescreve a malha (usado nas malhas dinâmicas da seta e dos pontos).</summary>
        public void ApplyTo(Mesh m)
        {
            m.Clear();
            if (_v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(_v);
            m.SetNormals(_n);
            m.SetUVs(0, _uv);
            m.SetUVs(1, _uv2);
            m.SetUVs(2, _uv3);
            m.SetColors(_c);
            m.SetTriangles(_t, 0);
            m.RecalculateBounds();
        }

        /// <summary>Cria um objeto com a malha e o material (sem colisor, sem sombras do Unity).</summary>
        public GameObject ToObject(string name, Transform parent, Material mat)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = ToMesh(name);
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            // sólidos projetam e recebem sombra real; transparentes (seta, sombras falsas, rede) não
            bool solid = mat != null && mat.renderQueue < 2450;
            r.shadowCastingMode = solid ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = solid;
            return g;
        }
    }
}
