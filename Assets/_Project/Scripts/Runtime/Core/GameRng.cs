using UnityEngine;

namespace RumoAoTopo.Core
{
    /// <summary>
    /// RNG determinístico (com semente) para simulação e resolução de lances.
    /// Mesma semente = mesmo resultado: facilita testes, replays e auditoria de "IA justa".
    /// </summary>
    public sealed class GameRng
    {
        readonly System.Random _r;

        public GameRng(int seed) { _r = new System.Random(seed); }

        public float Value => (float)_r.NextDouble();
        public float Range(float min, float max) => min + (max - min) * Value;
        public int Range(int minInclusive, int maxExclusive) => _r.Next(minInclusive, maxExclusive);
        public bool Chance(float p) => Value < p;

        /// <summary>Ponto uniforme dentro do círculo unitário.</summary>
        public Vector2 InsideUnitCircle()
        {
            float a = Value * Mathf.PI * 2f;
            float r = Mathf.Sqrt(Value);
            return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
        }
    }
}
