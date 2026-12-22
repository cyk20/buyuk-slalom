using System;
using System.Collections.Generic;

namespace BuyukSlalom.Core.Career
{
    public enum SponsorGoal { IlkOn = 0, Podyum = 1, Galibiyet = 2, KesintisizBitis = 3, HatasizYaris = 4, SezonSirasi = 5 }
    public enum SponsorState { Suruyor = 0, Tamam = 1, Kacti = 2 }

    /// <summary>Bir sezonluk sponsor anlaşması. Hedef tutunca ödül hemen ödenir; markaların hepsi kurgusaldır.</summary>
    [Serializable]
    public class SponsorContract
    {
        public string brand, trade;
        public SponsorGoal goal;
        /// <summary>Hedefin sayısı (ör. 3 podyum). Sezon sırası hedefinde 1.</summary>
        public int target = 1;
        /// <summary>Sezon sırası hedefinde ulaşılması gereken sıra.</summary>
        public int param;
        public int progress;
        public int signingBonus, reward;
        public string cosmeticId = "";
        public SponsorState state;

        public string GoalText => goal switch
        {
            SponsorGoal.IlkOn => $"{target} yarışta ilk 10'a gir",
            SponsorGoal.Podyum => target == 1 ? "Bir kez podyuma çık" : $"{target} kez podyuma çık",
            SponsorGoal.Galibiyet => target == 1 ? "Bir yarış kazan" : $"{target} yarış kazan",
            SponsorGoal.KesintisizBitis => $"Üst üste {target} yarışı bitir",
            SponsorGoal.HatasizYaris => $"{target} yarışı kapı kaçırmadan bitir",
            _ => $"Sezonu ilk {param} içinde bitir"
        };

        public string ProgressText => state == SponsorState.Tamam ? "Tamamlandı"
            : state == SponsorState.Kacti ? "Tutmadı"
            : goal == SponsorGoal.SezonSirasi ? "Sezon sonunda belli olur" : $"{progress} / {target}";

        /// <summary>Yarışı işler; hedef bu yarışla tutarsa true.</summary>
        public bool ApplyRace(int rank, int misses)
        {
            switch (goal)
            {
                case SponsorGoal.IlkOn: if (rank > 0 && rank <= 10) progress++; break;
                case SponsorGoal.Podyum: if (rank > 0 && rank <= 3) progress++; break;
                case SponsorGoal.Galibiyet: if (rank == 1) progress++; break;
                case SponsorGoal.KesintisizBitis: progress = rank > 0 ? progress + 1 : 0; break;
                case SponsorGoal.HatasizYaris: if (rank > 0 && misses == 0) progress++; break;
                default: return false;
            }
            return progress >= target;
        }
    }

    public static class SponsorFactory
    {
        public const int OffersPerSeason = 4;

        // Lig başına kurgusal markalar: bölgede esnaf, kıtada ulusal, Dünya Kupası'nda büyük markalar.
        static readonly (string brand, string trade)[] Regional =
        {
            ("Karlısu", "maden suyu"), ("Yamaçhan Fırını", "ekmek"), ("Boratekin", "halı"), ("Çığıroğlu", "bisküvi"),
            ("Dede Ocağı", "soba"), ("Teleferik Lokantası", "yemek")
        };
        static readonly (string brand, string trade)[] Continental =
        {
            ("Akbora Sigorta", "sigorta"), ("Kuzgunel", "eldiven"), ("Lodosan", "ısıtma"), ("Pervazlı", "pencere"),
            ("Sarkıt", "dondurma"), ("Tipiyol", "kış lastiği")
        };
        static readonly (string brand, string trade)[] World =
        {
            ("Tundrel", "outdoor giyim"), ("Veykana", "saat"), ("Orsalt", "enerji"), ("Nivakord", "halat ve teleferik"),
            ("Brennvik Oto", "otomobil"), ("Glasiyer Bank", "bankacılık")
        };

        static int BaseReward(LeagueTier t) => t == LeagueTier.Bolgesel ? 1800 : t == LeagueTier.KitaKupasi ? 5000 : 16000;

        /// <summary>Sezon başı teklifleri: farklı markalar, farklı hedefler, kolaydan zora. Aynı rng aynı teklifleri verir.</summary>
        public static List<SponsorContract> CreateOffers(LeagueTier tier, int races, Random rng)
        {
            var brands = new List<(string brand, string trade)>(tier == LeagueTier.Bolgesel ? Regional : tier == LeagueTier.KitaKupasi ? Continental : World);
            var goals = new List<SponsorGoal> { SponsorGoal.IlkOn, SponsorGoal.Podyum, SponsorGoal.Galibiyet, SponsorGoal.KesintisizBitis, SponsorGoal.HatasizYaris, SponsorGoal.SezonSirasi };
            var list = new List<SponsorContract>();
            for (int i = 0; i < OffersPerSeason; i++)
            {
                var b = Take(brands, rng);
                list.Add(Create(b.brand, b.trade, Take(goals, rng), rng.Next(0, 3), tier, races));
            }
            // En zor teklif ödülün yanında o ligin sponsor eşyasını da verir.
            SponsorContract best = list[0];
            foreach (var c in list) if (c.reward > best.reward) best = c;
            best.cosmeticId = CosmeticCatalog.SponsorItemFor(tier);
            list.Sort((a, b) => a.reward.CompareTo(b.reward));
            return list;
        }

        static T Take<T>(List<T> from, Random rng)
        {
            int i = rng.Next(from.Count);
            var v = from[i];
            from.RemoveAt(i);
            return v;
        }

        /// <summary>grade: 0 kolay, 1 orta, 2 zor.</summary>
        public static SponsorContract Create(string brand, string trade, SponsorGoal goal, int grade, LeagueTier tier, int races)
        {
            var c = new SponsorContract { brand = brand, trade = trade, goal = goal };
            float weight;
            switch (goal)
            {
                case SponsorGoal.IlkOn: c.target = Math.Min(races, 2 + grade); weight = 1f; break;
                case SponsorGoal.Podyum: c.target = 1 + grade; weight = 1.6f; break;
                case SponsorGoal.Galibiyet: c.target = grade == 2 ? 2 : 1; weight = 2.2f; break;
                case SponsorGoal.KesintisizBitis: c.target = Math.Min(races, races / 2 + grade); weight = 0.8f; break;
                case SponsorGoal.HatasizYaris: c.target = Math.Min(races, 2 + grade); weight = 0.9f; break;
                default: c.target = 1; c.param = grade == 0 ? 15 : grade == 1 ? 10 : 5; weight = 1.3f; break;
            }
            float value = BaseReward(tier) * weight * (0.8f + 0.45f * grade);
            c.reward = RoundTo(value, 100);
            c.signingBonus = RoundTo(value * 0.2f, 50);
            return c;
        }

        static int RoundTo(float v, int step) => (int)Math.Round(v / step) * step;
    }
}
