using System;
using UnityEngine;

namespace RumoAoTopo.Data
{
    /// <summary>Atributos usados pelo momento de jogo. A carreira completa terá o conjunto por posição.</summary>
    [Serializable]
    public sealed class PlayerAttributes
    {
        [Range(1, 99)] public int finishing = 62;
        [Range(1, 99)] public int passing = 60;
        [Range(1, 99)] public int shotPower = 64;
        [Range(1, 99)] public int composure = 55;
        /// <summary>Drible: chance de a IA tentar e acertar dribles quando você conduz (saves antigos começam em 58).</summary>
        [Range(1, 99)] public int dribbling = 58;

        public PlayerAttributes Clone() => (PlayerAttributes)MemberwiseClone();
    }

    public enum KitPattern { Solid, Stripes, Hoops, Halves, Sash, Band }

    /// <summary>Uniforme em tempo de execução. Nos dados (JSON) as cores vêm em hex.</summary>
    [Serializable]
    public sealed class KitDef
    {
        public string id;
        public Color primary = Color.white, secondary = Color.white, shorts = Color.white, socks = Color.white;
        public KitPattern pattern;

        public static KitDef FromHex(string id, string primary, string secondary, string shorts, string socks, KitPattern pattern)
        {
            return new KitDef
            {
                id = id,
                primary = Hex(primary), secondary = Hex(secondary), shorts = Hex(shorts), socks = Hex(socks),
                pattern = pattern
            };
        }

        static Color Hex(string h) => ColorUtility.TryParseHtmlString(h, out var c) ? c : Color.magenta;

        /// <summary>Uniforme reserva: inverte primária/secundária; se ainda conflitar, usa branco ou escuro.</summary>
        public KitDef Alternate(KitDef against)
        {
            var alt = new KitDef { id = id + "_alt", primary = secondary, secondary = primary, shorts = secondary, socks = secondary, pattern = pattern };
            if (Clashes(alt.primary, against.primary))
            {
                bool light = (against.primary.r + against.primary.g + against.primary.b) / 3f > 0.5f;
                var c = light ? new Color(0.12f, 0.13f, 0.18f) : Color.white;
                alt = new KitDef { id = id + (light ? "_dark" : "_white"), primary = c, secondary = primary, shorts = c, socks = c, pattern = KitPattern.Solid };
            }
            return alt;
        }

        /// <summary>
        /// Uniforme 2 (reserva) do clube: camisa clara com detalhes na cor do clube, ou escura se a principal já for clara.
        /// </summary>
        public KitDef SecondKit()
        {
            bool light = (primary.r + primary.g + primary.b) / 3f > 0.6f;
            var body = light ? new Color(0.1f, 0.12f, 0.2f) : new Color(0.97f, 0.97f, 0.98f);
            var accent = light ? (Clashes(secondary, body) ? primary : secondary) : primary;
            return new KitDef
            {
                id = id + "_2", primary = body, secondary = accent, shorts = body, socks = accent,
                pattern = pattern == KitPattern.Solid ? KitPattern.Band : KitPattern.Sash
            };
        }

        public static bool Clashes(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.45f;
    }

    /// <summary>Clubes fictícios só do protótipo.</summary>
    public static class PrototypeKits
    {
        public static readonly KitDef Home = KitDef.FromHex("vila_serrana", "#1B8A4C", "#F2F2F2", "#F2F2F2", "#1B8A4C", KitPattern.Stripes);
        public static readonly KitDef Away = KitDef.FromHex("porto_real", "#B81C22", "#1A1A1A", "#1A1A1A", "#B81C22", KitPattern.Hoops);
        public static readonly KitDef AwayKeeper = KitDef.FromHex("porto_real_gk", "#C6DB2A", "#202020", "#202020", "#C6DB2A", KitPattern.Solid);
    }

    public enum CelebrationId { DeslizeJoelhos, SaltoGiratorio, Zen }
    public enum UnlockKind { Free, Milestone, Premium }

    /// <summary>Comemorações com nomes genéricos (sem citar jogadores ou marcas).</summary>
    public sealed class CelebrationDef
    {
        public CelebrationId id;
        public string displayName;
        public UnlockKind unlock;
        public string unlockText;

        public static readonly CelebrationDef[] All =
        {
            new CelebrationDef { id = CelebrationId.DeslizeJoelhos, displayName = "Deslize de Joelhos", unlock = UnlockKind.Free, unlockText = "Grátis" },
            new CelebrationDef { id = CelebrationId.SaltoGiratorio, displayName = "Salto Giratório", unlock = UnlockKind.Milestone, unlockText = "Marco: 10 gols" },
            new CelebrationDef { id = CelebrationId.Zen, displayName = "Zen", unlock = UnlockKind.Premium, unlockText = "Premium" },
        };
    }
}

namespace RumoAoTopo.Data
{
    /// <summary>Jeito de bater pênalti/falta (só visual: não muda a chance de gol, para não ser "pagar para ganhar").</summary>
    public enum SetPieceStyle { Direto, Paradinha, CorridaLonga, Passinhos }

    /// <summary>Visual e estilo do seu jogador, escolhidos no Vestiário (salvos com a carreira).</summary>
    [Serializable]
    public sealed class PlayerStyle
    {
        public static readonly Color[] Skins =
        {
            new Color(0.98f, 0.84f, 0.73f), new Color(0.93f, 0.74f, 0.6f), new Color(0.82f, 0.6f, 0.44f),
            new Color(0.66f, 0.45f, 0.3f), new Color(0.45f, 0.3f, 0.2f), new Color(0.3f, 0.2f, 0.13f)
        };
        public static readonly Color[] HairColors =
        {
            new Color(0.1f, 0.07f, 0.05f), new Color(0.32f, 0.19f, 0.08f), new Color(0.6f, 0.38f, 0.16f),
            new Color(0.9f, 0.75f, 0.38f), new Color(0.85f, 0.32f, 0.12f), new Color(0.92f, 0.92f, 0.95f),
            new Color(0.2f, 0.5f, 1f), new Color(0.95f, 0.3f, 0.65f)
        };
        public static readonly Color[] BootColors =
        {
            new Color(1f, 0.85f, 0.1f), new Color(0.1f, 0.1f, 0.12f), new Color(0.97f, 0.97f, 1f),
            new Color(0.2f, 0.6f, 1f), new Color(1f, 0.35f, 0.2f), new Color(0.7f, 1f, 0.25f), new Color(1f, 0.35f, 0.7f)
        };
        public static readonly string[] SetPieceNames = { "Direto", "Paradinha", "Corrida longa", "Passinhos" };
        public const int HairStyleCount = 9, EyeCount = 4, BrowCount = 3, MouthCount = 3;

        public int skin = 1, hairStyle, hairColor, eyes, brows, mouth = 1, boots;
        public bool beard;
        public CelebrationId celebration = CelebrationId.DeslizeJoelhos;
        public SetPieceStyle penalty = SetPieceStyle.Direto;
        public SetPieceStyle freeKick = SetPieceStyle.Direto;

        public PlayerStyle Clone() => (PlayerStyle)MemberwiseClone();

        public Color SkinColor => Skins[Mathf.Clamp(skin, 0, Skins.Length - 1)];
        public Color HairColor => HairColors[Mathf.Clamp(hairColor, 0, HairColors.Length - 1)];
        public Color BootColor => BootColors[Mathf.Clamp(boots, 0, BootColors.Length - 1)];
    }
}
