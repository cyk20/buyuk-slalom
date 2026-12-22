using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace BuyukSlalom.EditorTools
{
    /// <summary>
    /// Açık sahneye bir pist dosyasından (varsayılan: Assets/Tracks/Track_Test.asset) yarış sahnesini kurar:
    /// çarpışma zemini, geniş arazi ve dağlar, kapılar, ağlar, orman, start ve bitiş alanı, seyirciler,
    /// kayakçı ve efektleri, kamera, ışık ve görsel efektler, yarış yöneticisi.
    /// Kapıları veya eğim profilini değiştirdikten sonra tekrar çalıştırmak pisti yeniden kurar.
    /// </summary>
    // Statik malzeme alanları her kurulumda yeniden atanır; otomatik temizliğe gerek yok.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class TestTrackBuilder
    {
        const string TrackPath = "Assets/Tracks/Track_Test.asset";
        const string RootName = "BuyukSlalom_Pist";
        const float ColliderHalfWidth = 110f;

        // Basit malzemeler
        static Material red, blue, pole, frame, white, ledScreen;
        static Material suit, suitAccent, suitDark, helmet, goggles, glove, ski, skiTop, boot;
        // Çevre ve efekt malzemeleri
        static Material farRing;
        static Material piste, terrain, trunk, needles, branchCards, net, ice, puff, trackMarkMat, farTree, farTreeShade, dye;
        static EnvironmentBuilder.FinishMaterials finishMats;

        [MenuItem("BuyukSlalom/Pisti Kur (açık sahne)")]
        [MenuItem("Tools/BuyukSlalom/Pisti Kur (açık sahne) %&t")] // Ctrl+Alt+T: açık sahnenin parkuru, yoksa test pisti
        public static void Build()
        {
            EnsureFolder("Assets", "Tracks");
            // Bir parkur sahnesi açıksa o parkur yeniden kurulur (katalogdaki tanım yeniden uygulanır), test pisti değil.
            var existing = Object.FindAnyObjectByType<RaceManager>();
            if (existing != null && existing.track != null && AssetDatabase.GetAssetPath(existing.track) != TrackPath)
            {
                var own = existing.track;
                var def = TrackCatalog.Find(own.name);
                if (def != null) { TrackCatalog.Apply(def, own); EditorUtility.SetDirty(own); AssetDatabase.SaveAssets(); }
                BuildInScene(own);
                return;
            }
            var track = AssetDatabase.LoadAssetAtPath<TrackLayout>(TrackPath);
            if (track == null)
            {
                track = ScriptableObject.CreateInstance<TrackLayout>();
                track.CreateDefault();
                AssetDatabase.CreateAsset(track, TrackPath);
            }
            // Gerçekçi fizik modeli sonradan eklendi: eski test pisti dosyasında bu süre yok, bot ölçümü yazılır.
            if (track.referenceTimeRealistic <= 0f)
            {
                track.referenceTimeRealistic = TrackLayout.TestTrackRealisticReference;
                EditorUtility.SetDirty(track);
                AssetDatabase.SaveAssets();
            }
            BuildInScene(track);
        }

        [MenuItem("BuyukSlalom/Grafik: Dokuları Yeniden Üret ve Pisti Kur")]
        public static void RegenerateTexturesAndBuild()
        {
            AssetDatabase.DeleteAsset(ProceduralTextures.Folder);
            Build();
        }

        /// <summary>Verilen pist dosyasını açık sahneye kurar (sahnede önceki pist varsa silinir).</summary>
        public static void BuildInScene(TrackLayout track)
        {
            try
            {
                EnsureFolder("Assets", "Materials");
                EnsureFolder("Assets", "Generated");
                track.InvalidateCache();
                MeshStore.Begin(track.name);
                var shape = new TerrainShape(track);
                var venue = new VenueLayout(Venue.For(track.name), shape);

                Progress("Dokular ve malzemeler", 0.05f);
                CreateMaterials(track, shape, venue);

                var old = GameObject.Find(RootName);
                if (old != null) Object.DestroyImmediate(old);
                var root = new GameObject(RootName);

                Progress("Zemin ve arazi", 0.35f);
                BuildCollider(track, root.transform);
                EnvironmentBuilder.BuildTerrain(shape, root.transform, piste, terrain);
                EnvironmentBuilder.BuildFarRing(shape, root.transform, farRing);

                Progress("Kapılar ve ağlar", 0.5f);
                BuildGates(track, root.transform);
                BuildNets(track, root.transform);
                EnvironmentBuilder.BuildRacingLine(track, root.transform, ice);
                EnvironmentBuilder.BuildPriorTracks(track, root.transform, trackMarkMat);
                EnvironmentBuilder.BuildDyeLines(track, root.transform, dye);

                Progress("Orman", 0.6f);
                int trees = EnvironmentBuilder.BuildForest(shape, root.transform, trunk, needles, branchCards, (x, z) => ForestExcluded(track, x, z) || venue.Occupied(x, z));
                trees += EnvironmentBuilder.BuildFarForest(shape, root.transform, farTree, farTreeShade, venue);

                Progress("Start, bitiş ve seyirciler", 0.8f);
                BuildStartFinish(shape, venue, root.transform);
                int people = EnvironmentBuilder.BuildFinishArea(shape, root.transform, finishMats, venue.Venue);
                people += EnvironmentBuilder.BuildCourseCrew(shape, root.transform, finishMats);

                Progress("Kayakçı, kamera ve ışık", 0.9f);
                var skier = BuildSkier(track, root.transform);
                var cam = SetupCamera(track, skier);
                SceneLook.Apply(cam.GetComponent<Camera>(), root.transform, track.night);
                if (track.night) NightLook.Apply(track, shape, root.transform);

                var rm = new GameObject("YarisYoneticisi").AddComponent<RaceManager>();
                rm.transform.SetParent(root.transform, false);
                rm.track = track;
                rm.skier = skier;
                rm.followCamera = cam;

                MeshStore.End(true);
                Undo.RegisterCreatedObjectUndo(root, "Pisti Kur");
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                Selection.activeGameObject = rm.gameObject;
                Debug.Log($"[BuyukSlalom] Pist kuruldu: {track.gates.Count} kapı, {trees} ağaç, {people} seyirci, referans süre {track.referenceTime:0.0} s. " +
                          "Sahneyi kaydet (Ctrl+S) ve Play'e bas.");
            }
            finally
            {
                MeshStore.End(false); // kurulum yarıda kaldıysa; başarılıysa zaten kapandı
                EditorUtility.ClearProgressBar();
            }
        }

        static void Progress(string info, float p) => EditorUtility.DisplayProgressBar("BuyukSlalom: pist kuruluyor", info, p);

        static bool ForestExcluded(TrackLayout t, float x, float z)
        {
            float ax = Mathf.Abs(x);
            if (z > t.finishZ - 95f && z < t.finishZ + 100f && ax < 85f) return true; // bitiş alanı ve seyirciler
            if (z > -45f && z < 12f && ax < 45f) return true;                         // start alanı
            return false;
        }

        // ------------------------------------------------------------------ Çarpışma zemini

        /// <summary>
        /// Kayakçının üzerinde kaydığı zemin (yalnızca çarpışma, görünmez). Görsel arazi bu bölgede aynı ızgarayı kullanır.
        /// </summary>
        static void BuildCollider(TrackLayout t, Transform parent)
        {
            var shape = new TerrainShape(t);
            float zStart = shape.ZStart, zEnd = shape.ZEnd, dz = TerrainShape.InnerStepZ, dx = TerrainShape.InnerStepX;
            int rows = Mathf.CeilToInt((zEnd - zStart) / dz) + 1;
            int cols = Mathf.CeilToInt(2f * ColliderHalfWidth / dx) + 1;
            var verts = new Vector3[rows * cols];
            for (int r = 0; r < rows; r++)
            {
                float z = zStart + r * dz;
                for (int c = 0; c < cols; c++)
                {
                    float x = -ColliderHalfWidth + c * dx;
                    verts[r * cols + c] = new Vector3(x, t.GetHeight(z) + shape.Bank(x), z);
                }
            }
            var tris = new int[(rows - 1) * (cols - 1) * 6];
            int k = 0;
            for (int r = 0; r < rows - 1; r++)
                for (int c = 0; c < cols - 1; c++)
                {
                    int a = r * cols + c, b = a + 1, d = a + cols, e = d + 1;
                    tris[k++] = a; tris[k++] = d; tris[k++] = b;
                    tris[k++] = b; tris[k++] = d; tris[k++] = e;
                }
            var mesh = new Mesh { name = $"{t.name}_Zemin" };
            if (verts.Length > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh = EnvironmentBuilder.SaveMesh(mesh, $"Assets/Generated/{t.name}_Zemin.asset");

            var go = new GameObject("ZeminCarpisma");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        // ------------------------------------------------------------------ Kapılar

        static void BuildGates(TrackLayout t, Transform parent)
        {
            var root = new GameObject("Kapilar").transform;
            root.SetParent(parent, false);
            var splitSet = new HashSet<int>(t.splitGates);
            for (int i = 0; i < t.gates.Count; i++)
            {
                var g = t.gates[i];
                var m = i % 2 == 0 ? red : blue;
                float side = g.innerX >= 0f ? 1f : -1f;
                var gate = new GameObject($"Kapi_{i + 1:00}" + (splitSet.Contains(i) ? "_AraZaman" : "")).transform;
                gate.SetParent(root, false);
                float y = t.GetHeight(g.z);
                // İç panel merkeze doğru, dış panel dışa doğru uzanır: geçiş aralığı [innerX, OuterX] açık kalır.
                // İç panel tabanından menteşeli (GateFlex): kayakçı yakın geçince yatıp sallanır.
                var hinge = new GameObject("IcPanel").transform;
                hinge.SetParent(gate, false);
                hinge.localPosition = new Vector3(g.innerX, y, g.z);
                Panel(hinge, 0f, -side * 0.75f, 0f, 0f, m);
                var flex = hinge.gameObject.AddComponent<GateFlex>();
                flex.innerX = g.innerX;
                flex.gateZ = g.z;
                flex.side = side;
                Panel(gate, g.OuterX, g.OuterX + side * 0.75f, g.z, y, m);
            }
        }

        static void Panel(Transform parent, float x1, float x2, float z, float y, Material m)
        {
            Prim(PrimitiveType.Cylinder, "Direk", parent, new Vector3(x1, y + 0.9f, z), new Vector3(0.035f, 0.9f, 0.035f), pole);
            Prim(PrimitiveType.Cylinder, "Direk", parent, new Vector3(x2, y + 0.9f, z), new Vector3(0.035f, 0.9f, 0.035f), pole);
            Prim(PrimitiveType.Cube, "Bez", parent, new Vector3((x1 + x2) * 0.5f, y + 1.32f, z), new Vector3(Mathf.Abs(x2 - x1), 0.62f, 0.012f), m);
            Prim(PrimitiveType.Cube, "BezSerit", parent, new Vector3((x1 + x2) * 0.5f, y + 1.6f, z), new Vector3(Mathf.Abs(x2 - x1), 0.06f, 0.016f), white);
        }

        // ------------------------------------------------------------------ Ağlar

        static void BuildNets(TrackLayout t, Transform parent)
        {
            var root = new GameObject("Aglar").transform;
            root.SetParent(parent, false);
            float hx = t.trackWidth * 0.5f + 0.6f;
            // Her taraf tek mesh: direkler arasında üst kenar ~9 cm sarkar (katener yaklaşımı), alt kenar karın hemen
            // üstünde eğimi izler. UV: u = mesafe / 10 m, v = 0..1 (malzeme döşemesi 10 m × 1,2 m'lik eski dörtgenle aynı).
            const float Span = 10f, Bottom = 0.25f, Top = 1.45f, Sag = 0.09f;
            const int Steps = 6;
            foreach (float sx in new[] { -1f, 1f })
            {
                float x = sx * hx;
                var mb = new MeshBuilder(1);
                var n = new Vector3(-sx, 0f, 0f);
                int prevB = -1, prevT = -1;
                float dist = 0f;
                Vector3 prevPos = Vector3.zero;
                float zEnd = t.length + 40f;
                for (float z0 = -10f; z0 < zEnd; z0 += Span)
                {
                    Prim(PrimitiveType.Cylinder, "Direk", root, new Vector3(x, t.GetHeight(z0) + 0.8f, z0), new Vector3(0.05f, 0.8f, 0.05f), pole);
                    for (int k = prevB < 0 ? 0 : 1; k <= Steps; k++)
                    {
                        float s = (float)k / Steps, z = z0 + s * Span;
                        var pos = new Vector3(x, t.GetHeight(z), z);
                        if (prevB >= 0) dist += Vector3.Distance(prevPos, pos);
                        prevPos = pos;
                        float sag = Sag * 4f * s * (1f - s);
                        int ib = mb.Add(pos + Vector3.up * (Bottom + sag * 0.3f), n, new Vector2(dist / Span, 0f));
                        int it = mb.Add(pos + Vector3.up * (Top - sag), n, new Vector2(dist / Span, 1f));
                        if (prevB >= 0)
                        {
                            mb.Tri(0, prevB, prevT, it);
                            mb.Tri(0, prevB, it, ib);
                        }
                        prevB = ib;
                        prevT = it;
                    }
                }
                Prim(PrimitiveType.Cylinder, "Direk", root, prevPos + Vector3.up * 0.8f, new Vector3(0.05f, 0.8f, 0.05f), pole);
                string side = sx < 0f ? "Sol" : "Sag";
                var mesh = EnvironmentBuilder.SaveMesh(mb.ToMesh($"{t.name}_Ag_{side}"), $"Assets/Generated/{t.name}_Ag_{side}.asset");
                var go = new GameObject($"Ag_{side}");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = net;
                mr.shadowCastingMode = ShadowCastingMode.On;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            }
        }

        // ------------------------------------------------------------------ Start ve bitiş

        /// <summary>Merkezin yapıları (<see cref="VenueBuilder"/>) ve bitişteki LED zaman tablosu.</summary>
        static void BuildStartFinish(TerrainShape shape, VenueLayout venue, Transform parent)
        {
            var root = new GameObject("StartBitis").transform;
            root.SetParent(parent, false);
            VenueBuilder.Build(shape, venue, root, finishMats, out var pos, out var rot);

            // Tablo yokuşa (gelen kayakçıya) dönük. Ekran 4:1 (doku 320 × 80).
            var boardFrame = Prim(PrimitiveType.Cube, "ZamanTablosu", root, pos, new Vector3(9.8f, 2.7f, 0.45f), frame, rot);
            var screen = Prim(PrimitiveType.Quad, "ZamanTablosuEkran", root, pos + rot * new Vector3(0f, 0f, -0.235f), new Vector3(9.2f, 2.3f, 1f), ledScreen, rot);
            screen.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            boardFrame.AddComponent<TimingBoard>().screen = screen.GetComponent<MeshRenderer>();
        }

        // ------------------------------------------------------------------ Kayakçı

        static SkierController BuildSkier(TrackLayout t, Transform parent)
        {
            var root = new GameObject("Kayakci");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(0f, t.GetHeight(2f), 2f);
            var sk = root.AddComponent<SkierController>();
            sk.trackHalfWidth = t.trackWidth * 0.5f - 1f;

            // Prosedürel iskeletli model: dönüşte içe yatma, kenara basma, diz bükme ve tuck SkierRig'de.
            sk.visualRoot = null;
            SkierModel.Build(root, sk, new SkierModel.Materials
            {
                suit = suit, suitAccent = suitAccent, suitDark = suitDark, bib = white,
                helmet = helmet, goggles = goggles, strap = glove, skin = finishMats.skin, glove = glove,
                boot = boot, metal = frame, skiTop = white, skiAccent = skiTop, skiDark = ski, pole = pole
            });

            // Manş boyunca kalan kayak izleri (eski 6 saniyelik TrailRenderer'ların yerine).
            var marks = root.AddComponent<SkiTrackMarks>();
            marks.skier = sk;
            marks.material = trackMarkMat;

            BuildSpray(root, sk);
            return sk;
        }

        /// <summary>İnce kar tozu bulutu: büyük, saydam, havada asılı kalıp yavaşça büyüyerek dağılır.</summary>
        static ParticleSystem BuildPowder(GameObject root)
        {
            var go = new GameObject("KarTozuBulutu");
            go.transform.SetParent(root.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 600;
            main.startLifetime = 1.4f;
            main.startSpeed = 0f;
            main.startSize = 1f;
            main.gravityModifier = 0.04f;
            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.55f, 0.55f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.7f, 1f, 1.8f));

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);

            var lim = ps.limitVelocityOverLifetime;
            lim.enabled = true;
            lim.limit = 30f;
            lim.dampen = 0f;
            lim.drag = 2.6f;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = puff;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortingFudge = 2f; // iri parçaların arkasında çizilsin
            return ps;
        }

        /// <summary>Kar püskürtme parçacık sistemi (SkierEffects tarafından elle beslenir).</summary>
        static void BuildSpray(GameObject root, SkierController sk)
        {
            var go = new GameObject("KarPuskurtmesi");
            go.transform.SetParent(root.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1500;
            main.startLifetime = 0.7f;
            main.startSpeed = 0f;
            main.startSize = 0.4f;
            main.gravityModifier = 0.55f;
            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.7f, 0.35f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.9f));

            var lim = ps.limitVelocityOverLifetime;
            lim.enabled = true;
            lim.limit = 40f;
            lim.dampen = 0f;
            lim.drag = 1.8f;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = puff;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;

            var fx = root.AddComponent<SkierEffects>();
            fx.skier = sk;
            fx.powder = BuildPowder(root);
            fx.spray = ps;
            root.AddComponent<SkierAudio>().skier = sk;
            root.AddComponent<SkierHaptics>().skier = sk;
        }

        // ------------------------------------------------------------------ Kamera

        static FollowCamera SetupCamera(TrackLayout t, SkierController skier)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            var fc = cam.GetComponent<FollowCamera>();
            if (fc == null) fc = cam.gameObject.AddComponent<FollowCamera>();
            fc.skier = skier;
            fc.track = t;
            cam.fieldOfView = fc.baseFov;
            var flakes = cam.GetComponent<SpeedFlakes>();
            if (flakes == null) flakes = cam.gameObject.AddComponent<SpeedFlakes>();
            flakes.skier = skier;
            flakes.material = puff;
            Vector3 p = skier.transform.position;
            cam.transform.position = p + new Vector3(0f, 4f, -8f);
            cam.transform.LookAt(p + new Vector3(0f, -1f, 8f));
            EditorUtility.SetDirty(cam.gameObject);
            return fc;
        }

        // ------------------------------------------------------------------ Malzemeler

        static void CreateMaterials(TrackLayout t, TerrainShape shape, VenueLayout venue)
        {
            red = GfxMaterials.Lit("KapiKirmizi", new Color(0.85f, 0.08f, 0.08f), 0.3f);
            blue = GfxMaterials.Lit("KapiMavi", new Color(0.08f, 0.22f, 0.85f), 0.3f);
            pole = GfxMaterials.Lit("Direk", new Color(0.12f, 0.12f, 0.13f), 0.5f);
            frame = GfxMaterials.Lit("Cerceve", new Color(0.18f, 0.19f, 0.21f), 0.35f, 0.3f);
            // Varsayılan doku siyah: tablo çalışma zamanında dokusunu alana kadar (editörde, ilk karede) sönük görünür.
            var black = new Color[16];
            for (int i = 0; i < black.Length; i++) black[i] = new Color(0.015f, 0.015f, 0.02f);
            ledScreen = GfxMaterials.Unlit("ZamanTablosu", new Color(1.9f, 1.9f, 1.9f), ProceduralTextures.Save("LedSonuk", 4, 4, black, ProceduralTextures.Kind.Color, aniso: 0));
            white = GfxMaterials.Lit("Beyaz", new Color(0.92f, 0.93f, 0.95f), 0.3f);

            // Yarış tulumu: kaplamalı kumaş, hafif parlak ama plastik gibi keskin yansımasız.
            suit = GfxMaterials.Lit("Tulum", new Color(0.85f, 0.1f, 0.1f), 0.42f);
            suitAccent = GfxMaterials.Lit("TulumBeyaz", new Color(0.92f, 0.92f, 0.95f), 0.42f);
            suitDark = GfxMaterials.Lit("TulumKoyu", new Color(0.08f, 0.08f, 0.12f), 0.5f);
            helmet = GfxMaterials.Lit("Kask", new Color(0.95f, 0.95f, 0.97f), 0.85f);
            goggles = GfxMaterials.Lit("Gozluk", new Color(1f, 0.6f, 0.1f), 0.95f, 0.6f);
            glove = GfxMaterials.Lit("Eldiven", new Color(0.05f, 0.05f, 0.06f), 0.3f);
            ski = GfxMaterials.Lit("Kayak", new Color(0.08f, 0.08f, 0.09f), 0.7f);
            skiTop = GfxMaterials.Lit("KayakUst", new Color(0.9f, 0.15f, 0.1f), 0.7f);
            boot = GfxMaterials.Lit("Bot", new Color(0.93f, 0.93f, 0.95f), 0.72f);

            // Dokular: pist ve toz kar bir kez üretilir; arazi renk haritası her kurulumda pist şekline göre yenilenir.
            var pAlb = LoadTex("Pist_Renk2");
            var pNrm = LoadTex("Pist_Normal2");
            if (pAlb == null || pNrm == null) ProceduralTextures.Piste(out pAlb, out pNrm);
            var dAlb = LoadTex("TozKar_Detay");
            var dNrm = LoadTex("TozKar_DetayNormal");
            if (dAlb == null || dNrm == null) ProceduralTextures.PowderDetail(out dAlb, out dNrm);
            var netTex = LoadTex("Ag2") ?? ProceduralTextures.Net();
            var puffTex = LoadTex("KarTozu") ?? ProceduralTextures.Puff();
            var trackTex = LoadTex("KayakIzi") ?? ProceduralTextures.SkiTrack();
            // Uzak gölgeler sahnenin ana ışığıyla pişirilir: gece parkurunda ay.
            var bakeLight = t.night ? NightLook.MoonDirection : SceneLook.SunDirection;
            var macro = ProceduralTextures.TerrainMacro($"{t.name}_Arazi_Renk", shape.Height, shape.X0, shape.X1, shape.Z0, shape.Z1,
                shape.TreeLine, shape.ZEnd, bakeLight, out var macroNormal, forestScale: venue.ForestTint);

            float tile = ProceduralTextures.PisteTileMeters;
            // Kar koşulu görünüşe de yansır: buzlu pist parlak ve hafif mavimsi (ratrak izleri daha silik), yumuşak kar mat.
            bool icy = t.snowGrip < 0.95f, soft = t.snowFriction > 1.04f;
            piste = GfxMaterials.LitTextured(icy ? "Pist_Buzlu" : soft ? "Pist_Yumusak" : "Pist",
                icy ? new Color(0.9f, 0.95f, 1f) : Color.white, icy ? 0.66f : soft ? 0.3f : 0.42f,
                pAlb, pNrm, new Vector2(1f / tile, 1f / tile), icy ? 0.5f : soft ? 0.9f : 0.75f);
            // Pist üzerinde 30 m'lik geniş detay: 12 m'lik karo tekrarını kırar (normali zayıf: iri lekeler yapmasın).
            GfxMaterials.AddDetail(piste, dAlb, dNrm, new Vector2(tile / 30f, tile / 30f), 0.2f);
            GfxMaterials.UseSnowShader(piste);

            float W = shape.X1 - shape.X0, D = shape.Z1 - shape.Z0;
            // Arazi ve uzak dağ malzemeleri parkura özel (renk haritaları pist şekline bağlı; parkurlar birbirini ezmesin).
            string matPrefix = t.name == "Track_Test" ? "" : t.name + "_";
            terrain = GfxMaterials.LitTextured(matPrefix + "Arazi", Color.white, 0.3f, macro, macroNormal, new Vector2(1f / W, 1f / D), 0.8f,
                new Vector2(-shape.X0 / W, -shape.Z0 / D));
            GfxMaterials.UseSnowShader(terrain);
            // Pürüzsüzlük renk dokusunun alfasından: kaya mat, kar parlak.
            terrain.SetFloat("_SmoothnessTextureChannel", 1f);
            terrain.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            EditorUtility.SetDirty(terrain);
            // Uzak dağ halkası: kendi (seyrek, 2048 px ≈ 11 m/piksel) renk haritası, aynı güneşle pişmiş gölgeler.
            var ringMacro = ProceduralTextures.TerrainMacro($"{t.name}_UzakDag_Renk", shape.RingHeight, shape.RX0, shape.RX1, shape.RZ0, shape.RZ1,
                shape.TreeLine, -1e9f, bakeLight, out var ringNormal, 2048, 32f, 46f);
            float RW = shape.RX1 - shape.RX0, RD = shape.RZ1 - shape.RZ0;
            farRing = GfxMaterials.LitTextured(matPrefix + "UzakDag", Color.white, 0.2f, ringMacro, ringNormal, new Vector2(1f / RW, 1f / RD), 0.5f,
                new Vector2(-shape.RX0 / RW, -shape.RZ0 / RD));
            // Yükseklikle incelen pus (BuyukSlalom/UzakDag): zirveler keskin, etekler puslu. Shader yoksa Lit kalır.
            var farShader = Shader.Find("BuyukSlalom/UzakDag");
            if (farShader != null)
            {
                farRing.shader = farShader;
                farRing.SetTexture("_BaseMap", ringMacro);
                farRing.SetTextureScale("_BaseMap", new Vector2(1f / RW, 1f / RD));
                farRing.SetTextureOffset("_BaseMap", new Vector2(-shape.RX0 / RW, -shape.RZ0 / RD));
                farRing.SetTexture("_BumpMap", ringNormal);
                farRing.SetFloat("_BumpScale", 0.5f);
                farRing.SetFloat("_HazeRef", t.GetHeight(t.finishZ));
                farRing.SetFloat("_HazeScale", 1200f);
                farRing.SetVector("_MainBounds", new Vector4(shape.X0, shape.X1, shape.Z0, shape.Z1));
                EditorUtility.SetDirty(farRing);
            }

            float pt = ProceduralTextures.PowderTileMeters;
            GfxMaterials.AddDetail(terrain, dAlb, dNrm, new Vector2(W / pt, D / pt), 0.9f);

            trunk = GfxMaterials.Lit("AgacGovde", new Color(0.27f, 0.18f, 0.12f), 0.1f);
            // İç koni: dal kartlarının arasından görünen koyu, gölgeli ağaç içi.
            needles = GfxMaterials.Lit("AgacYaprak", new Color(0.05f, 0.11f, 0.07f), 0.02f);
            // Dal dokusu her kurulumda yeniden çizilir (hızlı; ayar değişiklikleri doğrudan yansır).
            var branchTex = ProceduralTextures.FirBranch();
            branchCards = GfxMaterials.LitCutout("AgacDal", Color.white, 0.08f, branchTex, Vector2.one, 0.45f);
            // Uzak orman kartları; dağ gölgesindekiler arazi dokusundaki pişmiş gölgeyle aynı tonla çarpılır.
            var farTreeTex = ProceduralTextures.FarFirCard();
            farTree = GfxMaterials.LitCutout("UzakAgac", Color.white, 0.05f, farTreeTex, Vector2.one, 0.5f);
            farTreeShade = GfxMaterials.LitCutout("UzakAgacGolge", new Color(0.52f, 0.59f, 0.76f), 0.05f, farTreeTex, Vector2.one, 0.5f);
            net = GfxMaterials.LitCutout("Ag", new Color(0.95f, 0.35f, 0.08f), 0.1f, netTex, new Vector2(62f, 7.5f));
            // Kazınmış buz: çevresindeki kardan biraz koyu ve parlak; yarış çizgisini okutur ama otoyol gibi durmaz.
            // Yarış izi: kayak olukları, sıyrılmış parlak buz, kenarda gevşek kar (renk + normal + pürüzsüzlük).
            var wAlb = LoadTex("YarisIzi_Renk");
            var wNrm = LoadTex("YarisIzi_Normal");
            var wGls = LoadTex("YarisIzi_Parlaklik");
            if (wAlb == null || wNrm == null || wGls == null) ProceduralTextures.RaceWear(out wAlb, out wNrm, out wGls);
            ice = GfxMaterials.LitTransparent("BuzSeridi", Color.white, 1f, wAlb);
            GfxMaterials.AddNormalAndGloss(ice, wNrm, 1f, wGls);
            puff = GfxMaterials.ParticleAlpha("KarTozu", puffTex, new Color(0.92f, 0.94f, 1f, 1f));
            trackMarkMat = GfxMaterials.ParticleMultiply("KayakIziKalici", trackTex, new Color(0.56f, 0.63f, 0.79f, 1f));
            // Mavi boya: karı çarparak boyar (gölgede de doğru ton); yarış izinden önce çizilir, iz boyayı örter.
            dye = GfxMaterials.ParticleMultiply("MaviBoya", ProceduralTextures.DyeSpray(), new Color(0.16f, 0.36f, 0.95f, 1f));
            dye.renderQueue = 2995;
            EditorUtility.SetDirty(dye);

            var jacketColors = new[]
            {
                // Kırmızı, lacivert, sarı, yeşil, beyaz, siyah, turuncu, gri (kış montu tonları; seyirciler en çok koyu renk giyer).
                new Color(0.66f, 0.07f, 0.08f), new Color(0.07f, 0.12f, 0.32f), new Color(0.86f, 0.68f, 0.1f), new Color(0.07f, 0.28f, 0.16f),
                new Color(0.86f, 0.87f, 0.89f), new Color(0.045f, 0.045f, 0.055f), new Color(0.86f, 0.36f, 0.07f), new Color(0.3f, 0.32f, 0.35f)
            };
            var jackets = new Material[jacketColors.Length];
            for (int i = 0; i < jackets.Length; i++) jackets[i] = GfxMaterials.Lit($"Mont_{i}", jacketColors[i], 0.25f);
            finishMats = new EnvironmentBuilder.FinishMaterials
            {
                jackets = jackets,
                skin = GfxMaterials.Lit("Ten", new Color(0.85f, 0.65f, 0.52f), 0.3f),
                stand = GfxMaterials.Lit("Tribun", new Color(0.55f, 0.56f, 0.58f), 0.15f),
                frame = frame,
                screen = GfxMaterials.Lit("Ekran", new Color(0.03f, 0.08f, 0.2f), 0.92f),
                led = ledScreen,
                boards = new[]
                {
                    GfxMaterials.Lit($"Merkez_{t.name}_1", venue.Venue.main, 0.4f),
                    white,
                    GfxMaterials.Lit($"Merkez_{t.name}_2", venue.Venue.accent, 0.4f)
                }
            };
        }

        static Texture2D LoadTex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{ProceduralTextures.Folder}/{name}.png");

        // ------------------------------------------------------------------ Yardımcılar

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material m, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        /// <summary>İki nokta arasında uzanan kapsül/silindir uzuv. thickness: (genişlik x, derinlik z).</summary>
        static GameObject Limb(string name, Transform parent, Vector3 a, Vector3 b, Vector2 thickness, Material m, PrimitiveType type = PrimitiveType.Capsule)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            return Prim(type, name, parent, (a + b) * 0.5f, new Vector3(thickness.x, len * 0.5f, thickness.y), m,
                Quaternion.FromToRotation(Vector3.up, d));
        }

        static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
        }
    }
}
