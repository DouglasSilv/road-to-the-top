using System;
using RumoAoTopo.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace RumoAoTopo.Gameplay
{
    /// <summary>
    /// Executa um BallPlan: trajetória analítica até o evento (gol/defesa/interceptação),
    /// depois um trecho físico simples (quique, atrito, rede).
    /// </summary>
    public sealed class BallController : MonoBehaviour
    {
        BallPlan _plan;
        Action _onEvent, _onDone;
        bool _playing, _afterEvent;
        /// <summary>Depois do plano a bola continua solta (quica, rola, estica a rede) até ser parada.</summary>
        bool _free;
        Func<Vector3> _holdAnchor;
        float _t, _afterT;
        Vector3 _pos, _vel;
        Transform _shadow;
        TrailRenderer _trail;

        public bool IsPlaying => _playing;
        public bool PastEvent => _afterEvent;
        public float FlightTime => _t;

        /// <summary>A bola desenhada é maior que a real (só visual) para ler bem na tela do celular.</summary>
        public const float VisualScale = 1.5f;
        Transform _visual;

        /// <summary>Centro e raio da bola desenhada (maior que a real).</summary>
        public Vector3 VisualCenter => _visual.position;
        public static float VisualRadius => Pitch.BallRadius * VisualScale;

        /// <summary>Gira a bola desenhada para mostrar os gomos de um jeito bonito na cena da batida.</summary>
        public void PresentFor(Vector3 viewDir) =>
            _visual.rotation = Quaternion.LookRotation(viewDir) * Quaternion.Euler(18f, 32f, 0f);

        public static BallController Create(Transform parent)
        {
            var root = new GameObject("Bola");
            root.transform.SetParent(parent, false);
            var b = root.AddComponent<BallController>();

            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            g.name = "BolaVisual";
            Obj.Kill(g.GetComponent<Collider>());
            g.transform.SetParent(root.transform, false);
            g.transform.localScale = Vector3.one * (Pitch.BallRadius * 2f * VisualScale);
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = MaterialFactory.LitTextured("ball2", ProceduralTextures.Ball, Vector2.one);
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
            b._visual = g.transform;
            MaterialFactory.AddPlanarShadow(r);

            var mb = new MeshBuilder();
            mb.Quad(new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(-0.5f, 0f, 0.5f),
                Vector3.up, new Rect(0f, 0f, 1f, 1f), new Color32(0, 20, 0, 70));
            b._shadow = mb.ToObject("SombraBola", parent, MaterialFactory.Transparent("blob", ProceduralTextures.Blob)).transform;

            b._trail = root.AddComponent<TrailRenderer>();
            b._trail.time = 0.3f;
            b._trail.widthMultiplier = 0.22f;
            b._trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            b._trail.minVertexDistance = 0.12f;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.95f, 0.7f), 1f) },
                new[] { new GradientAlphaKey(0.75f, 0f), new GradientAlphaKey(0f, 1f) });
            b._trail.colorGradient = grad;
            b._trail.sharedMaterial = MaterialFactory.Transparent("white", null);
            b._trail.shadowCastingMode = ShadowCastingMode.Off;
            b._trail.emitting = false;
            return b;
        }

        public void Teleport(Vector3 p)
        {
            _playing = false;
            _free = false;
            _holdAnchor = null;
            transform.position = p;
            _trail.emitting = false;
            _trail.Clear();
            UpdateShadow();
        }

        public void Stop()
        {
            _playing = false;
            _free = false;
            _holdAnchor = null;
            _onEvent = null;
            _onDone = null;
            _trail.emitting = false;
        }

        /// <summary>Condução: a bola vai para <paramref name="p"/> rolando (gira de acordo com o deslocamento).</summary>
        public void FollowTo(Vector3 p)
        {
            _playing = false;
            _free = false;
            _holdAnchor = null;
            _trail.emitting = false;
            Move(p);
        }

        /// <summary>Bola presa (ex.: nas mãos do goleiro): acompanha o ponto dado a cada quadro.</summary>
        public void Hold(Func<Vector3> anchor)
        {
            _playing = false;
            _free = false;
            _trail.emitting = false;
            _holdAnchor = anchor;
        }

        /// <summary>Solta a bola com uma velocidade (física simples a partir daqui).</summary>
        public void Release(Vector3 velocity, bool inNet = false)
        {
            _playing = false;
            _holdAnchor = null;
            _free = true;
            _pos = transform.position;
            _vel = velocity;
            _netMode = inNet;
        }

        bool _netMode;

        public void Play(BallPlan plan, Action onEvent, Action onDone)
        {
            _free = false;
            _holdAnchor = null;
            _plan = plan;
            _onEvent = onEvent;
            _onDone = onDone;
            _t = 0f;
            _afterT = 0f;
            _afterEvent = false;
            _playing = true;
            _trail.Clear();
            _trail.emitting = plan.kind == KickKind.Shot;
        }

        void Update() => Step(Time.deltaTime);

        /// <summary>Um passo da bola (o Update chama com o tempo do quadro; as prévias do editor chamam direto).</summary>
        public void Step(float dt)
        {
            if (_holdAnchor != null)
            {
                Move(_holdAnchor());
                return;
            }
            if (!_playing)
            {
                if (_free && dt > 0f) FreeStep(dt);
                return;
            }
            _t += dt;

            if (!_afterEvent)
            {
                Move(_plan.PositionAt(Mathf.Min(_t, _plan.eventTime)));
                if (_t >= _plan.eventTime)
                {
                    _afterEvent = true;
                    _pos = _plan.eventPoint;
                    _vel = _plan.afterVelocity;
                    var cb = _onEvent;
                    _onEvent = null;
                    cb?.Invoke();
                }
                return;
            }

            _afterT += dt;
            _netMode = _plan.stopsInNet;
            FreeStep(dt);

            if (_afterT >= _plan.afterDuration)
            {
                _playing = false;
                _free = true;
                _trail.emitting = false;
                var cb = _onDone;
                _onDone = null;
                cb?.Invoke();
            }
        }

        /// <summary>
        /// Física simples da bola solta: gravidade, quique, atrito e — dentro do gol — a rede, que cede como uma mola
        /// (a bola afunda até ~0,9 m, a malha estufa no ponto do impacto e devolve a bola devagar).
        /// </summary>
        void FreeStep(float dt)
        {
            _vel.y += ShotResolver.Gravity * dt;
            _pos += _vel * dt;
            if (_pos.y < Pitch.BallRadius)
            {
                _pos.y = Pitch.BallRadius;
                _vel.y = _vel.y < 0f ? -_vel.y * 0.45f : _vel.y;
                if (_vel.y < 0.6f) _vel.y = 0f;
                float friction = 1f - Mathf.Min(1f, 1.5f * dt);
                _vel.x *= friction;
                _vel.z *= friction;
            }
            if (_netMode && _pos.z > Pitch.GoalZ - 0.3f) NetStep(dt);
            Move(_pos);
        }

        const float NetStiffness = 120f, NetMaxStretch = 0.9f;

        void NetStep(float dt)
        {
            const float r = Pitch.BallRadius;
            float back = Pitch.GoalZ + Pitch.NetDepth, gw = Pitch.GoalHalfWidth, gh = Pitch.CrossbarHeight;
            var net = World.GoalNet.Instance;
            bool touching = false;

            float pen = _pos.z + r - back; // fundo
            if (pen > 0f)
            {
                touching = true;
                _vel.z -= pen * NetStiffness * dt;
                if (pen > NetMaxStretch) { _pos.z = back + NetMaxStretch - r; _vel.z = Mathf.Min(_vel.z, 0f); }
                net?.Press(new Vector3(_pos.x, _pos.y, back), pen);
            }
            float side = Mathf.Abs(_pos.x) + r - gw; // laterais
            if (side > 0f && _pos.z > Pitch.GoalZ)
            {
                touching = true;
                float sx = Mathf.Sign(_pos.x);
                _vel.x -= sx * side * NetStiffness * dt;
                if (side > NetMaxStretch * 0.6f) { _pos.x = sx * (gw + NetMaxStretch * 0.6f - r); _vel.x = sx > 0f ? Mathf.Min(_vel.x, 0f) : Mathf.Max(_vel.x, 0f); }
                net?.Press(new Vector3(sx * gw, _pos.y, _pos.z), side);
            }
            float roof = _pos.y + r - gh; // teto
            if (roof > 0f && _pos.z > Pitch.GoalZ + 0.05f)
            {
                touching = true;
                _vel.y -= roof * NetStiffness * dt;
                if (roof > NetMaxStretch * 0.5f) { _pos.y = gh + NetMaxStretch * 0.5f - r; _vel.y = Mathf.Min(_vel.y, 0f); }
                net?.Press(new Vector3(_pos.x, gh, _pos.z), roof);
            }
            if (touching) _vel *= Mathf.Exp(-3.2f * dt); // a malha absorve energia
        }

        void Move(Vector3 p)
        {
            var delta = p - transform.position;
            transform.position = p;
            float dist = delta.magnitude;
            if (dist > 1e-4f)
            {
                var axis = Vector3.Cross(Vector3.up, delta / dist);
                if (axis.sqrMagnitude > 1e-6f)
                    _visual.Rotate(axis.normalized, dist / (Pitch.BallRadius * VisualScale) * Mathf.Rad2Deg, Space.World);
            }
            UpdateShadow();
        }

        void UpdateShadow()
        {
            var p = transform.position;
            // a bola desenhada é maior: sobe o visual para ela continuar apoiada no gramado
            _visual.position = p + Vector3.up * (Pitch.BallRadius * (VisualScale - 1f));
            _shadow.position = new Vector3(p.x, 0.014f, p.z);
            float s = Mathf.Lerp(0.55f, 0.25f, Mathf.Clamp01(p.y / 4f));
            _shadow.localScale = new Vector3(s, 1f, s);
        }
    }
}
