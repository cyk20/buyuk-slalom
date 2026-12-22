using System;
using System.Collections.Generic;

namespace BuyukSlalom.Core.Career
{
    /// <summary>
    /// Kurgusal alt lig sporcularını üretir ve sezonlar arasında geliştirir/yaşlandırır.
    /// Aynı seed ile her zaman aynı sporcular üretilir.
    /// Güç değerleri (gap) Dünya Kupası kazananı seviyesine göre orandır; alt ligler daha geniş farklarla başlar.
    /// </summary>
    public static class AthleteFactory
    {
        static readonly string[] Countries =
        {
            "AUT", "SUI", "NOR", "ITA", "FRA", "USA", "GER", "SLO", "CRO", "SWE", "CAN", "GBR",
            "CZE", "FIN", "JPN", "POL", "AND", "ARG", "ESP", "SVK", "BUL", "TUR", "NZL", "CHI"
        };

        static readonly string[] FirstNames =
        {
            "Aren", "Bastien", "Corin", "Davor", "Elias", "Fabio", "Gaspard", "Henrik", "Ilan", "Jarno",
            "Kasimir", "Leandro", "Matej", "Niklas", "Oskar", "Pirmin", "Quentin", "Rasmus", "Sandro", "Tobias",
            "Ulrich", "Valentin", "Wendel", "Yannick", "Zeno", "Anselm", "Brecht", "Cyprien", "Dario", "Emre",
            "Florin", "Goran", "Hugo", "Ivo", "Jonas", "Kerem", "Linus", "Marek", "Noe", "Odin"
        };

        static readonly string[] LastNames =
        {
            "Altmann", "Berrin", "Castellar", "Dovrek", "Eberli", "Falkner", "Grimstad", "Hollander", "Ivarsen", "Jerabek",
            "Kastner", "Lindqvist", "Morandi", "Novacek", "Oberholz", "Pellanda", "Quarteroni", "Rautio", "Steinlin", "Tavernier",
            "Uhlmann", "Varga", "Wieland", "Ylvisaker", "Zanoni", "Arbeloa", "Brunner", "Cervik", "Dalsgaard", "Eggert",
            "Forsgren", "Gasparini", "Heinzer", "Iselin", "Jovanovic", "Kollmann", "Lunardi", "Mattsson", "Nordahl", "Orsatti"
        };

        /// <summary>Lige göre başlangıç güç aralığı (gap, oran).</summary>
        public static (float min, float max) GapBand(LeagueTier tier) => tier switch
        {
            LeagueTier.Bolgesel => (0.07f, 0.16f),
            LeagueTier.KitaKupasi => (0.035f, 0.08f),
            _ => (0.01f, 0.04f)
        };

        public static List<GeneratedAthlete> CreatePopulation(int seed, int season, int perTier)
        {
            var rng = new Random(seed);
            var list = new List<GeneratedAthlete>();
            int n = 0;
            foreach (var tier in new[] { LeagueTier.Bolgesel, LeagueTier.KitaKupasi })
                for (int i = 0; i < perTier; i++)
                    list.Add(Create(rng, tier, season, $"gen-{seed}-{n++}", tier == LeagueTier.Bolgesel ? 16 : 19, tier == LeagueTier.Bolgesel ? 24 : 29));
            return list;
        }

        public static GeneratedAthlete Create(Random rng, LeagueTier tier, int season, string id, int minAge, int maxAge)
        {
            var (lo, hi) = GapBand(tier);
            int age = rng.Next(minAge, maxAge + 1);
            return new GeneratedAthlete
            {
                id = id,
                name = $"{FirstNames[rng.Next(FirstNames.Length)]} {LastNames[rng.Next(LastNames.Length)]}",
                country = Countries[rng.Next(Countries.Length)],
                birthYear = season - age,
                tier = tier,
                gap = Lerp(lo, hi, (float)rng.NextDouble()),
                consistency = 0.006f + (float)rng.NextDouble() * 0.008f,
                dnfRate = 0.06f + (float)rng.NextDouble() * 0.08f,
                run2Delta = ((float)rng.NextDouble() * 2f - 1f) * 0.004f
            };
        }

        /// <summary>Yaşa bağlı sezonluk değişim (gap'e eklenir; negatif = gelişme). Rastgelelik rng ile.</summary>
        public static float AgeDevelopment(int age, Random rng)
        {
            double u = rng.NextDouble();
            if (age <= 20) return -(float)(0.008 + u * 0.012);
            if (age <= 24) return -(float)(0.003 + u * 0.007);
            if (age <= 29) return (float)((u * 2 - 1) * 0.003);
            if (age <= 33) return (float)(u * 0.006);
            return (float)(0.004 + u * 0.008);
        }

        /// <summary>Rastgelelik olmadan ortalama yaş etkisi (gerçek sporcuların veri sonrası yılları için).</summary>
        public static float ExpectedAgeDevelopment(int age)
        {
            if (age <= 20) return -0.014f;
            if (age <= 24) return -0.0065f;
            if (age <= 29) return 0f;
            if (age <= 33) return 0.003f;
            return 0.008f;
        }

        public static void DevelopOneSeason(GeneratedAthlete a, int newSeason, Random rng)
        {
            int age = newSeason - a.birthYear;
            a.gap = Math.Max(0.002f, a.gap + AgeDevelopment(age, rng));
            if (age <= 28) a.consistency = Math.Max(0.003f, a.consistency - 0.0004f);
        }

        public static bool ShouldRetire(GeneratedAthlete a, int season, Random rng)
        {
            int age = season - a.birthYear;
            return age >= 38 || (age >= 34 && rng.NextDouble() < 0.3);
        }

        static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}
