using System.Collections;
using RumoAoTopo.Data;
using UnityEngine;

namespace RumoAoTopo.World
{
    /// <summary>
    /// Comemorações procedurais (placeholder). Na Fase 1 viram clipes de animação (Mixamo/Quaternius)
    /// mantendo os mesmos IDs, para que desbloqueios e loja não mudem.
    /// </summary>
    public static class CelebrationPlayer
    {
        public static IEnumerator Play(PlayerAvatar a, CelebrationId id, Vector3 runDir)
        {
            a.ResetPose();
            a.PoseLocked = true;
            switch (id)
            {
                case CelebrationId.SaltoGiratorio: yield return SaltoGiratorio(a, runDir); break;
                case CelebrationId.Zen: yield return Zen(a, runDir); break;
                default: yield return Deslize(a, runDir); break;
            }
        }

        /// <summary>Comemoração padrão de companheiro.</summary>
        public static IEnumerator Generic(PlayerAvatar a, Vector3 runDir)
        {
            a.ResetPose();
            a.PoseLocked = true;
            yield return Run(a, runDir, 0.8f, 6f);
            var p0 = a.transform.position;
            for (int hop = 0; hop < 2; hop++)
            {
                float t = 0f;
                while (t < 0.4f)
                {
                    t += Time.deltaTime;
                    float k = Mathf.Clamp01(t / 0.4f);
                    a.transform.position = p0 + Vector3.up * (4f * 0.35f * k * (1f - k));
                    a.ArmL.localRotation = Quaternion.Euler(0f, 0f, -165f);
                    a.ArmR.localRotation = Quaternion.Euler(0f, 0f, 165f);
                    yield return null;
                }
            }
            a.transform.position = p0;
            yield return new WaitForSeconds(0.8f);
        }

        static IEnumerator Run(PlayerAvatar a, Vector3 dir, float duration, float speed)
        {
            a.FaceDirection(dir);
            float t = 0f, phase = 0f;
            while (t < duration)
            {
                float dt = Time.deltaTime;
                t += dt;
                phase += dt * 13f;
                float s = Mathf.Sin(phase);
                a.transform.position += dir * (speed * dt);
                a.LegL.localRotation = Quaternion.Euler(s * 40f, 0f, 0f);
                a.LegR.localRotation = Quaternion.Euler(-s * 40f, 0f, 0f);
                a.ArmL.localRotation = Quaternion.Euler(-s * 35f, 0f, -10f);
                a.ArmR.localRotation = Quaternion.Euler(s * 35f, 0f, 10f);
                yield return null;
            }
            a.LegL.localRotation = Quaternion.identity;
            a.LegR.localRotation = Quaternion.identity;
        }

        static float Smooth(float k) => k * k * (3f - 2f * k);

