using System.Collections.Generic;
using System.IO;
using System.Linq;
using BuyukSlalom.Core;
using UnityEditor;
using UnityEngine;

namespace BuyukSlalom.EditorTools
{
    /// <summary>Sonuç CSV'sini seçip StreamingAssets/Roster.json'a çevirir ve özet gösterir.</summary>
    public static class RosterCsvImporter
    {
        [MenuItem("BuyukSlalom/Kadro: CSV İçe Aktar")]
        [MenuItem("Tools/BuyukSlalom/Kadro: CSV İçe Aktar")]
        public static void ImportMenu()
        {
            string csv = EditorUtility.OpenFilePanel("Sonuç CSV dosyasını seç", Directory.GetParent(Application.dataPath).FullName, "csv");
            if (string.IsNullOrEmpty(csv)) return;

            var warnings = new List<string>();
            var roster = CsvRosterParser.Parse(File.ReadAllText(csv), warnings);
            if (roster.races.Count == 0)
            {
                EditorUtility.DisplayDialog("CSV içe aktarma", "Hiç yarış okunamadı.\n\n" + string.Join("\n", warnings.Take(15)), "Tamam");
                return;
            }

            var strengths = StrengthCalculator.Calculate(roster);
            var seasons = roster.races.Select(r => r.season).Distinct().OrderBy(s => s).ToList();
            string summary =
                $"{roster.athletes.Count} sporcu, {roster.races.Count} yarış, sezonlar: {SeasonName.Of(seasons.First())} – {SeasonName.Of(seasons.Last())}\n" +
                $"Hesaplanan sporcu-sezon güç kaydı: {strengths.Count}\n" +
                (warnings.Count > 0 ? $"\n{warnings.Count} uyarı (ilk 10):\n" + string.Join("\n", warnings.Take(10)) : "\nUyarı yok.");

            if (!EditorUtility.DisplayDialog("CSV içe aktarma", summary + $"\n\n{RosterLoader.FileName} dosyasına yazılsın mı?", "Yaz", "Vazgeç"))
                return;

            RosterLoader.Save(roster);
            AssetDatabase.Refresh();
            foreach (var w in warnings) Debug.LogWarning("[BuyukSlalom] CSV: " + w);
            Debug.Log($"[BuyukSlalom] Kadro yazıldı: {RosterLoader.FilePath}");
        }

        [MenuItem("BuyukSlalom/Kadro: Güç Değerlerini Göster")]
        public static void ShowStrengths()
        {
            var roster = RosterLoader.Load();
            if (roster == null)
            {
                EditorUtility.DisplayDialog("Kadro", $"{RosterLoader.FileName} bulunamadı. Önce CSV içe aktar.", "Tamam");
                return;
            }
            var strengths = StrengthCalculator.Calculate(roster);
            foreach (int season in strengths.Select(s => s.season).Distinct().OrderBy(s => s))
            {
                var field = StrengthCalculator.SeasonField(strengths, season, 50);
                var lines = field.Select((s, i) =>
                    $"{i + 1,2}. {s.name} ({s.country})  puan {s.points,4}  fark %{s.gap * 100:0.00}  sapma %{s.consistency * 100:0.00}  DNF %{s.dnfRate * 100:0}  2.manş {s.run2Delta * 100:+0.00;-0.00}  ({s.runs} manş)");
                Debug.Log($"[BuyukSlalom] {SeasonName.Of(season)} sezonu ilk {field.Count}:\n" + string.Join("\n", lines));
            }
        }
    }
}
