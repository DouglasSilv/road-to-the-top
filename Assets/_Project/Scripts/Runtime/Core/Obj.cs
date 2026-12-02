using UnityEngine;

namespace RumoAoTopo.Core
{
    /// <summary>Destroy que também funciona fora do Play (montagem da cena pelo editor e capturas de prévia).</summary>
    public static class Obj
    {
        public static void Kill(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Object.Destroy(o);
            else Object.DestroyImmediate(o);
        }
    }
}
