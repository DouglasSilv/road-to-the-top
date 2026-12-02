using RumoAoTopo.Core;
using RumoAoTopo.World;
using UnityEngine;

namespace RumoAoTopo.Gameplay
{
    /// <summary>Dribles que a IA faz sozinha ao conduzir (o jogador não aciona: é só para o jogo parecer de verdade).</summary>
    public enum DribbleKind { Pedalada, Elastico, Caneta, Chapeu, Roleta, Corte, Arrancada }

    /// <summary>Um drible em andamento: quem conduz, quem é driblado, referencial (frente/lado) e tempo.</summary>
    public sealed class DribbleMove
    {
        public DribbleKind kind;
        public PlayerAvatar carrier, defender;
        /// <summary>Posição inicial de quem conduz e do marcador; f = frente, r = direita, s = lado da saída (+1/-1).</summary>
        public Vector3 c0, d0, f, r;
        public float s, t, dur;
        /// <summary>O marcador vai ganhar: no meio do drible ele toma a bola.</summary>
        public bool fails;
        /// <summary>Momento (0–1) em que o marcador toma a bola, se o drible falhar.</summary>
        public const float FailAt = 0.45f;
        public float K => Mathf.Clamp01(t / dur);
        public bool Done => t >= dur;
    }

    /// <summary>
    /// Coreografia de cada drible: caminho de quem conduz, caminho da bola, reação do marcador e pose do corpo.
    /// Tudo em função do progresso k (0–1), sem corrotinas (funciona igual no jogo e nas prévias do editor).
    /// </summary>
    public static class Dribbles
    {
        public static readonly string[] Names = { "PEDALADA!", "ELÁSTICO!", "CANETA!", "CHAPÉU!", "ROLETA!", "CORTE SECO!", "ARRANCADA!" };

        public static float Duration(DribbleKind k)
        {
            switch (k)
            {
                case DribbleKind.Pedalada: return 1.1f;
                case DribbleKind.Elastico: return 0.85f;
                case DribbleKind.Caneta: return 1.2f;
                case DribbleKind.Chapeu: return 1.3f;
                case DribbleKind.Roleta: return 1.0f;
                case DribbleKind.Corte: return 0.9f;
                default: return 1.0f;
            }
        }

        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        static float EaseOut(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x); }

