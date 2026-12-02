using System.Collections.Generic;
using UnityEngine;

namespace RumoAoTopo.Data
{
    /// <summary>Carrega (com cache) os dados estáticos de países, ligas, clubes e nomes, e valida a consistência.</summary>
    public static class WorldRepository
    {
        const string Root = "RumoAoTopo/Data/";
        static readonly Dictionary<string, CountryPack> Countries = new Dictionary<string, CountryPack>();
        static readonly Dictionary<string, NameBank> Names = new Dictionary<string, NameBank>();

        static string[] _countryIds;

        /// <summary>Ids dos países na ordem do índice (br, en, es...).</summary>
        public static string[] CountryIds()
        {
            if (_countryIds != null) return _countryIds;
            var idx = Load<CountryIndex>(Root + "Leagues/index");
            _countryIds = idx?.countries ?? new[] { "br" };
            return _countryIds;
        }

        public static CountryPack LoadCountry(string id)
        {
            if (Countries.TryGetValue(id, out var cached)) return cached;
            var pack = Load<CountryPack>(Root + "Leagues/" + id);
            if (pack != null) Countries[id] = pack;
            return pack;
        }

        public static NameBank LoadNames(string id)
        {
            if (Names.TryGetValue(id, out var cached)) return cached;
            var bank = Load<NameBank>(Root + "Names/" + id);
            if (bank != null) Names[id] = bank;
            return bank;
        }

        static T Load<T>(string path) where T : class
        {
            var ta = Resources.Load<TextAsset>(path);
            if (ta == null)
            {
                Debug.LogError($"[WorldRepository] Arquivo não encontrado: Resources/{path}.json");
                return null;
            }
            return JsonUtility.FromJson<T>(ta.text);
        }

        public static ClubDef FindClub(CountryPack pack, string clubId)
        {
            foreach (var c in pack.clubs)
                if (c.id == clubId) return c;
            return null;
        }

        /// <summary>Lista de problemas encontrados nos dados (vazia = tudo certo).</summary>
        public static List<string> Validate(CountryPack pack, NameBank names)
        {
            var errors = new List<string>();
            if (pack == null || pack.country == null || pack.clubs == null)
            {
                errors.Add("Pacote do país vazio ou mal formatado.");
                return errors;
            }

            var ids = new HashSet<string>();
            var shorts = new HashSet<string>();
            foreach (var c in pack.clubs)
            {
                if (string.IsNullOrEmpty(c.id) || !ids.Add(c.id)) errors.Add($"Id de clube vazio ou repetido: '{c.id}'");
                if (string.IsNullOrEmpty(c.name)) errors.Add($"{c.id}: sem nome");
                if (c.shortName == null || c.shortName.Length != 3 || !shorts.Add(c.shortName))
                    errors.Add($"{c.id}: sigla inválida ou repetida '{c.shortName}'");
                if (c.reputation < 1 || c.reputation > 100) errors.Add($"{c.id}: reputação fora de 1..100");
                foreach (var hex in new[] { c.primary, c.secondary, c.shorts, c.socks })
                    if (!ColorUtility.TryParseHtmlString(hex, out _)) errors.Add($"{c.id}: cor inválida '{hex}'");
                if (c.crest == null) errors.Add($"{c.id}: sem escudo");
            }

            var used = new HashSet<string>();
            foreach (var l in pack.country.leagues)
            {
                if (l.clubIds == null || l.clubIds.Length < 2) { errors.Add($"Liga {l.id} sem clubes"); continue; }
                if (l.clubIds.Length % 2 != 0) errors.Add($"Liga {l.id}: número ímpar de clubes ({l.clubIds.Length})");
                foreach (var cid in l.clubIds)
                {
                    if (!ids.Contains(cid)) errors.Add($"Liga {l.id}: clube inexistente '{cid}'");
                    if (!used.Add(cid)) errors.Add($"Clube '{cid}' aparece em mais de uma liga");
                }
            }
            foreach (var id in ids)
                if (!used.Contains(id)) errors.Add($"Clube '{id}' não está em nenhuma liga");

            if (names == null || names.firstNames == null || names.firstNames.Length < 20 || names.lastNames == null || names.lastNames.Length < 20)
                errors.Add("Banco de nomes ausente ou pequeno demais (mínimo de 20 nomes e 20 sobrenomes).");

            return errors;
        }
    }
}
