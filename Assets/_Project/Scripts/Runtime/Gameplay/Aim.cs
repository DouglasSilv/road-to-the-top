using RumoAoTopo.Controls;
using RumoAoTopo.Core;
using UnityEngine;

namespace RumoAoTopo.Gameplay
{
    public enum AimAction { Shot, Pass, Invalid }

    /// <summary>
    /// Margem de erro baseada em atributo. Mostrada na tela como um círculo (o jogador vê o risco).
    /// erro (graus) = 6,5° com atributo 1 ... 0,8° com atributo 99; assistência reduz proporcionalmente.
    /// </summary>
    public static class AimModel
    {
        public static float ErrorDegrees(int attribute, float assist) =>
            Mathf.Lerp(6.5f, 0.8f, Mathf.InverseLerp(1f, 99f, attribute)) * (1f - Mathf.Clamp01(assist));

        public static float SwayDegrees(int attribute, float assist) =>
            Mathf.Lerp(2.0f, 0.25f, Mathf.InverseLerp(1f, 99f, attribute)) * (1f - Mathf.Clamp01(assist));

        public static float RadiusAt(float degrees, float distance) =>
            Mathf.Max(0.05f, distance * Mathf.Tan(degrees * Mathf.Deg2Rad));

        public const int ChanceSamples = 96;

        /// <summary>
        /// Chance (0–100) de a bola cair dentro de uma região, sabendo que o erro é uniforme no círculo de raio
        /// <paramref name="radius"/> (igual à execução do chute). Amostragem determinística (espiral de Vogel).
        /// </summary>
        public static int ChanceInside(Vector2 center, float radius, System.Func<Vector2, bool> inside)
        {
            int hits = 0;
            const float golden = 2.39996323f;
            for (int i = 0; i < ChanceSamples; i++)
            {
                float r = radius * Mathf.Sqrt((i + 0.5f) / ChanceSamples);
                float a = i * golden;
                if (inside(center + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r))) hits++;
            }
            return Mathf.RoundToInt(100f * hits / ChanceSamples);
        }

        /// <summary>Chance de o chute ir na direção do gol (dentro das traves e abaixo do travessão).</summary>
        public static int ShotOnTargetChance(Vector3 aimOnGoalPlane, float radius)
        {
            float gw = Pitch.GoalHalfWidth - Pitch.BallRadius, top = Pitch.CrossbarHeight - Pitch.BallRadius;
            return ChanceInside(new Vector2(aimOnGoalPlane.x, aimOnGoalPlane.y), radius,
                p => Mathf.Abs(p.x) <= gw && p.y >= 0f && p.y <= top);
        }

        /// <summary>Chance de o passe chegar ao alcance do companheiro.</summary>
        public static int PassChance(Vector3 aimOnGround, float radius, Vector3 receiver, float reach)
        {
            var rc = new Vector2(receiver.x, receiver.z);
            return ChanceInside(new Vector2(aimOnGround.x, aimOnGround.z), radius, p => (p - rc).sqrMagnitude <= reach * reach);
        }

