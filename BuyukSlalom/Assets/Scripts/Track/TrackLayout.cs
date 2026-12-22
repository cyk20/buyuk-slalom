using System;
using System.Collections.Generic;
using UnityEngine;

namespace BuyukSlalom
{
    [Serializable]
    public struct ProfilePoint
    {
        [Tooltip("Startan itibaren mesafe (m)")] public float z;
        [Tooltip("Eğim açısı (derece)")] public float pitchDeg;
    }

    [Serializable]
    public class GateData
    {
        [Tooltip("Startan itibaren mesafe (m)")] public float z;
        [Tooltip("İç (dönüş) direğinin yatay konumu. + sağ, - sol")] public float innerX;
        [Tooltip("İç ve dış direk arası genişlik (m)")] public float width = 7f;

        /// <summary>Dış direk, iç direğin pist merkezinden uzak tarafındadır.</summary>
        public float OuterX => innerX + (innerX >= 0f ? 1f : -1f) * width;

        /// <summary>Kayakçı kapı çizgisini x konumunda geçtiyse, iç ve dış direk arasından geçmiş mi?</summary>
        public bool Contains(float x, float tolerance = 0.25f) =>
            x >= Mathf.Min(innerX, OuterX) - tolerance && x <= Mathf.Max(innerX, OuterX) + tolerance;
    }

    /// <summary>
    /// Elle tasarlanan bir parkurun verisi: eğim profili, kapılar, ara zaman noktaları.
    /// Sahne geometrisi "BuyukSlalom/Pisti Kur (açık sahne)" (Ctrl+Alt+T) ya da "Parkurlar: Tümünü Kur" menüsüyle bu veriden üretilir.
    /// </summary>
    [CreateAssetMenu(menuName = "BuyukSlalom/Pist Düzeni", fileName = "Track_Yeni")]
    public class TrackLayout : ScriptableObject
    {
        public string trackName = "Test Pisti";
        [Tooltip("Kurgusal kayak merkezinin adı (boşsa gösterilmez)")] public string venue = "";
        [Tooltip("Çevredeki dağların ve sırtların gürültü kaydırması: her parkurun manzarası farklı olsun (0 = test pisti)")]
        public int scenerySeed = 0;

        [Header("Kar ve ışık")]
        [Tooltip("Kenar tutuşu: 1 normal, <1 buzlu (dönüş açılır, kayma kolaylaşır), >1 sert ve tutucu kar")]
        public float snowGrip = 1f;
        [Tooltip("Kar sürtünmesi çarpanı: <1 hızlı (buz, sert kar), >1 yavaş (yumuşak, taze kar)")]
        public float snowFriction = 1f;
        [Tooltip("Gece yarışı: projektörlerle aydınlatılan pist")] public bool night = false;
        [Tooltip("Kariyerde bu parkurun hava eğilimi: -1 rastgele, 0 güneşli, 1 kapalı, 2 kar yağışı")]
        public int weatherBias = -1;

        [Tooltip("Orman yoğunluğu: 1 = varsayılan; >1.3 pistin hemen yanında sık orman (koridor), <1 seyrek, açık yamaç.")]
        [Range(0.2f, 2.5f)] public float forestDensity = 1f;

        [Tooltip("Vadi duvarlarının yüksekliği: 1 = varsayılan; <1 açık zirve ya da geniş vadi (ufuk görünür), >1 derin boğaz.")]
        [Range(0.3f, 1.6f)] public float valleyWalls = 1f;

        [Tooltip("Yamaçlardaki sırt ve kaya pürüzü: <1 yumuşak tepeler, >1 sivri kayalık sırtlar.")]
        [Range(0.3f, 1.6f)] public float ridgeRoughness = 1f;

