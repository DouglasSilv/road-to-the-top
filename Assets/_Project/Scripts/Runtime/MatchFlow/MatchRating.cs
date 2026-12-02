using System.Collections.Generic;
using UnityEngine;

namespace RumoAoTopo.MatchFlow
{
    /// <summary>
    /// Nota de 1 a 10. Parte de 6,0; gols/assistências sobem, erros descem.
    /// Valores serão movidos para Remote Config na Fase 1 para ajuste sem novo build.
    /// </summary>
    public static class MatchRating
    {
        public static float Compute(List<HeroEvent> events, int goalsFor, int goalsAgainst)
        {
            float r = 6f;
            int passes = 0;
            foreach (var e in events)
            {
                switch (e.type)
                {
                    case HeroEventType.Goal: r += 1.3f; break;
                    case HeroEventType.Assist: r += 0.9f; break;
                    case HeroEventType.ShotOnTarget: r += 0.1f; break;
                    case HeroEventType.ShotMissed: r -= 0.35f; break;
                    case HeroEventType.ShotWoodwork: r -= 0.15f; break;
                    case HeroEventType.ShotBlocked: r -= 0.2f; break;
                    case HeroEventType.PassCompleted: passes++; break;
                    case HeroEventType.PassLost: r -= 0.4f; break;
                    case HeroEventType.DribbleWon: r += 0.15f; break;
                    case HeroEventType.DribbleLost: r -= 0.25f; break;
                }
            }
            r += Mathf.Min(passes, 6) * 0.12f;
            if (events.Count == 0) r -= 0.3f;
            if (goalsFor > goalsAgainst) r += 0.3f;
            else if (goalsFor < goalsAgainst) r -= 0.3f;
            return Mathf.Round(Mathf.Clamp(r, 1f, 10f) * 10f) / 10f;
        }
    }
}
