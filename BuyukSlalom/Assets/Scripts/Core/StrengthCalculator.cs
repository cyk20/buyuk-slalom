using System;
using System.Collections.Generic;
using System.Linq;

namespace BuyukSlalom.Core
{
    /// <summary>Bir sporcunun bir sezondaki, sonuçlarından hesaplanan güç değerleri.</summary>
    [Serializable]
    public class AthleteSeasonStrength
    {
        public string athleteId, name, country;
        public int birthYear, season;
        /// <summary>Manş kazananına tipik süre farkı (oran, 0.01 = %1). Medyan.</summary>
        public float gap;
        /// <summary>Manştan manşa sapma (oran). Medyan mutlak sapmadan.</summary>
        public float consistency;
        /// <summary>Manş başına bitirememe olasılığı.</summary>
        public float dnfRate;
        /// <summary>2. manştaki farkın 1. manşa göre değişimi. Negatif = 2. manşta daha iyi.</summary>
        public float run2Delta;
        public int runs, races, points;
    }

    /// <summary>
    /// Yarış sonuçlarından güç değerleri hesaplar. Az manşı olan sporcular, tek bir sonuçla aşırı
    /// güçlü veya zayıf görünmesinler diye genel varsayılanlara doğru çekilir (PriorWeight manş kadar ağırlık).
    /// </summary>
    public static class StrengthCalculator
    {
        public const float PriorGap = 0.035f;
        public const float PriorConsistency = 0.008f;
        public const float PriorDnf = 0.10f;
        public const float PriorWeight = 4f;
        public const float MinConsistency = 0.002f;

        static readonly int[] WorldCupPoints =
            { 100, 80, 60, 50, 45, 40, 36, 32, 29, 26, 24, 22, 20, 18, 16, 15, 14, 13, 12, 11, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1 };

        public static int PointsForRank(int rank) => rank >= 1 && rank <= WorldCupPoints.Length ? WorldCupPoints[rank - 1] : 0;

        class Acc
        {
            public readonly List<float> gaps = new List<float>();
            public readonly List<float> deltas = new List<float>();
            public int attempts, fails, races, points;
        }

        public static List<AthleteSeasonStrength> Calculate(RosterFile roster)
        {
            var info = roster.athletes.Where(a => !string.IsNullOrEmpty(a.id)).GroupBy(a => a.id).ToDictionary(g => g.Key, g => g.First());
            var acc = new Dictionary<(string, int), Acc>();
            Acc Get(string id, int season)
            {
                if (!acc.TryGetValue((id, season), out var a)) acc[(id, season)] = a = new Acc();
                return a;
            }

            foreach (var race in roster.races)
            {
                var rows = race.results.Where(r => r.Started).ToList();
                var r1 = rows.Where(r => r.Run1Finished).Select(r => r.run1).ToList();
                var r2 = rows.Where(r => r.Run2Finished).Select(r => r.run2).ToList();
                float w1 = r1.Count > 0 ? r1.Min() : 0f;
                float w2 = r2.Count > 0 ? r2.Min() : 0f;

                var ranked = rows.Where(r => r.Total > 0f).OrderBy(r => r.Total).ToList();
                for (int i = 0; i < ranked.Count; i++)
                {
                    // Eşit sürelerde aynı sıra
                    int rank = i + 1;
                    while (rank > 1 && Math.Abs(ranked[rank - 2].Total - ranked[i].Total) < 0.005f) rank--;
                    Get(ranked[i].athleteId, race.season).points += PointsForRank(rank);
                }

                foreach (var row in rows)
                {
                    var a = Get(row.athleteId, race.season);
                    a.races++;
                    float gap1 = float.NaN;
                    if (row.Run1Failed) { a.attempts++; a.fails++; }
                    else if (row.Run1Finished && w1 > 0f)
                    {
                        a.attempts++;
                        gap1 = row.run1 / w1 - 1f;
                        a.gaps.Add(gap1);
                    }
                    if (row.Run2Failed) { a.attempts++; a.fails++; }
                    else if (row.Run2Finished && w2 > 0f)
                    {
                        a.attempts++;
                        float gap2 = row.run2 / w2 - 1f;
                        a.gaps.Add(gap2);
                        if (!float.IsNaN(gap1)) a.deltas.Add(gap2 - gap1);
                    }
                }
            }

            var result = new List<AthleteSeasonStrength>();
            foreach (var kv in acc)
            {
                var (id, season) = kv.Key;
                var a = kv.Value;
                info.TryGetValue(id, out var rec);
                int n = a.gaps.Count;
                float rawGap = n > 0 ? Median(a.gaps) : PriorGap;
                float rawCons = n >= 3 ? 1.4826f * Median(a.gaps.Select(g => Math.Abs(g - rawGap)).ToList()) : PriorConsistency;
                result.Add(new AthleteSeasonStrength
                {
                    athleteId = id,
                    name = rec?.name ?? id,
                    country = rec?.country ?? "",
                    birthYear = rec?.birthYear ?? 0,
                    season = season,
                    gap = Shrink(rawGap, n, PriorGap),
                    consistency = Math.Max(MinConsistency, Shrink(rawCons, n, PriorConsistency)),
                    dnfRate = (a.fails + PriorWeight * PriorDnf) / (a.attempts + PriorWeight),
                    run2Delta = a.deltas.Count > 0 ? a.deltas.Average() * a.deltas.Count / (a.deltas.Count + PriorWeight) : 0f,
                    runs = n,
                    races = a.races,
                    points = a.points
                });
            }
            return result.OrderBy(s => s.season).ThenByDescending(s => s.points).ThenBy(s => s.gap).ToList();
        }

        /// <summary>Bir sezonun Dünya Kupası kadrosu: puana göre ilk 'count' sporcu (eşitlikte daha küçük fark önde).</summary>
        public static List<AthleteSeasonStrength> SeasonField(List<AthleteSeasonStrength> all, int season, int count) =>
            all.Where(s => s.season == season).OrderByDescending(s => s.points).ThenBy(s => s.gap).Take(count).ToList();

        static float Shrink(float raw, int n, float prior) => (n * raw + PriorWeight * prior) / (n + PriorWeight);

        static float Median(List<float> v)
        {
            if (v.Count == 0) return 0f;
            var s = v.OrderBy(x => x).ToList();
            int m = s.Count / 2;
            return s.Count % 2 == 1 ? s[m] : 0.5f * (s[m - 1] + s[m]);
        }
    }
}
