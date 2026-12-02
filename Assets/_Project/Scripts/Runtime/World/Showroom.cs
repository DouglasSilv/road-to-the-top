using RumoAoTopo.Core;
using UnityEngine;

namespace RumoAoTopo.World
{
    /// <summary>
    /// "Palco" dos menus, longe do estádio: fundo azul em degradê e um tablado redondo onde o seu jogador
    /// (e o adversário da próxima partida) aparecem em pé, olhando para a câmera.
    /// </summary>
    public static class Showroom
    {
        public static readonly Vector3 Origin = new Vector3(0f, 0f, 4f); // no meio do campo, à noite: o estádio vira o fundo
        public enum Framing { Center, Home, Top, Group }

        /// <summary>Enquadramento atual: Center (VS), Home (jogador entre o topo e o cartão), Top (vestiário: painel embaixo).</summary>
        public static Framing Frame = Framing.Center;

        public static Vector3 CameraPos => Origin + (Frame == Framing.Center ? new Vector3(0f, 1.6f, -6.4f)
            : Frame == Framing.Home ? new Vector3(0f, 1.5f, -7.6f)
            : Frame == Framing.Group ? new Vector3(0f, 1.3f, -10.4f) : new Vector3(0f, 1.3f, -8.2f));

        public static Vector3 CameraLook => Origin + new Vector3(0f, Frame == Framing.Center ? 0.86f : Frame == Framing.Home ? 0.5f
            : Frame == Framing.Group ? 0.62f : -0.45f, 0f);
        public const float Fov = 38f;

        /// <summary>Posições dos jogadores no palco (olhando para -Z, onde fica a câmera).</summary>
        public static Vector3 Slot(int index, int count) =>
            Origin + (count <= 1 ? Vector3.zero : new Vector3(index == 0 ? -0.74f : 0.74f, 0f, 0f));

        static GameObject _root;

        /// <summary>O palco agora é o próprio gramado (o estádio noturno é o fundo, desfocado).</summary>
        public static void Ensure() { }

        static void Disc(Transform parent, Vector3 pos, float radius, float height, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.name = "Tablado";
            Obj.Kill(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.position = pos;
            g.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
