using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BuyukSlalom.EditorTools
{
    /// <summary>
    /// Pist dosyası (TrackLayout) için inspector: istatistikler, kurma/ölçme düğmeleri ve
    /// Scene görünümünde kapıları sürükleyerek düzenleme.
    /// </summary>
    [CustomEditor(typeof(TrackLayout))]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // editGates oturum boyunca kalsın
    public class TrackLayoutEditor : Editor
    {
        static bool editGates = true;

        void OnEnable() => SceneView.duringSceneGui += OnSceneGUI;
        void OnDisable() => SceneView.duringSceneGui -= OnSceneGUI;

        public override void OnInspectorGUI()
        {
            var t = (TrackLayout)target;

            EditorGUILayout.HelpBox(
                "Kapıları Scene görünümünde küreleri sürükleyerek taşıyabilirsin (iç direk). " +
                "Değişiklikten sonra 'Pisti açık sahneye kur' ile geometriyi yenile, ardından referans süreyi yeniden ölç.",
                MessageType.Info);

            float drop = -t.GetHeight(t.finishZ);
            float avgPitch = Mathf.Atan2(drop, Mathf.Max(1f, t.finishZ)) * Mathf.Rad2Deg;
            EditorGUILayout.LabelField("Kapı sayısı", t.gates.Count.ToString());
            EditorGUILayout.LabelField("Dikey düşüş", $"{drop:0} m (ortalama eğim {avgPitch:0.0}°)");
            EditorGUILayout.LabelField("Kazanan süresi", $"en zor {t.referenceTime:0.0} s, Kolay {t.EasyTime:0.0} s");

            bool sorted = true;
            for (int i = 1; i < t.gates.Count; i++) if (t.gates[i].z <= t.gates[i - 1].z) { sorted = false; break; }
            if (!sorted)
            {
                EditorGUILayout.HelpBox("Kapılar mesafeye (z) göre sıralı değil. Yarış kapı kontrolü sıralı liste bekler.", MessageType.Warning);
                if (GUILayout.Button("Kapıları sırala"))
                {
                    Undo.RecordObject(t, "Kapıları sırala");
                    t.gates = t.gates.OrderBy(g => g.z).ToList();
                    EditorUtility.SetDirty(t);
                }
            }
            if (t.gates.Any(g => g.z >= t.finishZ))
                EditorGUILayout.HelpBox("Bitiş çizgisinin ötesinde kapı var.", MessageType.Warning);

            editGates = EditorGUILayout.Toggle("Scene'de kapıları düzenle", editGates);

            EditorGUILayout.Space();
            if (GUILayout.Button("Pisti açık sahneye kur", GUILayout.Height(28)))
                TestTrackBuilder.BuildInScene(t);
            if (GUILayout.Button("Referans süreyi ölç (bot)"))
                ReferenceTimeBot.MeasureMenu();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Varsayılan kapıları üret"))
            {
                Undo.RecordObject(t, "Varsayılan kapılar");
                t.GenerateDefaultGates();
                EditorUtility.SetDirty(t);
            }
            if (GUILayout.Button("Ara zamanları otomatik ayarla"))
            {
                Undo.RecordObject(t, "Ara zamanlar");
                int c = t.gates.Count;
                t.splitGates = new[] { c / 4, c / 2, (3 * c) / 4 };
                EditorUtility.SetDirty(t);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();
            EditorGUI.BeginChangeCheck();
            DrawDefaultInspector();
            if (EditorGUI.EndChangeCheck())
            {
                t.InvalidateCache();
                SceneView.RepaintAll();
            }
        }

        void OnSceneGUI(SceneView view)
        {
            var t = target as TrackLayout;
            if (t == null || !editGates || t.gates == null) return;

            var splits = new System.Collections.Generic.HashSet<int>(t.splitGates ?? new int[0]);
            Vector3 up = Vector3.up * 0.15f;
            for (int i = 0; i < t.gates.Count; i++)
            {
                var g = t.gates[i];
                float y = t.GetHeight(g.z);
                var inner = new Vector3(g.innerX, y, g.z);
                var outer = new Vector3(g.OuterX, y, g.z);

                Handles.color = i % 2 == 0 ? new Color(1f, 0.25f, 0.2f) : new Color(0.3f, 0.5f, 1f);
                Handles.DrawLine(inner + up, outer + up, 4f);
                Handles.Label(inner + Vector3.up * 2.4f, splits.Contains(i) ? $"{i + 1} (ara zaman)" : $"{i + 1}");

                EditorGUI.BeginChangeCheck();
                float size = HandleUtility.GetHandleSize(inner) * 0.12f;
                Vector3 moved = Handles.FreeMoveHandle(inner + up, size, Vector3.zero, Handles.SphereHandleCap);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(t, "Kapı taşı");
                    float halfTrack = t.trackWidth * 0.5f - 1f;
                    g.innerX = Mathf.Round(Mathf.Clamp(moved.x, -halfTrack, halfTrack) * 10f) / 10f;
                    g.z = Mathf.Round(Mathf.Clamp(moved.z, 10f, t.finishZ - 5f) * 10f) / 10f;
                    EditorUtility.SetDirty(t);
                }
            }

            // Bitiş çizgisi ve ağ sınırları
            float fy = t.GetHeight(t.finishZ), hw = t.trackWidth * 0.5f;
            Handles.color = Color.yellow;
            Handles.DrawLine(new Vector3(-hw, fy, t.finishZ), new Vector3(hw, fy, t.finishZ), 3f);
            Handles.color = new Color(1f, 0.6f, 0.2f, 0.6f);
            for (float z = 0f; z < t.finishZ; z += 20f)
            {
                float y0 = t.GetHeight(z), y1 = t.GetHeight(z + 20f);
                Handles.DrawLine(new Vector3(-hw, y0, z), new Vector3(-hw, y1, z + 20f));
                Handles.DrawLine(new Vector3(hw, y0, z), new Vector3(hw, y1, z + 20f));
            }
        }
    }
}
