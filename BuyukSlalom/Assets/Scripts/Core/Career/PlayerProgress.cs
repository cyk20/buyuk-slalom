using System;
using System.Collections.Generic;

namespace BuyukSlalom.Core.Career
{
    /// <summary>Sporcu yetenekleri. Kayıtlı sıra değişmez; yeni yetenek sona eklenir.</summary>
    public enum Skill { Teknik = 0, Guc = 1, Denge = 2, Aerodinamik = 3, Zihinsel = 4 }

    public static class SkillInfo
    {
        public const int Count = 5;
        public const int MaxLevel = 10;

        public static string Name(Skill s) => s switch
        {
            Skill.Teknik => "Teknik",
            Skill.Guc => "Güç",
            Skill.Denge => "Denge",
            Skill.Aerodinamik => "Aerodinamik",
            _ => "Zihinsel"
        };

        public static string Description(Skill s) => s switch
        {
            Skill.Teknik => "Daha dar dönersin, kayaklar kenarı daha geç bırakır.",
            Skill.Guc => "Kapı çıkışında ve kaymada daha az hız kaybedersin.",
            Skill.Denge => "Denge göstergesi daha yavaş dolar, düşünce daha çabuk kalkarsın.",
            Skill.Aerodinamik => "Tuck pozisyonunda daha çok hızlanırsın.",
            _ => "İkinci manşta ön sıralarda start almanın baskısı azalır."
        };

        /// <summary>Verilen seviyedeki somut etki, tek cümle.</summary>
        public static string Effect(Skill s, int level)
        {
            if (level <= 0) return "Henüz geliştirilmedi.";
            var one = new int[Count];
            one[(int)s] = level;
            var fx = SkillEffects.From(one);
            return s switch
            {
                Skill.Teknik => $"Dönüş yarıçapı %{Pct(1f - fx.carveRadius)} dar, kayma sınırı %{Pct(fx.carveSlip - 1f)} geniş.",
                Skill.Guc => $"Dönüşte hava ve kar kaybı %{Pct(1f - fx.turnLoss)} az.",
                Skill.Denge => $"Gösterge %{Pct(1f - fx.balanceGain)} yavaş doluyor, düşünce %{Pct(1f - fx.fallTime)} çabuk kalkıyorsun.",
                Skill.Aerodinamik => $"Tuck'ta hava direnci %{Pct(1f - fx.dragTuck)} az.",
                _ => $"Baskının %{Pct(1f - fx.pressure)} kadarı etkisiz."
            };
        }

        static int Pct(float f) => (int)Math.Round(f * 100f);
    }

    /// <summary>
    /// Yeteneklerin fiziğe etkisi, hepsi çarpan. Seviye 0 oyunun bugünkü ayarıdır (hepsi 1): yetenekler oyuncuyu
    /// cezalandırmaz, yalnız üstüne ekler. Zorluk adımları seviye 0'a göre ayarlı kaldığı için hızlı yarış değişmez.
    /// </summary>
    public struct SkillEffects
    {
        public float carveRadius, carveSlip, lateral;
        public float turnLoss, skidEfficiency;
        public float balanceGain, balanceRecovery, netHit, fallTime;
        public float dragTuck, dragStanding;
        public float pressure;

        public static SkillEffects None => From(null);

        public static SkillEffects From(int[] levels)
        {
            float L(Skill s)
            {
                int i = (int)s;
                if (levels == null || i >= levels.Length) return 0f;
                return Math.Max(0, Math.Min(SkillInfo.MaxLevel, levels[i])) / (float)SkillInfo.MaxLevel;
            }
            float t = L(Skill.Teknik), g = L(Skill.Guc), d = L(Skill.Denge), a = L(Skill.Aerodinamik), z = L(Skill.Zihinsel);
            return new SkillEffects
            {
                carveRadius = 1f - 0.10f * t, carveSlip = 1f + 0.25f * t, lateral = 1f + 0.08f * t,
                turnLoss = 1f - 0.12f * g, skidEfficiency = 1f + 0.4f * g,
                balanceGain = 1f - 0.45f * d, balanceRecovery = 1f + 0.5f * d, netHit = 1f - 0.4f * d, fallTime = 1f - 0.3f * d,
                dragTuck = 1f - 0.16f * a, dragStanding = 1f - 0.03f * a,
                pressure = 1f - z
            };
        }