        /// <summary>Corrida, salto com giro de 180° abrindo os braços, aterrissagem com pernas afastadas.</summary>
        static IEnumerator SaltoGiratorio(PlayerAvatar a, Vector3 dir)
        {
            yield return Run(a, dir, 1.1f, 6.5f);
            var start = a.transform.position;
            float yaw0 = a.transform.eulerAngles.y;
            float t = 0f;
            const float T = 0.6f;
            while (t < T)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / T);
                a.transform.position = start + Vector3.up * (4f * 0.85f * k * (1f - k));
                a.transform.rotation = Quaternion.Euler(0f, yaw0 + 180f * Smooth(k), 0f);
                a.ArmL.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-10f, -95f, k));
                a.ArmR.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(10f, 95f, k));
                a.LegL.localRotation = Quaternion.Euler(-20f * k, 0f, 0f);
                a.LegR.localRotation = Quaternion.Euler(-20f * k, 0f, 0f);
                yield return null;
            }
            a.transform.position = start;
            yield return Blend(a, 0.15f,
                Quaternion.Euler(0f, 0f, -14f), Quaternion.Euler(0f, 0f, 14f),
                Quaternion.Euler(0f, 0f, -55f), Quaternion.Euler(0f, 0f, 55f),
                Quaternion.Euler(-8f, 0f, 0f), Quaternion.Euler(-10f, 0f, 0f));
            yield return new WaitForSeconds(1.6f);
        }

        /// <summary>Senta de pernas cruzadas, braços apoiados, cabeça baixa.</summary>
        static IEnumerator Zen(PlayerAvatar a, Vector3 dir)
        {
            yield return Run(a, dir, 0.9f, 5f);
            var p0 = a.transform.position;
            float t = 0f;
            const float T = 0.5f;
            while (t < T)
            {
                t += Time.deltaTime;
                float k = Smooth(Mathf.Clamp01(t / T));
                a.transform.position = p0 + Vector3.down * (0.5f * k);
                a.LegL.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(-85f, 25f, 0f), k);
                a.LegR.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(-85f, -25f, 0f), k);
                a.ArmL.localRotation = Quaternion.Slerp(Quaternion.Euler(0f, 0f, -6f), Quaternion.Euler(-35f, 0f, -25f), k);
                a.ArmR.localRotation = Quaternion.Slerp(Quaternion.Euler(0f, 0f, 6f), Quaternion.Euler(-35f, 0f, 25f), k);
                a.Head.localRotation = Quaternion.Euler(14f * k, 0f, 0f);
                yield return null;
            }
            yield return new WaitForSeconds(2f);
        }

        /// <summary>Corrida e deslize de joelhos com o tronco inclinado para trás e braços para o alto.</summary>
        static IEnumerator Deslize(PlayerAvatar a, Vector3 dir)
        {
            yield return Run(a, dir, 1f, 7f);
            var p0 = a.transform.position;
            float t = 0f;
            const float T = 1f;
            while (t < T)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / T);
                float e = 1f - (1f - k) * (1f - k);
                float drop = Mathf.Min(1f, k * 5f);
                // as canelas ficam "dentro" do gramado: visualmente lê como joelhos no chão
                a.transform.position = p0 + dir * (3.2f * e) + Vector3.down * (0.36f * drop);
                a.LegL.localRotation = Quaternion.Euler(-10f * drop, 0f, -6f * drop);
                a.LegR.localRotation = Quaternion.Euler(-10f * drop, 0f, 6f * drop);
                a.KneeL.localRotation = a.KneeR.localRotation = Quaternion.Euler(95f * drop, 0f, 0f); // de joelhos de verdade
                a.Upper.localRotation = Quaternion.Euler(-28f * drop, 0f, 0f);
                a.ArmL.localRotation = Quaternion.Slerp(Quaternion.Euler(0f, 0f, -10f), Quaternion.Euler(0f, 0f, -150f), drop);
                a.ArmR.localRotation = Quaternion.Slerp(Quaternion.Euler(0f, 0f, 10f), Quaternion.Euler(0f, 0f, 150f), drop);
                a.Head.localRotation = Quaternion.Euler(-20f * drop, 0f, 0f);
                yield return null;
            }
            yield return new WaitForSeconds(1.4f);
        }

        static IEnumerator Blend(PlayerAvatar a, float dur, Quaternion legL, Quaternion legR,
            Quaternion armL, Quaternion armR, Quaternion upper, Quaternion head)
        {
            var l0 = a.LegL.localRotation; var r0 = a.LegR.localRotation;
            var al0 = a.ArmL.localRotation; var ar0 = a.ArmR.localRotation;
            var u0 = a.Upper.localRotation; var h0 = a.Head.localRotation;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                a.LegL.localRotation = Quaternion.Slerp(l0, legL, k);
                a.LegR.localRotation = Quaternion.Slerp(r0, legR, k);
                a.ArmL.localRotation = Quaternion.Slerp(al0, armL, k);
                a.ArmR.localRotation = Quaternion.Slerp(ar0, armR, k);
                a.Upper.localRotation = Quaternion.Slerp(u0, upper, k);
                a.Head.localRotation = Quaternion.Slerp(h0, head, k);
                yield return null;
            }
        }
    }
}
