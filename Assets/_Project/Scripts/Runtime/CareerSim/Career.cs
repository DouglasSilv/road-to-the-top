using System;
using System.IO;
using RumoAoTopo.Data;
using RumoAoTopo.MatchFlow;
using UnityEngine;

namespace RumoAoTopo.CareerSim
{
    /// <summary>Estado salvo da carreira (versão mínima para o protótipo). Offline-first: JSON local.</summary>
    [Serializable]
    public sealed class CareerState
    {
        public int version = 1;
        public string playerName = "Novo Talento";
        public int age = 16;
        public string position = "ATA";
        public PlayerAttributes attributes = new PlayerAttributes();
        public int hiddenPotential = 84; // revelado por olheiros na Fase 1
        public float morale = 60f;
        public float coachTrust = 40f;
        public int marketValue = 25000;
        public int finishingXp, passingXp;
        public int matchesPlayed, goals, assists;
        public float averageRating;

        /// <summary>Visual, comemoração e jeito de bater (Vestiário). Sobrevive a uma nova carreira.</summary>
        public PlayerStyle style = new PlayerStyle();

        // ---- Treino diário e olheiros (MVP) ----
        public int trainingCharges = 3;
        public long trainingStampTicks;
        public int scoutLevel;
        public int scoutAdSeason;
        public float bestRating;
        /// <summary>Últimas 5 notas (forma recente, mostrada na tela inicial).</summary>
        public System.Collections.Generic.List<float> recentRatings = new System.Collections.Generic.List<float>();

        // ---- Modo carreira (null/vazio no jogo rápido do protótipo) ----
        public string countryId;          // país onde a carreira começou (liga inicial)
        public string nationality = "br"; // nacionalidade (seleção), escolhida à parte
        public string profile;            // PlayerProfile
        public CareerWorld world;
        public int seasonApps, seasonGoals, seasonAssists;
        public float seasonRatingSum;

        public bool HasCareer => world != null && !string.IsNullOrEmpty(world.clubId);
        public float SeasonAverage => seasonApps > 0 ? seasonRatingSum / seasonApps : 0f;
        public int Overall => (attributes.finishing + attributes.passing + attributes.shotPower + attributes.composure) / 4;
    }

    public sealed class CareerDelta
    {
        public float rating, morale, coachTrust;
        public int oldValue, newValue;
        public int oldFinishing, newFinishing, finishingXpGain;
        public int oldPassing, newPassing, passingXpGain;
    }

    /// <summary>Aplica o relatório da partida à carreira. É a ÚNICA ponte partida -> carreira.</summary>
    public static class CareerService
    {
        public static CareerDelta ApplyMatch(CareerState c, MatchReport r)
        {
            var d = new CareerDelta
            {
                rating = r.rating,
                oldValue = c.marketValue,
                oldFinishing = c.attributes.finishing,
                oldPassing = c.attributes.passing
            };

            c.recentRatings.Add(r.rating);
            if (r.rating > c.bestRating) c.bestRating = r.rating;
            while (c.recentRatings.Count > 5) c.recentRatings.RemoveAt(0);

            d.morale = Mathf.Clamp((r.rating - 6f) * 5f + (r.Won ? 2f : r.Lost ? -2f : 0f), -15f, 15f);
            c.morale = Mathf.Clamp(c.morale + d.morale, 0f, 100f);

            d.coachTrust = Mathf.Clamp((r.rating - 6.5f) * 4f, -10f, 10f);
            c.coachTrust = Mathf.Clamp(c.coachTrust + d.coachTrust, 0f, 100f);

            float factor = 1f + (r.rating - 6f) * 0.03f;
            c.marketValue = Mathf.Max(5000, Mathf.RoundToInt(c.marketValue * factor / 500f) * 500);

            d.finishingXpGain = r.shots * 4 + r.heroGoals * 12;
            d.passingXpGain = r.passesCompleted * 4 + r.heroAssists * 10;
            c.finishingXp += d.finishingXpGain;
            c.passingXp += d.passingXpGain;
            LevelUp(ref c.attributes.finishing, ref c.finishingXp, c.hiddenPotential);
            LevelUp(ref c.attributes.passing, ref c.passingXp, c.hiddenPotential);

            c.matchesPlayed++;
            c.goals += r.heroGoals;
            c.assists += r.heroAssists;
            c.averageRating += (r.rating - c.averageRating) / c.matchesPlayed;

            d.newValue = c.marketValue;
            d.newFinishing = c.attributes.finishing;
            d.newPassing = c.attributes.passing;
            return d;
        }

        static void LevelUp(ref int attribute, ref int xp, int potential)
        {
            int cost = 60 + attribute;
            while (xp >= cost && attribute < potential)
            {
                xp -= cost;
                attribute++;
                cost = 60 + attribute;
            }
            if (attribute >= potential) xp = Math.Min(xp, cost);
        }
    }

    public static class CareerRepository
    {
        public static string FilePath => Path.Combine(Application.persistentDataPath, "career_v1.json");

        public static CareerState Load()
        {
            try
            {
                if (File.Exists(FilePath))
                    return JsonUtility.FromJson<CareerState>(File.ReadAllText(FilePath)) ?? new CareerState();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Career] Falha ao carregar save, começando novo: {e.Message}");
            }
            return new CareerState();
        }

        public static void Save(CareerState c)
        {
            try
            {
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(c));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Career] Falha ao salvar: {e.Message}");
            }
        }
    }
}