        /// <summary>
        /// 2. manş baskısı: 1. manşı önde bitiren sporcunun denge göstergesi daha hızlı dolar (oran). Zihinsel azaltır.
        /// 1. manşta ve ilk 10 dışında baskı yok.
        /// </summary>
        public float PressureFor(int rankAfterFirstRun)
        {
            float p = rankAfterFirstRun <= 0 ? 0f : rankAfterFirstRun == 1 ? 0.35f : rankAfterFirstRun <= 3 ? 0.25f : rankAfterFirstRun <= 10 ? 0.12f : 0f;
            return p * pressure;
        }
    }

    /// <summary>Oyuncunun gelişimi: deneyim, yetenek puanları, para, sponsorlar ve dolap.</summary>
    [Serializable]
    public class PlayerProgress
    {
        /// <summary>Sonraki yetenek puanı için biriken deneyim.</summary>
        public int xp;
        /// <summary>Bugüne kadar kazanılan yetenek puanı (maliyet buna göre artar).</summary>
        public int pointsEarned;
        public int pointsFree;
        public int[] skills = new int[SkillInfo.Count];
        public int money = 500;
        public int campsThisSeason;

        public List<SponsorContract> contracts = new List<SponsorContract>();
        public List<SponsorContract> offers = new List<SponsorContract>();

        public List<string> owned = new List<string>();
        public string suit = CosmeticCatalog.DefaultSuit, helmet = CosmeticCatalog.DefaultHelmet, goggles = CosmeticCatalog.DefaultGoggles;

        public const int MaxContracts = 2;
        public const int CampsPerSeason = 2;
        public const int CampXp = 120;

        /// <summary>Eski kayıtlarda bulunmayan alanları tamamlar.</summary>
        public void Repair()
        {
            if (skills == null || skills.Length != SkillInfo.Count)
            {
                var s = new int[SkillInfo.Count];
                if (skills != null) Array.Copy(skills, s, Math.Min(skills.Length, s.Length));
                skills = s;
            }
            contracts ??= new List<SponsorContract>();
            offers ??= new List<SponsorContract>();
            owned ??= new List<string>();
            if (CosmeticCatalog.Find(suit)?.slot != CosmeticSlot.Tulum) suit = CosmeticCatalog.DefaultSuit;
            if (CosmeticCatalog.Find(helmet)?.slot != CosmeticSlot.Kask) helmet = CosmeticCatalog.DefaultHelmet;
            if (CosmeticCatalog.Find(goggles)?.slot != CosmeticSlot.Gozluk) goggles = CosmeticCatalog.DefaultGoggles;
        }

        public SkillEffects Effects => SkillEffects.From(skills);
        public int Level(Skill s) => skills[(int)s];

        // ---------------------------------------------------------------- Deneyim

        /// <summary>Sıradaki yetenek puanının bedeli: her puan bir öncekinden 10 XP pahalı.</summary>
        public int NextPointCost => 100 + 10 * pointsEarned;
        int SkillTotal { get { int n = 0; foreach (int v in skills) n += v; return n; } }
        public bool Maxed => SkillTotal + pointsFree >= SkillInfo.Count * SkillInfo.MaxLevel;

        /// <summary>Deneyim ekler, kazanılan yetenek puanı sayısını döndürür.</summary>
        public int AddXp(int amount)
        {
            int gained = 0;
            xp += Math.Max(0, amount);
            while (!Maxed && xp >= NextPointCost)
            {
                xp -= NextPointCost;
                pointsEarned++;
                pointsFree++;
                gained++;
            }
            return gained;
        }

        public bool Improve(Skill s)
        {
            if (pointsFree <= 0 || skills[(int)s] >= SkillInfo.MaxLevel) return false;
            pointsFree--;
            skills[(int)s]++;
            return true;
        }

        /// <summary>Yarış deneyimi: bitirmek, sıralama ve kapı kaçırmamak kazandırır; üst ligde daha çok.</summary>
        public static int XpForRace(int rank, int misses, LeagueTier tier)
        {
            if (rank <= 0) return 25;
            double position = 70.0 * Math.Pow(Math.Max(0.0, 1.0 - (rank - 1) / 30.0), 1.5);
            double raw = 50.0 + position + (misses == 0 ? 15.0 : 0.0);
            double scale = tier == LeagueTier.Bolgesel ? 1.0 : tier == LeagueTier.KitaKupasi ? 1.25 : 1.5;
            return (int)Math.Round(raw * scale);
        }

