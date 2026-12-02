using RumoAoTopo.Core;
using RumoAoTopo.MatchFlow;
using UnityEngine;

namespace RumoAoTopo.Gameplay
{
    public enum KickKind { Shot, Pass }

    public struct KickContext
    {
        public Vector3 ballPos, aimPoint, keeperPos;
        public int power;
        public Vector3[] defenders, receivers;
        public float defenderSkill, keeperSkill;
        public bool penalty;
        /// <summary>Onde o pé bate na bola (círculo unitário): x = direita, y = em cima. (0,0) = centro.</summary>
        public Vector2 contact;
    }

    /// <summary>
    /// Batida na bola. Centro = chute seco (comportamento base). Embaixo = cavadinha (mais alta e lenta, passa por cima
    /// de quem está no caminho). Em cima = folha seca (mais rápida e baixa). Lados = colocado com curva: a bola faz uma
    /// "barriga" para o lado oposto ao da batida e volta para o ponto mirado.
    /// </summary>
    public static class ShotStyle
    {
        public const float MaxCurve = 2.4f; // metros de "barriga" num chute de ~20 m

        public static Vector2 Clamp(Vector2 c) => c.sqrMagnitude > 1f ? c.normalized : c;

        public static float SpeedFactor(Vector2 c)
        {
            c = Clamp(c);
            return 1f + 0.12f * Mathf.Max(0f, c.y) - 0.5f * Mathf.Max(0f, -c.y) - 0.06f * Mathf.Abs(c.x);
        }

        /// <summary>Deslocamento lateral máximo (metros, + = direita de quem chuta) para um chute de <paramref name="distance"/> m.</summary>
        public static float Curve(Vector2 c, float distance) =>
            -Clamp(c).x * MaxCurve * Mathf.Clamp(distance / 20f, 0.4f, 1.4f);

        /// <summary>Batidas fora do centro são mais difíceis: aumentam a margem de erro.</summary>
        public static float ErrorFactor(Vector2 c) => 1f + 0.22f * Clamp(c).magnitude;

        /// <summary>Curva e folha seca enganam o goleiro (alcance menor).</summary>
        public static float KeeperReachFactor(Vector2 c)
        {
            c = Clamp(c);
            return 1f - 0.16f * Mathf.Abs(c.x) - 0.1f * Mathf.Max(0f, c.y);
        }

        public static string Name(Vector2 c)
        {
            c = Clamp(c);
            if (c.magnitude < 0.3f) return "CHUTE SECO";
            if (Mathf.Abs(c.y) >= Mathf.Abs(c.x)) return c.y < 0f ? "CAVADINHA" : "FOLHA SECA";
            return c.x < 0f ? "CURVA À DIREITA" : "CURVA À ESQUERDA";
        }

        public static string Hint(Vector2 c)
        {
            c = Clamp(c);
            if (c.magnitude < 0.3f) return "Forte e reto";
            if (Mathf.Abs(c.y) >= Mathf.Abs(c.x)) return c.y < 0f ? "Sobe e passa por cima da marcação" : "Rápido e baixo, difícil de pegar";
            return c.x < 0f ? "Faz curva para a direita" : "Faz curva para a esquerda";
        }
    }

    /// <summary>Plano completo da bola, decidido no instante do chute (determinístico e auditável).</summary>
    public sealed class BallPlan
    {
        public KickKind kind;
        public MomentOutcome outcome = MomentOutcome.None; // None em passe = passe completo
        public Vector3 start, velocity;
        public bool gravity;
        public float eventTime;
        public Vector3 eventPoint;
        public Vector3 afterVelocity;
        public float afterDuration;
        public bool stopsInNet;
        public int receiverIndex = -1, interceptorIndex = -1;
        public Vector3 keeperDivePoint;
        public float keeperDiveTime;
        /// <summary>Curva: deslocamento lateral = curveAxis * curve * 4s(1-s), s = t / curveTime. Zero no início e no alvo.</summary>
        public Vector3 curveAxis;
        public float curve, curveTime = 1f;

        public Vector3 PositionAt(float t)
        {
            var p = start + velocity * t;
            if (gravity) p.y += 0.5f * ShotResolver.Gravity * t * t;
            if (curve != 0f)
            {
                float s = Mathf.Clamp01(t / curveTime);
                p += curveAxis * (curve * 4f * s * (1f - s));
            }
            return p;
        }

        public Vector3 VelocityAt(float t)
        {
            var v = velocity;
            if (gravity) v.y += ShotResolver.Gravity * t;
            if (curve != 0f && t < curveTime)
            {
                float s = t / curveTime;
                v += curveAxis * (curve * 4f * (1f - 2f * s) / curveTime);
            }
            return v;
        }
    }

    /// <summary>
    /// Regras do lance. Sem rubberbanding: goleiro e defensores têm alcance definido só por habilidade e tempo.
    /// </summary>
    public static class ShotResolver
    {
        public const float Gravity = -9.81f;
        public const float ReceiveRadius = 1.8f;

