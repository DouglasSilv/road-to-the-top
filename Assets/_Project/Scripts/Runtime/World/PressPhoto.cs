using RumoAoTopo.Core;
using UnityEngine;

namespace RumoAoTopo.World
{
    /// <summary>
    /// "Foto de jornal": uma cópia do seu jogador é posada no gramado, perto da arquibancada, e fotografada com
    /// lente longa (torcida desfocada pelo enquadramento ao fundo). A pose segue o tom da matéria: comemorando,
    /// lamentando com as mãos na cabeça ou batendo palmas para a torcida.
    /// </summary>
    public static class PressPhoto
    {
        const int PhotoLayer = 30;

        public static Texture2D Render(PlayerAvatar hero, int tone, int w = 900, int h = 560)
        {
            var copy = Object.Instantiate(hero.gameObject);
            copy.name = "FotoTemp";
            foreach (var mb in copy.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
            var a = copy.GetComponent<PlayerAvatar>();
            var spot = new Vector3(-Pitch.HalfWidth + 7f, 0f, 30f);
            var camPos = spot + new Vector3(6.5f, 1.25f, -2.2f);
            copy.transform.position = spot;
            var toCam = camPos - spot;
            toCam.y = 0f;
            copy.transform.rotation = Quaternion.LookRotation(toCam.normalized) * Quaternion.Euler(0f, tone < 0 ? 30f : -20f, 0f);
            foreach (var r in copy.GetComponentsInChildren<Renderer>(true))
            {
                r.gameObject.layer = PhotoLayer;
                if (r.name == "Anel") r.enabled = false;
            }
            Pose(a, tone);

            var camGo = new GameObject("CameraFoto");
            var cam = camGo.AddComponent<Camera>();
            var main = Camera.main;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Look.Sky;
            cam.cullingMask = ~((1 << PlayerAvatar.PlayersLayer) | (1 << 5)) | (1 << PhotoLayer);
            cam.fieldOfView = 24f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 300f;
            cam.enabled = false;
            var focus = spot + Vector3.up * (tone < 0 ? 1.0f : 1.2f);
            cam.transform.position = camPos;
            cam.transform.LookAt(focus + new Vector3(0f, 0.15f, 0f));
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;
            cam.aspect = w / (float)h;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp, name = "FotoJornal" };
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = prev;
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            Obj.Kill(camGo);
            Obj.Kill(copy);
            Develop(tex, tone);
            return tex;
        }

        static void Pose(PlayerAvatar a, int tone)
        {
            a.Upper.localPosition = PlayerAvatar.UpperRest;
            if (tone > 0)
            {
                // grito de gol: braços abertos para cima, peito estufado, cabeça para trás
                a.ArmL.localRotation = Quaternion.Euler(-20f, 0f, -140f);
                a.ArmR.localRotation = Quaternion.Euler(-20f, 0f, 140f);
                a.ElbowL.localRotation = a.ElbowR.localRotation = Quaternion.Euler(-35f, 0f, 0f);
                a.Upper.localRotation = Quaternion.Euler(-12f, 0f, 0f);
                a.Head.localRotation = Quaternion.Euler(-16f, 0f, 0f);
                a.LegL.localRotation = Quaternion.Euler(-10f, 0f, -6f);
                a.LegR.localRotation = Quaternion.Euler(14f, 0f, 6f);
                a.KneeR.localRotation = Quaternion.Euler(28f, 0f, 0f);
            }
            else if (tone < 0)
            {
                // lamento: mãos na cabeça, olhando para baixo
                a.ArmL.localRotation = Quaternion.Euler(-150f, 0f, -35f);
                a.ArmR.localRotation = Quaternion.Euler(-150f, 0f, 35f);
                a.ElbowL.localRotation = a.ElbowR.localRotation = Quaternion.Euler(-120f, 0f, 0f);
                a.Upper.localRotation = Quaternion.Euler(10f, 0f, 0f);
                a.Head.localRotation = Quaternion.Euler(22f, 10f, 0f);
            }
            else
            {
                // aplaudindo a torcida
                a.ArmL.localRotation = Quaternion.Euler(-70f, 0f, -14f);
                a.ArmR.localRotation = Quaternion.Euler(-70f, 0f, 14f);
                a.ElbowL.localRotation = a.ElbowR.localRotation = Quaternion.Euler(-60f, 0f, 0f);
                a.Head.localRotation = Quaternion.Euler(-6f, -12f, 0f);
            }
        }

        /// <summary>"Revelação": leve tom de papel jornal, contraste, vinheta e granulação.</summary>
        static void Develop(Texture2D tex, int tone)
        {
            var px = tex.GetPixels32();
            int w = tex.width, h = tex.height;
            var rnd = new System.Random(w * 31 + h);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                var c = (Color)px[i];
                float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                // dessatura um pouco (impressão) e puxa para o quente do papel
                c = Color.Lerp(c, new Color(l, l, l), tone < 0 ? 0.55f : 0.22f);
                c = new Color(c.r * 1.03f + 0.02f, c.g * 1.0f + 0.015f, c.b * 0.9f, 1f);
                c = (c - new Color(0.5f, 0.5f, 0.5f, 0f)) * 1.12f + new Color(0.5f, 0.5f, 0.5f, 1f);
                float dx = x / (float)w - 0.5f, dy = y / (float)h - 0.5f;
                float vig = 1f - Mathf.SmoothStep(0.18f, 0.75f, Mathf.Sqrt(dx * dx * 1.4f + dy * dy * 2f)) * 0.45f;
                float grain = ((float)rnd.NextDouble() - 0.5f) * 0.07f;
                c = new Color(c.r * vig + grain, c.g * vig + grain, c.b * vig + grain, 1f);
                px[i] = c;
            }
            tex.SetPixels32(px);
            tex.Apply();
        }
    }
}
