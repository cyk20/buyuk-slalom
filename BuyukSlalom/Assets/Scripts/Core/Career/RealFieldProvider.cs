using System.Collections.Generic;
using System.Linq;

namespace BuyukSlalom.Core.Career
{
    public interface IRealFieldProvider
    {
        /// <summary>Sezonun gerçek Dünya Kupası kadrosu. Veri yoksa boş liste.</summary>
        List<RivalSpec> FieldFor(int season, int count);
    }

    /// <summary>
    /// Roster'dan hesaplanan güç değerlerinden sezon kadrosu üretir.
    /// Verinin bittiği sezondan sonrası için sporcuları yaşlarına göre ortalama gelişim/düşüşle ilerletir
    /// ve 37 yaşına gelenleri kadrodan çıkarır.
    /// </summary>
    public class RealFieldProvider : IRealFieldProvider
    {
        readonly List<AthleteSeasonStrength> strengths;
        readonly HashSet<int> seasons;

        public RealFieldProvider(List<AthleteSeasonStrength> strengths)
        {
            this.strengths = strengths ?? new List<AthleteSeasonStrength>();
            seasons = new HashSet<int>(this.strengths.Select(s => s.season));
        }

        public bool HasData => seasons.Count > 0;
        public int FirstSeason => HasData ? seasons.Min() : 0;
        public int LastSeason => HasData ? seasons.Max() : 0;

        public List<RivalSpec> FieldFor(int season, int count)
        {
            if (!HasData) return new List<RivalSpec>();
            if (seasons.Contains(season))
                return StrengthCalculator.SeasonField(strengths, season, count).Select(ToSpec).ToList();

            // Veri olmayan sezon: en yakın önceki sezonun kadrosundan (yoksa ilk sezondan) yaşa göre tahmin.
            int baseSeason = seasons.Where(s => s < season).DefaultIfEmpty(FirstSeason).Max();
            var basis = StrengthCalculator.SeasonField(strengths, baseSeason, count + 20);
            var projected = new List<RivalSpec>();
            foreach (var s in basis)
            {
                var spec = ToSpec(s);
                if (season > baseSeason && s.birthYear > 0)
                {
                    for (int y = baseSeason + 1; y <= season; y++)
                        spec.gap += AthleteFactory.ExpectedAgeDevelopment(y - s.birthYear);
                    spec.gap = System.Math.Max(0.002f, spec.gap);
                    if (season - s.birthYear >= 37) continue;
                }
                projected.Add(spec);
            }
            return projected.OrderBy(r => r.gap).Take(count).ToList();
        }

        static RivalSpec ToSpec(AthleteSeasonStrength s) => new RivalSpec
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
}
