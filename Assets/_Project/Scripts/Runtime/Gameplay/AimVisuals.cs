using System.Collections.Generic;
using RumoAoTopo.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace RumoAoTopo.Gameplay
{
    /// <summary>
    /// Mira estilo jogo casual: seta 3D grossa e amarela saindo da bola (com brilho correndo), trajetória pontilhada
    /// até o alvo, anel da margem de erro no alvo e linhas pontilhadas fracas até os companheiros (opções de passe).
    /// Tudo em malhas dinâmicas com 2 materiais transparentes => 2 draw calls.
    /// </summary>
    public sealed class AimVisuals : MonoBehaviour
    {
        const float DotSpacing = 0.62f;
        const float DotSize = 0.2f;

        readonly MeshBuilder _arrowMb = new MeshBuilder();
        readonly MeshBuilder _dotMb = new MeshBuilder();
        readonly List<Vector3> _path = new List<Vector3>();
        Mesh _arrowMesh, _dotMesh;
        MeshRenderer _arrowR, _dotR;
        Transform _cam;

        /// <summary>Ponto (no mundo) onde a interface escreve a porcentagem.</summary>
        public Vector3 LabelAnchor { get; private set; }
        public bool Visible => _arrowR != null && _arrowR.enabled;

        public void Init()
        {
            _arrowMesh = NewMesh("Seta", MaterialFactory.Transparent("white", null), out _arrowR);
            _dotMesh = NewMesh("Pontos", MaterialFactory.Transparent("dot", ProceduralTextures.Dot), out _dotR);
            Hide();
        }

        Mesh NewMesh(string n, Material m, out MeshRenderer r)
        {
            var g = new GameObject(n);
            g.transform.SetParent(transform, false);
            var mesh = new Mesh { name = n };
            mesh.MarkDynamic();
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return mesh;
        }

        public void Hide()
        {
            _arrowR.enabled = false;
            _dotR.enabled = false;
        }

        Transform Cam
        {
            get
            {
                if (_cam == null && Camera.main != null) _cam = Camera.main.transform;
                return _cam;
            }
        }

        // ---------------------------------------------------------------------------------------------

        /// <summary>Chute: seta na direção de saída da bola (inclinada pela elevação) + parábola pontilhada até o gol.</summary>
        public void ShowShot(Vector3 from, Vector3 target, int power, float radius, Color color, IList<Vector3> passOptions = null)
        {
            var v = ShotResolver.ShotVelocity(from, target, power, out float T);
            _path.Clear();
            const int n = 40;
            for (int i = 0; i <= n; i++)
            {
                float t = T * i / n;
                var p = from + v * t;
                p.y += 0.5f * ShotResolver.Gravity * t * t;
                _path.Add(p);
            }

            var flat = Geo.FlatDir(from, target);
            float elev = Mathf.Atan2(v.y, new Vector2(v.x, v.z).magnitude) * Mathf.Rad2Deg;
            var dir = Quaternion.AngleAxis(-Mathf.Min(elev * 0.8f, 22f), Vector3.Cross(Vector3.up, flat)) * flat;
            float len = Mathf.Lerp(2.4f, 4.0f, Mathf.Clamp01(power / 99f));
            BuildArrow(from, dir, len, color);

            BeginDots();
            DotsAlong(_path, len * 0.9f, color, 1f, DotSize);
            if (passOptions != null) foreach (var o in passOptions) DotsLine(from, o, Color.white, 0.45f);
            Ring(target, radius, Vector3.back, color);
            EndDots();
        }

        /// <summary>Passe: seta rente ao gramado + linha pontilhada até o alvo.</summary>
        public void ShowGround(Vector3 from, Vector3 target, float radius, Color color, IList<Vector3> passOptions = null)
        {
            var a = new Vector3(from.x, 0.05f, from.z);
            var b = new Vector3(target.x, 0.05f, target.z);
            var dir = Geo.FlatDir(a, b);
            float dist = Geo.FlatDistance(a, b);
            float len = Mathf.Clamp(dist * 0.35f, 2.0f, 3.8f);
            BuildArrow(from, dir, len, color);

            _path.Clear();
            int n = Mathf.Max(2, Mathf.CeilToInt(dist / 0.5f));
            for (int i = 0; i <= n; i++) _path.Add(Vector3.Lerp(a, b, i / (float)n));

            BeginDots();
            DotsAlong(_path, len * 0.9f, color, 1f, DotSize);
            if (passOptions != null) foreach (var o in passOptions) DotsLine(from, o, Color.white, 0.45f);
            Ring(b, radius, Vector3.up, color);
            EndDots();
        }

        /// <summary>
        /// Barra de força: seta saindo da bola na direção do deslize, comprimento proporcional à força (0–1).
        /// Se a bola está vindo (cruzamento/passe), mostra também a trajetória pontilhada dela até o ponto da batida.
        /// </summary>
        public void ShowPower(Vector3 from, Vector3 dir, float power01, Color color, Vector3? incomingFrom = null, Vector3? airStrike = null)
        {
            dir.y = 0f;
            dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.forward;
            float len = Mathf.Lerp(1.4f, 7.5f, Mathf.Clamp01(power01));
            BuildArrow(new Vector3(from.x, 0f, from.z), dir, len, color);
            BeginDots();
            if (incomingFrom.HasValue) IncomingDots(incomingFrom.Value, from, airStrike.HasValue);
            EndDots();
        }

        /// <summary>Só a trajetória da bola que está chegando (antes de deslizar).</summary>
        public void ShowIncoming(Vector3 from, Vector3 strike, bool air)
        {
            _arrowR.enabled = false;
            BeginDots();
            IncomingDots(from, strike, air);
            Ring(new Vector3(strike.x, 0.05f, strike.z), 0.7f, Vector3.up, new Color(1f, 0.85f, 0.15f));
            EndDots();
            LabelAnchor = strike + Vector3.up * 1.2f;
        }

        void IncomingDots(Vector3 from, Vector3 to, bool air)
        {
            _path.Clear();
            const int n = 30;
            for (int i = 0; i <= n; i++)
            {
                float k = i / (float)n;
                var p = Vector3.Lerp(from, to, k);
                if (air) p.y = Mathf.Lerp(from.y, to.y, k) + 3.5f * 4f * k * (1f - k);
                else p.y = 0.08f;
                _path.Add(p);
            }
            DotsAlong(_path, 0.4f, Color.white, 0.85f, DotSize);
        }

        // ---------------------------------------------------------------------------------------------

        /// <summary>
        /// Seta grossa com volume: topo em degradê (claro na base, forte na ponta), laterais mais escuras,
        /// faixa de brilho correndo da bola para a ponta.
        /// </summary>
        void BuildArrow(Vector3 ball, Vector3 dir, float len, Color baseColor)
        {
            var mb = _arrowMb;
            mb.Clear();
            var start = new Vector3(ball.x, 0.06f, ball.z) + Geo.FlatDir(Vector3.zero, dir) * 0.25f;
            var right = Vector3.Cross(Vector3.up, dir).normalized;
            var up = Vector3.Cross(dir, right).normalized;
            const float thick = 0.09f, tailHalf = 0.2f, shaftHalf = 0.3f, headHalf = 0.7f;
            float headLen = Mathf.Min(1.05f, len * 0.4f), shaftLen = len - headLen;

            Color tail = Color.Lerp(baseColor, Color.white, 0.3f); tail.a = 0.8f;
            Color tip = baseColor; tip.a = 0.98f;
            Color side = baseColor * 0.62f; side.a = 0.9f;
            float glow = Mathf.Repeat(Time.unscaledTime * 1.3f, 1.6f) - 0.3f; // posição relativa do brilho (0..1 = seta)

            const int seg = 10;
            Vector3 prevL = default, prevR = default;
            Color prevC = default;
            for (int i = 0; i <= seg; i++)
            {
                float k = i / (float)seg;
                float s = k * shaftLen;
                float half = Mathf.Lerp(tailHalf, shaftHalf, Mathf.Sqrt(k));
                var c = Color.Lerp(tail, tip, k);
                float g = Mathf.Clamp01(1f - Mathf.Abs(k * shaftLen / len - glow) / 0.12f);
                c = Color.Lerp(c, Color.white, g * 0.55f);
                var center = start + dir * s;
                var l = center - right * half;
                var r = center + right * half;
                if (i > 0)
                {
                    mb.Quad(prevL, prevR, r, l, up, new Rect(0.5f, 0.5f, 0f, 0f), prevC, prevC, c, c);
                    Side(mb, prevL, l, up, thick, side);
                    Side(mb, r, prevR, up, thick, side);
                }
                else Side(mb, r, l, up, thick, side); // tampa de trás
                prevL = l; prevR = r; prevC = c;
            }

            // ponta
            var hb = start + dir * shaftLen;
            var hl = hb - right * headHalf;
            var hr = hb + right * headHalf;
            var ht = start + dir * len;
            float gh = Mathf.Clamp01(1f - Mathf.Abs(1f - glow) / 0.15f);
            var tipC = Color.Lerp(tip, Color.white, gh * 0.5f);
            mb.Triangle(hl, ht, hr, up, Color.Lerp(tail, tip, 0.85f), tipC, Color.Lerp(tail, tip, 0.85f));
            Side(mb, hr, hl, up, thick, side);     // costas da ponta
            Side(mb, hl, ht, up, thick, side);
            Side(mb, ht, hr, up, thick, side);

            mb.ApplyTo(_arrowMesh);
            _arrowR.enabled = true;
            LabelAnchor = ht + Vector3.up * 0.7f + right * 0.9f;
        }

        /// <summary>Parede vertical da espessura da seta, de a até b (topo) descendo <paramref name="thick"/>.</summary>
        static void Side(MeshBuilder mb, Vector3 a, Vector3 b, Vector3 up, float thick, Color c)
        {
            var n = Vector3.Cross(b - a, up).normalized;
            mb.Quad(a - up * thick, b - up * thick, b, a, n, new Rect(0.5f, 0.5f, 0f, 0f), c);
        }

        // ---------------------------------------------------------------------------------------------

        void BeginDots() => _dotMb.Clear();

        void EndDots()
        {
            _dotMb.ApplyTo(_dotMesh);
            _dotR.enabled = true;
        }

        /// <summary>Pontos ao longo da trajetória, começando depois da seta, "andando" em direção ao alvo.</summary>
        void DotsAlong(List<Vector3> path, float skip, Color color, float alpha, float size)
        {
            float flow = Mathf.Repeat(Time.unscaledTime * 1.6f, DotSpacing);
            float acc = 0f, next = skip + flow;
            for (int i = 1; i < path.Count; i++)
            {
                float segLen = Vector3.Distance(path[i - 1], path[i]);
                while (next <= acc + segLen && segLen > 1e-5f)
                {
                    var p = Vector3.Lerp(path[i - 1], path[i], (next - acc) / segLen);
                    var c = Color.Lerp(Color.white, color, 0.45f);
                    c.a = alpha;
                    Billboard(p, size, c);
                    next += DotSpacing;
                }
                acc += segLen;
            }
        }

        void DotsLine(Vector3 from, Vector3 to, Color color, float alpha)
        {
            var a = new Vector3(from.x, 0.05f, from.z);
            var b = new Vector3(to.x, 0.05f, to.z);
            float dist = Vector3.Distance(a, b);
            var dir = (b - a) / Mathf.Max(dist, 1e-4f);
            for (float s = 1.2f; s < dist - 0.9f; s += DotSpacing * 1.2f)
            {
                var c = color;
                c.a = alpha;
                Flat(a + dir * s, DotSize * 0.75f, c);
            }
        }

        void Billboard(Vector3 p, float size, Color c)
        {
            var cam = Cam;
            var r = cam != null ? cam.right : Vector3.right;
            var u = cam != null ? cam.up : Vector3.up;
            float h = size * 0.5f;
            _dotMb.Quad(p - r * h - u * h, p + r * h - u * h, p + r * h + u * h, p - r * h + u * h,
                cam != null ? -cam.forward : Vector3.back, new Rect(0f, 0f, 1f, 1f), c);
        }

        void Flat(Vector3 p, float size, Color c)
        {
            float h = size * 0.5f;
            _dotMb.Quad(p + new Vector3(-h, 0f, -h), p + new Vector3(h, 0f, -h), p + new Vector3(h, 0f, h), p + new Vector3(-h, 0f, h),
                Vector3.up, new Rect(0f, 0f, 1f, 1f), c);
        }

        /// <summary>Anel do alvo (tamanho = margem de erro), usando a parte de fora da textura de ponto como borda.</summary>
        void Ring(Vector3 center, float radius, Vector3 normal, Color color)
        {
            radius = Mathf.Max(radius, 0.18f);
            var c = Color.Lerp(color, Color.white, 0.3f);
            const int n = 28;
            float dot = Mathf.Clamp(radius * 0.22f, 0.08f, 0.18f);
            var t1 = Vector3.Cross(normal, Mathf.Abs(normal.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
            var t2 = Vector3.Cross(normal, t1);
            var lift = normal * 0.03f;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.PI * 2f * i / n;
                var p = center + lift + (t1 * Mathf.Cos(a) + t2 * Mathf.Sin(a)) * radius;
                c.a = 0.95f;
                FacingQuad(p, dot, t1, t2, normal, c);
            }
            // centro
            c.a = 0.9f;
            FacingQuad(center + lift, Mathf.Max(0.14f, dot * 1.4f), t1, t2, normal, c);
        }

        void FacingQuad(Vector3 p, float size, Vector3 t1, Vector3 t2, Vector3 n, Color c)
        {
            float h = size * 0.5f;
            _dotMb.Quad(p - t1 * h - t2 * h, p + t1 * h - t2 * h, p + t1 * h + t2 * h, p - t1 * h + t2 * h, n,
                new Rect(0f, 0f, 1f, 1f), c);
        }
    }
}
