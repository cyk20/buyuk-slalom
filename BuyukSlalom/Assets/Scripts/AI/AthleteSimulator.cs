using System.Collections.Generic;
using UnityEngine;

namespace BuyukSlalom
{
    [System.Serializable]
    public class Athlete
    {
        public string name;
        public string country;
        [Tooltip("Kazanana ortalama süre farkı (oran, 0.01 = %1)")] public float gap;
        [Tooltip("Manştan manşa sapma (oran)")] public float consistency;
        [Tooltip("Manş başına bitirememe olasılığı")] public float dnfRate;
        [Tooltip("2. manşta farkın değişimi (negatif = 2. manşta daha iyi)")] public float run2Delta;
        [Tooltip("Gerçek kadrodan mı (false = üretilmiş/yer tutucu)")] public bool real;
        public string id;

        public static Athlete FromStrength(BuyukSlalom.Core.AthleteSeasonStrength s) => new Athlete
        {
            id = s.athleteId,
            name = s.name,
            country = s.country,
            gap = s.gap,
            consistency = s.consistency,
            dnfRate = s.dnfRate,
            run2Delta = s.run2Delta,
            real = true
        };
    }

    /// <summary>
    /// AI sporcuların sürelerini istatistiksel olarak üretir.
    /// M1: yer tutucu kadro. M2'de Roster.json'daki gerçek veriden hesaplanan değerler kullanılacak.
    /// </summary>
    public static class AthleteSimulator
    {
        static readonly string[] Countries =
        {
            "AUT", "SUI", "NOR", "ITA", "FRA", "USA", "GER", "SLO", "CRO", "SWE",
            "CAN", "AUT", "SUI", "NOR", "FRA", "ITA", "GBR", "CZE", "FIN", "JPN",
            "POL", "AND", "ARG", "BEL", "BUL", "ESP", "GRE", "SVK", "AUT", "SUI"
        };

        /// <summary>Yer tutucu rakipler: "Rakip 01" ... Güçleri sıraya göre azalır.</summary>
        public static List<Athlete> CreatePlaceholderField(int count, System.Random rng)
        {
            var list = new List<Athlete>(count);
            for (int i = 0; i < count; i++)
            {
                float rank01 = count > 1 ? i / (float)(count - 1) : 0f;
                list.Add(new Athlete
                {
                    name = $"Rakip {i + 1:00}",
                    country = Countries[i % Countries.Length],
                    gap = 0.003f + 0.035f * Mathf.Pow(rank01, 1.3f) + (float)(rng.NextDouble() * 0.003),
                    consistency = 0.004f + (float)(rng.NextDouble() * 0.006),
                    dnfRate = 0.05f + (float)(rng.NextDouble() * 0.07)
                });
            }
            return list;
        }

        /// <summary>Bir manş süresi üretir. DNF ise null döner.</summary>
        public static float? SimulateRun(Athlete a, float winnerTime, System.Random rng, int runIndex = 0)
        {
            float? f = Core.RaceSim.RunFactor(a.gap, a.consistency, a.dnfRate, a.run2Delta, runIndex, rng);
            return f.HasValue ? winnerTime * f.Value : (float?)null;
        }

        public static float Gaussian(System.Random rng) => Core.RaceSim.Gaussian(rng);
    }
}