        static Vector3 Bez(Vector3 a, Vector3 b, Vector3 c, float t)
        {
            t = Mathf.Clamp01(t);
            return Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t);
        }

        /// <summary>Onde estão quem conduz e a bola, e para onde quem conduz olha, no instante atual.</summary>
        public static void Evaluate(DribbleMove m, out Vector3 carrier, out Vector3 ball, out Vector3 face)
        {
            float k = m.K;
            var f = m.f; var r = m.r; float s = m.s;
            var c0 = m.c0; var D = m.d0;
            var side = r * s;
            const float foot = 0.45f;
            face = f;
            switch (m.kind)
            {
                case DribbleKind.Pedalada:
                {
                    if (k < 0.5f)
                    {
                        carrier = c0 + f * (0.6f * k / 0.5f);
                        ball = carrier + f * foot;
                    }
                    else
                    {
                        float u = (k - 0.5f) / 0.5f;
                        var burst = (f * 1.6f + side * 1.6f);
                        carrier = c0 + f * 0.6f + burst * EaseOut(u);
                        face = Vector3.Slerp(f, burst.normalized, Ease(u * 2f));
                        ball = carrier + (f + side * 0.6f).normalized * (foot + 0.2f);
                    }
                    break;
                }
                case DribbleKind.Elastico:
                {
                    var b0 = c0 + f * foot;
                    var bOut = b0 - side * 0.35f;
                    var bIn = c0 + f * 0.55f + side * 0.45f;
                    if (k < 0.35f)
                    {
                        float u = k / 0.35f;
                        carrier = c0 - side * (0.15f * u) + f * (0.2f * u);
                        ball = Vector3.Lerp(b0, bOut, Ease(u));
                    }
                    else if (k < 0.5f)
                    {
                        float u = (k - 0.35f) / 0.15f;
                        carrier = c0 - side * 0.15f + f * 0.2f + side * (0.2f * u);
                        ball = Vector3.Lerp(bOut, bIn, Ease(u));
                    }
                    else
                    {
                        float u = (k - 0.5f) / 0.5f;
                        var start = c0 + side * 0.05f + f * 0.2f;
                        var burst = f * 1.5f + side * 1.4f;
                        carrier = start + burst * EaseOut(u);
                        face = Vector3.Slerp(f, burst.normalized, Ease(u * 2f));
                        ball = Vector3.Lerp(bIn, carrier + burst.normalized * (foot + 0.25f), Ease(u * 1.5f));
                    }
                    break;
                }
                case DribbleKind.Caneta:
                case DribbleKind.Chapeu:
                {
                    bool lob = m.kind == DribbleKind.Chapeu;
                    // quem conduz contorna o marcador pelo lado; a bola passa entre as pernas (caneta) ou por cima (chapéu)
                    carrier = Bez(c0, D + side * 1.25f, D + f * (lob ? 1.9f : 1.5f), Ease(k));
                    face = Bez(c0, D + side * 1.25f, D + f * 1.6f, Mathf.Min(1f, k + 0.1f)) - carrier;
                    if (face.sqrMagnitude < 1e-4f) face = f;
                    var b0 = c0 + f * foot;
                    var land = D + f * (lob ? 1.9f : 1.4f);
                    float t0 = 0.12f, t1 = lob ? 0.7f : 0.55f;
                    if (k < t0) ball = b0;
                    else if (k < t1)
                    {
                        float u = (k - t0) / (t1 - t0);
                        ball = Vector3.Lerp(b0, land, u);
                        if (lob) ball.y += 2.4f * 4f * u * (1f - u);
                    }
                    else ball = land + f * (0.5f * (k - t1) / (1f - t1));
                    break;
                }
                case DribbleKind.Roleta:
                {
                    // gira 360° em volta da bola, que é arrastada para o lado
                    var center = c0 + f * foot + (side * 1.3f + f * 0.6f) * Ease(k);
                    float ang = -s * 360f * Ease(k);
                    carrier = center + Quaternion.Euler(0f, ang, 0f) * (-f * 0.42f);
                    ball = center;
                    face = Quaternion.Euler(0f, ang, 0f) * f;
                    break;
                }
                case DribbleKind.Corte:
                {
                    var b0 = c0 + f * foot;
                    if (k < 0.3f)
                    {
                        float u = k / 0.3f;
                        ball = b0 - f * (0.5f * Ease(u)); // puxa a bola para trás com a sola
                        carrier = c0 - f * (0.15f * u);
                    }
                    else
                    {
                        float u = (k - 0.3f) / 0.7f;
                        var bStart = b0 - f * 0.5f;
                        ball = bStart + side * (2.0f * EaseOut(u)) + f * (0.7f * u * u);
                        carrier = ball - Vector3.Slerp(side, f, u) * foot;
                        face = Vector3.Slerp(side, f, Ease(u));
                    }
                    break;
                }
                default: // arrancada: toque longo por um lado do marcador e corrida pelo outro
                {
                    var b0 = c0 + f * foot;
                    var target = D + side * 1.4f + f * 2.6f;
                    ball = k < 0.08f ? b0 : Vector3.Lerp(b0, target, EaseOut((k - 0.08f) / 0.55f));
                    carrier = Bez(c0, D - side * 0.2f + side * 1.9f, target - f * foot, Ease(k));
                    face = (target - carrier).sqrMagnitude > 0.05f ? target - carrier : f;
                    break;
                }
            }
            carrier.y = 0f;
            if (ball.y < Pitch.BallRadius) ball.y = Pitch.BallRadius;
            face.y = 0f;
        }

        /// <summary>Marcador enganado: pende para o lado errado, abre as pernas (caneta) ou olha a bola por cima (chapéu).</summary>
        public static Vector3 DefenderPos(DribbleMove m)
        {
            float k = m.K;
            var D = m.d0;
            var wrong = -m.r * m.s;
            switch (m.kind)
            {
                case DribbleKind.Caneta:
                case DribbleKind.Chapeu:
                    return D + m.f * (-0.25f * Ease(k));
                case DribbleKind.Arrancada:
                    return D + wrong * (0.2f * k) - m.f * (0.3f * Ease(k));
                default:
                    return D + wrong * (0.7f * EaseOut(k * 1.4f)) - m.f * (0.25f * k);
            }
        }

        /// <summary>Pose do corpo de quem dribla (pernas, braços e tronco) e do marcador.</summary>
        public static void Pose(DribbleMove m)
        {
            var a = m.carrier;
            float k = m.K, s = m.s;
            switch (m.kind)
            {
                case DribbleKind.Pedalada:
                    if (k < 0.5f)
                    {
                        // duas pedaladas: a perna passa por cima da bola fazendo um arco para fora
                        float ph = k / 0.5f * 2f;
                        float fr = ph - Mathf.Floor(ph);
                        bool right = ((int)ph % 2) == 0;
                        var leg = right ? a.LegR : a.LegL;
                        var other = right ? a.LegL : a.LegR;
                        float sw = Mathf.Sin(Mathf.PI * fr);
                        leg.localRotation = Quaternion.Euler(-40f * sw, 0f, (right ? 1f : -1f) * 32f * Mathf.Sin(Mathf.PI * fr * 2f + 0.6f));
                        other.localRotation = Quaternion.Euler(6f, 0f, 0f);
                        (right ? a.KneeR : a.KneeL).localRotation = Quaternion.Euler(45f * sw, 0f, 0f);
                        (right ? a.KneeL : a.KneeR).localRotation = Quaternion.Euler(18f, 0f, 0f);
                        a.Upper.localRotation = Quaternion.Euler(14f, 0f, (right ? -1f : 1f) * 10f * sw);
                        Arms(a, 0.8f);
                    }
                    else Run(a, k * 30f);
                    break;
                case DribbleKind.Elastico:
                    if (k < 0.5f)
                    {
                        float u = k / 0.5f;
                        // perna direita leva a bola para fora e puxa de volta (só com o "lado" do pé)
                        float outIn = u < 0.7f ? u / 0.7f : 1f - (u - 0.7f) / 0.3f;
                        a.LegR.localRotation = Quaternion.Euler(-20f, 0f, -s * 28f * outIn + s * 18f * (1f - outIn));
                        a.KneeR.localRotation = Quaternion.Euler(25f, 0f, 0f);
                        a.LegL.localRotation = Quaternion.Euler(4f, 0f, 0f);
                        a.KneeL.localRotation = Quaternion.Euler(22f, 0f, 0f);
                        a.Upper.localRotation = Quaternion.Euler(16f, 0f, s * 12f * (1f - outIn) - s * 8f * outIn);
                        Arms(a, 1f);
                    }
                    else Run(a, k * 30f);
                    break;
                case DribbleKind.Chapeu:
                    if (k < 0.18f)
                    {
                        // levanta a bola com o peito do pé (toque por baixo)
                        float u = k / 0.18f;
                        a.LegR.localRotation = Quaternion.Euler(Mathf.Lerp(25f, -55f, u), 0f, 0f);
                        a.KneeR.localRotation = Quaternion.Euler(Mathf.Lerp(70f, 10f, u), 0f, 0f);
                        a.Upper.localRotation = Quaternion.Euler(-6f, 0f, 0f);
                        Arms(a, 1f);
                    }
                    else Run(a, k * 28f);
                    break;
                case DribbleKind.Roleta:
                    a.LegL.localRotation = Quaternion.Euler(-15f * Mathf.Sin(k * 20f), 0f, -8f);
                    a.LegR.localRotation = Quaternion.Euler(15f * Mathf.Sin(k * 20f), 0f, 8f);
                    a.KneeL.localRotation = a.KneeR.localRotation = Quaternion.Euler(25f, 0f, 0f);
                    a.Upper.localRotation = Quaternion.Euler(12f, 0f, 0f);
                    Arms(a, 1.3f);
                    break;
                case DribbleKind.Corte:
                    if (k < 0.3f)
                    {
                        a.LegR.localRotation = Quaternion.Euler(-25f, 0f, 0f); // sola em cima da bola
                        a.KneeR.localRotation = Quaternion.Euler(35f, 0f, 0f);
                        a.Upper.localRotation = Quaternion.Euler(4f, 0f, 0f);
                        Arms(a, 0.9f);
                    }
                    else Run(a, k * 30f);
                    break;
                default:
                    Run(a, k * 34f);
                    break;
            }
            // cabeça olhando a bola
            a.Head.localRotation = Quaternion.Euler(18f, 0f, 0f);

            var d = m.defender;
            if (d == null) return;
            if (m.kind == DribbleKind.Caneta)
            {
                d.LegL.localRotation = Quaternion.Euler(0f, 0f, -20f);
                d.LegR.localRotation = Quaternion.Euler(0f, 0f, 20f);
                d.Upper.localRotation = Quaternion.Euler(22f, 0f, 0f);
                d.Head.localRotation = Quaternion.Euler(25f, 0f, 0f);
            }
            else if (m.kind == DribbleKind.Chapeu)
            {
                d.Head.localRotation = Quaternion.Euler(-35f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((k - 0.15f) / 0.6f)), 0f, 0f);
                d.ArmL.localRotation = Quaternion.Euler(-30f, 0f, -20f);
                d.ArmR.localRotation = Quaternion.Euler(-30f, 0f, 20f);
            }
            else
            {
                // pende para o lado errado
                float lean = Mathf.Sin(Mathf.PI * Mathf.Clamp01(k * 1.3f));
                d.Upper.localRotation = Quaternion.Euler(10f, 0f, s * 16f * lean);
                d.LegL.localRotation = Quaternion.Euler(0f, 0f, -14f * lean);
                d.LegR.localRotation = Quaternion.Euler(0f, 0f, 14f * lean);
                d.KneeL.localRotation = d.KneeR.localRotation = Quaternion.Euler(30f * lean, 0f, 0f);
            }
        }

        static void Arms(PlayerAvatar a, float open)
        {
            a.ArmL.localRotation = Quaternion.Euler(-10f, 0f, -30f * open);
            a.ArmR.localRotation = Quaternion.Euler(-10f, 0f, 30f * open);
            a.ElbowL.localRotation = a.ElbowR.localRotation = Quaternion.Euler(-35f, 0f, 0f);
        }

        /// <summary>Passada de corrida (quando o drible vira arrancada).</summary>
        static void Run(PlayerAvatar a, float phase)
        {
            float sn = Mathf.Sin(phase);
            a.LegL.localRotation = Quaternion.Euler(-sn * 42f, 0f, 0f);
            a.LegR.localRotation = Quaternion.Euler(sn * 42f, 0f, 0f);
            a.KneeL.localRotation = Quaternion.Euler(6f + Mathf.Max(0f, Mathf.Sin(phase + 0.9f)) * 70f, 0f, 0f);
            a.KneeR.localRotation = Quaternion.Euler(6f + Mathf.Max(0f, -Mathf.Sin(phase + 0.9f)) * 70f, 0f, 0f);
            a.ArmL.localRotation = Quaternion.Euler(sn * 44f, 0f, -10f);
            a.ArmR.localRotation = Quaternion.Euler(-sn * 44f, 0f, 10f);
            a.ElbowL.localRotation = a.ElbowR.localRotation = Quaternion.Euler(-75f, 0f, 0f);
            a.Upper.localRotation = Quaternion.Euler(14f, sn * 6f, 0f);
        }
    }
}
