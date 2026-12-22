using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BuyukSlalom.EditorTools
{
    /// <summary>
    /// Kariyer menüsünü, test pistini ve kurulmuş parkurları tek tıkla açan ya da doğrudan oynatan pencere.
    /// Unity'de Play her zaman açık sahneyi oynatır; bu pencere doğru sahneyi açmayı kolaylaştırır.
    /// </summary>
    public class TrackPicker : EditorWindow
    {
        Vector2 scroll;

        [MenuItem("BuyukSlalom/Parkur Seç (aç veya oyna)", priority = 0)]
        [MenuItem("Tools/BuyukSlalom/Parkur Seç (aç veya oyna)")]
        public static void Open()
        {
            var w = GetWindow<TrackPicker>(false, "Parkur Seç");
            w.minSize = new Vector2(420, 300);
            w.Show();
        }

        void OnGUI()
        {
            EditorGUILayout.HelpBox("Play her zaman açık olan sahneyi oynatır. Buradan sahneyi aç ya da doğrudan oyna.", MessageType.Info);
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorGUILayout.HelpBox("Oyun çalışıyor. Başka sahne seçmek için önce Play'i durdur.", MessageType.Warning);
                return;
            }

            scroll = EditorGUILayout.BeginScrollView(scroll);
            Row("Kariyer menüsü", TrackCatalogBuilder.MenuScenePath, null);
            Row("Test Pisti", "Assets/Scenes/TestTrack.unity", null);
            EditorGUILayout.Space(6);

            bool anyMissing = false;
            TrackCatalog.Tier? lastTier = null;
            foreach (var d in TrackCatalog.All)
            {
                if (lastTier != d.tier)
                {
                    EditorGUILayout.Space(4);
                    EditorGUILayout.LabelField(d.tier == TrackCatalog.Tier.DunyaKupasi ? "Dünya Kupası / Kıta Kupası" : "Bölgesel", EditorStyles.boldLabel);
                    lastTier = d.tier;
                }
                string path = $"{TrackCatalogBuilder.SceneFolder}/{d.id}.unity";
                anyMissing |= !File.Exists(path);
                Row($"{d.venue} · {d.name}", path, d.character);
            }
            EditorGUILayout.EndScrollView();

            if (anyMissing)
            {
                EditorGUILayout.HelpBox("Kurulmamış parkurlar var.", MessageType.Warning);
                if (GUILayout.Button("Parkurlar: Tümünü Kur")) EditorApplication.delayCall += TrackCatalogBuilder.BuildAllMenu;
            }
        }

        static void Row(string label, string path, string tooltip)
        {
            bool exists = File.Exists(path);
            bool isOpen = EditorSceneManager.GetActiveScene().path == path;
            using (new EditorGUILayout.HorizontalScope())
            {
                var style = isOpen ? EditorStyles.boldLabel : EditorStyles.label;
                EditorGUILayout.LabelField(new GUIContent(isOpen ? label + "  (açık)" : label, tooltip), style);
                using (new EditorGUI.DisabledScope(!exists))
                {
                    if (GUILayout.Button("Aç", GUILayout.Width(50))) OpenScene(path, false);
                    if (GUILayout.Button("Oyna", GUILayout.Width(60))) OpenScene(path, true);
                }
                if (!exists) GUILayout.Label("kurulmadı", EditorStyles.miniLabel, GUILayout.Width(60));
            }
        }

        static void OpenScene(string path, bool play)
        {
            // Pencere çizimi sırasında sahne değiştirmemek için bir sonraki editör adımına bırakılır.
            EditorApplication.delayCall += () =>
            {
                if (EditorSceneManager.GetActiveScene().path != path)
                {
                    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                    EditorSceneManager.OpenScene(path);
                }
                if (play) EditorApplication.EnterPlaymode();
            };
        }
    }
}
