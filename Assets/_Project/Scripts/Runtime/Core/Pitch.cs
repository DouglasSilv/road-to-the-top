using UnityEngine;

namespace RumoAoTopo.Core
{
    /// <summary>
    /// Medidas oficiais do campo (metros). Origem no centro do campo; o gol atacado fica em +Z.
    /// </summary>
    public static class Pitch
    {
        public const float HalfWidth = 34f;
        public const float GoalZ = 52.5f;
        public const float GoalHalfWidth = 3.66f;
        public const float CrossbarHeight = 2.44f;
        public const float PostRadius = 0.06f;
        public const float NetDepth = 2f;
        public const float BallRadius = 0.11f;

        public static Vector3 GoalCenter => new Vector3(0f, 0f, GoalZ);
    }

    public static class Geo
    {
        public static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        public static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        public static Vector3 FlatDir(Vector3 from, Vector3 to)
        {
            var d = to - from;
            d.y = 0f;
            float m = d.magnitude;
            return m > 1e-4f ? d / m : Vector3.forward;
        }

        public static Vector3 ClosestPointOnSegment(Vector3 a, Vector3 b, Vector3 p)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            return a + ab * t;
        }
    }
}
