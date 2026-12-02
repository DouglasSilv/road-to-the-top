using System.Collections;
using RumoAoTopo.Core;
using RumoAoTopo.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace RumoAoTopo.World
{
    /// <summary>
    /// Jogador estilizado "em blocos" (cabeça grande, corpo retangular, membros em caixas), todo pintado por um único
    /// atlas 128x64 => 1 material por jogador. Animações procedurais por pivôs (quadril, ombros, pescoço).
    /// </summary>
    public sealed class PlayerAvatar : MonoBehaviour
    {
        public static readonly Vector3 UpperRest = new Vector3(0f, 0.80f, 0f);
        const float HipY = 0.70f;

        public Transform Upper, Head, LegL, LegR, ArmL, ArmR;
        /// <summary>Articulações (joelhos e cotovelos): dobram na corrida, no chute e nas poses.</summary>
        public Transform KneeL, KneeR, ElbowL, ElbowR;
        bool _walking;

        /// <summary>Palco dos menus: parado "vivo" estilo FIFA (respira, troca o peso, olha em volta, muda de pose).</summary>
        public bool ShowroomIdle;
        /// <summary>Pose fixa no palco (-1 = alterna sozinho). 1 = mãos na cintura.</summary>
        public int FixedPose = -1;
        /// <summary>Quanto a cabeça gira (graus) em relação ao corpo na pose fixa.</summary>
        public float HeadTurn;
        int _pose = -1, _nextPose;
        float _poseUntil;

        struct ArmPose
        {
            public Vector3 armL, armR, elbowL, elbowR;
            public ArmPose(Vector3 aL, Vector3 aR, Vector3 eL, Vector3 eR) { armL = aL; armR = aR; elbowL = eL; elbowR = eR; }
        }

        static readonly ArmPose[] IdlePoses =
        {
            new ArmPose(new Vector3(2f, 0f, -8f), new Vector3(2f, 0f, 8f), new Vector3(-12f, 0f, 0f), new Vector3(-12f, 0f, 0f)),          // soltos
            new ArmPose(new Vector3(-6f, 0f, -12f), new Vector3(4f, 0f, 9f), new Vector3(-28f, 0f, 0f), new Vector3(-14f, 0f, 0f)),        // à vontade (um braço levemente dobrado)
            new ArmPose(new Vector3(28f, 0f, -12f), new Vector3(28f, 0f, 12f), new Vector3(-40f, 0f, 0f), new Vector3(-40f, 0f, 0f)),       // braços para trás
            new ArmPose(new Vector3(-28f, 12f, -16f), new Vector3(-28f, -12f, 16f), new Vector3(-100f, 55f, 0f), new Vector3(-100f, -55f, 0f)), // braços cruzados
            new ArmPose(new Vector3(-10f, 0f, -10f), new Vector3(-75f, -10f, 10f), new Vector3(-15f, 0f, 0f), new Vector3(-95f, 0f, 0f)),   // ajeita a camisa
            new ArmPose(new Vector3(0f, 0f, -8f), new Vector3(0f, 0f, 168f), new Vector3(-10f, 0f, 0f), new Vector3(-35f, 0f, 0f)),         // alonga o braço
        };

        /// <summary>Prévias do editor: aplica a pose do palco de uma vez (sem esperar quadros).</summary>
        public void PreviewIdle()
        {
            for (int i = 0; i < 6; i++) TickShowroomIdle(1f);
        }

        void TickShowroomIdle(float dt)
        {
            float t = Time.time + _seed * 3.7f;
            if (FixedPose >= 0) { _pose = FixedPose; _poseUntil = Time.time + 1f; }
            if (Time.time >= _poseUntil)
            {
                // sorteia a próxima pose; poses "ativas" (camisa/alongar) são curtas e voltam ao normal
                int prev = _pose;
                _pose = _nextPose;
                bool shortPose = _pose >= 4;
                _poseUntil = Time.time + (shortPose ? 1.6f : Random.Range(4.5f, 8f));
                _nextPose = shortPose ? (prev >= 0 && prev < 4 ? prev : 0) : Random.Range(0, 100) < 25 ? Random.Range(4, 6) : Random.Range(0, 4);
                if (_pose < 0) _pose = 0;
            }
            var p = IdlePoses[Mathf.Clamp(_pose, 0, IdlePoses.Length - 1)];
            float k = 1f - Mathf.Exp(-3.2f * dt);
            ArmL.localRotation = Quaternion.Slerp(ArmL.localRotation, Quaternion.Euler(p.armL), k);
            ArmR.localRotation = Quaternion.Slerp(ArmR.localRotation, Quaternion.Euler(p.armR), k);
            ElbowL.localRotation = Quaternion.Slerp(ElbowL.localRotation, Quaternion.Euler(p.elbowL), k);
            ElbowR.localRotation = Quaternion.Slerp(ElbowR.localRotation, Quaternion.Euler(p.elbowR), k);

            // peso alternando devagar entre as pernas: quadril desloca, um joelho dobra, tronco compensa
            float w = Mathf.Sin(t * 0.45f) * 0.7f + Mathf.Sin(t * 0.17f) * 0.3f;
            float breathe = Mathf.Sin(t * 1.6f);
            Upper.localPosition = UpperRest + new Vector3(w * 0.025f, breathe * 0.009f - Mathf.Abs(w) * 0.012f, 0f);
            Upper.localRotation = Quaternion.Slerp(Upper.localRotation, Quaternion.Euler(1.5f + breathe * 0.8f, Mathf.Sin(t * 0.3f) * 4f, -w * 3f), k * 2f);
            LegL.localRotation = Quaternion.Slerp(LegL.localRotation, Quaternion.Euler(0f, 0f, w * 2.5f), k);
            LegR.localRotation = Quaternion.Slerp(LegR.localRotation, Quaternion.Euler(0f, 0f, w * 2.5f), k);
            KneeL.localRotation = Quaternion.Slerp(KneeL.localRotation, Quaternion.Euler(3f + Mathf.Max(0f, -w) * 14f, 0f, 0f), k);
            KneeR.localRotation = Quaternion.Slerp(KneeR.localRotation, Quaternion.Euler(3f + Mathf.Max(0f, w) * 14f, 0f, 0f), k);

            // cabeça: olha em volta com pausas (ruído suave), às vezes para a câmera
            float look = Mathf.PerlinNoise(t * 0.25f, _seed) * 2f - 1f;
            float nod = Mathf.PerlinNoise(_seed, t * 0.3f) * 2f - 1f;
            // com pose fixa (vestiário) a cabeça volta para a câmera: o rosto fica à mostra mesmo com o corpo de lado
            float lookYaw = FixedPose >= 0 ? HeadTurn + look * 8f : look * 22f;
            Head.localRotation = Quaternion.Slerp(Head.localRotation, Quaternion.Euler(nod * 6f - (_pose == 4 ? 14f : 0f), lookYaw, -w * 2f), k);
        }
        public bool PoseLocked;
        /// <summary>Material do atlas (pele, uniforme, rosto) — usado por objetos de cena como a camisa erguida.</summary>
        public Material AtlasMaterial => _mat;

        PlayerLook _look;
        MeshFilter _headMesh;
        Texture2D _atlas;
        Material _mat;
        Transform _shadow, _ring;
        MeshRenderer _ringRenderer;
        bool _isKeeper;
        Color? _ringColor;
        Coroutine _move, _anim;
        bool _running, _kicking;
        float _runPhase, _seed, _yaw;

        static readonly Quaternion ArmRestL = Quaternion.Euler(0f, 0f, -7f);
        static readonly Quaternion ArmRestR = Quaternion.Euler(0f, 0f, 7f);
        static readonly Quaternion KeeperArmL = Quaternion.Euler(-25f, 0f, -38f);
        static readonly Quaternion KeeperArmR = Quaternion.Euler(-25f, 0f, 38f);

        public static PlayerAvatar Create(string name, KitDef kit, Color skin, Color hair, Color boots, bool keeper,
            Transform parent, int number = 0)
        {
            var look = PlayerLook.FromSeed(name, kit, skin, hair, boots, keeper, number);
            return Create(name, look, parent);
        }

        public static PlayerAvatar Create(string name, PlayerLook look, Transform parent)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var a = root.AddComponent<PlayerAvatar>();
            var t = root.transform;
            a._seed = Random.value * 10f;
            a._look = look;
            a._isKeeper = look.keeper;
            a._atlas = new Texture2D(PlayerLook.AtlasW, PlayerLook.AtlasH, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "Atlas_" + name
            };
            look.Paint(a._atlas);
            a._mat = MaterialFactory.LitUnique(a._atlas);
            if (a._mat.HasProperty("_GroundAO")) a._mat.SetFloat("_GroundAO", 1f);

            a._shadow = Decal("Sombra", t, 1.05f, MaterialFactory.Transparent("blob", ProceduralTextures.Blob),
                new Color(0f, 0.08f, 0f, 0.3f), 0.012f).transform;
            var ring = Decal("Anel", t, 1.35f, MaterialFactory.Transparent("ring", ProceduralTextures.Ring), Color.white, 0.02f);
            a._ring = ring.transform;
            a._ringRenderer = ring.GetComponent<MeshRenderer>();
            a._ringRenderer.enabled = false;

            var sw = new System.Func<PlayerLook.Slot, Rect[]>(s => MeshBuilder.Same(PlayerLook.Swatch(s)));
            var white = new Color32(255, 255, 255, 255);

            // ----- pernas (pivô no quadril) -----
            a.LegL = BuildLeg("PernaE", t, -0.11f, a._mat, sw, white);
            a.LegR = BuildLeg("PernaD", t, 0.11f, a._mat, sw, white);

            // ----- calção -----
            var mb = new MeshBuilder();
            mb.Box(new Vector3(0f, 0.72f, 0f), new Vector3(0.45f, 0.26f, 0.29f), sw(PlayerLook.Slot.Shorts), white);
            mb.ToObject("Calcao", t, a._mat);

            // ----- tronco (pivô na cintura) -----
            a.Upper = Pivot("Tronco", t, UpperRest);
            mb = new MeshBuilder();
            var shirt = sw(PlayerLook.Slot.Primary);
            shirt[(int)BoxFace.Front] = PlayerLook.ShirtFront;
            shirt[(int)BoxFace.Back] = PlayerLook.ShirtBack;
            mb.Box(new Vector3(0f, 0.25f, 0f), new Vector3(0.47f, 0.52f, 0.29f), shirt, white);
            mb.ToObject("Camisa", a.Upper, a._mat);

            a.ArmL = BuildArm("BracoE", a.Upper, -0.31f, look.keeper, a._mat, sw, white);
            a.ArmR = BuildArm("BracoD", a.Upper, 0.31f, look.keeper, a._mat, sw, white);
            a.ElbowL = a.ArmL.Find("Cotovelo");
            a.ElbowR = a.ArmR.Find("Cotovelo");
            a.KneeL = a.LegL.Find("Joelho");
            a.KneeR = a.LegR.Find("Joelho");

            // ----- cabeça grande (pivô no pescoço) -----
            a.Head = Pivot("Cabeca", a.Upper, new Vector3(0f, 0.51f, 0f));
            a._headMesh = HeadMesh(look).ToObject("Rosto", a.Head, a._mat).GetComponent<MeshFilter>();

            // sombra projetada pelo sol em todas as partes do corpo (sombra e anel ficam de fora)
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
                if (r.transform != a._shadow && r.transform != a._ring)
                {
                    MaterialFactory.AddPlanarShadow(r);
                }

            a.UpdateSponsor();
            SetLayer(root.transform, PlayersLayer);
            a.ResetPose();
            return a;
        }

        /// <summary>Camada dos jogadores (no palco dos menus eles são desenhados nítidos por cima do estádio desfocado).</summary>
        public const int PlayersLayer = 8;

        static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) SetLayer(t.GetChild(i), layer);
        }

        static MeshBuilder HeadMesh(PlayerLook look)
        {
            var white = new Color32(255, 255, 255, 255);
            Rect[] Sw(PlayerLook.Slot s) => MeshBuilder.Same(PlayerLook.Swatch(s));
            var mb = new MeshBuilder();
            var head = Sw(PlayerLook.Slot.Skin);
            head[(int)BoxFace.Front] = PlayerLook.Face;
            mb.Box(new Vector3(0f, 0.25f, 0f), new Vector3(0.5f, 0.48f, 0.46f), head, white);
            // orelhas
            mb.Box(new Vector3(-0.265f, 0.22f, -0.01f), new Vector3(0.04f, 0.12f, 0.09f), Sw(PlayerLook.Slot.Skin), white);
            mb.Box(new Vector3(0.265f, 0.22f, -0.01f), new Vector3(0.04f, 0.12f, 0.09f), Sw(PlayerLook.Slot.Skin), white);
            AddHair(mb, look.hairStyle, Sw(PlayerLook.Slot.Hair), white, Sw(PlayerLook.Slot.HairTop));
            if (look.headband)
                mb.Box(new Vector3(0f, 0.41f, 0f), new Vector3(0.515f, 0.065f, 0.475f), Sw(PlayerLook.Slot.White), white);
            return mb;
        }

        /// <summary>Aplica o visual do Vestiário (cores, olhos, cabelo) na hora, sem recriar o boneco.</summary>
        public void ApplyStyle(PlayerStyle s)
        {
            if (s == null) return;
            _look.Apply(s);
            _look.Paint(_atlas);
            var old = _headMesh.sharedMesh;
            _headMesh.sharedMesh = HeadMesh(_look).ToMesh("Rosto");
            if (old != null) Obj.Kill(old);
        }

        static Transform BuildLeg(string n, Transform parent, float x, Material mat,
            System.Func<PlayerLook.Slot, Rect[]> sw, Color32 white)
        {
            // coxa (pivô no quadril) + canela (pivô no joelho, y = -0,30)
            var p = Pivot(n, parent, new Vector3(x, HipY, 0f));
            var mb = new MeshBuilder();
            mb.Box(new Vector3(0f, -0.06f, 0f), new Vector3(0.17f, 0.13f, 0.17f), sw(PlayerLook.Slot.Shorts), white);
            mb.Box(new Vector3(0f, -0.21f, 0f), new Vector3(0.15f, 0.2f, 0.15f), sw(PlayerLook.Slot.Skin), white);
            mb.ToObject("Coxa", p, mat);
            var knee = Pivot("Joelho", p, new Vector3(0f, -0.3f, 0f));
            mb = new MeshBuilder();
            mb.Box(new Vector3(0f, -0.03f, 0f), new Vector3(0.148f, 0.08f, 0.148f), sw(PlayerLook.Slot.Skin), white);
            mb.Box(new Vector3(0f, -0.075f, 0f), new Vector3(0.165f, 0.05f, 0.165f), sw(PlayerLook.Slot.Trim), white);
            mb.Box(new Vector3(0f, -0.2f, 0f), new Vector3(0.16f, 0.2f, 0.16f), sw(PlayerLook.Slot.Socks), white);
            mb.Box(new Vector3(0f, -0.345f, 0.045f), new Vector3(0.18f, 0.1f, 0.29f), sw(PlayerLook.Slot.Boots), white);
            mb.Box(new Vector3(0f, -0.39f, 0.045f), new Vector3(0.185f, 0.02f, 0.3f), sw(PlayerLook.Slot.Sole), white);
            mb.ToObject("Canela", knee, mat);
            return p;
        }

        static Transform BuildArm(string n, Transform parent, float x, bool keeper, Material mat,
            System.Func<PlayerLook.Slot, Rect[]> sw, Color32 white)
        {
            // braço (pivô no ombro) + antebraço (pivô no cotovelo, y = -0,19)
            var p = Pivot(n, parent, new Vector3(x, 0.45f, 0f));
            var mb = new MeshBuilder();
            mb.Box(new Vector3(0f, -0.06f, 0f), new Vector3(0.16f, 0.2f, 0.17f), sw(PlayerLook.Slot.Primary), white);
            mb.Box(new Vector3(0f, -0.17f, 0f), new Vector3(0.132f, 0.06f, 0.132f), sw(keeper ? PlayerLook.Slot.Primary : PlayerLook.Slot.Skin), white);
            mb.ToObject("Braco", p, mat);
            var elbow = Pivot("Cotovelo", p, new Vector3(0f, -0.19f, 0f));
            mb = new MeshBuilder();
            if (keeper)
            {
                mb.Box(new Vector3(0f, -0.1f, 0f), new Vector3(0.14f, 0.2f, 0.14f), sw(PlayerLook.Slot.Primary), white);
                mb.Box(new Vector3(0f, -0.27f, 0f), new Vector3(0.19f, 0.15f, 0.19f), sw(PlayerLook.Slot.Gloves), white);
            }
            else
            {
                mb.Box(new Vector3(0f, -0.1f, 0f), new Vector3(0.13f, 0.2f, 0.13f), sw(PlayerLook.Slot.Skin), white);
                mb.Box(new Vector3(0f, -0.25f, 0f), new Vector3(0.14f, 0.1f, 0.14f), sw(PlayerLook.Slot.Skin), white);
            }
            mb.ToObject("Antebraco", elbow, mat);
            return p;
        }

        /// <summary>Cabelo em blocos por cima da cabeça (cabeça: x ±0,25, y 0,01–0,49, z ±0,23).</summary>
        static void AddHair(MeshBuilder mb, HairStyle style, Rect[] hair, Color32 white, Rect[] top = null)
        {
            top = top ?? hair;
            var back = new Vector3(0.52f, 0.3f, 0.06f);
            switch (style)
            {
                case HairStyle.Topete:
                    mb.Box(new Vector3(0f, 0.55f, 0.01f), new Vector3(0.52f, 0.16f, 0.48f), hair, white);
                    mb.Box(new Vector3(0f, 0.35f, -0.245f), back, hair, white);
                    break;
                case HairStyle.Espetado:
                    mb.Box(new Vector3(0f, 0.51f, 0f), new Vector3(0.52f, 0.07f, 0.48f), hair, white);
                    for (int i = 0; i < 5; i++)
                    {
                        float x = -0.2f + i * 0.1f;
                        float z = (i % 2 == 0) ? 0.08f : -0.08f;
                        mb.Box(new Vector3(x, 0.57f, z), new Vector3(0.13f, 0.13f, 0.13f), hair, white, Quaternion.Euler(0f, 45f, 45f));
                    }
                    mb.Box(new Vector3(0f, 0.35f, -0.245f), back, hair, white);
                    break;
                case HairStyle.Raspado:
                    mb.Box(new Vector3(0f, 0.495f, 0f), new Vector3(0.51f, 0.03f, 0.47f), hair, white);
                    mb.Box(new Vector3(0f, 0.36f, -0.235f), new Vector3(0.51f, 0.26f, 0.03f), hair, white);
                    break;
                case HairStyle.Longo:
                    mb.Box(new Vector3(0f, 0.52f, 0f), new Vector3(0.53f, 0.09f, 0.49f), hair, white);
                    mb.Box(new Vector3(0f, 0.22f, -0.25f), new Vector3(0.54f, 0.52f, 0.08f), hair, white);
                    mb.Box(new Vector3(-0.27f, 0.3f, -0.07f), new Vector3(0.05f, 0.38f, 0.32f), hair, white);
                    mb.Box(new Vector3(0.27f, 0.3f, -0.07f), new Vector3(0.05f, 0.38f, 0.32f), hair, white);
                    break;
                case HairStyle.Moicano:
                    mb.Box(new Vector3(0f, 0.54f, -0.02f), new Vector3(0.15f, 0.1f, 0.5f), hair, white);
                    mb.Box(new Vector3(0f, 0.62f, -0.02f), new Vector3(0.13f, 0.08f, 0.46f), top, white); // pontas
                    mb.Box(new Vector3(0f, 0.33f, -0.24f), new Vector3(0.14f, 0.34f, 0.04f), hair, white);
                    mb.Box(new Vector3(0f, 0.495f, 0f), new Vector3(0.505f, 0.02f, 0.465f), hair, white);
                    break;
                case HairStyle.BlackPower:
                    mb.Box(new Vector3(0f, 0.55f, -0.02f), new Vector3(0.62f, 0.26f, 0.56f), hair, white);
                    mb.Box(new Vector3(0f, 0.32f, -0.27f), new Vector3(0.6f, 0.34f, 0.12f), hair, white);
                    break;
                case HairStyle.Coque:
                    // cabelo longo puxado para trás, preso num coque no alto da nuca
                    mb.Box(new Vector3(0f, 0.52f, 0f), new Vector3(0.53f, 0.09f, 0.49f), hair, white);
                    mb.Box(new Vector3(0f, 0.3f, -0.25f), new Vector3(0.53f, 0.42f, 0.07f), hair, white);
                    mb.Box(new Vector3(-0.265f, 0.36f, -0.08f), new Vector3(0.04f, 0.26f, 0.3f), hair, white);
                    mb.Box(new Vector3(0.265f, 0.36f, -0.08f), new Vector3(0.04f, 0.26f, 0.3f), hair, white);
                    mb.Box(new Vector3(0f, 0.6f, -0.2f), new Vector3(0.2f, 0.18f, 0.18f), hair, white);
                    break;
                case HairStyle.Cacheado:
                    // cachinhos: vários cubinhos por cima da cabeça
                    mb.Box(new Vector3(0f, 0.5f, 0f), new Vector3(0.51f, 0.05f, 0.47f), hair, white);
                    for (int x = 0; x < 4; x++)
                    for (int z = 0; z < 4; z++)
                    {
                        float yy = 0.55f + ((x * 7 + z * 3) % 3) * 0.025f;
                        mb.Box(new Vector3(-0.19f + x * 0.127f, yy, -0.18f + z * 0.12f), new Vector3(0.14f, 0.12f, 0.13f), hair, white);
                    }
                    mb.Box(new Vector3(0f, 0.36f, -0.245f), new Vector3(0.52f, 0.3f, 0.07f), hair, white);
                    break;
                default: // Curto
                    mb.Box(new Vector3(0f, 0.52f, 0f), new Vector3(0.52f, 0.09f, 0.48f), hair, white);
                    mb.Box(new Vector3(0f, 0.36f, -0.245f), back, hair, white);
                    break;
            }
        }

        /// <summary>Quad deitado no chão (sombra, anel). Fica preso ao gramado mesmo quando o jogador pula.</summary>
        static GameObject Decal(string n, Transform parent, float size, Material mat, Color color, float y)
        {
            var mb = new MeshBuilder();
            float h = size * 0.5f;
            mb.Quad(new Vector3(-h, 0f, -h), new Vector3(h, 0f, -h), new Vector3(h, 0f, h), new Vector3(-h, 0f, h),
                Vector3.up, new Rect(0f, 0f, 1f, 1f), color);
            var g = mb.ToObject(n, parent, mat);
            g.transform.localPosition = new Vector3(0f, y, 0f);
            return g;
        }

        static Transform Pivot(string n, Transform parent, Vector3 lp)
        {
            var g = new GameObject(n).transform;
            g.SetParent(parent, false);
            g.localPosition = lp;
            return g;
        }

        /// <summary>Troca o uniforme (clube da carreira, uniforme reserva etc.). Goleiro mantém o dele.</summary>
        public void ApplyKit(KitDef kit)
        {
            if (_isKeeper || kit == null) return;
            _look.kit = kit;
            _look.Paint(_atlas);
            UpdateSponsor();
        }

        MeshRenderer _sponsor;
        static readonly System.Collections.Generic.Dictionary<Texture, Material> SponsorMats =
            new System.Collections.Generic.Dictionary<Texture, Material>();

        /// <summary>Logo do patrocinador no peito (fictício, escolhido pelo id do uniforme/clube).</summary>
        void UpdateSponsor()
        {
            string id = _look.kit?.id ?? "";
            int dot = id.IndexOf('_', 3);
            string clubKey = id.EndsWith("_2") ? id.Substring(0, id.Length - 2) : id; // uniforme 2 mantém o patrocinador
            var tex = UI.SponsorLogos.Get(UI.SponsorLogos.IndexFor(clubKey));
            if (!SponsorMats.TryGetValue(tex, out var mat) || mat == null)
            {
                mat = MaterialFactory.TransparentUnique(tex);
                SponsorMats[tex] = mat;
            }
            if (_sponsor == null)
            {
                var mb = new MeshBuilder();
                float w = 0.19f, h = 0.064f;
                // virado para a frente do jogador (+Z); quem olha de frente vê o +X à esquerda
                mb.Quad(new Vector3(w, -h, 0f), new Vector3(-w, -h, 0f), new Vector3(-w, h, 0f), new Vector3(w, h, 0f), Vector3.forward,
                    new Rect(0f, 0f, 1f, 1f), new Color32(235, 235, 235, 255));
                var g = mb.ToObject("Patrocinio", Upper, mat);
                g.transform.localPosition = new Vector3(0f, 0.24f, 0.148f);
                g.layer = gameObject.layer;
                _sponsor = g.GetComponent<MeshRenderer>();
            }
            _sponsor.sharedMaterial = mat;
        }

        public void SetNumber(int number)
        {
            if (_look.number == number) return;
            _look.number = number;
            _look.Paint(_atlas);
        }

        void OnDestroy()
        {
            if (_atlas != null) Destroy(_atlas);
            if (_mat != null) Destroy(_mat);
        }

        // ---------- API usada pelo momento ----------

        /// <summary>
        /// Retrato do jogador (busto) com fundo transparente, para a carta: uma cópia do boneco é fotografada
        /// longe da cena por uma câmera temporária.
        /// </summary>
        public Texture2D RenderPortrait(int w = 330, int h = 372)
        {
            var copy = Instantiate(gameObject);
            copy.name = "RetratoTemp";
            foreach (var mb in copy.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
            var t = copy.transform;
            t.position = new Vector3(0f, -3000f, 0f);
            t.rotation = Quaternion.Euler(0f, 180f - 18f, 0f);
            foreach (var r in copy.GetComponentsInChildren<Renderer>(true))
            {
                r.gameObject.layer = 30;
                if (r.name == "Sombra" || r.name == "Anel") r.enabled = false;
                var mats = r.sharedMaterials;
                if (mats.Length > 1) r.sharedMaterials = new[] { mats[0] }; // sem a sombra "achatada" no retrato
            }
            var camGo = new GameObject("CameraRetrato");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.cullingMask = 1 << 30;
            cam.fieldOfView = 24f;
            cam.nearClipPlane = 0.1f;
            cam.enabled = false;
            var center = t.position + Vector3.up * 1.32f;
            cam.transform.position = center + new Vector3(0f, 0.05f, -4.2f);
            cam.transform.LookAt(center);
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;
            cam.aspect = w / (float)h;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            Obj.Kill(camGo);
            Obj.Kill(copy);
            return tex;
        }

        /// <summary>Esconde/mostra o boneco (ex.: na cena da batida a câmera fica onde está o corpo).</summary>
        public void SetVisible(bool visible)
        {
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
                r.enabled = visible && (r != _ringRenderer || _ringColor.HasValue);
        }

        public void SetRing(Color? c)
        {
            if (_ringColor == c) return;
            _ringColor = c;
            _ringRenderer.enabled = c.HasValue;
            if (c.HasValue)
            {
                var mf = _ring.GetComponent<MeshFilter>();
                var cols = new Color32[4];
                for (int i = 0; i < 4; i++) cols[i] = c.Value;
                mf.sharedMesh.colors32 = cols;
            }
        }

        public void FaceTowards(Vector3 p)
        {
            var d = p - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 1e-4f) FaceDirection(d);
        }

        public void FaceDirection(Vector3 d)
        {
            d.y = 0f;
            if (d.sqrMagnitude < 1e-6f) return;
            transform.rotation = Quaternion.LookRotation(d);
            _yaw = transform.eulerAngles.y;
        }

        public void Place(Vector3 p, Vector3 lookAt)
        {
            ResetPose();
            transform.position = new Vector3(p.x, 0f, p.z);
            FaceTowards(lookAt);
        }

        public void ResetPose()
        {
            StopAllCoroutines();
            _move = _anim = null;
            _running = _kicking = false;
            PoseLocked = false;
            KeeperSet = false;
            Dribbling = false;
            _speed = 0f;
            var p = transform.position;
            transform.SetPositionAndRotation(new Vector3(p.x, 0f, p.z), Quaternion.Euler(0f, _yaw, 0f));
            Upper.localPosition = UpperRest;
            Upper.localRotation = Quaternion.identity;
            Head.localRotation = Quaternion.identity;
            LegL.localRotation = Quaternion.identity;
            LegR.localRotation = Quaternion.identity;
            KneeL.localRotation = KneeR.localRotation = Quaternion.identity;
            ElbowL.localRotation = ElbowR.localRotation = Quaternion.Euler(_isKeeper ? -35f : -10f, 0f, 0f);
            _walking = false;
            ShowroomIdle = false;
            FixedPose = -1;
            _pose = -1;
            _nextPose = 0;
            _poseUntil = 0f;
            ArmL.localRotation = _isKeeper ? KeeperArmL : ArmRestL;
            ArmR.localRotation = _isKeeper ? KeeperArmR : ArmRestR;
        }

        // ---------- Locomoção livre (jogo corrido: a IA conduz todos os jogadores a cada quadro) ----------

        float _speed;
        /// <summary>Velocidade atual (m/s) da locomoção livre.</summary>
        public float Speed => _speed;
        /// <summary>Goleiro em posição de espera: agachado, passadas laterais curtas em vez de corrida.</summary>
        public bool KeeperSet;
        /// <summary>Corre com a bola nos pés (passada mais curta, tronco à frente).</summary>
        public bool Dribbling;

        /// <summary>
        /// Um passo de locomoção em direção a <paramref name="target"/> (acelera e freia suave), virando para
        /// <paramref name="lookAt"/> se dado (ex.: defensor correndo de costas olhando a bola) ou para onde anda.
        /// </summary>
        public void Steer(Vector3 target, float maxSpeed, float dt, Vector3? lookAt = null, float turnRate = 620f)
        {
            if (dt <= 0f || PoseLocked) return;
            if (_move != null) { StopCoroutine(_move); _move = null; }
            var p = transform.position;
            p.y = 0f;
            var d = target - p;
            d.y = 0f;
            float dist = d.magnitude;
            float want = Mathf.Min(maxSpeed, dist * 2.6f);
            _speed = Mathf.MoveTowards(_speed, want, (want > _speed ? 11f : 16f) * dt);
            if (dist > 0.02f) p += d / dist * Mathf.Min(dist, _speed * dt);
            transform.position = p;
            _running = _speed > 0.7f;
            _walking = _speed < 3.3f;
            var face = lookAt.HasValue ? lookAt.Value - p : (dist > 0.3f ? d : Vector3.zero);
            face.y = 0f;
            if (face.sqrMagnitude > 1e-4f)
            {
                var rot = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(face), turnRate * dt);
                transform.rotation = rot;
                _yaw = rot.eulerAngles.y;
            }
        }

        /// <summary>Para a locomoção livre na hora (sem coroutines de movimento).</summary>
        public void Halt()
        {
            _speed = 0f;
            _running = false;
        }

        /// <summary>Cabeceio: pulo curto com o tronco projetado e a cabeça golpeando à frente.</summary>
        public void PlayHeader()
        {
            if (!isActiveAndEnabled) return;
            if (_anim != null) StopCoroutine(_anim);
            _anim = StartCoroutine(HeaderRoutine());
        }

        IEnumerator HeaderRoutine()
        {
            _kicking = true;
            var baseY = transform.position.y;
            float T = 0.55f;
            for (float t = 0f; t < T; t += Time.deltaTime)
            {
                float k = t / T;
                var p = transform.position;
                p.y = baseY + 0.45f * Mathf.Sin(Mathf.PI * k);
                transform.position = p;
                float strike = Mathf.Clamp01((k - 0.35f) / 0.25f);
                Upper.localRotation = Quaternion.Euler(Mathf.Lerp(-18f, 24f, strike), 0f, 0f);
                Head.localRotation = Quaternion.Euler(Mathf.Lerp(-20f, 18f, strike), 0f, 0f);
                ArmL.localRotation = Quaternion.Euler(-40f, 0f, -60f);
                ArmR.localRotation = Quaternion.Euler(-40f, 0f, 60f);
                KneeL.localRotation = KneeR.localRotation = Quaternion.Euler(40f * Mathf.Sin(Mathf.PI * k), 0f, 0f);
                yield return null;
            }
            var q = transform.position;
            q.y = 0f;
            transform.position = q;
            _kicking = false;
            _anim = null;
        }

        /// <summary>Anda até um ponto (passos curtos, sem pressa) — usado nas cenas de história.</summary>
        public void WalkTo(Vector3 target, float duration, Vector3? faceAfter = null)
        {
            MoveTo(target, duration, faceAfter);
            _walking = true;
        }

        public void MoveTo(Vector3 target, float duration, Vector3? faceAfter = null)
        {
            if (!isActiveAndEnabled) return;
            _walking = false;
            if (_move != null) StopCoroutine(_move);
            _move = StartCoroutine(MoveRoutine(target, duration, faceAfter));
        }

        IEnumerator MoveRoutine(Vector3 target, float duration, Vector3? faceAfter)
        {
            var start = transform.position;
            target.y = 0f;
            if (Geo.FlatDistance(start, target) > 0.15f)
            {
                FaceTowards(target);
                _running = true;
                float t = 0f;
                while (t < duration)
                {
                    t += Time.deltaTime;
                    float k = Mathf.Clamp01(t / duration);
                    transform.position = Vector3.Lerp(start, target, k * k * (3f - 2f * k) * 0.35f + k * 0.65f);
                    yield return null;
                }
                transform.position = target;
                _running = false;
            }
            if (faceAfter.HasValue) FaceTowards(faceAfter.Value);
            _move = null;
        }

        public void PlayKick()
        {
            if (!isActiveAndEnabled) return;
            if (_anim != null) StopCoroutine(_anim);
            _anim = StartCoroutine(KickRoutine());
        }

        IEnumerator KickRoutine()
        {
            _kicking = true;
            // preparação: perna atrás, braços abertos para equilíbrio, tronco para trás
            yield return Pose(0.13f, 50f, Quaternion.Euler(-35f, 0f, -55f), Quaternion.Euler(10f, 0f, 45f), -10f, 85f);
            // golpe: a perna estica e atravessa, tronco vem à frente
            yield return Pose(0.08f, -90f, Quaternion.Euler(-20f, 0f, -40f), Quaternion.Euler(20f, 0f, 30f), 14f, 5f);
            // finalização
            yield return Pose(0.32f, 0f, ArmRestL, ArmRestR, 0f, 4f);
            _kicking = false;
            _anim = null;
        }

        IEnumerator Pose(float dur, float legR, Quaternion armL, Quaternion armR, float lean, float kneeR = 0f)
        {
            var kn0 = KneeR.localRotation;
            var kn1 = Quaternion.Euler(kneeR, 0f, 0f);
            var l0 = LegR.localRotation;
            var a0 = ArmL.localRotation;
            var b0 = ArmR.localRotation;
            var u0 = Upper.localRotation;
            var l1 = Quaternion.Euler(legR, 0f, 0f);
            var u1 = Quaternion.Euler(lean, 0f, 0f);
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                k = k * k * (3f - 2f * k);
                LegR.localRotation = Quaternion.Slerp(l0, l1, k);
                KneeR.localRotation = Quaternion.Slerp(kn0, kn1, k);
                ArmL.localRotation = Quaternion.Slerp(a0, armL, k);
                ArmR.localRotation = Quaternion.Slerp(b0, armR, k);
                Upper.localRotation = Quaternion.Slerp(u0, u1, k);
                yield return null;
            }
        }

        public void Dive(Vector3 point, float duration)
        {
            if (!isActiveAndEnabled) return;
            if (_anim != null) StopCoroutine(_anim);
            _anim = StartCoroutine(DiveRoutine(point, duration));
        }

        IEnumerator DiveRoutine(Vector3 point, float duration)
        {
            PoseLocked = true;
            KeeperSet = false;
            var start = transform.position;
            start.y = 0f;
            var startRot = transform.rotation;
            float lateral = point.x - start.x;
            float side = Mathf.Sign(lateral == 0f ? 1f : lateral);
            float d = Mathf.Max(0.18f, duration);
            var armL0 = ArmL.localRotation;
            var armR0 = ArmR.localRotation;

            // 1) passo de impulso: agacha e transfere o peso para o lado do salto
            float prep = Mathf.Min(0.1f, d * 0.3f);
            for (float t = 0f; t < prep; t += Time.deltaTime)
            {
                float k = t / prep;
                Upper.localPosition = UpperRest + Vector3.down * (0.08f * k);
                KneeL.localRotation = KneeR.localRotation = Quaternion.Euler(45f * k, 0f, 0f);
                transform.position = start + new Vector3(side * 0.12f * k, 0f, 0f);
                yield return null;
            }
            var from = transform.position;
            float flight = Mathf.Max(0.12f, d - prep);

            if (Mathf.Abs(lateral) > 0.85f)
            {
                // 2a) mergulho: voa em arco, corpo deita de lado, braços esticados na direção da bola
                float reachUp = Mathf.Clamp(point.y, 0.1f, 2.4f);
                var endPos = new Vector3(point.x - side * Mathf.Lerp(1.15f, 1.6f, reachUp / 2.4f), 0f, start.z - 0.25f);
                float apex = Mathf.Lerp(0.12f, 0.85f, reachUp / 2.2f);
                var endRot = Quaternion.AngleAxis(-side * Mathf.Lerp(62f, 84f, reachUp / 2.4f), Vector3.forward) * startRot;
                var arm = Quaternion.Euler(-10f, 0f, -side * 170f);
                for (float t = 0f; t < flight; t += Time.deltaTime)
                {
                    float k = Mathf.Clamp01(t / flight);
                    float e = 1f - (1f - k) * (1f - k);
                    var pos = Vector3.Lerp(from, endPos, e);
                    pos.y = apex * Mathf.Sin(Mathf.PI * Mathf.Min(1f, k * 1.15f) * 0.5f) * (1f - k * 0.35f);
                    transform.position = pos;
                    transform.rotation = Quaternion.Slerp(startRot, endRot, Mathf.Clamp01(e * 1.2f));
                    ArmL.localRotation = Quaternion.Slerp(armL0, side < 0f ? Quaternion.Euler(-10f, 0f, -172f) : Quaternion.Euler(-10f, 0f, -150f), e);
                    ArmR.localRotation = Quaternion.Slerp(armR0, side > 0f ? Quaternion.Euler(-10f, 0f, 172f) : Quaternion.Euler(-10f, 0f, 150f), e);
                    ElbowL.localRotation = ElbowR.localRotation = Quaternion.Slerp(Quaternion.Euler(-35f, 0f, 0f), Quaternion.Euler(-5f, 0f, 0f), e);
                    LegL.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(-8f, 0f, side * 10f - 6f), e);
                    LegR.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(12f, 0f, side * 10f + 6f), e);
                    KneeL.localRotation = Quaternion.Euler(Mathf.Lerp(45f, 10f, e), 0f, 0f);
                    KneeR.localRotation = Quaternion.Euler(Mathf.Lerp(45f, 35f, e), 0f, 0f);
                    Upper.localPosition = UpperRest;
                    Head.localRotation = Quaternion.Euler(0f, 0f, side * 18f * e);
                    yield return null;
                }
                // 3a) queda: encosta no gramado e escorrega um pouco
                var p0 = transform.position;
                var r0 = transform.rotation;
                var lie = new Vector3(endPos.x + side * 0.25f, 0f, endPos.z);
                var lieRot = Quaternion.AngleAxis(-side * 88f, Vector3.forward) * startRot;
                for (float f = 0f; f < 0.28f; f += Time.deltaTime)
                {
                    float k = f / 0.28f;
                    transform.position = Vector3.Lerp(p0, lie, 1f - (1f - k) * (1f - k));
                    transform.rotation = Quaternion.Slerp(r0, lieRot, k);
                    yield return null;
                }
                transform.SetPositionAndRotation(lie, lieRot);
                yield return new WaitForSeconds(0.9f);
                // 4a) levanta: rola de volta e fica de pé
                p0 = transform.position;
                r0 = transform.rotation;
                for (float f = 0f; f < 0.55f; f += Time.deltaTime)
                {
                    float k = f / 0.55f;
                    k = k * k * (3f - 2f * k);
                    transform.rotation = Quaternion.Slerp(r0, startRot, k);
                    transform.position = Vector3.Lerp(p0, new Vector3(p0.x - side * 0.6f, 0f, p0.z), k);
                    ArmL.localRotation = Quaternion.Slerp(ArmL.localRotation, KeeperArmL, k);
                    ArmR.localRotation = Quaternion.Slerp(ArmR.localRotation, KeeperArmR, k);
                    LegL.localRotation = Quaternion.Slerp(LegL.localRotation, Quaternion.identity, k);
                    LegR.localRotation = Quaternion.Slerp(LegR.localRotation, Quaternion.identity, k);
                    yield return null;
                }
            }
            else if (point.y > 1.75f)
            {
                // 2b) bola alta no meio: salta com os dois braços para cima (espalma por cima)
                for (float t = 0f; t < flight + 0.25f; t += Time.deltaTime)
                {
                    float k = Mathf.Clamp01(t / (flight + 0.25f));
                    var pos = Vector3.Lerp(from, new Vector3(start.x + lateral * 0.7f, 0f, start.z - 0.15f), Mathf.Min(1f, k * 1.6f));
                    pos.y = 0.55f * Mathf.Sin(Mathf.PI * k);
                    transform.position = pos;
                    float up = Mathf.Clamp01(k * 2.5f);
                    ArmL.localRotation = Quaternion.Slerp(armL0, Quaternion.Euler(-15f, 0f, -168f), up);
                    ArmR.localRotation = Quaternion.Slerp(armR0, Quaternion.Euler(-15f, 0f, 168f), up);
                    ElbowL.localRotation = ElbowR.localRotation = Quaternion.Euler(-8f, 0f, 0f);
                    KneeL.localRotation = KneeR.localRotation = Quaternion.Euler(35f * Mathf.Sin(Mathf.PI * k), 0f, 0f);
                    Head.localRotation = Quaternion.Euler(-25f * up, 0f, 0f);
                    Upper.localPosition = UpperRest;
                    yield return null;
                }
                transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
            }
            else
            {
                // 2c) bola no corpo: fecha o espaço, agacha e segura com as duas mãos na frente
                float chest = Mathf.Clamp(point.y, 0.2f, 1.6f);
                for (float t = 0f; t < flight + 0.2f; t += Time.deltaTime)
                {
                    float k = Mathf.Clamp01(t / (flight + 0.2f));
                    float e = 1f - (1f - k) * (1f - k);
                    transform.position = Vector3.Lerp(from, new Vector3(start.x + lateral * 0.85f, 0f, start.z - 0.35f), e);
                    float low = 1f - chest / 1.6f;
                    Upper.localPosition = UpperRest + Vector3.down * (0.18f * low * e);
                    Upper.localRotation = Quaternion.Euler(Mathf.Lerp(0f, 35f * low + 8f, e), 0f, 0f);
                    KneeL.localRotation = KneeR.localRotation = Quaternion.Euler(Mathf.Lerp(45f, 25f + 60f * low, e), 0f, 0f);
                    var reach = Quaternion.Euler(Mathf.Lerp(-55f, -95f, 1f - low), 0f, 0f);
                    ArmL.localRotation = Quaternion.Slerp(armL0, reach * Quaternion.Euler(0f, 0f, -8f), e);
                    ArmR.localRotation = Quaternion.Slerp(armR0, reach * Quaternion.Euler(0f, 0f, 8f), e);
                    ElbowL.localRotation = ElbowR.localRotation = Quaternion.Euler(-30f * e, 0f, 0f);
                    yield return null;
                }
            }
            _anim = null;
        }

        /// <summary>Bola segura pelo goleiro: posição entre as mãos (no mundo).</summary>
        public Vector3 HandsPoint => Upper.position + transform.forward * 0.42f + transform.up * 0.2f;

        void Update()
        {
            if (PoseLocked) return;
            float dt = Time.deltaTime;
            if (ShowroomIdle && !_running && !_kicking)
            {
                TickShowroomIdle(dt);
                return;
            }
            if (_isKeeper && KeeperSet)
            {
                TickKeeperSet(dt);
                return;
            }
            if (_running)
            {
                // corrida (ou caminhada): pernas e braços balançam, joelhos dobram na volta da passada, cotovelos dobrados
                float speed = _walking ? 7f : 13f, swing = _walking ? 26f : 42f;
                _runPhase += dt * speed;
                float s = Mathf.Sin(_runPhase);
                float bendL = Mathf.Max(0f, Mathf.Sin(_runPhase + 0.9f)) * (_walking ? 30f : 70f);
                float bendR = Mathf.Max(0f, -Mathf.Sin(_runPhase + 0.9f)) * (_walking ? 30f : 70f);
                LegL.localRotation = Quaternion.Euler(-s * swing, 0f, 0f);
                KneeL.localRotation = Quaternion.Euler(bendL + 6f, 0f, 0f);
                if (!_kicking)
                {
                    LegR.localRotation = Quaternion.Euler(s * swing, 0f, 0f);
                    KneeR.localRotation = Quaternion.Euler(bendR + 6f, 0f, 0f);
                }
                ArmL.localRotation = Quaternion.Euler(s * swing * 1.05f, 0f, -10f);
                ArmR.localRotation = Quaternion.Euler(-s * swing * 1.05f, 0f, 10f);
                ElbowL.localRotation = ElbowR.localRotation = Quaternion.Euler(_walking ? -25f : -75f, 0f, 0f);
                Upper.localPosition = UpperRest + Vector3.up * (Mathf.Abs(Mathf.Cos(_runPhase)) * (_walking ? 0.025f : 0.05f));
                if (!_kicking) Upper.localRotation = Quaternion.Euler(_walking ? 3f : Dribbling ? 15f : 10f, Mathf.Sin(_runPhase) * 6f, 0f);
                Head.localRotation = Quaternion.Euler(_walking ? 0f : -6f, -Mathf.Sin(_runPhase) * 4f, 0f);
            }
            else if (!_kicking)
            {
                float k = 1f - Mathf.Exp(-12f * dt);
                LegL.localRotation = Quaternion.Slerp(LegL.localRotation, Quaternion.identity, k);
                LegR.localRotation = Quaternion.Slerp(LegR.localRotation, Quaternion.identity, k);
                // parado: peso do corpo alternando de leve entre as pernas, joelhos levemente soltos
                float sway = Mathf.Sin(Time.time * 1.3f + _seed);
                KneeL.localRotation = Quaternion.Slerp(KneeL.localRotation, Quaternion.Euler((_isKeeper ? 25f : 4f) + Mathf.Max(0f, sway) * 5f, 0f, 0f), k);
                KneeR.localRotation = Quaternion.Slerp(KneeR.localRotation, Quaternion.Euler((_isKeeper ? 25f : 4f) + Mathf.Max(0f, -sway) * 5f, 0f, 0f), k);
                var elbowRest = Quaternion.Euler(_isKeeper ? -35f : -12f + sway * 3f, 0f, 0f);
                ElbowL.localRotation = Quaternion.Slerp(ElbowL.localRotation, elbowRest, k);
                ElbowR.localRotation = Quaternion.Slerp(ElbowR.localRotation, elbowRest, k);
                Head.localRotation = Quaternion.Slerp(Head.localRotation, Quaternion.identity, k);
                float breathe = Mathf.Sin(Time.time * 2.2f + _seed);
                if (_isKeeper)
                {
                    // posição de espera: inclinado, braços abertos, balançando de um pé para o outro
                    ArmL.localRotation = Quaternion.Slerp(ArmL.localRotation, KeeperArmL, k);
                    ArmR.localRotation = Quaternion.Slerp(ArmR.localRotation, KeeperArmR, k);
                    Upper.localRotation = Quaternion.Slerp(Upper.localRotation,
                        Quaternion.Euler(14f, 0f, Mathf.Sin(Time.time * 3f + _seed) * 4f), k);
                    Upper.localPosition = UpperRest + Vector3.up * (breathe * 0.012f - 0.03f);
                }
                else
                {
                    ArmL.localRotation = Quaternion.Slerp(ArmL.localRotation, ArmRestL, k);
                    ArmR.localRotation = Quaternion.Slerp(ArmR.localRotation, ArmRestR, k);
                    Upper.localRotation = Quaternion.Slerp(Upper.localRotation, Quaternion.Euler(0f, 0f, sway * 1.5f), k);
                    Upper.localPosition = UpperRest + Vector3.up * (breathe * 0.01f);
                }
            }
        }

        float _shuffle;

        /// <summary>
        /// Goleiro "armado": base larga, joelhos dobrados, tronco à frente, mãos abertas na altura da cintura.
        /// Deslocando-se, dá passadas laterais curtas (sem cruzar as pernas) e quica na ponta dos pés.
        /// </summary>
        void TickKeeperSet(float dt)
        {
            float k = 1f - Mathf.Exp(-12f * dt);
            var local = transform.InverseTransformDirection(_lastVel);
            float lat = Mathf.Clamp(local.x / 3f, -1f, 1f), fwd = Mathf.Clamp(local.z / 3f, -1f, 1f);
            float moving = Mathf.Clamp01(_speed / 2.5f);
            _shuffle += dt * (6f + 8f * moving);
            float step = Mathf.Sin(_shuffle) * moving;
            float bounce = Mathf.Abs(Mathf.Sin(_shuffle)) * (0.02f + 0.03f * moving);
            LegL.localRotation = Quaternion.Slerp(LegL.localRotation, Quaternion.Euler(-fwd * 18f * step, 0f, -9f - 7f * Mathf.Max(0f, step * -Mathf.Sign(lat))), k);
            LegR.localRotation = Quaternion.Slerp(LegR.localRotation, Quaternion.Euler(fwd * 18f * step, 0f, 9f + 7f * Mathf.Max(0f, step * Mathf.Sign(lat))), k);
            KneeL.localRotation = Quaternion.Slerp(KneeL.localRotation, Quaternion.Euler(32f + 8f * Mathf.Max(0f, step), 0f, 0f), k);
            KneeR.localRotation = Quaternion.Slerp(KneeR.localRotation, Quaternion.Euler(32f + 8f * Mathf.Max(0f, -step), 0f, 0f), k);
            Upper.localPosition = UpperRest + Vector3.down * (0.07f - bounce);
            Upper.localRotation = Quaternion.Slerp(Upper.localRotation, Quaternion.Euler(18f, 0f, -lat * 5f), k);
            var armL = Quaternion.Euler(-30f, 0f, -42f);
            var armR = Quaternion.Euler(-30f, 0f, 42f);
            ArmL.localRotation = Quaternion.Slerp(ArmL.localRotation, armL, k);
            ArmR.localRotation = Quaternion.Slerp(ArmR.localRotation, armR, k);
            ElbowL.localRotation = ElbowR.localRotation = Quaternion.Slerp(ElbowL.localRotation, Quaternion.Euler(-45f, 0f, 0f), k);
            Head.localRotation = Quaternion.Slerp(Head.localRotation, Quaternion.Euler(-12f, 0f, 0f), k);
        }

        Vector3 _lastPosForVel, _lastVel;

        void LateUpdate()
        {
            // sombra e anel ficam no gramado, deitados, mesmo no pulo/mergulho
            var p = transform.position;
            if (Time.deltaTime > 1e-5f) _lastVel = Vector3.Lerp(_lastVel, (p - _lastPosForVel) / Time.deltaTime, 0.3f);
            _lastPosForVel = p;
            float h = Mathf.Max(0f, p.y);
            _shadow.SetPositionAndRotation(new Vector3(p.x, 0.012f, p.z), Quaternion.identity);
            float s = Mathf.Lerp(1f, 0.6f, Mathf.Clamp01(h / 1.5f));
            _shadow.localScale = new Vector3(s, 1f, s);
            if (_ringRenderer.enabled)
            {
                _ring.SetPositionAndRotation(new Vector3(p.x, 0.02f, p.z), Quaternion.Euler(0f, Time.time * 60f, 0f));
            }
        }
    }
}
