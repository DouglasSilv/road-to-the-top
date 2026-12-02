using System;
using System.Collections.Generic;
using RumoAoTopo.Core;
using RumoAoTopo.Data;
using UnityEngine;

namespace RumoAoTopo.CareerSim
{
    public enum PlayerRole { GOL, ZAG, MEI, ATA }

    /// <summary>Jogador fictício gerado. Não é salvo: é recriado a partir da semente (o save guarda só o que muda).</summary>
    [Serializable]
    public sealed class GeneratedPlayer
    {
        public string id;
        public string firstName, lastName, displayName;
        public int age;
        public PlayerRole role;
        public int overall;
        public int potential; // oculto para o jogador; revelado por olheiros
        public int shirtNumber;
    }

    /// <summary>
    /// Gera elencos determinísticos: mesma semente de mundo + mesmo clube = mesmo elenco, em qualquer aparelho.
    /// </summary>
    public static class SquadGenerator
    {
        static readonly (PlayerRole role, int count)[] Template =
        {
            (PlayerRole.GOL, 3), (PlayerRole.ZAG, 8), (PlayerRole.MEI, 7), (PlayerRole.ATA, 5)
        };

        public static List<GeneratedPlayer> Generate(ClubDef club, NameBank names, int worldSeed)
        {
            var rng = new GameRng(StableHash(club.id) ^ worldSeed);
            int baseOvr = Mathf.RoundToInt(Mathf.Lerp(50f, 82f, club.reputation / 100f));
            var squad = new List<GeneratedPlayer>(23);
            var usedNames = new HashSet<string>();
            var usedNumbers = new HashSet<int> { 1, 12, 23 };
            int gkIndex = 0, nextNumber = 2;

            foreach (var (role, count) in Template)
            {
                for (int i = 0; i < count; i++)
                {
                    int age = rng.Range(17, 35);
                    int ovr = Mathf.Clamp(baseOvr + rng.Range(-6, 7) + AgeCurve(age), 38, 92);
                    int growth = Mathf.Max(0, 24 - age) * rng.Range(1, 3);
                    var p = new GeneratedPlayer
                    {
                        id = $"{club.id}_{squad.Count:00}",
                        age = age,
                        role = role,
                        overall = ovr,
                        potential = Mathf.Clamp(ovr + growth, ovr, 95)
                    };
                    PickName(p, names, rng, usedNames);

                    if (role == PlayerRole.GOL) p.shirtNumber = gkIndex == 0 ? 1 : gkIndex == 1 ? 12 : 23;
                    else
                    {
                        while (usedNumbers.Contains(nextNumber)) nextNumber++;
                        p.shirtNumber = nextNumber;
                        usedNumbers.Add(nextNumber);
                    }
                    if (role == PlayerRole.GOL) gkIndex++;
                    squad.Add(p);
                }
            }
            return squad;
        }

        static void PickName(GeneratedPlayer p, NameBank n, GameRng rng, HashSet<string> used)
        {
            for (int attempt = 0; attempt < 12; attempt++)
            {
                p.firstName = n.firstNames[rng.Range(0, n.firstNames.Length)];
                p.lastName = n.lastNames[rng.Range(0, n.lastNames.Length)];
                float roll = rng.Value;
                bool hasNick = n.nicknames != null && n.nicknames.Length > 0;
                if (hasNick && roll < n.nicknameChance) p.displayName = n.nicknames[rng.Range(0, n.nicknames.Length)];
                else if (roll < n.nicknameChance + n.singleNameChance) p.displayName = p.firstName;
                else p.displayName = $"{p.firstName} {p.lastName}";
                if (used.Add(p.displayName)) return;
            }
            p.displayName = $"{p.firstName} {p.lastName} {used.Count}";
            used.Add(p.displayName);
        }

        /// <summary>Pico entre 24 e 30 anos; jovens ainda crescendo, veteranos caindo.</summary>
        static int AgeCurve(int age) => age < 21 ? -(21 - age) * 2 : age > 31 ? -(age - 31) * 2 : 0;

        /// <summary>Hash estável (FNV-1a): string.GetHashCode muda entre plataformas/execuções.</summary>
        public static int StableHash(string s)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char ch in s)
                {
                    h ^= ch;
                    h *= 16777619;
                }
                return (int)h;
            }
        }
    }
}