        public static float ShotSpeed(int power) => Mathf.Lerp(19f, 29f, Mathf.Clamp01(power / 99f));

        public static Vector3 ShotVelocity(Vector3 from, Vector3 to, int power, out float time, float speedFactor = 1f)
        {
            var d = to - from;
            var flat = new Vector3(d.x, 0f, d.z);
            time = Mathf.Max(0.15f, flat.magnitude / (ShotSpeed(power) * speedFactor));
            var v = flat / time;
            v.y = (d.y - 0.5f * Gravity * time * time) / time;
            return v;
        }

        public static BallPlan Shot(KickContext c, GameRng rng)
        {
            var plan = new BallPlan { kind = KickKind.Shot, start = c.ballPos, gravity = true };
            plan.velocity = ShotVelocity(c.ballPos, c.aimPoint, c.power, out float T, ShotStyle.SpeedFactor(c.contact));
            var flatDir = Geo.FlatDir(c.ballPos, c.aimPoint);
            plan.curveAxis = Vector3.Cross(Vector3.up, flatDir).normalized;
            plan.curve = ShotStyle.Curve(c.contact, Geo.FlatDistance(c.ballPos, c.aimPoint));
            plan.curveTime = T;
            plan.keeperDivePoint = c.keeperPos;
            plan.keeperDiveTime = 0.3f;

            // 1) bloqueio por defensor (bola baixa passando perto do corpo)
            float blockReach = 0.4f + 0.3f * c.defenderSkill;
            if (c.defenders != null)
            {
                for (float t = 0.05f; t < T; t += 0.02f)
                {
                    var p = plan.PositionAt(t);
                    if (p.y > 1.9f) continue;
                    for (int i = 0; i < c.defenders.Length; i++)
                    {
                        float dx = p.x - c.defenders[i].x, dz = p.z - c.defenders[i].z;
                        if (dx * dx + dz * dz > blockReach * blockReach) continue;
                        var v = plan.VelocityAt(t);
                        plan.outcome = MomentOutcome.Blocked;
                        plan.eventTime = t;
                        plan.eventPoint = p;
                        plan.interceptorIndex = i;
                        plan.afterVelocity = new Vector3(rng.Range(-5f, 5f), rng.Range(1.5f, 4f), -v.z * 0.25f);
                        plan.afterDuration = 0.9f;
                        return plan;
                    }
                }
            }

            // 2) onde a bola cruza a linha do gol (a trajetória passa exatamente pelo ponto mirado)
            var cross = c.aimPoint;
            float ax = Mathf.Abs(cross.x);
            const float r = Pitch.BallRadius;
            float outerPost = Pitch.GoalHalfWidth + 2f * Pitch.PostRadius + r;
            bool inside = ax <= Pitch.GoalHalfWidth - r && cross.y <= Pitch.CrossbarHeight - r;
            bool hitsPost = !inside && ax > Pitch.GoalHalfWidth - r && ax <= outerPost && cross.y <= Pitch.CrossbarHeight + r;
            bool hitsBar = !inside && !hitsPost && cross.y > Pitch.CrossbarHeight - r
                           && cross.y <= Pitch.CrossbarHeight + 2f * Pitch.PostRadius + r && ax <= Pitch.GoalHalfWidth + r;
            bool onTarget = inside || hitsPost || hitsBar;

            // 3) goleiro: alcance = corpo + (tempo disponível - reação) * velocidade de mergulho
            var k = c.keeperPos;
            float tk = T;
            if (plan.velocity.z > 0.01f && c.ballPos.z < k.z)
                tk = Mathf.Clamp((k.z - c.ballPos.z) / plan.velocity.z, 0.05f, T);
            var pk = plan.PositionAt(tk);
            float reaction = Mathf.Lerp(0.42f, 0.22f, c.keeperSkill);
            float diveSpeed = Mathf.Lerp(4.5f, 7f, c.keeperSkill);
            float lateral = pk.x - k.x;
            float reach = 0.55f + Mathf.Max(0f, tk - reaction) * diveSpeed;
            int wrongGuess = 0;

            if (c.penalty)
            {
                // No pênalti o goleiro escolhe um lado antes (40% esq., 40% dir., 20% fica).
                float g = rng.Value;
                int guess = g < 0.4f ? -1 : g < 0.8f ? 1 : 0;
                int side = Mathf.Abs(lateral) < 0.6f ? 0 : (lateral > 0f ? 1 : -1);
                if (guess != 0 && guess == side) reach = 0.55f + Mathf.Max(0f, tk - 0.05f) * diveSpeed;
                else if (guess != 0) { reach = side == 0 ? 0.5f : 0f; wrongGuess = guess; }
            }

            reach = Mathf.Min(reach * ShotStyle.KeeperReachFactor(c.contact), 3.3f);
            bool reachable = Mathf.Abs(lateral) <= reach && pk.y <= 2.5f;
            plan.keeperDiveTime = tk;
            plan.keeperDivePoint = wrongGuess != 0
                ? new Vector3(k.x + wrongGuess * 2.2f, 0.5f, k.z)
                : new Vector3(k.x + Mathf.Clamp(lateral, -reach, reach), Mathf.Clamp(pk.y, 0.2f, 2.3f), k.z);

            if (onTarget && reachable)
            {
                var v = plan.VelocityAt(tk);
                plan.outcome = MomentOutcome.Saved;
                plan.eventTime = tk;
                plan.eventPoint = pk;
                plan.afterVelocity = new Vector3(
                    Mathf.Sign(lateral) * rng.Range(2f, 6f), rng.Range(1f, 4f), -Mathf.Abs(v.z) * rng.Range(0.15f, 0.35f));
                plan.afterDuration = 1f;
                return plan;
            }

            var vEnd = plan.VelocityAt(T);
            plan.eventTime = T;
            plan.eventPoint = plan.PositionAt(T);
            if (inside)
            {
                plan.outcome = MomentOutcome.Goal;
                plan.afterVelocity = vEnd * 0.8f; // entra com força e estufa a rede
                plan.afterDuration = 1.1f;
                plan.stopsInNet = true;
            }
            else if (hitsPost)
            {
                plan.outcome = MomentOutcome.Woodwork;
                plan.afterVelocity = new Vector3(-vEnd.x * 0.4f - Mathf.Sign(cross.x) * 1.5f, vEnd.y * 0.5f, -vEnd.z * 0.45f);
                plan.afterDuration = 1f;
            }
            else if (hitsBar)
            {
                plan.outcome = MomentOutcome.Woodwork;
                plan.afterVelocity = new Vector3(vEnd.x * 0.5f, Mathf.Abs(vEnd.y) * 0.4f + 2f, -vEnd.z * 0.4f);
                plan.afterDuration = 1f;
            }
            else
            {
                plan.outcome = MomentOutcome.Missed;
                plan.afterVelocity = vEnd;
                plan.afterDuration = 0.7f;
            }
            return plan;
        }

