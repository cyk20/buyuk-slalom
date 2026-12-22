using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BuyukSlalom
{
    public enum Weather { Gunesli, Kapali, KarYagisi }

    /// <summary>
    /// Yarış günü havası (rapor 3.6). Güneşli: sahne kurulumundaki görünüm. Kapalı (düz ışık): güneş bulutların
    /// ardında zayıf ve dağınık, gölgeler neredeyse yok (pist kabartısı okunmaz, mavi çizgiler önem kazanır), gökyüzü
    /// düz açık gri, pus yoğun ve uzak dağlar gökyüzüne karışıyor, renkler soluk. Kar yağışı: kapalı havanın üstüne
    /// kameranın çevresinde rüzgârla salınarak düşen kar taneleri ve daha kısa görüş. Sahne kurulumuna dokunmaz:
    /// başlangıç değerlerini saklar, seçilen havayı çalışma zamanında üstüne uygular.
    /// </summary>
    public class WeatherLook : MonoBehaviour
    {
        /// <summary>Seçili hava; sahne yeniden yüklense de oturum boyunca korunur (hızlı yarışta L ile seçilir).</summary>
        public static Weather Current { get; private set; } = Weather.Gunesli;

        /// <summary>
        /// Gece parkuru: ışık sahnede kurulu (ay, projektörler, yıldızlı gök). Kapalı hava ve kar yalnız ay ışığını kısar,
        /// pusu artırır ve kar tanelerini açar; gündüzün bulut ışığı (parlak ortam, düz gri gök) uygulanmaz.
        /// </summary>
        public static bool Night { get; private set; }

        /// <summary>Gece projektörlerinin pistteki yaklaşık aydınlığı (doğrusal): kar püskürtmesi bununla parlar.</summary>
        public const float NightFloodLevel = 0.85f;

        // Bulutlu gökyüzü karla yaklaşık aynı parlaklıkta (kar, düzgün bir gökten gelen ışığın ~%90'ını yansıtır);
        // 1'in üstündeki değer HDR'de geçerli. Sis rengiyle aynı: uzak dağlar göğe dikişsiz karışır.
        static readonly Color OvercastSky = new Color(1.0f, 1.02f, 1.06f);

        Light sun;
        float sunIntensity, shadowStrength;
        Color sunColor;
        Color ambSky, ambEq, ambGround;
        float fogDensity, reflection;
        Color fogColor;
        Material skybox;
        Camera cam;
        CameraClearFlags clearFlags;
        Color background;
        Volume overlay;
        ParticleSystem snowfall;
        bool captured;

        public static WeatherLook Ensure()
        {
            var w = FindAnyObjectByType<WeatherLook>();
            if (w == null) w = new GameObject("Hava").AddComponent<WeatherLook>();
            return w;
        }

        void Capture()
        {
            if (captured) return;
            captured = true;
            sun = RenderSettings.sun;
            if (sun == null)
                foreach (var l in FindObjectsByType<Light>())
                    if (l.type == LightType.Directional) { sun = l; break; }
            if (sun != null) { sunIntensity = sun.intensity; shadowStrength = sun.shadowStrength; sunColor = sun.color; }
            ambSky = RenderSettings.ambientSkyColor;
            ambEq = RenderSettings.ambientEquatorColor;
            ambGround = RenderSettings.ambientGroundColor;
            fogDensity = RenderSettings.fogDensity;
            fogColor = RenderSettings.fogColor;
            reflection = RenderSettings.reflectionIntensity;
            skybox = RenderSettings.skybox;
            cam = Camera.main;
            if (cam != null) { clearFlags = cam.clearFlags; background = cam.backgroundColor; }

            // Kapalı hava renk ayarı: sahnedeki ana efekt hacminin üstünde, ağırlığı 0 (güneşli) ya da 1 (kapalı).
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var ca = profile.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.05f);
            ca.contrast.Override(-8f);
            ca.saturation.Override(-22f);
            var st = profile.Add<SplitToning>(true);
            st.shadows.Override(new Color(0.5f, 0.51f, 0.53f));
            st.highlights.Override(new Color(0.5f, 0.5f, 0.5f));
            st.balance.Override(0f);
            var bl = profile.Add<Bloom>(true);
            bl.intensity.Override(0.05f);
            var go = new GameObject("HavaEfekti");
            go.transform.SetParent(transform, false);
            overlay = go.AddComponent<Volume>();
            overlay.isGlobal = true;
            overlay.priority = 20f;
            overlay.sharedProfile = profile;
            overlay.weight = 0f;
        }

        public void SetNight(bool night) => Night = night;

        public void Apply(Weather w)
        {
            Capture();
            Current = w;
            bool oc = w != Weather.Gunesli, snow = w == Weather.KarYagisi;
            if (Night)
            {
                if (sun != null) sun.intensity = sunIntensity * (snow ? 0.15f : oc ? 0.35f : 1f);
                RenderSettings.fogDensity = snow ? 0.0016f : oc ? 0.0009f : fogDensity;
                if (overlay != null) overlay.weight = 0f;
                SetSnowfall(snow);
                return;
            }
            if (sun != null)
            {
                sun.intensity = oc ? sunIntensity * (snow ? 0.13f : 0.2f) : sunIntensity;
                sun.shadowStrength = oc ? 0.2f : shadowStrength;
                sun.color = oc ? new Color(0.93f, 0.95f, 1f) : sunColor;
            }
            // Bulut tabanından gelen geniş, yönsüz ışık: üst ve yan ortam ışığı güçlü ve nötr gri.
            RenderSettings.ambientSkyColor = oc ? new Color(1.05f, 1.08f, 1.14f) : ambSky;
            RenderSettings.ambientEquatorColor = oc ? new Color(0.98f, 1.0f, 1.04f) : ambEq;
            RenderSettings.ambientGroundColor = oc ? new Color(0.86f, 0.87f, 0.9f) : ambGround;
            RenderSettings.fogDensity = snow ? 0.0017f : oc ? 0.0008f : fogDensity;
            RenderSettings.fogColor = oc ? OvercastSky : fogColor;
            RenderSettings.reflectionIntensity = oc ? 0.5f : reflection;
            RenderSettings.skybox = oc ? null : skybox;
            if (cam != null)
            {
                cam.clearFlags = oc ? CameraClearFlags.SolidColor : clearFlags;
                cam.backgroundColor = oc ? OvercastSky : background;
            }
            if (overlay != null) overlay.weight = oc ? 1f : 0f;
            SetSnowfall(snow);
        }

        /// <summary>
        /// Yağan kar: kameraya bağlı kutudan (önünde 3–27 m) doğan taneler dünyada düşer, gürültüyle salınır; kamera
        /// hızlanınca hafifçe çizgiye uzar (hız tanecikleriyle aynı malzeme).
        /// </summary>
        void SetSnowfall(bool on)
        {
            if (!on) { if (snowfall != null) snowfall.gameObject.SetActive(false); return; }
            if (snowfall == null)
            {
                var flakes = FindAnyObjectByType<SpeedFlakes>();
                if (cam == null || flakes == null || flakes.material == null) return;
                var go = new GameObject("KarYagisi");
                go.transform.SetParent(cam.transform, false);
                // Taneler yakında olmalı: 30 m'nin ötesinde 5 cm'lik tane bir pikselin altına düşer, karla karışır.
                go.transform.localPosition = new Vector3(0f, 2.5f, 15f);
                snowfall = go.AddComponent<ParticleSystem>();
                snowfall.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = snowfall.main;
                main.loop = true;
                main.prewarm = true; // yarış başında taneler zaten havada
                main.playOnAwake = true;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 7000;
                main.startLifetime = 3.5f;
                main.startSpeed = 0f;
                // Yumuşak kenarlı doku: görünen çap boyun yarısı kadar.
                main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.17f);
                main.gravityModifier = 0f;
                // Kapalı gökyüzüne karşı tane arkadan aydınlanır, gökten koyu (gri) görünür; ağaçların önünde açık kalır.
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.8f, 0.82f, 0.86f, 1f), new Color(0.93f, 0.94f, 0.97f, 1f));
                var em = snowfall.emission;
                em.rateOverTime = 1400f;
                var sh = snowfall.shape;
                sh.enabled = true;
                sh.shapeType = ParticleSystemShapeType.Box;
                sh.scale = new Vector3(28f, 13f, 24f);
                var vel = snowfall.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
                vel.y = new ParticleSystem.MinMaxCurve(-1.6f, -1.0f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
                var noise = snowfall.noise;
                noise.enabled = true;
                noise.strength = 0.5f;
                noise.frequency = 0.35f;
                noise.scrollSpeed = 0.2f;
                var col = snowfall.colorOverLifetime;
                col.enabled = true;
                var g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.1f), new GradientAlphaKey(0.9f, 0.85f), new GradientAlphaKey(0f, 1f) });
                col.color = new ParticleSystem.MinMaxGradient(g);
                var r = go.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = flakes.material;
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.lengthScale = 1f;
                r.velocityScale = 0f;
                r.cameraVelocityScale = 0.006f;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            snowfall.gameObject.SetActive(true);
            if (!snowfall.isPlaying) snowfall.Play();
        }

        /// <summary>Kariyer yarışı için belirlenimci hava: aynı yarış hep aynı havada (~%62 güneşli, %26 kapalı, %12 kar).</summary>
        public static Weather ForRace(string raceKey) => ForRace(raceKey, -1);

        /// <summary>
        /// Yarışın havası (aynı yarış her açılışta aynı hava). bias ≥ 0: parkurun hava eğilimi (ör. rüzgârlı zirvede
        /// kar yağışı) yarışların ~%55'inde geçerli, kalanında genel dağılım.
        /// </summary>
        public static Weather ForRace(string raceKey, int bias)
        {
            uint h = 2166136261u;
            foreach (char c in raceKey) { h ^= c; h *= 16777619u; }
            uint p = h % 100u;
            if (bias >= 0 && bias <= 2 && (h / 100u) % 100u < 55u) return (Weather)bias;
            return p < 12u ? Weather.KarYagisi : p < 38u ? Weather.Kapali : Weather.Gunesli;
        }

        public static Weather Next(Weather w) => (Weather)(((int)w + 1) % 3);

        public static string Name(Weather w) => w == Weather.Kapali ? (Night ? "Bulutlu gece" : "Kapalı (düz ışık)") : w == Weather.KarYagisi ? "Kar yağışı" : Night ? "Açık gece" : "Güneşli";
        public static string ShortName(Weather w) => w == Weather.Kapali ? (Night ? "Bulutlu" : "Kapalı") : w == Weather.KarYagisi ? "Kar" : Night ? "Açık" : "Güneşli";
    }
}