        /// <summary>Ekranda gösterilen ad: "Mekan · Parkur" (mekan yoksa yalnız parkur).</summary>
        public string DisplayName => string.IsNullOrEmpty(venue) ? trackName : $"{venue}, {trackName}";
        [Tooltip("Pist uzunluğu (m), bitiş sonrası düzlük hariç")] public float length = 900f;
        [Tooltip("Bitiş çizgisinin konumu (m)")] public float finishZ = 880f;
        [Tooltip("Ağlar arası pist genişliği (m)")] public float trackWidth = 50f;
        [Tooltip("En zor seviyede kazananın manş süresi (s, klasik fizik; bot ölçümü)")]
        public float referenceTime = 45f;
        [Tooltip("Gerçekçi fizik modelinde bot ile ölçülen referans süre (s). 0 = ölçülmedi, klasik süre kullanılır")]
        public float referenceTimeRealistic = 0f;
        [Tooltip("Kolay seviyede kazananın manş süresi (s, klasik fizik). 0 = kapı ritminden hesaplanır")]
        public float easyTime = 0f;

        public List<ProfilePoint> profile = new List<ProfilePoint>();
        public List<GateData> gates = new List<GateData>();
        [Tooltip("Ara zaman alınan kapıların sıra numaraları (0'dan başlar)")]
        public int[] splitGates = new int[0];

        const float CacheStart = -100f;
        const float CacheStep = 1f;
        [NonSerialized] float[] heightCache;

        void OnValidate() => InvalidateCache();
        public void InvalidateCache() => heightCache = null;

        public float GetPitch(float z)
        {
            if (profile == null || profile.Count == 0) return 15f;
            if (z <= profile[0].z) return profile[0].pitchDeg;
            for (int i = 1; i < profile.Count; i++)
            {
                if (z <= profile[i].z)
                {
                    var a = profile[i - 1];
                    var b = profile[i];
                    return Mathf.Lerp(a.pitchDeg, b.pitchDeg, Mathf.InverseLerp(a.z, b.z, z));
                }
            }
            return profile[profile.Count - 1].pitchDeg;
        }

        /// <summary>Pist ekseninde zemin yüksekliği. Start (z=0) yüksekliği 0'dır.</summary>
        public float GetHeight(float z)
        {
            EnsureCache();
            float f = (z - CacheStart) / CacheStep;
            int i = Mathf.Clamp(Mathf.FloorToInt(f), 0, heightCache.Length - 2);
            return Mathf.LerpUnclamped(heightCache[i], heightCache[i + 1], f - i);
        }

        void EnsureCache()
        {
            if (heightCache != null) return;
            int n = Mathf.CeilToInt((length + 300f - CacheStart) / CacheStep) + 2;
            heightCache = new float[n];
            float y = 0f;
            for (int i = 1; i < n; i++)
            {
                float zMid = CacheStart + (i - 0.5f) * CacheStep;
                y -= Mathf.Tan(GetPitch(zMid) * Mathf.Deg2Rad) * CacheStep;
                heightCache[i] = y;
            }
            int zeroIndex = Mathf.RoundToInt(-CacheStart / CacheStep);
            float y0 = heightCache[zeroIndex];
            for (int i = 0; i < n; i++) heightCache[i] -= y0;
        }

        // Basit hız modeli: ara zaman oranlarını ve referans süre tahminini üretmek için.
        float ModelSpeed(float z)
        {
            float p = GetPitch(z) * Mathf.Deg2Rad;
            float a = 9.81f * (Mathf.Sin(p) - 0.035f * Mathf.Cos(p));
            float vt = Mathf.Sqrt(Mathf.Max(0.5f, a) / 0.006f);
            return Mathf.Max(4f, vt * (1f - Mathf.Exp(-Mathf.Max(0f, z) / 40f)));
        }

        public float ModelTime(float z)
        {
            float t = 0f;
            for (float s = 0f; s < z; s += 1f) t += Mathf.Min(1f, z - s) / ModelSpeed(s + 0.5f);
            return t;
        }

        /// <summary>z noktasına kadar geçen sürenin toplam süreye oranı (0–1).</summary>
        public float TimeFraction(float z) => Mathf.Clamp01(ModelTime(z) / ModelTime(finishZ));

