using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BuyukSlalom.EditorTools
{
    /// <summary>
    /// Sahnenin görünümü: alçak kış güneşi, prosedürel gökyüzü, mavi tonlu ortam ışığı, hava perspektifi (sis),
    /// gölge ve kenar yumuşatma kalitesi, post-processing (tonlama, renk, bloom, vinyet, hareket bulanıklığı).
    /// </summary>
    public static class SceneLook
    {
        const string ProfilePath = "Assets/Generated/PostFX_Pist.asset";
        const string NightProfilePath = "Assets/Generated/PostFX_Pist_Gece.asset";

        /// <summary>
        /// Kış güneşi (26°), vadinin aşağısından sağ-önden: pist yüzeyi aydınlık kalır (N·L ≈ 0,63), sağ vadi duvarının
        /// gölgesi bitiş alanına uzanmaz (22°/-130° denemesinde bitiş gölgede kalıyordu), kapı ve ağaç gölgeleri
        /// kameraya doğru uzanır, ratrak fitilleri yan ışıkla okunur. Uzak dağ gölgeleri de bu yönle pişirilir.
        /// </summary>
        public static readonly Quaternion SunRotation = Quaternion.Euler(26f, -145f, 0f);
        public static Vector3 SunDirection => -(SunRotation * Vector3.forward);

        public static void Apply(Camera cam, Transform root, bool night = false)
        {
            SetupSun();
            SetupSky();
            SetupPipeline();
            if (cam != null) SetupCamera(cam);
            SetupVolume(root, night);
        }

        static void SetupSun()
        {
            Light sun = null;
            foreach (var l in Object.FindObjectsByType<Light>())
                if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null)
            {
                sun = new GameObject("Directional Light").AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            sun.transform.rotation = SunRotation;
            sun.color = new Color(1f, 0.93f, 0.84f);
            sun.intensity = 2.0f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.9f;
            EditorUtility.SetDirty(sun);
            RenderSettings.sun = sun;
        }

        const string SkyShader = "BuyukSlalom/Gokyuzu";

        static void SetupSky()
        {
            // Bulutlu 360° panorama (kodla çizilir): güneş diski ve parıltısı güneş ışığının yönüyle aynı yerde.
            // Ufuk rengi sis rengiyle aynı: uzak dağlar gökyüzüne dikişsiz karışır.
            var fogColor = new Color(0.74f, 0.81f, 0.91f);
            var sunDir = SunDirection;
            Material sky;
            if (Shader.Find(SkyShader) != null)
            {
                // Her pikselde hesaplanan gökyüzü: bulutlar ekran çözünürlüğünde keskin, güneş diski HDR (bloom).
                sky = GfxMaterials.Get("Gokyuzu", SkyShader);
                sky.SetVector("_Zenith", new Vector4(0.16f, 0.36f, 0.74f, 0f));
                sky.SetVector("_Horizon", new Vector4(fogColor.r, fogColor.g, fogColor.b, 0f));
                sky.SetVector("_SunDir", sunDir);
                sky.SetVector("_SunTint", new Vector4(1f, 0.94f, 0.82f, 0f));
                sky.SetFloat("_SunIntensity", 6f);
                sky.SetFloat("_Exposure", 1.05f);
                sky.SetFloat("_CloudScale", 1.6f);
                sky.SetFloat("_Coverage", 0f);
                sky.SetVector("_Wind", new Vector4(0.004f, 0.0015f, 0f, 0f));
            }
            else
            {
                // Yedek: önceden çizilmiş 360° panorama dokusu.
                const string skyName = "Gokyuzu_v4";
                var skyTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ProceduralTextures.Folder}/{skyName}.png")
                             ?? ProceduralTextures.SkyPanorama(skyName, sunDir, fogColor);
                sky = GfxMaterials.Get("Gokyuzu", "Skybox/Panoramic");
                sky.SetTexture("_MainTex", skyTex);
                sky.SetFloat("_Mapping", 1f);      // enlem-boylam
                sky.SetFloat("_ImageType", 0f);    // 360°
                sky.SetFloat("_Rotation", 0f);
                sky.SetFloat("_Exposure", 1.05f);
                sky.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f, 0.5f));
            }
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;

            // Kar ortamı: gökyüzünden mavi, yerden (karın yansıması) açık gri ortam ışığı.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.60f, 0.70f, 0.88f);
            RenderSettings.ambientEquatorColor = new Color(0.70f, 0.75f, 0.82f);
            // Kar ışığın çoğunu geri yansıtır: gölgedeki yüzeyler ve kayakçının alt yüzü yerden de aydınlanır.
            RenderSettings.ambientGroundColor = new Color(0.64f, 0.66f, 0.70f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.85f;

            // Hava perspektifi: uzak dağlar maviye çalan bir pusla soluklaşır.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            // Açık kış günü: 2 km'de ~%30, 6 km'de ~%60, 12 km'de ~%85 pus (uzak dağ halkası mavi-gri soluklaşır).
            RenderSettings.fogDensity = 0.00016f;
            RenderSettings.fogColor = fogColor;
            DynamicGI.UpdateEnvironment();
        }

        static void SetupPipeline()
        {
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                // 220 m: pist kenarındaki ağaç gölgeleri ileride kesilmez; 4 kaskat yakında keskinliği korur.
                urp.shadowDistance = 220f;
                urp.shadowCascadeCount = 4;
                urp.cascade4Split = new Vector3(0.06f, 0.18f, 0.45f);
                urp.mainLightShadowmapResolution = 4096;
                urp.msaaSampleCount = 4;
                EditorUtility.SetDirty(urp);
            }
        }

        static void SetupCamera(Camera cam)
        {
            cam.farClipPlane = 20000f;
            cam.nearClipPlane = 0.25f;
            cam.allowHDR = true;
            cam.allowMSAA = true;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.renderShadows = true;
            data.antialiasing = AntialiasingMode.None; // MSAA (4x) ince direkler ve ağlar için yeterli
            EditorUtility.SetDirty(data);
            EditorUtility.SetDirty(cam);
        }

        /// <summary>
        /// Efekt profili tüm parkurlarda ortak (gece parkuru ayrı dosya). Dosya silinmez, içi yeniden yazılır: silinip
        /// yeniden yaratılsaydı kimliği değişir, önceden kurulmuş parkur sahnelerinin profil bağlantısı kopardı.
        /// </summary>
        static void SetupVolume(Transform root, bool night)
        {
            string path = night ? NightProfilePath : ProfilePath;
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            else
            {
                foreach (var old in profile.components.ToArray())
                {
                    AssetDatabase.RemoveObjectFromAsset(old);
                    Object.DestroyImmediate(old, true);
                }
                profile.components.Clear();
            }

            // ACES: parlak karın vurgularını yumuşak sıkıştırır (kar saf beyaza patlamaz, doku okunur).
            Add<Tonemapping>(profile, c => c.mode.Override(TonemappingMode.ACES));
            Add<ColorAdjustments>(profile, c =>
            {
                c.postExposure.Override(night ? 0.1f : -0.2f);
                c.contrast.Override(night ? 10f : 6f);
                c.saturation.Override(night ? -6f : 4f);
            });
            Add<WhiteBalance>(profile, c => c.temperature.Override(night ? -2f : -4f));
            // Kış fotoğrafının "sıcak güneş, mavi gölge" ayrımı. Gece: projektörlerin sıcak beyazı, karanlıkta lacivert.
            Add<SplitToning>(profile, c =>
            {
                c.shadows.Override(night ? new Color(0.42f, 0.5f, 0.66f) : new Color(0.47f, 0.53f, 0.63f));
                c.highlights.Override(night ? new Color(0.55f, 0.52f, 0.47f) : new Color(0.57f, 0.53f, 0.47f));
                c.balance.Override(night ? -25f : -10f);
            });
            // Gece: projektör lambaları ve ay parıldar.
            Add<Bloom>(profile, c =>
            {
                c.threshold.Override(night ? 0.9f : 1.1f);
                c.intensity.Override(night ? 0.55f : 0.15f);
                c.scatter.Override(night ? 0.72f : 0.62f);
            });
            // Çok hafif film greni büyük beyaz alanlarda renk bantlanmasını kırar.
            Add<FilmGrain>(profile, c =>
            {
                c.type.Override(FilmGrainLookup.Thin1);
                c.intensity.Override(0.12f);
                c.response.Override(0.85f);
            });
            Add<Vignette>(profile, c =>
            {
                c.intensity.Override(0.22f);
                c.smoothness.Override(0.45f);
            });
            // Görüş açısı hızla 70°'ye çıkınca kenarlardaki gerilmeyi azaltır (direkler, ağaçlar dik kalır).
            Add<PaniniProjection>(profile, c =>
            {
                c.distance.Override(0.12f);
                c.cropToFit.Override(1f);
            });
            Add<MotionBlur>(profile, c =>
            {
                c.mode.Override(MotionBlurMode.CameraOnly);
                c.quality.Override(MotionBlurQuality.Medium);
                c.intensity.Override(0.18f);
                c.clamp.Override(0.04f);
            });
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var go = new GameObject("GorselEfektler");
            go.transform.SetParent(root, false);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = profile;
        }

        static void Add<T>(VolumeProfile profile, System.Action<T> setup) where T : VolumeComponent
        {
            var c = profile.Add<T>(false);
            c.name = typeof(T).Name;
            c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            setup(c);
            AssetDatabase.AddObjectToAsset(c, profile);
        }
    }
}
