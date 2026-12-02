using RumoAoTopo.Core;
using UnityEngine;

namespace RumoAoTopo.Gameplay
{
    /// <summary>
    /// Regras do drible (puras, testáveis):
    /// <list type="bullet">
    /// <item><b>Repertório:</b> dribles difíceis só com Drible alto (caneta 66+, chapéu 70+...).</item>
    /// <item><b>Chance de tentar</b> quando o marcador chega de frente: cresce com o Drible e com a vantagem sobre a
    /// Marcação do adversário (quem dribla bem arrisca mais; contra zagueiro forte, arrisca menos).</item>
    /// <item><b>Chance de dar certo:</b> curva logística da diferença Drible − Marcação, menos a dificuldade do drible.
    /// Iguais (60 x 60) numa pedalada ≈ 65%; 75 x 60 ≈ 92% (teto); 50 x 65 ≈ 22%; caneta é bem mais arriscada.</item>
    /// </list>
    /// </summary>
    public static class DribbleModel
    {
        public const float MinSuccess = 0.12f, MaxSuccess = 0.92f;

        public static float AttemptChance(int dribbling, int marking) =>
            Mathf.Clamp(0.1f + (dribbling - 45) * 0.011f + (dribbling - marking) * 0.004f, 0.05f, 0.75f);

        /// <summary>Dificuldade de cada drible (pontos de atributo que ele "custa").</summary>
        public static int Difficulty(DribbleKind k)
        {
            switch (k)
            {
                case DribbleKind.Corte: return -2;
                case DribbleKind.Arrancada: return -3;
                case DribbleKind.Elastico: return 4;
                case DribbleKind.Roleta: return 5;
                case DribbleKind.Caneta: return 8;
                case DribbleKind.Chapeu: return 9;
                default: return 0; // pedalada
            }
        }

        /// <summary>Drible mínimo para o jogador ter o lance no repertório.</summary>
        public static int Required(DribbleKind k)
        {
            switch (k)
            {
                case DribbleKind.Pedalada: return 50;
                case DribbleKind.Roleta: return 58;
                case DribbleKind.Elastico: return 62;
                case DribbleKind.Caneta: return 66;
                case DribbleKind.Chapeu: return 70;
                default: return 0; // corte seco e arrancada: qualquer um tenta
            }
        }

        public static float SuccessChance(int dribbling, int marking, DribbleKind k)
        {
            float x = (dribbling - marking - Difficulty(k) + 5f) / 8f;
            return Mathf.Clamp(1f / (1f + Mathf.Exp(-x)), MinSuccess, MaxSuccess);
        }

        /// <summary>Sorteia um drible do repertório (caneta e chapéu só com o marcador bem de frente).</summary>
        public static DribbleKind Pick(GameRng rng, int dribbling, bool defenderInFront)
        {
            var options = new System.Collections.Generic.List<DribbleKind>();
            foreach (DribbleKind k in System.Enum.GetValues(typeof(DribbleKind)))
            {
                if (dribbling < Required(k)) continue;
                if (!defenderInFront && (k == DribbleKind.Caneta || k == DribbleKind.Chapeu)) continue;
                options.Add(k);
            }
            return options[rng.Range(0, options.Count)];
        }
    }
}
