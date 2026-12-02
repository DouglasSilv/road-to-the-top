using RumoAoTopo.Core;
using UnityEngine;

namespace RumoAoTopo.Gameplay
{
    public enum CamMode { Stadium, Overview, Aim, ShotFlight, PassFlight, Hold, Celebrate, Showroom, BallCloseup, Cinematic, Follow }

    /// <summary>
    /// Câmera por estados. "Aim" = zoom atrás da bola, olhando na direção da mira.
    /// Usa tempo não escalado para continuar suave durante a câmera lenta do gol.
    /// </summary>
    public sealed class MomentCamera : MonoBehaviour
    {
        public Camera Cam;
        public CamMode Mode = CamMode.Stadium;
        public Vector3 Ball, Carrier, AimTarget, Focus;
        public Vector3 FlightOrigin, FlightDir = Vector3.forward;
        public Transform CelebrateTarget;
        /// <summary>Cena da batida: centro da bola desenhada e direção do chute.</summary>
        public Vector3 CloseupBall, CloseupDir = Vector3.forward;
        /// <summary>Distância atrás da bola, altura, FOV e deslocamento do olhar na cena da batida.</summary>
        public float CloseupBack = 1.5f, CloseupLift = 0.3f, CloseupFov = 40f;
        public Vector3 CloseupShift;
        /// <summary>Cenas de história: posição, alvo, FOV e suavidade definidos pelo roteiro.</summary>
        public Vector3 CinePos, CineLook;
        public float CineFov = 45f, CineSmooth = 0.6f;

        Vector3 _vel;
        float _orbit, _shake;

        float _lastRawFov = 58f;

        public void Shake(float amount) => _shake = Mathf.Max(_shake, amount);

        public void Snap()
        {
            Desired(out var pos, out var look, out var fov, out _);
            _lastRawFov = fov;
            fov = AspectFov(fov);
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(look - pos);
            Cam.fieldOfView = fov;
            _vel = Vector3.zero;
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            Desired(out var pos, out var look, out var fov, out float smooth);
            _lastRawFov = Mathf.Lerp(_lastRawFov, fov, 1f - Mathf.Exp(-6f * dt));
            var p = Vector3.SmoothDamp(transform.position, pos, ref _vel, smooth, Mathf.Infinity, dt);
            transform.position = p;
            var dir = look - p;
            if (dir.sqrMagnitude > 1e-4f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-10f * dt));
            Cam.fieldOfView = AspectFov(_lastRawFov);

            if (_shake > 0f)
            {
                transform.position += Random.insideUnitSphere * (_shake * 0.25f);
                _shake = Mathf.MoveTowards(_shake, 0f, dt * 2f);
            }
        }

        /// <summary>
        /// Os ângulos são pensados para RETRATO (FOV vertical). Em paisagem (editor), fecha o FOV vertical
        /// para manter mais ou menos a mesma largura de campo.
        /// </summary>
        float AspectFov(float f) => Cam.aspect > 1f ? Mathf.Max(30f, f * 0.62f) : f;

        void Desired(out Vector3 pos, out Vector3 look, out float fov, out float smooth)
        {
            var up = Vector3.up;
            switch (Mode)
            {
                case CamMode.Overview:
                {
                    // alta, atrás do jogador, enquadrando o jogador embaixo e o gol em cima
                    var d = Geo.FlatDir(Carrier, Pitch.GoalCenter);
                    pos = Geo.Flat(Carrier) - d * 10f + up * 12.5f;
                    look = Vector3.Lerp(Geo.Flat(Carrier), Pitch.GoalCenter, 0.45f);
                    fov = 56f;
                    smooth = 0.4f;
                    break;
                }
                case CamMode.Aim:
                {
                    // terceira pessoa: atrás e acima da bola, inclinada para baixo, olhando na direção da mira
                    var d = Geo.FlatDir(Ball, AimTarget);
                    float dist = Geo.FlatDistance(Ball, AimTarget);
                    pos = Geo.Flat(Ball) - d * 8.5f + up * 10f;
                    look = Geo.Flat(Ball) + d * Mathf.Clamp(dist * 0.5f, 5f, 10f);
                    fov = 55f;
                    smooth = 0.25f;
                    break;
                }
                case CamMode.ShotFlight:
                {
                    // acompanha a bola e se aproxima (zoom) enquanto ela viaja
                    var o = Geo.Flat(FlightOrigin);
                    var follow = Geo.Flat(Ball) - o;
                    pos = o - FlightDir * 7f + up * 8f + follow * 0.45f;
                    look = Vector3.Lerp(Ball, Pitch.GoalCenter, 0.25f);
                    fov = 50f;
                    smooth = 0.3f;
                    break;
                }
                case CamMode.PassFlight:
                    pos = Geo.Flat(Ball) - FlightDir * 9f + up * 11f;
                    look = Ball + FlightDir * 3f;
                    fov = 55f;
                    smooth = 0.3f;
                    break;
                case CamMode.Hold:
                    pos = transform.position;
                    look = Ball;
                    fov = _lastRawFov;
                    smooth = 0.5f;
                    break;
                case CamMode.BallCloseup:
                {
                    // bem perto, atrás da bola, um pouco acima: a bola ocupa o meio da tela e o gol aparece ao fundo
                    var d = Geo.FlatDir(Vector3.zero, CloseupDir);
                    pos = CloseupBall - d * CloseupBack + up * CloseupLift + CloseupShift * 0.5f;
                    look = CloseupBall + d * 0.6f + up * 0.02f + CloseupShift;
                    fov = CloseupFov;
                    smooth = 0.18f;
                    break;
                }
                case CamMode.Follow:
                {
                    // transmissão: alta e atrás da jogada (olhando para o gol atacado), acompanha a bola
                    var b = Geo.Flat(Ball);
                    pos = b + new Vector3(0f, 15f, -12.5f);
                    look = b + new Vector3(0f, 0f, 6f);
                    fov = 56f;
                    smooth = 0.45f;
                    break;
                }
                case CamMode.Cinematic:
                    pos = CinePos;
                    look = CineLook;
                    fov = CineFov;
                    smooth = CineSmooth;
                    break;
                case CamMode.Showroom:
                    pos = World.Showroom.CameraPos;
                    look = World.Showroom.CameraLook;
                    fov = World.Showroom.Fov;
                    smooth = 0.05f;
                    break;
                case CamMode.Celebrate:
                {
                    _orbit += Time.unscaledDeltaTime * 22f;
                    var t = CelebrateTarget != null ? Geo.Flat(CelebrateTarget.position) : Focus;
                    pos = t + Quaternion.Euler(0f, _orbit, 0f) * new Vector3(0f, 0f, 5f) + up * 2.4f;
                    look = t + up * 1.1f;
                    fov = 50f;
                    smooth = 0.45f;
                    break;
                }
                default:
                {
                    // menus: volta lenta e alta pelo estádio, com o gol no centro
                    _orbit += Time.unscaledDeltaTime * 3f;
                    var c = new Vector3(0f, 0f, 40f);
                    pos = c + Quaternion.Euler(0f, Mathf.Sin(_orbit * 0.02f) * 35f, 0f) * new Vector3(0f, 0f, -14f) + up * 10f;
                    look = new Vector3(0f, 0.5f, 47f);
                    fov = 55f;
                    smooth = 1.2f;
                    break;
                }
            }
        }
    }
}
