using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace BuyukSlalom
{
    /// <summary>
    /// Hayalet sürüş (rapor 3.3, GDD): her parkur ve fizik modeli için kişisel en iyi manş kaydedilir; sonraki
    /// inişlerde yarı saydam bir kayakçı olarak aynı anda start alır. Kayıt 30 Hz: konum, yön ve duruş (içe yatma,
    /// kenar açısı, esneme). Görüntü, kayakçının beden parçalarının kopyası; aynı <see cref="SkierRig.Pose"/> ile
    /// canlandırılır. Dosya: persistentDataPath/hayalet_{parkur}_{model}.bin.
    /// </summary>
    public class GhostRun : MonoBehaviour
    {
        const string OffPrefKey = "BuyukSlalom.HayaletKapali";
        const float SampleInterval = 1f / 30f;
        const int FrameFloats = 11; // t, x, y, z, qx, qy, qz, qw, yatma, kenar, esneme

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(OffPrefKey, 0) == 0;
            set { PlayerPrefs.SetInt(OffPrefKey, value ? 0 : 1); PlayerPrefs.Save(); }
        }

        SkierController skier;
        SkierRig rig;
        string key;

        // Kayıt
        readonly List<float> rec = new List<float>(16000);
        bool recording;
        float recTime, nextSample;

        // Kayıtlı en iyi ve oynatma
        float[] best;
        public float BestTime { get; private set; } = -1f;
        /// <summary>Son bitirilen inişin kaydı ve ondan önceki kişisel en iyi (iniş analizi için; yoksa null).</summary>
        public float[] LastRun { get; private set; }
        public float[] PreviousBest { get; private set; }
        public bool HasGhost => best != null && best.Length >= FrameFloats * 2;
        GameObject ghostGo;
        SkierRig ghostRig;
        bool playing;
        float playTime;
        int cursor;

        public void Init(SkierController sk, string trackName, PhysicsModel model)
        {
            skier = sk;
            rig = sk.GetComponent<SkierRig>();
            key = $"{Sanitize(trackName)}_{model}";
            Load();
        }

        string FilePath => Path.Combine(Application.persistentDataPath, $"hayalet_{key}.bin");

        static string Sanitize(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in s) sb.Append(char.IsLetterOrDigit(c) ? c : '_');
            return sb.ToString();
        }

        // ------------------------------------------------------------ Kayıt

        public void BeginRun()
        {
            rec.Clear();
            recording = true;
            recTime = 0f;
            nextSample = 0f;
            Sample();
            if (Enabled && HasGhost) StartPlayback();
        }

        /// <summary>Manş bitti. Bitirildiyse ve en iyiyse kaydedilir; yeni rekorsa true döner.</summary>
        public bool EndRun(bool finished, float time)
        {
            if (!recording) return false;
            Sample();
            recording = false;
            if (!finished || rec.Count < FrameFloats * 2) return false;
            LastRun = rec.ToArray();
            PreviousBest = best;
            if (BestTime > 0f && time >= BestTime) return false;
            best = rec.ToArray();
            BestTime = time;
            Save();
            return true;
        }

        public void CancelRun()
        {
            recording = false;
            StopPlayback();
        }

        void Sample()
        {
            if (skier == null) return;
            var t = skier.transform;
            Vector3 p = t.position;
            Quaternion q = t.rotation;
            rec.Add(recTime);
            rec.Add(p.x); rec.Add(p.y); rec.Add(p.z);
            rec.Add(q.x); rec.Add(q.y); rec.Add(q.z); rec.Add(q.w);
            rec.Add(rig != null ? rig.Inclination : 0f);
            rec.Add(rig != null ? rig.EdgeAngle : 0f);
            rec.Add(rig != null ? rig.Flex : 0.35f);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (recording)
            {
                recTime += dt;
                if (recTime >= nextSample)
                {
                    Sample();
                    nextSample = recTime + SampleInterval;
                }
            }
            if (playing) Play(dt);
        }

        // ------------------------------------------------------------ Oynatma

        void StartPlayback()
        {
            if (ghostGo == null) BuildGhost();
            if (ghostGo == null) return;
            playTime = 0f;
            cursor = 0;
            playing = true;
            ghostGo.SetActive(true);
            Play(0f);
        }

        public void StopPlayback()
        {
            playing = false;
            if (ghostGo != null) ghostGo.SetActive(false);
        }

        void Play(float dt)
        {
            playTime += dt;
            int frames = best.Length / FrameFloats;
            float endT = best[(frames - 1) * FrameFloats];
            // Hayalet bitişten 2 s sonra kaybolur.
            if (playTime > endT + 2f) { StopPlayback(); return; }
            if (!SampleAt(best, playTime, ref cursor, out var pos, out var rot, out var pose)) return;
            ghostGo.transform.SetPositionAndRotation(pos, rot);
            if (ghostRig != null) ghostRig.Pose(pose.x, pose.y, pose.z, 0f);
        }

        /// <summary>Kayakçının beden parçalarını kopyalar; yarı saydam, gölgesiz, açık mavi "cam" malzemeyle.</summary>
        void BuildGhost()
        {
            if (skier == null || rig == null || rig.rigRoot == null) return;
            ghostGo = CloneBody(rig, "Hayalet", GhostMaterial(), out ghostRig);
            ghostGo.SetActive(false);
        }

        /// <summary>
        /// Kayakçının beden parçalarının kendi başına canlandırılabilen kopyası (hayalet, tekrar). Kopyadaki iskelet
        /// bileşeni kayakçıya bağlı değildir (kendiliğinden güncellenmez); duruş <see cref="SkierRig.Pose"/> ile verilir.
        /// overrideMat null ise özgün malzemeler (önlük numarası dahil) ve gölgeler korunur.
        /// </summary>
        public static GameObject CloneBody(SkierRig rig, string name, Material overrideMat, out SkierRig cloneRig)
        {
            var go = new GameObject(name);
            var body = Instantiate(rig.rigRoot.gameObject, go.transform, false);
            body.name = rig.rigRoot.name;
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.identity;

            if (overrideMat != null)
                foreach (var r in body.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < mats.Length; i++) mats[i] = overrideMat;
                    r.sharedMaterials = mats;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }

            var c = go.AddComponent<SkierRig>();
            c.skier = null;
            c.rigRoot = body.transform;
            c.thighLength = rig.thighLength; c.shinLength = rig.shinLength;
            c.upperArmLength = rig.upperArmLength; c.foreArmLength = rig.foreArmLength;
            c.torsoLength = rig.torsoLength; c.poleLength = rig.poleLength;
            c.stanceHalfWidth = rig.stanceHalfWidth; c.ankleHeight = rig.ankleHeight;
            c.skiHalfWidth = rig.skiHalfWidth;
            c.angulation = rig.angulation; c.maxInclination = rig.maxInclination;
            c.carveEdgeFactor = rig.carveEdgeFactor; c.skidEdgeFactor = rig.skidEdgeFactor;
            Transform F(Transform src) => src == null ? null : body.transform.Find(src.name);
            c.pelvis = F(rig.pelvis); c.torso = F(rig.torso); c.head = F(rig.head);
            c.thighL = F(rig.thighL); c.shinL = F(rig.shinL); c.thighR = F(rig.thighR); c.shinR = F(rig.shinR);
            c.upperArmL = F(rig.upperArmL); c.foreArmL = F(rig.foreArmL); c.handL = F(rig.handL);
            c.upperArmR = F(rig.upperArmR); c.foreArmR = F(rig.foreArmR); c.handR = F(rig.handR);
            c.poleL = F(rig.poleL); c.poleR = F(rig.poleR); c.skiL = F(rig.skiL); c.skiR = F(rig.skiR);
            cloneRig = c;
            return go;
        }

        /// <summary>Kayıttan t anındaki durumu okur (doğrusal ara değer). frames boş değilse true.</summary>
        public static bool SampleAt(float[] frames, float t, ref int cursor, out Vector3 pos, out Quaternion rot, out Vector3 pose)
        {
            pos = Vector3.zero; rot = Quaternion.identity; pose = Vector3.zero;
            int frames_n = frames == null ? 0 : frames.Length / FrameFloats;
            if (frames_n < 2) return false;
            cursor = Mathf.Clamp(cursor, 0, frames_n - 2);
            while (cursor < frames_n - 2 && frames[(cursor + 1) * FrameFloats] <= t) cursor++;
            int a = cursor * FrameFloats, b = (cursor + 1) * FrameFloats;
            float ta = frames[a], tb = frames[b];
            float k = tb > ta ? Mathf.Clamp01((t - ta) / (tb - ta)) : 1f;
            pos = Vector3.Lerp(new Vector3(frames[a + 1], frames[a + 2], frames[a + 3]), new Vector3(frames[b + 1], frames[b + 2], frames[b + 3]), k);
            rot = Quaternion.Slerp(new Quaternion(frames[a + 4], frames[a + 5], frames[a + 6], frames[a + 7]),
                                   new Quaternion(frames[b + 4], frames[b + 5], frames[b + 6], frames[b + 7]), k);
            pose = Vector3.Lerp(new Vector3(frames[a + 8], frames[a + 9], frames[a + 10]), new Vector3(frames[b + 8], frames[b + 9], frames[b + 10]), k);
            return true;
        }

        public static float Duration(float[] frames) =>
            frames == null || frames.Length < FrameFloats ? 0f : frames[(frames.Length / FrameFloats - 1) * FrameFloats];

        static Material ghostMat;

        static Material GhostMaterial()
        {
            if (ghostMat != null) return ghostMat;
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            ghostMat = new Material(sh) { name = "Hayalet" };
            ghostMat.SetFloat("_Surface", 1f);
            ghostMat.SetFloat("_Blend", 0f);
            ghostMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            ghostMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            ghostMat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            ghostMat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            // Derinlik yazılır: iç içe geçen beden parçaları birbirinin içinden görünmez, siluet temiz kalır.
            ghostMat.SetFloat("_ZWrite", 1f);
            ghostMat.SetFloat("_Smoothness", 0.6f);
            ghostMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            ghostMat.SetOverrideTag("RenderType", "Transparent");
            ghostMat.renderQueue = (int)RenderQueue.Transparent;
            ghostMat.SetColor("_BaseColor", new Color(0.3f, 0.6f, 1f, 0.55f));
            ghostMat.EnableKeyword("_EMISSION");
            ghostMat.SetColor("_EmissionColor", new Color(0.1f, 0.28f, 0.65f));
            return ghostMat;
        }

        /// <summary>
        /// Kayıttaki her z eşiğinin (kapılar, bitiş) geçiş zamanı; kayıt eşiğe ulaşmadıysa NaN.
        /// Konum z'si kayıt boyunca artar (yokuş aşağı), geçiş iki örnek arasında doğrusal ara değerle bulunur.
        /// </summary>
        public static float[] CrossingTimes(float[] frames, IList<float> zs)
        {
            var res = new float[zs.Count];
            int n = frames.Length / FrameFloats, k = 0;
            for (int i = 0; i < zs.Count; i++)
            {
                res[i] = float.NaN;
                float z = zs[i];
                while (k < n - 1 && frames[(k + 1) * FrameFloats + 3] < z) k++;
                if (k >= n - 1) continue;
                int a = k * FrameFloats, b = a + FrameFloats;
                float za = frames[a + 3], zb = frames[b + 3];
                if (zb < z) continue;
                float u = zb > za ? Mathf.Clamp01((z - za) / (zb - za)) : 0f;
                res[i] = Mathf.Lerp(frames[a], frames[b], u);
            }
            return res;
        }

        // ------------------------------------------------------------ Dosya

        void Save()
        {
            try
            {
                using var w = new BinaryWriter(File.Open(FilePath, FileMode.Create));
                w.Write(1); // sürüm
                w.Write(BestTime);
                w.Write(best.Length);
                foreach (float f in best) w.Write(f);
            }
            catch (System.Exception e) { Debug.LogWarning($"[BuyukSlalom] Hayalet kaydedilemedi: {e.Message}"); }
        }

        /// <summary>Parkurdaki kişisel en iyi manş (menü için); kayıt yoksa -1.</summary>
        public static float ReadBestTime(string trackName, PhysicsModel model)
        {
            string path = Path.Combine(Application.persistentDataPath, $"hayalet_{Sanitize(trackName)}_{model}.bin");
            try
            {
                if (!File.Exists(path)) return -1f;
                using var r = new BinaryReader(File.OpenRead(path));
                return r.ReadInt32() == 1 ? r.ReadSingle() : -1f;
            }
            catch (IOException) { return -1f; }
        }

        void Load()
        {
            best = null;
            BestTime = -1f;
            try
            {
                if (!File.Exists(FilePath)) return;
                using var r = new BinaryReader(File.OpenRead(FilePath));
                if (r.ReadInt32() != 1) return;
                float t = r.ReadSingle();
                int n = r.ReadInt32();
                if (n <= 0 || n % FrameFloats != 0 || n > 2_000_000) return;
                var data = new float[n];
                for (int i = 0; i < n; i++) data[i] = r.ReadSingle();
                best = data;
                BestTime = t;
            }
            catch (System.Exception e) { Debug.LogWarning($"[BuyukSlalom] Hayalet okunamadı: {e.Message}"); best = null; BestTime = -1f; }
        }
    }
}