        /// <summary>Marcação próxima aumenta o erro; frieza (composure) reduz esse efeito.</summary>
        public static float PressureMultiplier(float nearestDefender, int composure)
        {
            if (nearestDefender >= 2.5f) return 1f;
            return 1f + 0.45f * (1f - composure / 100f) * (1f - nearestDefender / 2.5f);
        }
    }

    /// <summary>
    /// Mira por arrasto relativo (o dedo não cobre o alvo). O alvo vive numa "superfície dobrada":
    /// gramado (passes) que vira o plano do gol (chutes) ao cruzar a linha de fundo dentro da área do gol.
    /// Toque curto sem arrastar = executar.
    /// </summary>
    public sealed class AimController
    {
        public const float TapSlopPx = 14f;   // em pixels de referência (altura 720)
        public const float TapMaxTime = 0.35f;
        const float GoalSensitivity = 0.011f;  // metros por pixel de referência no plano do gol
        const float GroundSensitivity = 0.03f; // idem no gramado (escala com a distância)

        public Vector3 Target { get; private set; }
        public bool OnGoalPlane { get; private set; }
        public bool Dragging { get; private set; }
        public bool HasInteracted { get; private set; }

        bool _pressValid;
        float _pressTime, _moved;
        Vector2 _last;
        Vector3 _right = Vector3.right, _fwd = Vector3.forward;

        public void Reset()
        {
            Target = new Vector3(0f, 1.1f, Pitch.GoalZ);
            OnGoalPlane = true;
            HasInteracted = false;
            CancelGesture();
        }

        public void Restore(Vector3 target, bool onGoalPlane)
        {
            Target = target;
            OnGoalPlane = onGoalPlane;
            HasInteracted = true;
            CancelGesture();
        }

        public void CancelGesture()
        {
            _pressValid = false;
            Dragging = false;
        }

        /// <summary>Processa o ponteiro. Retorna true quando houve um toque de execução.</summary>
        public bool Tick(PointerState p, Transform cam, Vector3 ball)
        {
            bool tapped = false;
            float toRef = 720f / Mathf.Max(1, Mathf.Min(Screen.width, Screen.height));

            if (p.pressedThisFrame)
            {
                _pressValid = true;
                _pressTime = Time.unscaledTime;
                _last = p.position;
                _moved = 0f;
                Dragging = false;
                _right = Geo.FlatDir(Vector3.zero, cam.right);
                _fwd = Geo.FlatDir(Vector3.zero, cam.forward);
            }
            else if (_pressValid && p.isDown)
            {
                Vector2 delta = (p.position - _last) * toRef;
                _last = p.position;
                _moved += delta.magnitude;
                if (!Dragging && _moved > TapSlopPx)
                {
                    Dragging = true;
                    HasInteracted = true;
                }
                if (Dragging) Apply(delta, ball);
            }

            if (_pressValid && p.releasedThisFrame)
            {
                if (!Dragging && Time.unscaledTime - _pressTime <= TapMaxTime) tapped = true;
                _pressValid = false;
                Dragging = false;
            }
            return tapped;
        }

        void Apply(Vector2 d, Vector3 ball)
        {
            var t = Target;
            if (OnGoalPlane)
            {
                float sx = Vector3.Dot(_right, Vector3.right) >= 0f ? 1f : -1f;
                t.x += d.x * GoalSensitivity * sx;
                t.y += d.y * GoalSensitivity;
                if (t.y < 0f)
                {
                    // desceu abaixo do gramado: volta para o chão, à frente da linha de fundo
                    t = new Vector3(t.x, 0f, Pitch.GoalZ - 0.5f + t.y * 3f);
                    OnGoalPlane = false;
                }
                else
                {
                    t.x = Mathf.Clamp(t.x, -8f, 8f);
                    t.y = Mathf.Min(t.y, 5f);
                    t.z = Pitch.GoalZ;
                }
            }
            else
            {
                float dist = Geo.FlatDistance(ball, t);
                float k = GroundSensitivity * (0.6f + dist / 25f);
                t += (_right * d.x + _fwd * d.y) * k;
                t.y = 0f;
                if (t.z > Pitch.GoalZ)
                {
                    if (Mathf.Abs(t.x) <= Pitch.GoalHalfWidth + 4f)
                    {
                        t = new Vector3(t.x, Mathf.Min((t.z - Pitch.GoalZ) / 3f, 1f), Pitch.GoalZ);
                        OnGoalPlane = true;
                    }
                    else t.z = Pitch.GoalZ - 0.3f;
                }
                if (!OnGoalPlane)
                {
                    t.x = Mathf.Clamp(t.x, -Pitch.HalfWidth + 0.5f, Pitch.HalfWidth - 0.5f);
                    t.z = Mathf.Clamp(t.z, 0f, Pitch.GoalZ);
                    var off = Geo.Flat(t - ball);
                    if (off.magnitude < 3f)
                    {
                        if (off.sqrMagnitude < 0.01f) off = _fwd;
                        t = Geo.Flat(ball) + off.normalized * 3f;
                    }
                }
            }
            Target = t;
        }

        /// <summary>Alvo com oscilação (sway) — a mira nunca fica 100% parada; atributo define a amplitude.</summary>
        public Vector3 DisplayTarget(float time, float swayRadius)
        {
            float n1 = (Mathf.PerlinNoise(time * 0.9f, 0.31f) - 0.5f) * 2f;
            float n2 = (Mathf.PerlinNoise(7.7f, time * 0.9f) - 0.5f) * 2f;
            var t = Target;
            if (OnGoalPlane)
            {
                t.x += n1 * swayRadius;
                t.y = Mathf.Max(0.05f, t.y + n2 * swayRadius);
            }
            else
            {
                t.x += n1 * swayRadius;
                t.z += n2 * swayRadius;
            }
            return t;
        }
    }
}
