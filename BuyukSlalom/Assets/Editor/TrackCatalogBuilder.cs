using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BuyukSlalom.EditorTools
{
    /// <summary>
    /// Parkur kataloğundaki (TrackCatalog) her parkur için pist dosyasını (Assets/Tracks) yazar, boş bir sahneye pisti
    /// kurar, gerekirse bot ile referans süreleri ölçer ve sahneyi Assets/Scenes/Parkurlar altına kaydeder. Sahneler
    /// Build Settings'e eklenir: kariyer takvimi ve hızlı yarış menüsü onları adıyla (parkur kimliği) açar.
    /// </summary>
    public static class TrackCatalogBuilder
    {
        public const string SceneFolder = "Assets/Scenes/Parkurlar";
        public const string MenuScenePath = "Assets/Scenes/KariyerMenu.unity";

        [MenuItem("BuyukSlalom/Parkurlar: Tümünü Kur")]
        [MenuItem("Tools/BuyukSlalom/Parkurlar: Tümünü Kur")]
        public static void BuildAllMenu()
        {
            if (Playing()) return;
            if (!EditorUtility.DisplayDialog("Parkurlar",
                    $"{TrackCatalog.All.Length} parkurun sahnesi kurulacak (her biri ~40 s; referans süresi ölçülmemiş parkurlarda bot ölçümü de yapılır). " +
                    "Açık sahne kaydedilmezse değişiklikleri kaybolur.", "Kur", "Vazgeç"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ReportBuilt(BuildAll(false));
        }

        [MenuItem("BuyukSlalom/Parkurlar: Tümünü Kur ve Referans Sürelerini Yeniden Ölç")]
        public static void BuildAllRemeasureMenu()
        {
            if (Playing()) return;
            if (!EditorUtility.DisplayDialog("Parkurlar", "Tüm parkurlar kurulup her birinde iki fizik modeliyle bot ölçümü yapılacak (parkur başına dakikalar sürer). Aynı ölçümün hızlısı: Tests~/BotOlcum, 11 parkur 2-3 dakika.", "Kur", "Vazgeç"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ReportBuilt(BuildAll(true));
        }

        /// <summary>Oyun oynarken sahne kurulamaz; sessizce hata vermek yerine söylenir.</summary>
        static bool Playing()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode) return false;
            EditorUtility.DisplayDialog("Parkurlar", "Oyun çalışırken parkurlar kurulamaz. Önce Play'i durdur.", "Tamam");
            return true;
        }

        /// <summary>Kurulumdan sonra ne yapılacağını söyler: Play açık sahneyi oynatır, o yüzden kariyer menüsü açılır.</summary>
        static void ReportBuilt(List<string> built)
        {
            EditorUtility.DisplayDialog("Parkurlar",
                $"{built.Count} parkur kuruldu ve kariyer menüsü sahnesi açıldı.\n\n" +
                "Oynamak için Play'e bas, 'Hızlı yarış' satırındaki < > ile parkuru seç ya da yeni kariyer başlat.\n\n" +
                "Bir parkuru doğrudan açmak için: BuyukSlalom → Parkur Seç. (Play her zaman açık olan sahneyi oynatır; " +
                "test pisti açıkken Play'e basarsan test pisti gelir.)", "Tamam");
        }

        /// <summary>Parkurları kurar. only: yalnız bu kimlikler (null = hepsi). Batch modda da çalışır.</summary>
        public static List<string> BuildAll(bool remeasure, ICollection<string> only = null)
        {
            string previous = EditorSceneManager.GetActiveScene().path;
            var built = new List<string>();
            var log = new System.Text.StringBuilder();
            try
            {
                for (int i = 0; i < TrackCatalog.All.Length; i++)
                {
                    var d = TrackCatalog.All[i];
                    if (only != null && !only.Contains(d.id)) continue;
                    var t = BuildOne(d, remeasure);
                    built.Add(d.id);
                    log.Append($"\n  {d.id}: {t.gates.Count} kapı, {t.finishZ:0} m, düşüş {-t.GetHeight(t.finishZ):0} m, referans {t.referenceTime:0.0} s (gerçekçi {t.referenceTimeRealistic:0.0} s)");
                }
                UpdateBuildSettings();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                // Kurulumdan sonra kariyer menüsü açılır: önceki sahne (çoğu zaman test pisti) açılırsa Play yine onu oynatır
                // ve parkurlar kurulmamış gibi görünür.
                if (!Application.isBatchMode)
                {
                    string reopen = built.Count > 0 && System.IO.File.Exists(MenuScenePath) ? MenuScenePath : previous;
                    if (!string.IsNullOrEmpty(reopen) && System.IO.File.Exists(reopen)) EditorSceneManager.OpenScene(reopen);
                }
            }
            Debug.Log($"[BuyukSlalom] {built.Count} parkur kuruldu:{log}");
            return built;
        }

        public static TrackLayout BuildOne(TrackCatalog.Def d, bool remeasure)
        {
            EnsureFolder("Assets", "Tracks");
            EnsureFolder("Assets", "Scenes");
            EnsureFolder("Assets/Scenes", "Parkurlar");
            // Önce sahne: tekli modda yeni sahne kullanılmayan varlıkları bellekten boşaltır; pist dosyası sonra yüklenir.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string assetPath = $"Assets/Tracks/{d.id}.asset";
            var t = AssetDatabase.LoadAssetAtPath<TrackLayout>(assetPath);
            if (t == null)
            {
                t = ScriptableObject.CreateInstance<TrackLayout>();
                AssetDatabase.CreateAsset(t, assetPath);
            }
            TrackCatalog.Apply(d, t);
            EditorUtility.SetDirty(t);
            AssetDatabase.SaveAssets();

            TestTrackBuilder.BuildInScene(t);
            if (remeasure || d.referenceTime <= 0f || d.referenceTimeRealistic <= 0f) Measure(t);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, $"{SceneFolder}/{d.id}.unity"); // eski örgü dosyaları da bu kayıtta silinir (MeshStore)
            return t;
        }

        /// <summary>Açık sahnedeki parkurda iki fizik modeliyle bot ölçümü; sonuçlar pist dosyasına yazılır.</summary>
        public static void Measure(TrackLayout t)
        {
            var rm = Object.FindAnyObjectByType<RaceManager>();
            if (rm == null || rm.skier == null) return;
            var sk = rm.skier;
            var prev = sk.physicsModel;
            bool show = !Application.isBatchMode;
            sk.physicsModel = PhysicsModel.Klasik;
            if (ReferenceTimeBot.Measure(t, sk, out var best, show))
            {
                t.referenceTime = Mathf.Round(best.time * ReferenceTimeBot.ClassicScale * 10f) / 10f;
                Debug.Log($"[BuyukSlalom] Bot {t.name} klasik: {best.time:0.00} s → referans {t.referenceTime:0.0} s ({best.maxSpeed * 3.6f:0} km/sa, kayma {best.skidTime:0.0} s)");
            }
            else Debug.LogWarning($"[BuyukSlalom] Bot {t.name} klasik modelde bitiremedi ({best.gatesPassed}/{t.gates.Count} kapı).");
            sk.physicsModel = PhysicsModel.Gercekci;
            if (ReferenceTimeBot.Measure(t, sk, out best, show))
            {
                t.referenceTimeRealistic = Mathf.Round(best.time * ReferenceTimeBot.RealisticScale * 10f) / 10f;
                Debug.Log($"[BuyukSlalom] Bot {t.name} gerçekçi: {best.time:0.00} s → referans {t.referenceTimeRealistic:0.0} s ({best.maxSpeed * 3.6f:0} km/sa, kayma {best.skidTime:0.0} s)");
            }
            else Debug.LogWarning($"[BuyukSlalom] Bot {t.name} gerçekçi modelde bitiremedi ({best.gatesPassed}/{t.gates.Count} kapı).");
            sk.physicsModel = prev;
            EditorUtility.SetDirty(t);
        }

        /// <summary>Menü, test pisti ve kurulmuş tüm parkur sahneleri Build Settings'te (menü başta, sıra korunur).</summary>
        public static void UpdateBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            void Add(string path)
            {
                if (System.IO.File.Exists(path) && list.All(s => s.path != path)) list.Add(new EditorBuildSettingsScene(path, true));
            }
            Add(MenuScenePath);
            Add("Assets/Scenes/TestTrack.unity");
            foreach (var d in TrackCatalog.All) Add($"{SceneFolder}/{d.id}.unity");
            int menu = list.FindIndex(s => s.path == MenuScenePath);
            if (menu > 0) { var m = list[menu]; list.RemoveAt(menu); list.Insert(0, m); }
            EditorBuildSettings.scenes = list.ToArray();
        }

        static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
        }
    }
}