        public static BallPlan Pass(KickContext c)
        {
            var plan = new BallPlan { kind = KickKind.Pass, start = c.ballPos, gravity = false };
            var dir = c.aimPoint - c.ballPos;
            dir.y = 0f;
            float dist = Mathf.Max(0.5f, dir.magnitude);
            dir /= dist;
            float speed = Mathf.Clamp(12f + dist * 0.45f, 12f, 24f);
            plan.velocity = dir * speed;

            // receptor: companheiro cuja posição fica perto da linha do passe
            int recv = -1;
            float recvS = float.MaxValue;
            if (c.receivers != null)
            {
                for (int i = 0; i < c.receivers.Length; i++)
                {
                    var rel = c.receivers[i] - c.ballPos;
                    rel.y = 0f;
                    float s = Vector3.Dot(rel, dir);
                    if (s < 1f || s > dist + 3f) continue;
                    float perp = (rel - dir * s).magnitude;
                    if (perp <= ReceiveRadius && s < recvS) { recvS = s; recv = i; }
                }
            }

            // interceptação: alcance cresce com o tempo que a bola leva até o defensor
            int inter = -1;
            float interS = float.MaxValue;
            int n = c.defenders?.Length ?? 0;
            for (int i = 0; i <= n; i++)
            {
                bool keeper = i == n;
                var pos = keeper ? c.keeperPos : c.defenders[i];
                float skill = keeper ? c.keeperSkill : c.defenderSkill;
                var rel = pos - c.ballPos;
                rel.y = 0f;
                float s = Vector3.Dot(rel, dir);
                if (s < 0.8f) continue;
                float perp = (rel - dir * s).magnitude;
                float tAt = s / speed;
                float reach = 0.5f + Mathf.Min(1.2f, tAt * 2.2f * (0.6f + 0.6f * skill));
                if (perp <= reach && s < interS) { interS = s; inter = i; }
            }

            float limit = recv >= 0 ? recvS : dist + 4f;
            if (inter >= 0 && interS < limit)
            {
                plan.outcome = MomentOutcome.Intercepted;
                plan.interceptorIndex = inter;
                plan.eventTime = interS / speed;
                plan.eventPoint = c.ballPos + dir * interS;
                plan.afterVelocity = Vector3.zero;
                plan.afterDuration = 0.2f;
            }
            else if (recv >= 0)
            {
                plan.outcome = MomentOutcome.None;
                plan.receiverIndex = recv;
                plan.eventTime = recvS / speed;
                plan.eventPoint = c.ballPos + dir * recvS;
                plan.afterVelocity = Vector3.zero;
                plan.afterDuration = 0.05f;
            }
            else
            {
                plan.outcome = MomentOutcome.PassMisplaced;
                plan.eventTime = dist / speed;
                plan.eventPoint = c.ballPos + dir * dist;
                plan.afterVelocity = plan.velocity * 0.7f;
                plan.afterDuration = 0.8f;
            }
            return plan;
        }
    }
}
