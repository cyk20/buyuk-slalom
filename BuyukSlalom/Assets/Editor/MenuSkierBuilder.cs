using System.IO;
using UnityEditor;
using UnityEngine;

namespace BuyukSlalom.EditorTools
{
    /// <summary>
    /// Menüdeki kayakçı önizlemesi (dolap ve yeni kariyer) için Assets/Resources/MenuKayakci.prefab dosyasını üretir.
    /// Yarış sahnelerindeki modelin aynısıdır. Dosya yoksa ve kayakçı malzemeleri hazırsa (bir pist kurulmuşsa) proje
    /// açılınca kendiliğinden üretilir; elle: BuyukSlalom → Menü Kayakçısını Üret.
    /// </summary>
    public static class MenuSkierBuilder
    {
        public const string PrefabPath = "Assets/Resources/" + SkierPreview.ResourceName + ".prefab";

        [InitializeOnLoadMethod]
        static void AutoBuild()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || File.Exists(PrefabPath)) return;
                Build();
            };
        }

        [MenuItem("BuyukSlalom/Menü Kayakçısını Üret")]
        public static void BuildMenu()
        {
            if (!Build()) EditorUtility.DisplayDialog("Menü kayakçısı", "Kayakçı malzemeleri bulunamadı. Önce bir pist kur (BuyukSlalom → Pisti Kur).", "Tamam");
        }

        static Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{GfxMaterials.Folder}/{name}.mat");

        public static bool Build()
        {
            var m = new SkierModel.Materials
            {
                suit = Mat("Tulum"), suitAccent = Mat("TulumBeyaz"), suitDark = Mat("TulumKoyu"), bib = Mat("Beyaz"),
                helmet = Mat("Kask"), goggles = Mat("Gozluk"), strap = Mat("Eldiven"), skin = Mat("Ten"), glove = Mat("Eldiven"),
                boot = Mat("Bot"), metal = Mat("Cerceve"), skiTop = Mat("Beyaz"), skiAccent = Mat("KayakUst"), skiDark = Mat("Kayak"), pole = Mat("Direk")
            };
            if (m.suit == null || m.helmet == null || m.goggles == null || m.skin == null || m.boot == null) return false;
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");

            // Açık sahneyi kirletmemek için ayrı bir önizleme sahnesinde kurulur.
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            var root = new GameObject(SkierPreview.ResourceName);
            try
            {
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
                var rig = SkierModel.Build(root, null, m);
                rig.Pose(24f, 27f, 0.4f, 0f);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool ok);
                if (ok) Debug.Log($"[BuyukSlalom] Menü kayakçısı üretildi: {PrefabPath}");
                return ok;
            }
            finally
            {
                Object.DestroyImmediate(root);
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
