using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BuyukSlalom.EditorTools
{
    /// <summary>
    /// Assets/Scenes/KariyerMenu.unity sahnesini oluşturur ve Build Settings'e kariyer menüsü + yarış sahnelerini ekler.
    /// Açık sahneye dokunmaz (yeni sahne eklemeli açılıp kaydedilir ve kapatılır).
    /// </summary>
    public static class CareerMenuBuilder
    {
        const string MenuPath = "Assets/Scenes/KariyerMenu.unity";
        static readonly string[] RaceScenes = { "Assets/Scenes/TestTrack.unity" };

        [MenuItem("BuyukSlalom/Kariyer Menüsü Sahnesini Kur")]
        [MenuItem("Tools/BuyukSlalom/Kariyer Menüsü Sahnesini Kur")]
        public static void Build()
        {
            var previous = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.16f, 0.24f, 0.36f);
            camGo.AddComponent<AudioListener>();
            new GameObject("KariyerMenu").AddComponent<CareerMenu>();

            bool ok = EditorSceneManager.SaveScene(scene, MenuPath);
            if (previous.IsValid()) UnityEngine.SceneManagement.SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
            if (!ok)
            {
                Debug.LogError("[BuyukSlalom] Kariyer menüsü sahnesi kaydedilemedi.");
                return;
            }

            var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(MenuPath, true) };
            foreach (var path in RaceScenes)
                if (System.IO.File.Exists(path)) list.Add(new EditorBuildSettingsScene(path, true));
            foreach (var existing in EditorBuildSettings.scenes)
                if (list.All(s => s.path != existing.path)) list.Add(existing);
            EditorBuildSettings.scenes = list.ToArray();

            AssetDatabase.Refresh();
            Debug.Log($"[BuyukSlalom] Kariyer menüsü kuruldu: {MenuPath}. Build Settings: {string.Join(", ", list.Select(s => System.IO.Path.GetFileNameWithoutExtension(s.path)))}. " +
                      "Kariyeri denemek için KariyerMenu sahnesini açıp Play'e bas.");
        }
    }
}
