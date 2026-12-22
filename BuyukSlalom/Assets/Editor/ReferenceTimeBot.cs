using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BuyukSlalom.EditorTools
{
    /// <summary>
    /// Sahnedeki pistte, oyundaki SkierController fiziğiyle inen bir bot çalıştırır ve ulaşılabilir en iyi süreyi ölçer.
    /// Sonuç parkurun referans süresi (en zor seviyenin kazananı) olarak kaydedilebilir. Aramayı <see cref="LineSearch"/> yapar.
    /// </summary>
    public static class ReferenceTimeBot
    {
        /// <summary>Aynı pistte tekrarlanabilir sonuç için sabit tohumlar; her biri bağımsız bir arama, en iyisi alınır.</summary>
        static readonly int[] Seeds = { 1, 2 };

        public struct Result
        {
            public bool finished;
            public float time;
            public int gatesPassed;
            public float maxSpeed;
            public float skidTime;
            /// <summary>Kapılara ortalama mesafe (m), hız kaybettiren panel teması sayısı, stratejinin adı.</summary>
            public float margin;
            public int contacts;
            public string strategy;
            /// <summary>Bağımsız aramaların en iyi süreleri arasındaki fark (oran): küçükse ölçüm güvenilir.</summary>
            public float spread;
        }

        [MenuItem("BuyukSlalom/Referans Süreyi Ölç (bot)")]
        [MenuItem("Tools/BuyukSlalom/Referans Süreyi Ölç (bot)")]
        public static void MeasureMenu()
        {
            var managers = Object.FindObjectsByType<RaceManager>();
            if (managers.Length == 0 || managers[0].track == null || managers[0].skier == null)
            {
                EditorUtility.DisplayDialog("Referans süre", "Sahnede pist bulunamadı. Önce BuyukSlalom → Pisti Kur (açık sahne) ile pisti kur (Ctrl+Alt+T).", "Tamam");
                return;
            }
            var rm = managers[0];
            // Oyuncunun seçtiği fizik modeli ölçülür (yarış ekranında F ile değiştirilir); sonuç o modelin alanına yazılır.
            rm.skier.physicsModel = SkierController.PreferredModel;
            bool realistic = rm.skier.physicsModel == PhysicsModel.Gercekci;
            Result best;
            bool ok = Measure(rm.track, rm.skier, out best, true);
            if (!ok)
            {
                EditorUtility.DisplayDialog("Referans süre",
                    $"Bot pisti bitiremedi (en fazla {best.gatesPassed} kapı geçti) ya da ölçüm iptal edildi. Kapılar bu fizik için fazla dar olabilir.", "Tamam");
                return;
            }

            float scaled = Mathf.Round(best.time * (realistic ? RealisticScale : ClassicScale) * 10f) / 10f;
            string info = $"En iyi bot süresi: {best.time:0.00} s (iki arama arasındaki fark %{best.spread * 100f:0.0})\n" +
                          $"En yüksek hız: {best.maxSpeed * 3.6f:0} km/sa, kayarak geçen süre: {best.skidTime:0.0} s, panel teması: {best.contacts}\n" +
                          $"Strateji: {best.strategy}, kapıya ortalama mesafe {best.margin:0.0} m\n" +
                          $"Fizik modeli: {(realistic ? "Gerçekçi" : "Klasik")}\n\n" +
                          $"Şu anki referans süre: {(realistic ? rm.track.referenceTimeRealistic : rm.track.referenceTime):0.0} s";
            Debug.Log("[BuyukSlalom] Bot ölçümü — " + info.Replace("\n", " | "));
            if (EditorUtility.DisplayDialog("Referans süre", info + $"\n\nReferans süre {scaled:0.0} s olarak kaydedilsin mi? (bot süresi, oyuncu ölçeğine çevrilmiş)", "Kaydet", "Vazgeç"))
            {
                Undo.RecordObject(rm.track, "Referans süre");
                if (realistic) rm.track.referenceTimeRealistic = scaled;
                else rm.track.referenceTime = scaled;
                EditorUtility.SetDirty(rm.track);
                AssetDatabase.SaveAssets();
            }
        }

        /// <summary>
        /// Bot süresini oyundaki referans süreye çeviren ölçek: test pistinin oyuncuyla ayarlanmış referansları (44,5 ve 54,4 s)
        /// bölü botun aynı pistte bulduğu süre. Böylece en zor seviye her parkurda test pistindeki kadar zordur.
        /// </summary>
        public const float ClassicScale = 44.5f / 42.4f, RealisticScale = TrackLayout.TestTrackRealisticReference / 52.3f;

        /// <summary>En iyi hattı arar. En az bir bitiş varsa true döner. skills: kariyer yetenekleriyle ölçmek için.</summary>
        public static bool Measure(TrackLayout track, SkierController template, out Result best, bool showProgress, Core.Career.SkillEffects? skills = null)
        {
            Physics.SyncTransforms();
            var go = new GameObject("BotKayakci") { hideFlags = HideFlags.HideAndDontSave };
            var sk = go.AddComponent<SkierController>();
            EditorUtility.CopySerialized(template, sk);
            sk.visualRoot = null;
            sk.ApplySnow(track.snowGrip, track.snowFriction);
            if (skills.HasValue) sk.ApplySkills(skills.Value);
            best = default;
            LineSearch.Plan top = null;
            float worst = 0f;
            try
            {
                for (int s = 0; s < Seeds.Length; s++)
                {
                    int run = s;
                    var search = new LineSearch(sk, track, Seeds[s])
                    {
                        Cancelled = f => showProgress && EditorUtility.DisplayCancelableProgressBar("Bot ölçümü",
                            $"{track.DisplayName}: arama {run + 1}/{Seeds.Length}", (run + f) / Seeds.Length)
                    };
                    var p = search.Run();
                    if (p == null) return false;
                    if (top == null || p.Better(top)) top = p;
                    worst = Mathf.Max(worst, p.time);
                }
            }
            finally
            {
                if (showProgress) EditorUtility.ClearProgressBar();
                Object.DestroyImmediate(go);
            }
            float margin = 0f;
            foreach (float m in top.margin) margin += m / top.margin.Length;
            best = new Result
            {
                finished = top.Finished, time = top.time, gatesPassed = top.gates, maxSpeed = top.maxSpeed, skidTime = top.skid,
                contacts = top.contacts, margin = margin, strategy = top.pursuit ? "hat izleme" : "kapıya yönelme",
                spread = top.Finished ? worst / top.time - 1f : 0f
            };
            return best.finished;
        }
    }
}
