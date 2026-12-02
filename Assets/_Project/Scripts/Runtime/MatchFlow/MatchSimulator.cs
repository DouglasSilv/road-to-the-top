using System.Collections.Generic;
using RumoAoTopo.Core;
using RumoAoTopo.Data;
using UnityEngine;

namespace RumoAoTopo.MatchFlow
{
    public sealed class MatchState
    {
        public string homeName, awayName;
        public int goalsFor, goalsAgainst, minute;
    }

    /// <summary>
    /// Simula o que NÃO é jogado: os minutos entre momentos-chave e, se o jogador pedir, os próprios momentos.
    /// Sem rubberbanding: probabilidades dependem só de força dos times e atributos.
    /// </summary>
    public sealed class MatchSimulator
    {
        const float GoalsPerMinutePerTeam = 0.006f;
        readonly GameRng _rng;
        readonly float _ourShare;

        public MatchSimulator(GameRng rng, float ourStrength, float opponentStrength)
        {
            _rng = rng;
            _ourShare = ourStrength / Mathf.Max(0.01f, ourStrength + opponentStrength);
        }

        public void SimulateSpan(MatchState s, int toMinute, List<string> log)
        {
            for (int m = s.minute + 1; m <= toMinute; m++)
            {
                if (_rng.Chance(GoalsPerMinutePerTeam * 2f * _ourShare))
                {
                    s.goalsFor++;
                    log.Add($"{m}' Gol do {s.homeName} (simulado)");
                }
                if (_rng.Chance(GoalsPerMinutePerTeam * 2f * (1f - _ourShare)))
                {
                    s.goalsAgainst++;
                    log.Add($"{m}' Gol do {s.awayName} (simulado)");
                }
            }
            s.minute = Mathf.Max(s.minute, toMinute);
        }

        public MomentResult SimulateMoment(MomentSpec spec, PlayerAttributes a, float keeperSkill, float defenderSkill)
        {
            var r = new MomentResult { momentId = spec.id, minute = spec.minute, simulated = true };
            bool hasMates = spec.teammates != null && spec.teammates.Length > 0;

            if (!spec.penalty && hasMates && _rng.Chance(0.35f))
            {
                float passOk = Mathf.Clamp(0.55f + (a.passing - 50) / 150f - defenderSkill * 0.2f, 0.2f, 0.92f);
                if (_rng.Chance(passOk))
                {
                    r.heroEvents.Add(new HeroEvent(HeroEventType.PassCompleted, spec.minute));
                    if (_rng.Chance(0.35f - keeperSkill * 0.1f))
                    {
                        r.outcome = MomentOutcome.Goal;
                        r.teamScored = true;
                        r.heroAssisted = true;
                        r.heroEvents.Add(new HeroEvent(HeroEventType.Assist, spec.minute));
                    }
                    else r.outcome = MomentOutcome.Saved;
                }
                else
                {
                    r.outcome = MomentOutcome.Intercepted;
                    r.heroEvents.Add(new HeroEvent(HeroEventType.PassLost, spec.minute));
                }
                return r;
            }

            float goal = Mathf.Clamp(
                0.18f + (a.finishing - 50) / 160f - keeperSkill * 0.15f
                + (spec.penalty ? 0.5f : 0f) + (spec.bigChance ? 0.12f : 0f), 0.05f, 0.88f);
            float roll = _rng.Value;
            if (roll < goal)
            {
                r.outcome = MomentOutcome.Goal;
                r.teamScored = true;
                r.heroScored = true;
                r.heroEvents.Add(new HeroEvent(HeroEventType.Goal, spec.minute));
            }
            else if (roll < goal + (1f - goal) * 0.5f)
            {
                r.outcome = MomentOutcome.Saved;
                r.heroEvents.Add(new HeroEvent(HeroEventType.ShotOnTarget, spec.minute));
            }
            else
            {
                r.outcome = MomentOutcome.Missed;
                r.heroEvents.Add(new HeroEvent(HeroEventType.ShotMissed, spec.minute));
            }
            return r;
        }
    }
}