        // ---------------------------------------------------------------- Antrenman kampı

        public static int CampCost(LeagueTier t) => t == LeagueTier.Bolgesel ? 1500 : t == LeagueTier.KitaKupasi ? 4000 : 10000;
        public bool CanCamp(LeagueTier t) => campsThisSeason < CampsPerSeason && money >= CampCost(t) && !Maxed;

        /// <summary>Kampa gider; kazanılan yetenek puanı sayısını, gidilemiyorsa -1 döndürür.</summary>
        public int GoToCamp(LeagueTier t)
        {
            if (!CanCamp(t)) return -1;
            money -= CampCost(t);
            campsThisSeason++;
            return AddXp(CampXp);
        }

        // ---------------------------------------------------------------- Dolap

        public bool Owns(string id)
        {
            var c = CosmeticCatalog.Find(id);
            return c != null && (c.source == CosmeticSource.Baslangic || owned.Contains(id));
        }

        public void Unlock(string id)
        {
            if (CosmeticCatalog.Find(id) != null && !Owns(id)) owned.Add(id);
        }

        public bool Buy(string id)
        {
            var c = CosmeticCatalog.Find(id);
            if (c == null || c.source != CosmeticSource.Magaza || Owns(id) || money < c.price) return false;
            money -= c.price;
            owned.Add(id);
            return true;
        }

        public bool Wear(string id)
        {
            var c = CosmeticCatalog.Find(id);
            if (c == null || !Owns(id)) return false;
            switch (c.slot)
            {
                case CosmeticSlot.Tulum: suit = id; break;
                case CosmeticSlot.Kask: helmet = id; break;
                default: goggles = id; break;
            }
            return true;
        }

        public string Worn(CosmeticSlot s) => s == CosmeticSlot.Tulum ? suit : s == CosmeticSlot.Kask ? helmet : goggles;

        // ---------------------------------------------------------------- Sponsorlar

        public bool Sign(SponsorContract offer)
        {
            if (offer == null || contracts.Count >= MaxContracts || !offers.Remove(offer)) return false;
            contracts.Add(offer);
            money += offer.signingBonus;
            return true;
        }

        /// <summary>Yarış sonucunu anlaşmalara işler; bu yarışla tamamlananları öder ve döndürür.</summary>
        public List<SponsorContract> ApplyRace(int rank, int misses)
        {
            var done = new List<SponsorContract>();
            foreach (var c in contracts)
                if (c.state == SponsorState.Suruyor && c.ApplyRace(rank, misses)) { Pay(c); done.Add(c); }
            return done;
        }

        /// <summary>Sezon bitti: sezon sırası hedefleri sonuçlanır, tamamlanmayanlar düşer. Tüm anlaşmaları döndürür.</summary>
        public List<SponsorContract> CloseSeason(int finalRank)
        {
            foreach (var c in contracts)
            {
                if (c.state != SponsorState.Suruyor) continue;
                if (c.goal == SponsorGoal.SezonSirasi && finalRank > 0 && finalRank <= c.param) { c.progress = 1; Pay(c); }
                else c.state = SponsorState.Kacti;
            }
            var all = contracts;
            contracts = new List<SponsorContract>();
            offers = new List<SponsorContract>();
            campsThisSeason = 0;
            return all;
        }

        void Pay(SponsorContract c)
        {
            c.state = SponsorState.Tamam;
            money += c.reward;
            if (!string.IsNullOrEmpty(c.cosmeticId)) Unlock(c.cosmeticId);
        }
    }

    /// <summary>Son yarışın kariyere etkisi (sezon ekranında gösterilir).</summary>
    [Serializable]
    public class RaceReport
    {
        public string trackId;
        /// <summary>0 = rapor yok, -1 = bitiremedi, -2 = 2. manşa kalamadı (ilk 30 dışı).</summary>
        public int rank;
        public int racePoints, xp, skillPoints, sponsorMoney;
        public List<string> sponsorsDone = new List<string>();
    }
}
