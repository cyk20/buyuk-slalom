using System;
using System.Collections.Generic;

// Bu klasördeki (Core) kodlar UnityEngine kullanmaz: Unity dışında da test edilebilir.
namespace BuyukSlalom.Core
{
    /// <summary>
    /// StreamingAssets/Roster.json dosyasının yapısı. Kullanıcı bu dosyayı elle düzenleyebilir
    /// veya Editor'deki CSV içe aktarma aracıyla üretebilir.
    /// </summary>
    [Serializable]
    public class RosterFile
    {
        public int version = 1;
        public string discipline = "GS";
        public string gender = "M";
        public List<AthleteRecord> athletes = new List<AthleteRecord>();
        public List<RaceRecord> races = new List<RaceRecord>();
    }

    [Serializable]
    public class AthleteRecord
    {
        public string id;
        public string name;
        public string country;
        public int birthYear;
    }

    [Serializable]
    public class RaceRecord
    {
        /// <summary>Sezon başlangıç yılı: 2015 = 2015/16 sezonu.</summary>
        public int season;
        public string date;
        public string venue;
        public List<ResultRow> results = new List<ResultRow>();
    }

    /// <summary>
    /// Bir sporcunun bir yarıştaki sonucu.
    /// status: OK (iki manşı bitirdi), DNF1/DSQ1 (1. manşta elendi), DNF2/DSQ2 (2. manşta elendi),
    /// DNQ (1. manşı bitirdi ama 2. manşa kalamadı), DNS (start almadı).
    /// Süreler saniye cinsindendir, olmayan süre 0'dır.
    /// </summary>
    [Serializable]
    public class ResultRow
    {
        public string athleteId;
        public string status = "OK";
        public float run1;
        public float run2;

        public bool Run1Finished => run1 > 0f && (status == "OK" || status == "DNF2" || status == "DSQ2" || status == "DNQ");
        public bool Run2Finished => run2 > 0f && status == "OK";
        public bool Run1Failed => status == "DNF1" || status == "DSQ1";
        public bool Run2Failed => status == "DNF2" || status == "DSQ2";
        public bool Started => status != "DNS";
        public float Total => Run1Finished && Run2Finished ? run1 + run2 : 0f;
    }

    public static class SeasonName
    {
        /// <summary>2015 → "2015/16"</summary>
        public static string Of(int startYear) => $"{startYear}/{(startYear + 1) % 100:00}";
    }
}
