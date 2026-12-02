using System;
using UnityEngine;

namespace RumoAoTopo.CareerSim
{
    public enum TrainingFocus { Finalizacao, Passe, Forca, Frieza, Drible }

    /// <summary>
    /// Treino diário: até 3 sessões guardadas, uma recarrega a cada 4 horas (relógio do aparelho, em UTC).
    /// Cada sessão dá +1 no atributo escolhido, sem passar do potencial oculto. Sem pagar para treinar mais.
    /// </summary>
    public static class TrainingService
    {
        public const int MaxCharges = 3;
        public static readonly TimeSpan Recharge = TimeSpan.FromHours(4);

        public static readonly string[] FocusNames = { "Finalização", "Passe", "Força do chute", "Frieza", "Drible" };

        /// <summary>Atualiza as cargas pelo tempo que passou (chamar antes de ler).</summary>
        public static void Refill(CareerState c, DateTime nowUtc)
        {
            if (c.trainingStampTicks <= 0 || c.trainingCharges >= MaxCharges)
            {
                c.trainingStampTicks = nowUtc.Ticks;
                c.trainingCharges = Mathf.Clamp(c.trainingCharges, 0, MaxCharges);
                return;
            }
            var elapsed = nowUtc - new DateTime(c.trainingStampTicks, DateTimeKind.Utc);
            if (elapsed < TimeSpan.Zero) // relógio voltou: recomeça a contagem sem dar nem tirar cargas
            {
                c.trainingStampTicks = nowUtc.Ticks;
                return;
            }
            int gained = (int)(elapsed.Ticks / Recharge.Ticks);
            if (gained <= 0) return;
            c.trainingCharges = Mathf.Min(MaxCharges, c.trainingCharges + gained);
            c.trainingStampTicks = c.trainingCharges >= MaxCharges ? nowUtc.Ticks : c.trainingStampTicks + gained * Recharge.Ticks;
        }

        /// <summary>Tempo até a próxima sessão (zero se já há sessão disponível).</summary>
        public static TimeSpan NextIn(CareerState c, DateTime nowUtc)
        {
            Refill(c, nowUtc);
            if (c.trainingCharges > 0) return TimeSpan.Zero;
            var next = new DateTime(c.trainingStampTicks, DateTimeKind.Utc) + Recharge;
            var left = next - nowUtc;
            return left < TimeSpan.Zero ? TimeSpan.Zero : left;
        }

        public static int Value(CareerState c, TrainingFocus f)
        {
            switch (f)
            {
                case TrainingFocus.Passe: return c.attributes.passing;
                case TrainingFocus.Forca: return c.attributes.shotPower;
                case TrainingFocus.Frieza: return c.attributes.composure;
                case TrainingFocus.Drible: return c.attributes.dribbling;
                default: return c.attributes.finishing;
            }
        }

        /// <summary>Faz uma sessão. Devolve false se não há sessão disponível.</summary>
        public static bool Train(CareerState c, TrainingFocus f, DateTime nowUtc, out int gain)
        {
            gain = 0;
            Refill(c, nowUtc);
            if (c.trainingCharges <= 0) return false;
            if (c.trainingCharges >= MaxCharges) c.trainingStampTicks = nowUtc.Ticks; // a recarga começa a contar agora
            c.trainingCharges--;
            int cap = Mathf.Clamp(c.hiddenPotential, 40, 99);
            if (Value(c, f) < cap) gain = 1;
            switch (f)
            {
                case TrainingFocus.Passe: c.attributes.passing += gain; break;
                case TrainingFocus.Forca: c.attributes.shotPower += gain; break;
                case TrainingFocus.Frieza: c.attributes.composure += gain; break;
                case TrainingFocus.Drible: c.attributes.dribbling += gain; break;
                default: c.attributes.finishing += gain; break;
            }
            c.morale = Mathf.Clamp(c.morale + 1f, 0f, 100f);
            c.coachTrust = Mathf.Clamp(c.coachTrust + 0.5f, 0f, 100f);
            return true;
        }
    }

    /// <summary>
    /// Olheiros: revelam aos poucos o potencial oculto como uma faixa. Nível 1 (±8) depois de 5 jogos na carreira,
    /// nível 2 (±3) depois de 15. Um anúncio recompensado adianta um nível (1 vez por temporada).
    /// </summary>
    public static class ScoutService
    {
        public static int Level(CareerState c)
        {
            int byGames = c.matchesPlayed >= 15 ? 2 : c.matchesPlayed >= 5 ? 1 : 0;
            return Mathf.Clamp(Mathf.Max(byGames, c.scoutLevel), 0, 2);
        }

        /// <summary>Faixa estimada do potencial, ou null se ainda não há relatório.</summary>
        public static Vector2Int? PotentialRange(CareerState c)
        {
            int lvl = Level(c);
            if (lvl == 0) return null;
            int spread = lvl == 1 ? 8 : 3;
            // o centro da faixa é deslocado de forma estável (não dá para "descobrir" o valor exato pela média)
            int offset = (int)((uint)(c.world?.worldSeed ?? 0) % (uint)(spread + 1)) - spread / 2;
            int center = c.hiddenPotential + offset;
            return new Vector2Int(Mathf.Clamp(center - spread, 1, 99), Mathf.Clamp(center + spread, 1, 99));
        }

        public static bool CanCallWithAd(CareerState c) => Level(c) < 2 && c.scoutAdSeason != (c.world?.year ?? 0);

        public static void CallWithAd(CareerState c)
        {
            if (!CanCallWithAd(c)) return;
            c.scoutLevel = Mathf.Min(2, Level(c) + 1);
            c.scoutAdSeason = c.world?.year ?? 0;
        }
    }
}
