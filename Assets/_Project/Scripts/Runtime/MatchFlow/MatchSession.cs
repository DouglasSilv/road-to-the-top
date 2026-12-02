using System.Collections.Generic;
using RumoAoTopo.Data;
using UnityEngine;

namespace RumoAoTopo.MatchFlow
{
    /// <summary>
    /// Uma partida: sequência de momentos-chave intercalada com simulação.
    /// Erros nunca encerram a partida; cada momento apenas gera um MomentResult.
    /// </summary>
    public sealed class MatchSession
    {
        public const int FreeUndosPerMatch = 1;
        public const int MaxAdUndosPerMatch = 3;

        public readonly MatchState State;
        public readonly MomentSpec[] Moments;
        public readonly List<MomentResult> Results = new List<MomentResult>();
        public readonly List<string> Log = new List<string>();
        readonly MatchSimulator _sim;

        public int Index { get; private set; } = -1;
        public int FreeUndosLeft { get; private set; } = FreeUndosPerMatch;
        public int AdUndosUsed { get; private set; }
        public int AdUndosLeft => MaxAdUndosPerMatch - AdUndosUsed;
        public bool CanUseAdUndo => AdUndosUsed < MaxAdUndosPerMatch;

        public MomentSpec Current => Index >= 0 && Index < Moments.Length ? Moments[Index] : null;
        public bool HasNext => Index + 1 < Moments.Length;

        public MatchSession(string home, string away, MomentSpec[] moments, MatchSimulator sim)
        {
            State = new MatchState { homeName = home, awayName = away };
            Moments = moments;
            _sim = sim;
        }

        /// <summary>Simula até o próximo momento e o torna o atual.</summary>
        public MomentSpec AdvanceToNext()
        {
            var next = Moments[Index + 1];
            _sim.SimulateSpan(State, next.minute - 1, Log);
            Index++;
            State.minute = next.minute;
            return next;
        }

        public void Record(MomentResult r)
        {
            Results.Add(r);
            string text;
            if (r.teamScored)
            {
                State.goalsFor++;
                text = r.heroScored ? "Gol seu!" : r.heroAssisted ? "Gol com assistência sua!" : "Gol do time!";
            }
            else text = MomentResult.Describe(r.outcome);
            Log.Add($"{r.minute}' {text}{(r.simulated ? " (simulado)" : "")}");
        }

        public bool TryUseFreeUndo()
        {
            if (FreeUndosLeft <= 0) return false;
            FreeUndosLeft--;
            return true;
        }

        public void RegisterAdUndo() => AdUndosUsed++;

        public void SimulateRemaining(PlayerAttributes a, float keeperOffset, float defenderOffset)
        {
            if (Current != null && Results.Count == Index) Record(SimCurrent(a, keeperOffset, defenderOffset));
            while (HasNext)
            {
                AdvanceToNext();
                Record(SimCurrent(a, keeperOffset, defenderOffset));
            }
        }

        MomentResult SimCurrent(PlayerAttributes a, float ko, float dfo)
        {
            var s = Current;
            return _sim.SimulateMoment(s, a, Mathf.Clamp01(s.keeperSkill + ko), Mathf.Clamp01(s.defenderSkill + dfo));
        }

        public MatchReport Finish()
        {
            _sim.SimulateSpan(State, 90, Log);
            Log.Add("90' Fim de jogo");
            var rep = new MatchReport
            {
                home = State.homeName, away = State.awayName,
                goalsFor = State.goalsFor, goalsAgainst = State.goalsAgainst
            };
            foreach (var r in Results) rep.events.AddRange(r.heroEvents);
            foreach (var e in rep.events)
            {
                switch (e.type)
                {
                    case HeroEventType.Goal: rep.heroGoals++; rep.shots++; rep.shotsOnTarget++; break;
                    case HeroEventType.Assist: rep.heroAssists++; break;
                    case HeroEventType.ShotOnTarget: rep.shots++; rep.shotsOnTarget++; break;
                    case HeroEventType.ShotMissed:
                    case HeroEventType.ShotWoodwork:
                    case HeroEventType.ShotBlocked: rep.shots++; break;
                    case HeroEventType.PassCompleted: rep.passesCompleted++; break;
                }
            }
            rep.rating = MatchRating.Compute(rep.events, rep.goalsFor, rep.goalsAgainst);
            rep.log.AddRange(Log);
            return rep;
        }
    }
}
