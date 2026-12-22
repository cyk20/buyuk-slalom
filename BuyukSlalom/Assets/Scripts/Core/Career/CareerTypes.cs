using System;
using System.Collections.Generic;

namespace BuyukSlalom.Core.Career
{
    public enum LeagueTier { Bolgesel = 0, KitaKupasi = 1, DunyaKupasi = 2 }

    public static class LeagueTierNames
    {
        public static string Of(LeagueTier t) => t switch
        {
            LeagueTier.Bolgesel => "Bölgesel Lig",
            LeagueTier.KitaKupasi => "Kıta Kupası",
            _ => "Dünya Kupası"
        };

        /// <summary>Yönelme hâli: "Bölgesel Lig'e", "Kıta Kupası'na"</summary>
        public static string Dative(LeagueTier t) => t == LeagueTier.Bolgesel ? "Bölgesel Lig'e" : Of(t) + "'na";

        /// <summary>Bulunma hâli: "Bölgesel Lig'de", "Kıta Kupası'nda"</summary>
        public static string Locative(LeagueTier t) => t == LeagueTier.Bolgesel ? "Bölgesel Lig'de" : Of(t) + "'nda";
    }

    [Serializable]
    public class PlayerProfile
    {
        public string name = "Oyuncu";
        public string country = "TUR";
        /// <summary>Kariyerin başladığı sezonun başlangıç yılı (2015 = 2015/16).</summary>
        public int startSeason = 2015;
        public int startAge = 18;
        public int skinTone, hairStyle, hairColor, face;
        public int BirthYear => startSeason - startAge;
    }

    /// <summary>Kariyer kuralları. Değerler geçici varsayılanlardır (bkz. İLERLEME.md, ertelenen soru 3).</summary>
    [Serializable]
    public class CareerSettings
    {
        public int regionalRaces = 6;
        public int continentalRaces = 8;
        public int worldCupRaces = 9;
        /// <summary>Sezon sonunda bu sıraya kadar olanlar bir üst lige çıkar.</summary>
        public int promotionPlaces = 3;
        public int worldCupFieldSize = 50;
        public int lowerTierFieldSize = 40;
        public string defaultTrackId = "Track_Test";

        /// <summary>
        /// Lig takvimlerinin parkurları, yarış sırasıyla (takvim daha uzunsa başa döner). Dünya Kupası'nın son yarışı
        /// Final Pisti. Sahnesi kurulmamış bir parkur test pistinde koşulur. Boş liste (eski kayıtlar): varsayılanlar.
        /// </summary>
        public string[] regionalTracks = DefaultRegionalTracks;
        public string[] continentalTracks = DefaultContinentalTracks;
        public string[] worldCupTracks = DefaultWorldCupTracks;

        public static readonly string[] DefaultRegionalTracks = { "Parkur_B1_Yayla", "Parkur_B2_KayinTepe", "Parkur_B3_KuzeyYamaci" };
        public static readonly string[] DefaultContinentalTracks =
        {
            "Parkur_01_Acilis", "Parkur_03_OrmanKoridoru", "Parkur_B3_KuzeyYamaci", "Parkur_04_UzunDuzluk",
            "Parkur_05_KirikEgim", "Parkur_07_RuzgarliZirve", "Parkur_02_BuzDuvari", "Parkur_06_GeceYarisi"
        };
        public static readonly string[] DefaultWorldCupTracks =
        {
            "Parkur_01_Acilis", "Parkur_03_OrmanKoridoru", "Parkur_02_BuzDuvari", "Parkur_04_UzunDuzluk", "Parkur_05_KirikEgim",
            "Parkur_06_GeceYarisi", "Parkur_07_RuzgarliZirve", "Parkur_02_BuzDuvari", "Parkur_08_Final"
        };

        /// <summary>Ligin takvimindeki i. yarışın parkuru.</summary>
        public string TrackFor(LeagueTier t, int raceIndex)
        {
            string[] list = t switch
            {
                LeagueTier.Bolgesel => regionalTracks != null && regionalTracks.Length > 0 ? regionalTracks : DefaultRegionalTracks,
                LeagueTier.KitaKupasi => continentalTracks != null && continentalTracks.Length > 0 ? continentalTracks : DefaultContinentalTracks,
                _ => worldCupTracks != null && worldCupTracks.Length > 0 ? worldCupTracks : DefaultWorldCupTracks
            };
            // Dünya Kupası: son yarış her zaman listenin sonundaki final parkuru.
            int n = RacesFor(t);
            if (t == LeagueTier.DunyaKupasi && raceIndex == n - 1) return list[list.Length - 1];
            return list[raceIndex % list.Length];
        }

        public int RacesFor(LeagueTier t) => t switch
        {
            LeagueTier.Bolgesel => regionalRaces,
            LeagueTier.KitaKupasi => continentalRaces,
            _ => worldCupRaces
        };
    }

    [Serializable]
    public class RaceEvent
    {
        public string trackId;
        public string name;
        /// <summary>Oyuncunun derecesi: 0 henüz koşulmadı, -1 bitiremedi, -2 ikinci manşa kalamadı.</summary>
        public int playerRank;
    }

    [Serializable]
    public class StandingEntry
    {
        public string id, name, country;
        public bool isPlayer;
        public int points, wins, podiums, races;
    }

    /// <summary>Kodla üretilmiş, kariyer boyunca kalıcı kurgusal sporcu.</summary>
    [Serializable]
    public class GeneratedAthlete
    {
        public string id, name, country;
        public int birthYear;
        public LeagueTier tier;
        public float gap, consistency, dnfRate, run2Delta;
    }

    /// <summary>Bir yarıştaki rakip: gerçek kadrodan veya üretilmiş.</summary>
    public class RivalSpec
    {
        public string id, name, country;
        public float gap, consistency, dnfRate, run2Delta;
        public bool real;
    }

    /// <summary>Bir yarışın sonucu: sporcu ve toplam süresi (DNF ise negatif).</summary>
    public struct RaceResultEntry
    {
        public string id, name, country;
        public bool isPlayer;
        public float total;
        public RaceResultEntry(string id, string name, string country, bool isPlayer, float total)
        {
            this.id = id; this.name = name; this.country = country; this.isPlayer = isPlayer; this.total = total;
        }
    }

    [Serializable]
    public class SeasonRecord
    {
        public int season;
        public LeagueTier tier;
        public int finalRank;
        public int points;
        public int wins, podiums;
    }
}
