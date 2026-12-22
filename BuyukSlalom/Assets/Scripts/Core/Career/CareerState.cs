using System;
using System.Collections.Generic;
using System.Linq;

namespace BuyukSlalom.Core.Career
{
    /// <summary>Sezon sonu özeti.</summary>
    public class SeasonSummary
    {
        public int season;
        public LeagueTier tier;
        public int rank;
        public int points;
        public bool promoted;
        public LeagueTier nextTier;
        public List<StandingEntry> finalStandings;
        public List<string> promotedGenerated = new List<string>();
        /// <summary>Sezonun sponsor anlaşmaları, sonuçlarıyla.</summary>
        public List<SponsorContract> sponsors = new List<SponsorContract>();
        /// <summary>Şampiyonlukla açılan dolap eşyalarının kimlikleri.</summary>
        public List<string> unlocked = new List<string>();
    }

    /// <summary>
    /// Kariyerin tüm durumu (kayıt dosyası olarak JSON'a yazılır) ve kuralları.
    /// Akış: StartNew → (BuildField → oyuncu yarışır → RecordRace) × takvim → EndSeason → ...
    /// </summary>
    [Serializable]
    public class CareerState
    {
        public const string PlayerId = "player";

        public int version = 2;
        public int seed;
        public PlayerProfile player = new PlayerProfile();
        public PlayerProgress progress = new PlayerProgress();
        public RaceReport lastRace = new RaceReport();
        public CareerSettings settings = new CareerSettings();
        public int season;
        public LeagueTier tier;
        public int raceIndex;
        public List<RaceEvent> calendar = new List<RaceEvent>();
        public List<StandingEntry> standings = new List<StandingEntry>();
        public List<GeneratedAthlete> generated = new List<GeneratedAthlete>();
        public List<SeasonRecord> history = new List<SeasonRecord>();
        public int nextGeneratedId;
        /// <summary>0 Kolay, 1 Normal, 2 Zor, 3 Gerçekçi</summary>
        public int difficulty = 1;

        public bool SeasonFinished => raceIndex >= calendar.Count;
        public RaceEvent CurrentRace => SeasonFinished ? null : calendar[raceIndex];
        public int PlayerAge => season - player.BirthYear;

        public static CareerState StartNew(PlayerProfile profile, int seed, CareerSettings settings = null)
        {
            var s = new CareerState
            {
                seed = seed,
                player = profile,
                settings = settings ?? new CareerSettings(),
                season = profile.startSeason,
                tier = LeagueTier.Bolgesel
            };
            s.generated = AthleteFactory.CreatePopulation(seed, s.season, s.settings.lowerTierFieldSize);
            s.nextGeneratedId = s.generated.Count;
            s.BeginSeason();
            return s;
        }

        void BeginSeason()
        {
            raceIndex = 0;
            standings = new List<StandingEntry>();
            calendar = new List<RaceEvent>();
            int n = settings.RacesFor(tier);
            string prefix = tier switch
            {
                LeagueTier.Bolgesel => "Bölgesel Yarış",
                LeagueTier.KitaKupasi => "Kıta Kupası",
                _ => "Dünya Kupası"
            };
            for (int i = 0; i < n; i++)
                calendar.Add(new RaceEvent { trackId = settings.TrackFor(tier, i), name = $"{prefix} {i + 1}" });
            lastRace = new RaceReport();
            progress.offers = SponsorFactory.CreateOffers(tier, n, Rng(4242));
        }

        /// <summary>Kayıt yüklendikten sonra: önceki sürümlerde olmayan alanları tamamlar.</summary>
        public void Repair()
        {
            progress ??= new PlayerProgress();
            lastRace ??= new RaceReport();
            progress.Repair();
            if (version < 2)
            {
                version = 2;
                if (!SeasonFinished) progress.offers = SponsorFactory.CreateOffers(tier, calendar.Count, Rng(4242));
            }
        }

        Random Rng(int salt) => new Random(unchecked(seed * 486187739 + season * 7919 + raceIndex * 131 + salt));

        /// <summary>Oyuncunun ligindeki sıradaki yarışın rakipleri (oyuncu hariç).</summary>
        public List<RivalSpec> BuildField(IRealFieldProvider real) => FieldForTier(tier, real);

        List<RivalSpec> FieldForTier(LeagueTier t, IRealFieldProvider real)
        {
            var list = new List<RivalSpec>();
            if (t == LeagueTier.DunyaKupasi && real != null)
                list.AddRange(real.FieldFor(season, settings.worldCupFieldSize));
            list.AddRange(generated.Where(g => g.tier == t).Select(g => new RivalSpec
            {
                id = g.id, name = g.name, country = g.country,
                gap = g.gap, consistency = g.consistency, dnfRate = g.dnfRate, run2Delta = g.run2Delta, real = false
            }));
            return list;
        }

