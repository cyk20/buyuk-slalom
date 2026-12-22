using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BuyukSlalom.EditorTools
{
    /// <summary>
    /// Gece parkuru (TrackLayout.night): güneş yerine zayıf, mavimsi ay ışığı; lacivert, yıldızlı gökyüzü ve ay diski;
    /// koyu pus (uzak dağlar karanlığa karışır); pistin iki yanında, şaşırtmalı dizilmiş projektör direkleri. Her direkte
    /// pisti aşağı doğru aydınlatan bir spot ışık (gölgesiz, Forward+ kümeli ışık döngüsü) ve bloom'da parlayan lambalar.
    /// SceneLook.Apply'dan sonra çağrılır; gündüz parkurlarının ortak malzemelerine dokunmaz (gökyüzü ayrı malzeme).
    /// </summary>
    public static class NightLook
    {
        const string SkyShader = "BuyukSlalom/Gokyuzu";

        /// <summary>Ay: vadinin karşı tarafında, 38° yüksekte. Ay ışığı gölgeleri projektörlerinkinden farklı yöne düşer.</summary>
        public static readonly Quaternion MoonRotation = Quaternion.Euler(38f, 150f, 0f);
        public static Vector3 MoonDirection => -(MoonRotation * Vector3.forward);

        public const float MastSpacing = 44f;     // aynı taraftaki iki direk arası (karşı taraf yarım aralık kaydırılmış)
        public const float MastHeight = 21f;
        public const float LightIntensity = 1500f; // URP noktasal ışık: ters kare azalma; ~40 m'de ~1 aydınlık
        public const float LightRange = 110f;

        public static int Apply(TrackLayout t, TerrainShape shape, Transform root)
        {
            SetupMoonAndSky();
            return BuildFloodlights(t, shape, root);
        }

        static void SetupMoonAndSky()
        {
            var moon = RenderSettings.sun;
            if (moon != null)
            {
                moon.transform.rotation = MoonRotation;
                moon.color = new Color(0.62f, 0.72f, 1f);
                moon.intensity = 0.13f;
                moon.shadows = LightShadows.Soft;
                moon.shadowStrength = 0.55f;
                EditorUtility.SetDirty(moon);
            }
            var moonDir = MoonDirection;

            // Gökyüzü renkleri gündüz modeline göre verilir, pozlama çok düşük: bulutlar ay ışığında soluk gri-mavi.
            // Yıldızlar ve ay diski pozlamadan sonra eklenir (parlak kalır, bloom'a girer).
            var horizon = new Color(0.5f, 0.56f, 0.68f);
            if (Shader.Find(SkyShader) != null)
            {
                var sky = GfxMaterials.Get("Gokyuzu_Gece", SkyShader);
                sky.SetVector("_Zenith", new Vector4(0.2f, 0.26f, 0.42f, 0f));
                sky.SetVector("_Horizon", new Vector4(horizon.r, horizon.g, horizon.b, 0f));
                sky.SetVector("_SunDir", moonDir);
                sky.SetVector("_SunTint", new Vector4(0.82f, 0.88f, 1f, 0f));
                sky.SetFloat("_SunIntensity", 40f);
                sky.SetFloat("_Exposure", 0.045f);
                sky.SetFloat("_CloudScale", 1.6f);
                sky.SetFloat("_Coverage", -0.06f);
                sky.SetVector("_Wind", new Vector4(0.003f, 0.001f, 0f, 0f));
                sky.SetFloat("_Stars", 0.5f);
                EditorUtility.SetDirty(sky);
                RenderSettings.skybox = sky;
            }

            // Ortam: gökten çok zayıf lacivert, yerden (projektörle aydınlanan karın yansıması) biraz daha açık.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.09f, 0.115f, 0.175f);
            RenderSettings.ambientEquatorColor = new Color(0.08f, 0.1f, 0.14f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.17f, 0.2f);
            RenderSettings.reflectionIntensity = 0.6f;
            // Pus rengi gökyüzünün ufkuyla aynı (pozlanmış): uzak dağlar karanlığa dikişsiz karışır.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.00055f;
            RenderSettings.fogColor = new Color(0.1f, 0.12f, 0.165f);
            DynamicGI.UpdateEnvironment();
        }

        /// <summary>
        /// Direkler pist ağının dışında, arazinin üstünde. Sol ve sağ taraf yarım aralık kaydırılmış: piste düşen ışık
        /// eşit dağılır, kapı direkleri iki yöne hafif gölge düşürmüş gibi okunur. Her lamba biraz aşağı yöne (vadiye)
        /// ve pistin ortasına bakar.
        /// </summary>
        static int BuildFloodlights(TrackLayout t, TerrainShape shape, Transform root)
        {
            var steel = GfxMaterials.Lit("Projektor_Celik", new Color(0.42f, 0.44f, 0.47f), 0.45f, 0.6f);
            var lamp = GfxMaterials.Unlit("Projektor_Lamba", new Color(9f, 8.6f, 7.8f));
            var mb = new MeshBuilder(2);
            var group = new GameObject("Projektorler");
            group.transform.SetParent(root, false);

            float half = t.trackWidth * 0.5f;
            int count = 0;
            for (int side = -1; side <= 1; side += 2)
            {
                float zStart = side < 0 ? -30f : -30f + MastSpacing * 0.5f;
                for (float z = zStart; z < t.finishZ + 60f; z += MastSpacing)
                {
                    // Bitişte tribünün arkasında durur (öndeyken sundurmanın içinden geçiyordu).
                    float x = side * (half + (z > t.finishZ + 8f ? 17.5f : 7f));
                    var foot = new Vector3(x, shape.Height(x, z) - 0.3f, z);
                    var top = foot + Vector3.up * MastHeight;
                    float zt = z + 14f;
                    var target = new Vector3(-side * 3f, t.GetHeight(zt), zt);
                    var aim = Quaternion.LookRotation(target - top);

                    // Direk: konik çelik boru, üstte lamba çerçevesi (yatay kiriş), dört lamba.
                    mb.Cylinder(0, Matrix4x4.Translate(foot), 0f, MastHeight + 0.4f, 0.32f, 0.17f, 10);
                    var yawOnly = Quaternion.Euler(0f, aim.eulerAngles.y, 0f);
                    var frame = Matrix4x4.TRS(top + Vector3.up * 0.5f, yawOnly, Vector3.one);
                    mb.Box(0, frame * Matrix4x4.Translate(new Vector3(0f, 0f, 0f)), new Vector3(3.4f, 0.14f, 0.14f));
                    mb.Box(0, frame * Matrix4x4.Translate(new Vector3(0f, 0.9f, 0f)), new Vector3(3.4f, 0.14f, 0.14f));
                    for (int k = 0; k < 4; k++)
                    {
                        float lx = -1.2f + 0.8f * k;
                        var lp = top + Vector3.up * (0.45f + (k % 2) * 0.9f) + yawOnly * new Vector3(lx, 0f, 0.25f);
                        var m = Matrix4x4.TRS(lp, aim, Vector3.one);
                        mb.Box(0, m, new Vector3(0.62f, 0.46f, 0.32f));                        // gövde
                        mb.Box(1, m * Matrix4x4.Translate(new Vector3(0f, 0f, 0.17f)), new Vector3(0.52f, 0.36f, 0.03f)); // cam
                    }

                    var lgo = new GameObject($"Projektor_{count:00}");
                    lgo.transform.SetParent(group.transform, false);
                    lgo.transform.SetPositionAndRotation(top + Vector3.up * 0.9f + aim * Vector3.forward * 0.5f, aim);
                    var l = lgo.AddComponent<Light>();
                    l.type = LightType.Spot;
                    l.color = new Color(1f, 0.96f, 0.9f);
                    l.intensity = LightIntensity;
                    l.range = LightRange;
                    l.spotAngle = 118f;
                    l.innerSpotAngle = 70f;
                    l.shadows = LightShadows.None;
                    l.renderMode = LightRenderMode.ForcePixel;
                    l.lightmapBakeType = LightmapBakeType.Realtime;
                    count++;
                }
            }

            var mesh = EnvironmentBuilder.SaveMesh(mb.ToMesh($"{t.name}_Projektorler"), $"Assets/Generated/{t.name}_Projektorler.asset");
            var go = new GameObject("ProjektorDirekleri");
            go.transform.SetParent(group.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = new[] { steel, lamp };
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return count;
        }
    }
}