        /// <summary>
        /// Klavyeyle inen bir oyuncunun manş süresi. Kayıtlı inişler (5 parkur, 107 kapı arası, 2026-12-22) oyuncunun eğimden
        /// neredeyse bağımsız bir ritimle indiğini gösterdi: iki kapı arası 1,02 s + yolun her metresi için 0,031 s, ~2 s.
        /// Bir parkur hesaba katılmadan tahmin edilince hata %2–6,5.
        /// </summary>
        public float RhythmTime()
        {
            if (gates == null || gates.Count == 0) return finishZ / 14f;
            float t = 0.13f * (gates[0].z - 2f);
            for (int i = 1; i < gates.Count; i++)
            {
                float dz = gates[i].z - gates[i - 1].z, dx = gates[i].innerX - gates[i - 1].innerX;
                t += 1.02f + 0.031f * Mathf.Sqrt(dz * dz + dx * dx);
            }
            return t + 0.054f * (finishZ - gates[gates.Count - 1].z);
        }

        /// <summary>
        /// Kolay seviyede kazananın süresi. Oyuncunun ritminin %10 üstü: kapı kaçırma cezalarıyla birlikte oyuncu, test pistinde
        /// ayarlandığı gibi, manş başına birkaç saniye payla kazanana denk gelir.
        /// </summary>
        public float EasyTime => easyTime > 0f ? easyTime : 1.1f * RhythmTime();

        /// <summary>
        /// Kolay kazananının en zor seviyenin kazananına oranı. Pistten piste değişir: yumuşak pistte bot ile insan arasındaki fark
        /// azdır (Yayla 1,35), dik ve uzun pistte büyüktür (Final 1,63).
        /// </summary>
        public float EasyRatio => referenceTime > 0f ? Mathf.Clamp(EasyTime / referenceTime, 1.15f, 2f) : 1.573f;

        [ContextMenu("Varsayılan test pistini oluştur")]
        public void CreateDefault()
        {
            trackName = "Test Pisti";
            length = 900f;
            finishZ = 880f;
            trackWidth = 50f;
            profile = new List<ProfilePoint>
            {
                P(-100, 3), P(-10, 4), P(0, 10), P(40, 16), P(130, 17), P(170, 24), P(300, 23),
                P(340, 12), P(470, 12), P(510, 21), P(690, 20), P(730, 15), P(870, 14),
                P(900, 6), P(960, 2), P(1200, 1)
            };
            InvalidateCache();
            GenerateDefaultGates();
            // Bütün parkurların ölçeği bu pist: süreler oyuncunun denemeleriyle ayarlandı (en zor 44,5 s, Kolay 70 s).
            referenceTime = 44.5f;
            easyTime = 70f;
            referenceTimeRealistic = TestTrackRealisticReference;
        }

        /// <summary>
        /// Test pistinde gerçekçi fizik modelinin referans süresi. Bugünkü bot aynı pisti klasik modelde 42,4 s, gerçekçi modelde
        /// 52,3 s'de iniyor; parkurların bot süreleri bu iki orana göre ölçeklenir (ReferenceTimeBot).
        /// </summary>
        public const float TestTrackRealisticReference = 54.4f;

        [ContextMenu("Varsayılan kapıları yeniden üret")]
        public void GenerateDefaultGates()
        {
            gates = new List<GateData>();
            var rnd = new System.Random(7);
            float z = 45f;
            int i = 0;
            while (z < finishZ - 30f)
            {
                float steep = Mathf.InverseLerp(10f, 24f, GetPitch(z));
                float offset = Mathf.Lerp(3f, 6.5f, steep) + (float)(rnd.NextDouble() * 2 - 1) * 0.8f;
                float side = i % 2 == 0 ? 1f : -1f;
                gates.Add(new GateData { z = Mathf.Round(z * 10f) / 10f, innerX = Mathf.Round(side * offset * 10f) / 10f, width = 7f });
                z += Mathf.Lerp(32f, 27f, steep) + (float)(rnd.NextDouble() * 2 - 1) * 2f;
                i++;
            }
            int c = gates.Count;
            splitGates = new[] { c / 4, c / 2, (3 * c) / 4 };
        }

        static ProfilePoint P(float z, float pitch) => new ProfilePoint { z = z, pitchDeg = pitch };
    }
}