        /// <summary>
        /// Oyuncunun ligindeki bir yarışın sonucunu puan tablosuna işler, deneyim ve sponsor hedeflerini günceller,
        /// takvimde ilerler. misses: oyuncunun iki manşta kaçırdığı kapı sayısı; missedCut: 1. manşı bitirdi ama ilk
        /// 30'a giremediği için 2. manşa kalamadı (derecesi yok, sponsorlar için bitirilmemiş yarış sayılır).
        /// </summary>
        public RaceReport RecordRace(List<RaceResultEntry> results, int misses = 0, bool missedCut = false)
        {
            ApplyResults(standings, results);
            int rank = -1;
            foreach (var r in results)
                if (r.isPlayer && r.total > 0f) rank = 1 + results.Count(o => !o.isPlayer && o.total > 0f && o.total < r.total);

            var report = new RaceReport { trackId = SeasonFinished ? "" : CurrentRace.trackId, rank = rank, racePoints = StrengthCalculator.PointsForRank(rank) };
            report.xp = PlayerProgress.XpForRace(rank, misses, tier);
            report.skillPoints = progress.AddXp(report.xp);
            foreach (var c in progress.ApplyRace(rank, misses))
            {
                report.sponsorMoney += c.reward;
                report.sponsorsDone.Add(c.brand);
            }
            if (missedCut && rank < 0) report.rank = -2;
            if (!SeasonFinished) CurrentRace.playerRank = report.rank;
            lastRace = report;
            raceIndex++;
            return report;
        }

        static void ApplyResults(List<StandingEntry> table, List<RaceResultEntry> results)
        {
            var finishers = results.Where(r => r.total > 0f).OrderBy(r => r.total).ToList();
            foreach (var r in results)
            {
                var e = table.FirstOrDefault(x => x.id == r.id);
                if (e == null)
                {
                    e = new StandingEntry { id = r.id, name = r.name, country = r.country, isPlayer = r.isPlayer };
                    table.Add(e);
                }
                e.races++;
                int rank = finishers.FindIndex(f => f.id == r.id) + 1;
                if (rank <= 0) continue;
                e.points += StrengthCalculator.PointsForRank(rank);
                if (rank == 1) e.wins++;
                if (rank <= 3) e.podiums++;
            }
        }

        public List<StandingEntry> SortedStandings() => Sort(standings);

        static List<StandingEntry> Sort(List<StandingEntry> t) =>
            t.OrderByDescending(e => e.points).ThenByDescending(e => e.wins).ThenByDescending(e => e.podiums).ThenBy(e => e.name).ToList();

