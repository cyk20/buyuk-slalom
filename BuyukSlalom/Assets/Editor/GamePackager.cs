using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BuyukSlalom.EditorTools
{
    /// <summary>
    /// Oyunu Unity olmadan çalışan bir klasöre paketler (Windows, 64 bit). Varsayılan yer, proje klasörünün yanındaki "Paket".
    /// Şirket ve ürün adı bilerek değiştirilmez: kariyer kaydı ve hayaletler bu adlarla bulunan klasörde durur, böylece
    /// editörde başlanan kariyer pakette kaldığı yerden sürer.
    /// Komut satırından: -executeMethod BuyukSlalom.EditorTools.GamePackager.BuildBatch -paketKlasoru "C:\...\BuyukSlalom"
    /// </summary>
    public static class GamePackager
    {
        public const string Version = "1.0.0";
        const string ExeName = "BuyukSlalom.exe";
        const string IconPath = "Assets/Settings/OyunIkonu.png";
        const string TestScene = "Assets/Scenes/TestTrack.unity";
        const string TestMeshes = "Assets/Generated/Track_Test_Orguler.asset";

        static string DefaultFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Paket", "BuyukSlalom"));

        [MenuItem("BuyukSlalom/Oyunu Paketle (Windows)", priority = 200)]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string open = EditorSceneManager.GetActiveScene().path;
            string dir = DefaultFolder;
            bool ok = Build(dir, out string message);
            if (!string.IsNullOrEmpty(open)) EditorSceneManager.OpenScene(open);
            EditorUtility.DisplayDialog("Oyunu Paketle", message, "Tamam");
            if (ok) EditorUtility.RevealInFinder(Path.Combine(dir, ExeName));
        }

        public static void BuildBatch()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-paketKlasoru");
            bool ok = Build(i >= 0 && i + 1 < args.Length ? args[i + 1] : DefaultFolder, out string message);
            Debug.Log("[BuyukSlalom] " + message);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Build(string dir, out string message)
        {
            var scenes = new List<string> { TrackCatalogBuilder.MenuScenePath, TestScene };
            scenes.AddRange(TrackCatalog.All.Select(d => $"{TrackCatalogBuilder.SceneFolder}/{d.id}.unity"));
            var missing = scenes.Where(s => !File.Exists(s)).ToList();
            if (missing.Count > 0)
            {
                message = "Şu sahneler eksik, önce kurulmalı: " + string.Join(", ", missing.Select(Path.GetFileNameWithoutExtension));
                return false;
            }
            // Test pisti toplu kurulumda yer almaz; eski biçimde kaldıysa paketten önce yenilenir.
            if (!File.Exists(TestMeshes))
            {
                var s = EditorSceneManager.OpenScene(TestScene);
                TestTrackBuilder.Build();
                EditorSceneManager.SaveScene(s);
            }

            PlayerSettings.bundleVersion = Version;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.SplashScreen.show = false;
            SetIcon();

            Directory.CreateDirectory(dir);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                target = BuildTarget.StandaloneWindows64,
                locationPathName = Path.Combine(dir, ExeName),
                options = BuildOptions.CompressWithLz4HC
            });
            if (report.summary.result != BuildResult.Succeeded)
            {
                message = $"Paketleme başarısız ({report.summary.totalErrors} hata). Ayrıntı Console penceresinde.";
                return false;
            }
            // Hata ayıklama bilgisi oyunla birlikte taşınmaz (klasör adları Unity'nin kendi üretimi).
            foreach (var pattern in new[] { "BuyukSlalom_*_DoNotShip", "BuyukSlalom_*_ButDontShipItWithYourGame" })
                foreach (var extra in Directory.GetDirectories(dir, pattern)) Directory.Delete(extra, true);
            WriteReadme(dir);
            long bytes = new DirectoryInfo(dir).GetFiles("*", SearchOption.AllDirectories).Sum(f => f.Length);
            message = $"Paket hazır: {dir} ({bytes / 1048576} MB, {scenes.Count} sahne, {report.summary.totalTime.TotalMinutes:0.0} dk).";
            return true;
        }

        static void SetIcon()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon == null) return;
            int n = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Any).Length;
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, Enumerable.Repeat(icon, n).ToArray(), IconKind.Any);
        }

        static void WriteReadme(string dir)
        {
            var t = new StringBuilder();
            t.AppendLine($"Büyük Slalom {Version}").AppendLine();
            t.AppendLine("Önce zip dosyasını bir klasöre çıkar, sonra BuyukSlalom.exe dosyasını çalıştır. Dosyaları birbirinden ayırma.");
            t.AppendLine("Windows \"bilgisayarınızı korudu\" derse: Ek bilgi, sonra Yine de çalıştır. Oyun imzalı olmadığı için çıkar.").AppendLine();
            t.AppendLine("Sol ve sağ ok ya da A, D : dönüş (basılı tuttukça sertleşir)");
            t.AppendLine("Yukarı ok                : tuck");
            t.AppendLine("Aşağı ok                 : fren");
            t.AppendLine("Boşluk                   : başla, devam et");
            t.AppendLine("K                        : parkuru gez (starttan önce)");
            t.AppendLine("C                        : kamera");
            t.AppendLine("T                        : inişin tekrarı (manştan sonra)");
            t.AppendLine("G                        : hayalet açık ya da kapalı");
            t.AppendLine("M                        : ses açık ya da kapalı");
            t.AppendLine("V                        : gamepad titreşimi açık ya da kapalı");
            t.AppendLine("Z, F, L                  : zorluk, fizik, hava (hızlı yarışta, starttan önce)");
            t.AppendLine("R                        : baştan başla (hızlı yarışta)");
            t.AppendLine("ESC                      : menüye dön (start ekranında ya da sonuç tablosunda)").AppendLine();
            t.AppendLine("Kariyer kaydı: %USERPROFILE%\\AppData\\LocalLow\\DefaultCompany\\BuyukSlalom\\kariyer.json");
            File.WriteAllText(Path.Combine(dir, "OKU.txt"), t.ToString(), new UTF8Encoding(true));
        }
    }
}
