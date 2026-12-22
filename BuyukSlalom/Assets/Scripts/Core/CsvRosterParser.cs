using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace BuyukSlalom.Core
{
    /// <summary>
    /// Yarış sonuçlarını içeren CSV'yi RosterFile'a çevirir. Her satır = bir sporcunun bir yarıştaki sonucu.
    ///
    /// Başlık satırı zorunludur. Sütunlar (sıra önemsiz, büyük/küçük harf önemsiz):
    ///   sezon      2015/16 veya 2015
    ///   tarih      2015-10-25 (yarışları ayırt etmek için)
    ///   yer        Yarışın yapıldığı yer
    ///   sporcu_id  İsteğe bağlı. Boşsa isim + doğum yılından üretilir
    ///   isim       Sporcunun adı
    ///   ulke       3 harfli ülke kodu
    ///   dogum_yili 1990 (bilinmiyorsa boş)
    ///   durum      OK, DNF1, DNF2, DSQ1, DSQ2, DNQ, DNS (boşsa süreye göre tahmin edilir)
    ///   mans1      1. manş süresi: 68.45, 68,45 veya 1:08.45
    ///   mans2      2. manş süresi
    /// Ayraç olarak ; , veya sekme kullanılabilir (ilk satırdan algılanır). Ayraç ; veya sekme ise ondalık virgül de kabul edilir.
    /// </summary>
    public static class CsvRosterParser
    {
        static readonly string[] Required = { "sezon", "tarih", "yer", "isim", "ulke", "mans1", "mans2" };

        public static RosterFile Parse(string text, List<string> warnings)
        {
            var roster = new RosterFile();
            var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            int headerIndex = Array.FindIndex(lines, l => l.Trim().Length > 0);
            if (headerIndex < 0) { warnings.Add("Dosya boş."); return roster; }

            string header = lines[headerIndex].TrimStart('\uFEFF');
            char sep = header.Contains(';') ? ';' : header.Contains('\t') ? '\t' : ',';
            var cols = SplitLine(header, sep).Select(Normalize).ToList();
            foreach (var r in Required)
                if (!cols.Contains(r)) warnings.Add($"Başlıkta '{r}' sütunu yok.");
            if (warnings.Count > 0) return roster;

            int C(string name) => cols.IndexOf(name);
            var athletes = new Dictionary<string, AthleteRecord>();
            var races = new Dictionary<string, RaceRecord>();

            for (int li = headerIndex + 1; li < lines.Length; li++)
            {
                if (lines[li].Trim().Length == 0) continue;
                var f = SplitLine(lines[li], sep);
                string Get(string name) { int i = C(name); return i >= 0 && i < f.Count ? f[i].Trim() : ""; }
                int lineNo = li + 1;

                if (!TryParseSeason(Get("sezon"), out int season)) { warnings.Add($"Satır {lineNo}: sezon okunamadı ('{Get("sezon")}')."); continue; }
                string name = Get("isim");
                if (name.Length == 0) { warnings.Add($"Satır {lineNo}: isim boş."); continue; }
                int.TryParse(Get("dogum_yili"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int birth);
                string id = Get("sporcu_id");
                if (id.Length == 0) id = MakeId(name, birth);

                bool allowComma = sep != ',';
                float r1 = 0f, r2 = 0f;
                string t1 = Get("mans1"), t2 = Get("mans2");
                if (t1.Length > 0 && !TryParseTime(t1, allowComma, out r1)) warnings.Add($"Satır {lineNo}: 1. manş süresi okunamadı ('{t1}').");
                if (t2.Length > 0 && !TryParseTime(t2, allowComma, out r2)) warnings.Add($"Satır {lineNo}: 2. manş süresi okunamadı ('{t2}').");

                string status = Get("durum").ToUpperInvariant();
                if (status.Length == 0) status = r1 > 0f && r2 > 0f ? "OK" : r1 > 0f ? "DNQ" : "DNF1";
                if (!IsKnownStatus(status)) { warnings.Add($"Satır {lineNo}: bilinmeyen durum '{status}'."); continue; }

                if (!athletes.TryGetValue(id, out var a))
                {
                    a = new AthleteRecord { id = id, name = name, country = Get("ulke").ToUpperInvariant(), birthYear = birth };
                    athletes[id] = a;
                }
                else if (a.birthYear == 0 && birth > 0) a.birthYear = birth;

                string key = $"{season}|{Get("tarih")}|{Get("yer")}";
                if (!races.TryGetValue(key, out var race))
                {
                    race = new RaceRecord { season = season, date = Get("tarih"), venue = Get("yer") };
                    races[key] = race;
                }
                if (race.results.Any(x => x.athleteId == id))
                {
                    warnings.Add($"Satır {lineNo}: {name} bu yarışta zaten var, satır atlandı.");
                    continue;
                }
                race.results.Add(new ResultRow { athleteId = id, status = status, run1 = r1, run2 = r2 });
            }

            roster.athletes = athletes.Values.OrderBy(a => a.name).ToList();
            roster.races = races.Values.OrderBy(r => r.season).ThenBy(r => r.date).ToList();
            return roster;
        }

        static bool IsKnownStatus(string s) =>
            s == "OK" || s == "DNF1" || s == "DNF2" || s == "DSQ1" || s == "DSQ2" || s == "DNQ" || s == "DNS";

        static string Normalize(string h)
        {
            // Türkçe karakterler ve aksanlar: "İsim" → "isim", "Doğum Yılı" → "dogum_yili", "Manş1" → "mans1"
            var sb = new StringBuilder();
            foreach (char ch in h.Trim().Replace('İ', 'I').Replace('ı', 'i').Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) sb.Append(ch);
            h = sb.ToString().ToLowerInvariant().Replace(' ', '_');
            if (h == "run1" || h == "1.mans" || h == "1._mans") return "mans1";
            if (h == "run2" || h == "2.mans" || h == "2._mans") return "mans2";
            return h;
        }

        public static bool TryParseSeason(string s, out int year)
        {
            year = 0;
            s = s.Trim();
            if (s.Length >= 4 && int.TryParse(s.Substring(0, 4), NumberStyles.Integer, CultureInfo.InvariantCulture, out year))
                return year > 1950 && year < 2100;
            return false;
        }

        /// <summary>"68.45", "68,45", "1:08.45" → saniye.</summary>
        public static bool TryParseTime(string s, bool allowDecimalComma, out float seconds)
        {
            seconds = 0f;
            s = s.Trim();
            if (allowDecimalComma) s = s.Replace(',', '.');
            double total = 0;
            var parts = s.Split(':');
            for (int i = 0; i < parts.Length; i++)
            {
                if (!double.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out double v)) return false;
                total = total * 60 + v;
            }
            seconds = (float)total;
            return seconds > 0f;
        }

        public static string MakeId(string name, int birthYear)
        {
            var sb = new StringBuilder();
            foreach (char ch in name.Normalize(NormalizationForm.FormD))
            {
                var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (cat == UnicodeCategory.NonSpacingMark) continue;
                if (char.IsLetterOrDigit(ch)) sb.Append(char.ToLowerInvariant(ch));
                else if (sb.Length > 0 && sb[sb.Length - 1] != '-') sb.Append('-');
            }
            string slug = sb.ToString().Trim('-');
            return birthYear > 0 ? $"{slug}-{birthYear}" : slug;
        }

        static List<string> SplitLine(string line, char sep)
        {
            var result = new List<string>();
            var cur = new StringBuilder();
            bool quoted = false;
            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];
                if (ch == '"')
                {
                    if (quoted && i + 1 < line.Length && line[i + 1] == '"') { cur.Append('"'); i++; }
                    else quoted = !quoted;
                }
                else if (ch == sep && !quoted) { result.Add(cur.ToString()); cur.Clear(); }
                else cur.Append(ch);
            }
            result.Add(cur.ToString());
            return result;
        }
    }
}