        /// <summary>
        /// Sezonu kapatır: oyuncunun sıralaması ve yükselmesi, diğer liglerin arka planda simülasyonu,
        /// üretilmiş sporcuların yükselme/düşmesi, gelişim, emeklilik ve yeni sezona geçiş.
        /// </summary>
        public SeasonSummary EndSeason(IRealFieldProvider real)
        {
            var table = SortedStandings();
            int rank = table.FindIndex(e => e.isPlayer) + 1;
            var me = rank > 0 ? table[rank - 1] : new StandingEntry();
            var summary = new SeasonSummary
            {
                season = season, tier = tier, rank = rank, points = me.points, finalStandings = table,
                promoted = tier < LeagueTier.DunyaKupasi && rank > 0 && rank <= settings.promotionPlaces
            };
            summary.nextTier = summary.promoted ? tier + 1 : tier;
            summary.sponsors = progress.CloseSeason(rank);
            if (rank == 1)
            {
                foreach (var id in tier == LeagueTier.DunyaKupasi
                             ? new[] { CosmeticCatalog.ChampionHelmet, CosmeticCatalog.WorldChampionSuit }
                             : new[] { CosmeticCatalog.ChampionHelmet })
                    if (!progress.Owns(id)) { progress.Unlock(id); summary.unlocked.Add(id); }
            }
            history.Add(new SeasonRecord { season = season, tier = tier, finalRank = rank, points = me.points, wins = me.wins, podiums = me.podiums });

            // Her lig için sezon sıralaması: oyuncunun ligi gerçek sonuçlardan, diğerleri arka planda simüle edilir.
            var tierTables = new Dictionary<LeagueTier, List<StandingEntry>>();
            foreach (LeagueTier t in Enum.GetValues(typeof(LeagueTier)))
                tierTables[t] = t == tier ? table : SimulateSeason(t, real);

            var rng = Rng(9001);
            // Her ligin üretilmiş sporcuları, o ligin sezon sıralamasına göre (puan alamayanlar en sonda).
            List<GeneratedAthlete> Ranked(LeagueTier t)
            {
                var tbl = tierTables[t];
                return generated.Where(g => g.tier == t)
                    .OrderBy(g => { int i = tbl.FindIndex(e => e.id == g.id); return i < 0 ? int.MaxValue : i; })
                    .ToList();
            }
            var moves = new List<(GeneratedAthlete a, LeagueTier to)>();
            // Yükselmeler (oyuncu hariç)
            foreach (var t in new[] { LeagueTier.Bolgesel, LeagueTier.KitaKupasi })
                foreach (var g in Ranked(t).Take(settings.promotionPlaces))
                {
                    moves.Add((g, t + 1));
                    summary.promotedGenerated.Add(g.name);
                }
            // Düşmeler: Dünya Kupası'nda kadro sınırının dışında kalan üretilmiş sporcular ve Kıta Kupası'nın en kötüleri
            var wcTable = tierTables[LeagueTier.DunyaKupasi];
            foreach (var g in generated.Where(g => g.tier == LeagueTier.DunyaKupasi))
            {
                int i = wcTable.FindIndex(e => e.id == g.id);
                if (i < 0 || i >= settings.worldCupFieldSize) moves.Add((g, LeagueTier.KitaKupasi));
            }
            var kitaRanked = Ranked(LeagueTier.KitaKupasi);
            var regionalRanked = Ranked(LeagueTier.Bolgesel);
            foreach (var (a, to) in moves) a.tier = to;

            // Yeni sezon: gelişim ve emeklilik
            season++;
            foreach (var g in generated) AthleteFactory.DevelopOneSeason(g, season, rng);
            generated.RemoveAll(g => AthleteFactory.ShouldRetire(g, season, rng));
            var active = new HashSet<GeneratedAthlete>(generated);

            // Kıta Kupası'nı hedef büyüklükte tut: fazlaysa geçen sezon Kıta'da yarışmış en kötüler düşer,
            // eksikse Bölgesel'den sıradaki en iyiler yükselir.
            int diff = generated.Count(g => g.tier == LeagueTier.KitaKupasi) - settings.lowerTierFieldSize;
            if (diff > 0)
                foreach (var g in kitaRanked.Where(g => active.Contains(g) && g.tier == LeagueTier.KitaKupasi).Reverse().Take(diff).ToList())
                    g.tier = LeagueTier.Bolgesel;
            else if (diff < 0)
                foreach (var g in regionalRanked.Where(g => active.Contains(g) && g.tier == LeagueTier.Bolgesel).Take(-diff).ToList())
                {
                    g.tier = LeagueTier.KitaKupasi;
                    summary.promotedGenerated.Add(g.name);
                }

            // Bölgesel ligi genç sporcularla tamamla
            int need = settings.lowerTierFieldSize - generated.Count(g => g.tier == LeagueTier.Bolgesel);
            for (int i = 0; i < need; i++)
                generated.Add(AthleteFactory.Create(rng, LeagueTier.Bolgesel, season, $"gen-{seed}-{nextGeneratedId++}", 16, 19));

            tier = summary.nextTier;
            BeginSeason();
            return summary;
        }

        List<StandingEntry> SimulateSeason(LeagueTier t, IRealFieldProvider real)
        {
            var field = FieldForTier(t, real);
            var table = new List<StandingEntry>();
            if (field.Count == 0) return table;
            var rng = Rng(1000 + (int)t);
            int races = settings.RacesFor(t);
            for (int r = 0; r < races; r++)
            {
                var first = new List<(RivalSpec s, float f)>();
                foreach (var s in field)
                {
                    var f = RaceSim.RunFactor(s.gap, s.consistency, s.dnfRate, s.run2Delta, 0, rng);
                    if (f.HasValue) first.Add((s, f.Value));
                }
                var qualified = first.OrderBy(x => x.f).Take(30).ToList();
                var results = new List<RaceResultEntry>();
                foreach (var (s, f1) in qualified)
                {
                    var f2 = RaceSim.RunFactor(s.gap, s.consistency, s.dnfRate, s.run2Delta, 1, rng);
                    results.Add(new RaceResultEntry(s.id, s.name, s.country, false, f2.HasValue ? f1 + f2.Value : -1f));
                }
                ApplyResults(table, results);
            }
            return Sort(table);
        }
    }
}
