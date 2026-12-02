using System;

namespace RumoAoTopo.Data
{
    // Esquema dos dados de ligas/clubes. Ver docs/ARQUITETURA.md e docs/DADOS.md.
    // Tudo é editável em JSON (um arquivo por país); uniformes e escudos são gerados a partir destes campos.

    /// <summary>Resources/RumoAoTopo/Data/Leagues/index.json: ordem dos países no jogo.</summary>
    [Serializable]
    public sealed class CountryIndex
    {
        public string[] countries;
    }

    /// <summary>Um arquivo por país: Resources/RumoAoTopo/Data/Leagues/&lt;id&gt;.json</summary>
    [Serializable]
    public sealed class CountryPack
    {
        public int version;
        public CountryDef country;
        public ClubDef[] clubs;
    }

    [Serializable]
    public sealed class CountryDef
    {
        public string id;            // "br"
        public string displayName;   // "Brasil"
        public string nameBankId;    // "br" -> Resources/RumoAoTopo/Data/Names/br.json
        public LeagueDef[] leagues;
    }

    [Serializable]
    public sealed class LeagueDef
    {
        public string id;            // "br_1"
        public string displayName;   // nome paródia, editável
        public int tier;             // 1 = elite
        public int promotionSlots;
        public int relegationSlots;
        public int reputation;       // 1..100, define salários/propostas
        public string[] clubIds;
    }

    [Serializable]
    public sealed class ClubDef
    {
        public string id;
        public string name;          // nome exibido (cidade/região + apelido original)
        public string city;
        public string shortName;     // 3 letras, único no país
        public int reputation;       // 1..100
        public int budget;           // moeda do jogo
        public string primary, secondary, shorts, socks; // cores hex "#RRGGBB"
        public string pattern;       // solid | stripes | hoops | halves | sash | band
        public CrestDef crest;
        public string stadiumName;

        public KitPattern Pattern => Enum.TryParse(pattern, true, out KitPattern p) ? p : KitPattern.Solid;
        public KitDef ToKit() => KitDef.FromHex(id, primary, secondary, shorts, socks, Pattern);
    }

    [Serializable]
    public sealed class CrestDef
    {
        public string shape;         // shield | circle | diamond | roundsquare | pennant
        public string symbol;        // star | ball | chevron | mountain | crown | wave | none
        public int seed;             // reservado para variações procedurais
    }

    /// <summary>Resources/RumoAoTopo/Data/Names/&lt;id&gt;.json</summary>
    [Serializable]
    public sealed class NameBank
    {
        public string id;
        public string[] firstNames;
        public string[] lastNames;
        public string[] nicknames;
        public float nicknameChance = 0.12f;   // "Juninho", "Alemão"...
        public float singleNameChance = 0.35f; // só o primeiro nome na camisa (comum no Brasil)
    }
}
