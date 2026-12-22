using System.Collections.Generic;

namespace BuyukSlalom.Core.Career
{
    public enum CosmeticSlot { Tulum = 0, Kask = 1, Gozluk = 2 }
    public enum CosmeticSource { Baslangic, Magaza, Sponsor, Basari }
    /// <summary>Tulum deseni; renklerle birlikte çalışma anında dokuya çizilir.</summary>
    public enum SuitPattern { Duz, Bantli, Capraz, Kademeli, Ratrak, Ag }

    public class CosmeticItem
    {
        public string id, name;
        public CosmeticSlot slot;
        public CosmeticSource source;
        public int price;
        /// <summary>0xRRGGBB. Tulumda gövde, yan panel ve desen; kask ve gözlükte yalnız ilki kullanılır.</summary>
        public uint main, side, ink;
        public SuitPattern pattern;
        /// <summary>Satılmayan eşyanın nasıl kazanıldığı.</summary>
        public string howTo = "";
    }

    /// <summary>Dolaptaki eşyalar. İstatistiğe etkileri yok; gerçek marka, takım veya ülke forması yok.</summary>
    public static class CosmeticCatalog
    {
        public const string DefaultSuit = "tulum_kirmizi", DefaultHelmet = "kask_beyaz", DefaultGoggles = "gozluk_turuncu";
        public const string ChampionHelmet = "kask_altin", WorldChampionSuit = "tulum_kristal";

        static CosmeticItem Suit(string id, string name, int price, uint main, uint side, uint ink, SuitPattern p,
            CosmeticSource src = CosmeticSource.Magaza, string howTo = "") =>
            new CosmeticItem { id = id, name = name, slot = CosmeticSlot.Tulum, price = price, main = main, side = side, ink = ink, pattern = p, source = src, howTo = howTo };

        static CosmeticItem One(CosmeticSlot slot, string id, string name, int price, uint c, CosmeticSource src = CosmeticSource.Magaza, string howTo = "") =>
            new CosmeticItem { id = id, name = name, slot = slot, price = price, main = c, side = c, ink = c, source = src, howTo = howTo };

        public static readonly CosmeticItem[] All =
        {
            Suit(DefaultSuit, "Kırmızı kapı", 0, 0xD91A1A, 0xEBEBF2, 0xD91A1A, SuitPattern.Duz, CosmeticSource.Baslangic),
            Suit("tulum_mavi", "Mavi kapı", 0, 0x1F45C8, 0xEBEBF2, 0x1F45C8, SuitPattern.Duz, CosmeticSource.Baslangic),
            Suit("tulum_cam", "Orman Koridoru", 1200, 0x1F5B43, 0xD9E6DC, 0x2F7D5C, SuitPattern.Bantli),
            Suit("tulum_ratrak", "Ratrak izi", 2000, 0xE8EDF4, 0x3A4B66, 0x9FB2CC, SuitPattern.Ratrak),
            Suit("tulum_boya", "Pist boyası", 3000, 0xF2F5FA, 0x1E3FA0, 0x1E3FA0, SuitPattern.Capraz),
            Suit("tulum_buz", "Buz Duvarı", 4500, 0xBFE4F5, 0x0F3D66, 0x1B6FA8, SuitPattern.Kademeli),
            Suit("tulum_ag", "Güvenlik ağı", 6500, 0xF0701E, 0x20242E, 0xB23E0A, SuitPattern.Ag),
            Suit("tulum_gece", "Gece Yarışı", 9000, 0x141B33, 0xF4D35E, 0x2C3A66, SuitPattern.Kademeli),
            Suit("tulum_safak", "İlk ışık", 14000, 0xF28A5B, 0x5B2A6E, 0x8C3B7A, SuitPattern.Kademeli),
            Suit("tulum_sponsor", "Takım tulumu", 0, 0x0E6E6E, 0xF2C14E, 0x0A4B4F, SuitPattern.Capraz, CosmeticSource.Sponsor, "Dünya Kupası'nda en değerli sponsor hedefini tuttur."),
            Suit(WorldChampionSuit, "Kristal küre", 0, 0xF4F8FF, 0xC9A227, 0xA9C8EE, SuitPattern.Kademeli, CosmeticSource.Basari, "Dünya Kupası'nı sezon birincisi bitir."),

            One(CosmeticSlot.Kask, DefaultHelmet, "Beyaz", 0, 0xF2F2F7, CosmeticSource.Baslangic),
            One(CosmeticSlot.Kask, "kask_siyah", "Siyah", 600, 0x23262E),
            One(CosmeticSlot.Kask, "kask_kirmizi", "Kırmızı", 800, 0xD8262C),
            One(CosmeticSlot.Kask, "kask_mavi", "Mavi", 800, 0x2348C4),
            One(CosmeticSlot.Kask, "kask_turuncu", "Turuncu", 1500, 0xF0701E),
            One(CosmeticSlot.Kask, "kask_buz", "Buz mavisi", 2500, 0xA9DAF0),
            One(CosmeticSlot.Kask, "kask_sponsor", "Kasaba kaskı", 0, 0x3F8F6B, CosmeticSource.Sponsor, "Bölgesel Lig'de en değerli sponsor hedefini tuttur."),
            One(CosmeticSlot.Kask, ChampionHelmet, "Altın", 0, 0xD9A92B, CosmeticSource.Basari, "Herhangi bir ligi sezon birincisi bitir."),

            One(CosmeticSlot.Gozluk, DefaultGoggles, "Turuncu cam", 0, 0xFF991A, CosmeticSource.Baslangic),
            One(CosmeticSlot.Gozluk, "gozluk_duman", "Füme cam", 500, 0x3A3F4A),
            One(CosmeticSlot.Gozluk, "gozluk_mavi", "Mavi ayna", 900, 0x4B9BFF),
            One(CosmeticSlot.Gozluk, "gozluk_yesil", "Yeşil ayna", 900, 0x55D98A),
            One(CosmeticSlot.Gozluk, "gozluk_pembe", "Pembe ayna", 1800, 0xFF7FB2),
            One(CosmeticSlot.Gozluk, "gozluk_sponsor", "Gümüş ayna", 0, 0xDDE6F0, CosmeticSource.Sponsor, "Kıta Kupası'nda en değerli sponsor hedefini tuttur."),
        };

        static Dictionary<string, CosmeticItem> byId;

        public static CosmeticItem Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (byId == null)
            {
                byId = new Dictionary<string, CosmeticItem>();
                foreach (var c in All) byId[c.id] = c;
            }
            return byId.TryGetValue(id, out var r) ? r : null;
        }

        public static string SponsorItemFor(LeagueTier t) =>
            t == LeagueTier.Bolgesel ? "kask_sponsor" : t == LeagueTier.KitaKupasi ? "gozluk_sponsor" : "tulum_sponsor";
    }
}
