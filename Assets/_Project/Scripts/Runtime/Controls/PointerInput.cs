using UnityEngine;

namespace RumoAoTopo.Controls
{
    public struct PointerState
    {
        public Vector2 position;
        public bool isDown;
        public bool pressedThisFrame;
        public bool releasedThisFrame;
    }

    /// <summary>
    /// Leitura de toque/mouse que compila tanto com o Input System novo quanto com o Input Manager antigo.
    /// (RAT_INPUT_SYSTEM é definido pelo asmdef quando o pacote com.unity.inputsystem existe.)
    /// </summary>
    public static class PointerInput
    {
        public static PointerState Read()
        {
#if RAT_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            var p = UnityEngine.InputSystem.Pointer.current;
            if (p == null) return default;
            return new PointerState
            {
                position = p.position.ReadValue(),
                isDown = p.press.isPressed,
                pressedThisFrame = p.press.wasPressedThisFrame,
                releasedThisFrame = p.press.wasReleasedThisFrame
            };
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (UnityEngine.Input.touchCount > 0)
            {
                var t = UnityEngine.Input.GetTouch(0);
                bool ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                return new PointerState
                {
                    position = t.position,
                    isDown = !ended,
                    pressedThisFrame = t.phase == TouchPhase.Began,
                    releasedThisFrame = ended
                };
            }
            return new PointerState
            {
                position = UnityEngine.Input.mousePosition,
                isDown = UnityEngine.Input.GetMouseButton(0),
                pressedThisFrame = UnityEngine.Input.GetMouseButtonDown(0),
                releasedThisFrame = UnityEngine.Input.GetMouseButtonUp(0)
            };
#else
            return default;
#endif
        }
    }
}
