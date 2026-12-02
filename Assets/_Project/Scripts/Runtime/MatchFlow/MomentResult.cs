using System;
using System.Collections.Generic;

namespace RumoAoTopo.MatchFlow
{
    public enum MomentOutcome { None, Goal, Saved, Missed, Woodwork, Blocked, Intercepted, PassMisplaced }

    public enum HeroEventType { Goal, Assist, ShotOnTarget, ShotMissed, ShotWoodwork, ShotBlocked, PassCompleted, PassLost, DribbleWon, DribbleLost }

    [Serializable]
    public struct HeroEvent
    {
        public HeroEventType type;
        public int minute;
        public HeroEvent(HeroEventType type, int minute) { this.type = type; this.minute = minute; }
    }

    /// <summary>
    /// Contrato entre o momento de jogo e a partida/carreira: o momento só devolve ISTO.
    /// A carreira nunca conhece detalhes de câmera, mira ou física.
    /// </summary>
    public sealed class MomentResult
    {
        public string momentId;
        public int minute;
        public MomentOutcome outcome;
        public bool teamScored;
        public bool heroScored;
        public bool heroAssisted;
        public bool simulated;
        public readonly List<HeroEvent> heroEvents = new List<HeroEvent>();

        public static string Describe(MomentOutcome o)
        {
            switch (o)
            {
                case MomentOutcome.Goal: return "Gol!";
                case MomentOutcome.Saved: return "Defesa do goleiro";
                case MomentOutcome.Missed: return "Chute para fora";
                case MomentOutcome.Woodwork: return "Bola na trave";
                case MomentOutcome.Blocked: return "Chute bloqueado";
                case MomentOutcome.Intercepted: return "Passe interceptado";
                case MomentOutcome.PassMisplaced: return "Passe errado";
                default: return "Lance sem conclusão";
            }
        }
    }

    public sealed class MatchReport
    {
        public string home, away;
        public int goalsFor, goalsAgainst;
        public float rating;
        public int heroGoals, heroAssists, passesCompleted, shots, shotsOnTarget;
        public readonly List<HeroEvent> events = new List<HeroEvent>();
        public readonly List<string> log = new List<string>();

        public bool Won => goalsFor > goalsAgainst;
        public bool Lost => goalsFor < goalsAgainst;
    }
}
