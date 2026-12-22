using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BuyukSlalom.EditorTools
{
    /// <summary>Pistin çevresi: geniş arazi ve dağlar, karlı çam ormanı, bitiş alanı ve seyirciler, yarış çizgisi.</summary>
    public static class EnvironmentBuilder
    {
        // ------------------------------------------------------------------ Arazi

        /// <summary>
        /// Görsel arazi: pist bölgesinde çarpışma zeminiyle aynı ızgara (dikişsiz), dışarı doğru seyrelen hücrelerle
        /// ±1,7 km'ye kadar vadi ve dağlar. Alt mesh 0 = pist (ratrak karı), 1 = arazi.
        /// </summary>
        public static void BuildTerrain(TerrainShape s, Transform parent, Material piste, Material terrain)
        {
            var t = s.Track;
            // Uzakta en fazla 40 m: 60 m'de sırtlar (en ince sırt gürültüsü ~36 m) bitişten yukarı bakınca köşeli görünüyordu.
            var xs = Axis(-TerrainShape.InnerHalfWidth, TerrainShape.InnerHalfWidth, TerrainShape.InnerStepX, s.X0, s.X1, 5f, 1.15f, 40f);
            // z ekseninde pist dışında da sık adım (16 m): x yönündeki 4 m'lik pist ızgarası ile birlikte uzun ince
            // üçgenler oluşmasın; aksi hâlde vadi sonundaki yamaçlarda aşağı bakışta dikey gölge çizgileri görünür.
            var zs = Axis(s.ZStart, s.ZEnd, TerrainShape.InnerStepZ, s.Z0, s.Z1, 4f, 1.15f, 16f);
            int cols = xs.Count, rows = zs.Count;

            var b = new MeshBuilder(2);
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                    b.Add(new Vector3(xs[c], s.Height(xs[c], zs[r]), zs[r]), Vector3.up, new Vector2(xs[c], zs[r]));

            float pisteHalf = t.trackWidth * 0.5f + 5f;
            for (int r = 0; r < rows - 1; r++)
            {
                float zc = (zs[r] + zs[r + 1]) * 0.5f;
                for (int c = 0; c < cols - 1; c++)
                {
                    float xc = (xs[c] + xs[c + 1]) * 0.5f;
                    int sub = Mathf.Abs(xc) < pisteHalf && zc > -40f && zc < s.ZEnd ? 0 : 1;
                    int a = r * cols + c, bb = a + 1, d = a + cols, e = d + 1;
                    b.Tri(sub, a, d, bb);
                    b.Tri(sub, bb, d, e);
                }
            }
            var mesh = b.ToMesh($"{t.name}_Arazi");
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh = SaveMesh(mesh, $"Assets/Generated/{t.name}_Arazi.asset");

            var go = new GameObject("Arazi");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = new[] { piste, terrain };
            // Çift yüzlü gölge: güneşe bakan yamaç gölge kademesinin dışında kalınca yalnız güneşe sırtı dönük yüzler
            // gölge haritasına girer; tek yüzlüde bunlar atlanıyor, derin vadide pistin üstüne keskin kenarlı ışık
            // lekesi düşüyordu (Buz Duvarı, bitişten yukarı bakış).
            mr.shadowCastingMode = ShadowCastingMode.TwoSided;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        /// <summary>İç bölgede sabit adım (çarpışma zeminiyle aynı formül), dışarıda büyüyen adım.</summary>
        /// <summary>
        /// Uzak dağ halkası: ana arazinin çevresinde 11 km'ye uzanan, seyrek ızgaralı tek mesh. Gölge düşürmez;
        /// gölgeleri ve rengi kendi makro dokusunda pişmiştir, sis onu uzaklıkla soluklaştırır.
        /// </summary>
        public static void BuildFarRing(TerrainShape s, Transform parent, Material mat)
        {
            var xs = RingAxis(s.X0, s.X1, s.RX0, s.RX1);
            var zs = RingAxis(s.Z0, s.Z1, s.RZ0, s.RZ1);
            int cols = xs.Count, rows = zs.Count;
            var b = new MeshBuilder(1);
            // Normaller ızgara adımına yakın aralıkla örneklenir: daha ince ayrıntı geometride yokken gölgelemeye
            // girerse köşeli ve benekli görünür (ince ayrıntıyı makro dokunun normal haritası taşır).
            const float e = 60f;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    float x = xs[c], z = zs[r];
                    float h = s.RingHeight(x, z);
                    var n = new Vector3(s.RingHeight(x - e, z) - s.RingHeight(x + e, z), 2f * e,
                                        s.RingHeight(x, z - e) - s.RingHeight(x, z + e)).normalized;
                    b.Add(new Vector3(x, h, z), n, new Vector2(x, z));
                }
            const float shrink = 250f;
            bool Inside(float x, float z) => x > s.X0 + shrink && x < s.X1 - shrink && z > s.Z0 + shrink && z < s.Z1 - shrink;
            for (int r = 0; r < rows - 1; r++)
                for (int c = 0; c < cols - 1; c++)
                {
                    if (Inside(xs[c], zs[r]) && Inside(xs[c + 1], zs[r]) && Inside(xs[c], zs[r + 1]) && Inside(xs[c + 1], zs[r + 1])) continue;
                    int a = r * cols + c, bb = a + 1, d = a + cols, f = d + 1;
                    b.Tri(0, a, d, bb);
                    b.Tri(0, bb, d, f);
                }
            var mesh = SaveMesh(b.ToMesh($"{s.Track.name}_UzakDaglar", true), $"Assets/Generated/{s.Track.name}_UzakDaglar.asset");
            var go = new GameObject("UzakDaglar");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        /// <summary>Halka ızgarası ekseni: ana arazi içinde 200 m, sınırdan dışarı 60 m'den başlayıp 120 m'ye büyüyen adım.</summary>
        static List<float> RingAxis(float a, float b, float lo, float hi)
        {
            var inner = new List<float>();
            int n = Mathf.Max(1, Mathf.CeilToInt((b - a) / 200f));
            for (int i = 0; i <= n; i++) inner.Add(Mathf.Lerp(a, b, (float)i / n));
            var before = new List<float>();
            float p = a, st = 60f;
            while (p > lo + 0.01f) { st = Mathf.Min(st * 1.12f, 120f); p = Mathf.Max(lo, p - st); before.Add(p); }
            before.Reverse();
            before.AddRange(inner);
            p = b; st = 60f;
            while (p < hi - 0.01f) { st = Mathf.Min(st * 1.12f, 120f); p = Mathf.Min(hi, p + st); before.Add(p); }
            return before;
        }

        static List<float> Axis(float innerMin, float innerMax, float innerStep, float outerMin, float outerMax, float step0, float growth, float maxStep)
        {
            var inner = new List<float>();
            int n = Mathf.CeilToInt((innerMax - innerMin) / innerStep) + 1;
            for (int i = 0; i < n; i++) inner.Add(innerMin + i * innerStep);
            float last = inner[inner.Count - 1];

            var before = new List<float>();
            float p = innerMin, st = step0;
            while (p > outerMin + 0.01f) { st = Mathf.Min(st * growth, maxStep); p = Mathf.Max(outerMin, p - st); before.Add(p); }
            before.Reverse();

            var after = new List<float>();
            p = last; st = step0;
            while (p < outerMax - 0.01f) { st = Mathf.Min(st * growth, maxStep); p = Mathf.Min(outerMax, p + st); after.Add(p); }

            before.AddRange(inner);
            before.AddRange(after);
            return before;
        }

        // ------------------------------------------------------------------ Orman

        /// <summary>
        /// Karlı ladinler: dal kartlı ağaç türleri üretilir, ağaçlar parçalar (chunk) hâlinde tek mesh'te birleştirilir.
        /// Piste yakın ağaçlar sık dallı, uzaktakiler seyrek dallı türlerden seçilir.
        /// Malzemeler: gövde, koyu iç koni (dalların arkasındaki boşluğu doldurur), alfa kesmeli dal kartları.
        /// </summary>
        public static int BuildForest(TerrainShape s, Transform parent, Material trunk, Material core, Material branch,
            System.Func<float, float, bool> excluded)
        {
            var t = s.Track;
            var near = new MeshBuilder[5];
            var far = new MeshBuilder[4];
            for (int i = 0; i < near.Length; i++) near[i] = FirTree(new System.Random(100 + i), 0.42f);
            for (int i = 0; i < far.Length; i++) far[i] = FirTree(new System.Random(200 + i), 0.8f);

            // Parkura özel yerleşim (test pisti eski tohumla aynı kalır) ve yoğunluk: koridor parkurunda ağaçlar ağın
            // hemen arkasından başlar ve pistin yakınında toplanır; açık yamaçta seyrek.
            var rnd = new System.Random(11 + t.scenerySeed);
            float fd = Mathf.Clamp(t.forestDensity, 0.2f, 2.5f);
            bool corridor = fd > 1.3f;
            var chunks = new Dictionary<int, MeshBuilder>();
            float minX = t.trackWidth * 0.5f + (corridor ? 3f : 6f), maxX = 330f;
            float nearBias = corridor ? 2.6f : 1.7f;
            int cap = Mathf.RoundToInt(2200f * Mathf.Max(fd, 0.2f));
            int attempts = Mathf.RoundToInt(9000f * Mathf.Max(fd, 1f));
            int placed = 0;
            var spots = new List<Vector2>();
            for (int i = 0; i < attempts && placed < cap; i++)
            {
                float x, z;
                // Doğal görünüm için ağaçların yarısından fazlası mevcut bir ağacın yakınına (küme) düşer.
                if (spots.Count > 20 && rnd.NextDouble() < 0.6)
                {
                    var o = spots[rnd.Next(spots.Count)];
                    float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = 3f + (float)rnd.NextDouble() * 8f;
                    x = o.x + Mathf.Cos(a) * d; z = o.y + Mathf.Sin(a) * d;
                }
                else
                {
                    z = -150f + (float)rnd.NextDouble() * (t.length + 450f);
                    x = (rnd.Next(2) == 0 ? -1f : 1f) * Mathf.Lerp(minX, maxX, Mathf.Pow((float)rnd.NextDouble(), nearBias));
                }
                float side = Mathf.Sign(x), ax = Mathf.Abs(x);
                if (ax < minX || ax > maxX + 20f || z < -160f || z > t.length + 320f) continue;
                if (excluded != null && excluded(x, z)) continue;
                float y = s.Height(x, z);
                float density = Mathf.Lerp(0.3f, 1f, Mathf.InverseLerp(s.TreeLine + 140f, s.TreeLine - 10f, y)) * Mathf.Min(fd, 1f);
                if (rnd.NextDouble() > density) continue;
                float slope = Mathf.Abs(s.Height(x + 2f, z) - s.Height(x - 2f, z)) * 0.25f;
                if (slope > 1.1f) continue;

                var v = ax < 110f ? near[rnd.Next(near.Length)] : far[rnd.Next(far.Length)];
                float sc = 0.7f + (float)rnd.NextDouble() * 0.65f;
                var rot = Quaternion.Euler(((float)rnd.NextDouble() - 0.5f) * 4f, (float)rnd.NextDouble() * 360f, ((float)rnd.NextDouble() - 0.5f) * 4f);
                var m = Matrix4x4.TRS(new Vector3(x, y - 0.3f, z), rot, Vector3.one * sc);
                int key = (side > 0f ? 10000 : 0) + Mathf.FloorToInt((z + 300f) / 120f) * 2 + (ax > 110f ? 1 : 0);
                if (!chunks.TryGetValue(key, out var cb)) chunks[key] = cb = new MeshBuilder(3);
                cb.Append(v, m);
                spots.Add(new Vector2(x, z));
                placed++;
            }

            var root = new GameObject("Orman").transform;
            root.SetParent(parent, false);
            int idx = 0;
            foreach (var kv in chunks.OrderBy(k => k.Key))
            {
                var mesh = SaveMesh(kv.Value.ToMesh($"{t.name}_Orman_{idx}"), $"Assets/Generated/{t.name}_Orman_{idx}.asset");
                var go = new GameObject($"Orman_{idx:00}");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = new[] { trunk, core, branch };
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                idx++;
            }
            return placed;
        }

        /// <summary>
        /// Tek ladin: gövde (0), koyu iç koni (1), dal kartları (2). Dallar halkalar hâlinde dizilir;
        /// alttakiler uzun ve sarkık, üsttekiler kısa ve dik. spacing: halkalar arası mesafe (m).
        /// </summary>
        /// <summary>
        /// Uzak orman: ayrıntılı ağaçların bittiği yerden itibaren (vadi sonu, pistten uzak yamaçlar) arazi dokusundaki
        /// orman maskesine göre dağıtılan, çapraz iki karttan oluşan ucuz ağaçlar (ağaç başına 4 üçgen). Doku tek başına
        /// uzaktan bulanık gri bir leke gibi görünüyordu; kartlar ormana siluet ve doku kazandırır. Dağ gölgesinde kalan
        /// ağaçlar (güneşe ışın yürütülerek bulunur) dokudaki pişmiş gölgeyle aynı tonda, koyu malzemeyle çizilir.
        /// </summary>
        public static int BuildFarForest(TerrainShape s, Transform parent, Material lit, Material shaded, VenueLayout venue)
        {
            var t = s.Track;
            const float NearMaxX = 350f, XMax = 950f, Cell = 400f;
            const int MaxTrees = 16000;
            float nearEndZ = s.ZEnd + 30f, zMin = -200f, zMax = Mathf.Min(s.Z1 - 100f, s.ZEnd + 1700f);
            var sun = SceneLook.SunDirection.normalized;
            var rnd = new System.Random(23);
            var chunks = new Dictionary<int, MeshBuilder>();
            int placed = 0;
            for (int i = 0; i < 600000 && placed < MaxTrees; i++)
            {
                float x = ((float)rnd.NextDouble() * 2f - 1f) * XMax;
                float z = zMin + (float)rnd.NextDouble() * (zMax - zMin);
                if (Mathf.Abs(x) < NearMaxX && z > -160f && z < nearEndZ) continue; // ayrıntılı orman bölgesi
                float y = s.Height(x, z);
                float gx = (s.Height(x + 2f, z) - s.Height(x - 2f, z)) * 0.25f;
                float gz = (s.Height(x, z + 2f) - s.Height(x, z - 2f)) * 0.25f;
                float slope = Mathf.Atan(Mathf.Sqrt(gx * gx + gz * gz)) * Mathf.Rad2Deg;
                float cover = ProceduralTextures.ForestCover(x, z, y, slope, s.TreeLine, s.ZEnd) * venue.ForestTint(x, z);
                if (venue.Occupied(x, z)) continue;
                if (rnd.NextDouble() > cover) continue;

                bool inShadow = !SunVisible(s, new Vector3(x, y + 6f, z), sun);
                float h = 10f + (float)rnd.NextDouble() * 7f;
                float w = h * (0.4f + (float)rnd.NextDouble() * 0.12f);
                int key = Mathf.FloorToInt((x + 4000f) / Cell) * 1000 + Mathf.FloorToInt((z + 4000f) / Cell);
                if (!chunks.TryGetValue(key, out var cb)) chunks[key] = cb = new MeshBuilder(2);
                CrossCard(cb, inShadow ? 1 : 0, new Vector3(x, y - 0.4f, z), (float)rnd.NextDouble() * Mathf.PI, w, h);
                placed++;
            }

            var root = new GameObject("UzakOrman").transform;
            root.SetParent(parent, false);
            int idx = 0;
            foreach (var kv in chunks.OrderBy(k => k.Key))
            {
                var mesh = SaveMesh(kv.Value.ToMesh($"{t.name}_UzakOrman_{idx}"), $"Assets/Generated/{t.name}_UzakOrman_{idx}.asset");
                var go = new GameObject($"UzakOrman_{idx:00}");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = new[] { lit, shaded };
                mr.shadowCastingMode = ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                idx++;
            }
            return placed;
        }

        /// <summary>Noktadan güneşe doğru arazi yüksekliğinin üstünde kalıyor mu (artan adımlı ışın yürütme).</summary>
        static bool SunVisible(TerrainShape s, Vector3 p, Vector3 sun)
        {
            float d = 6f;
            for (int k = 0; k < 120; k++)
            {
                var q = p + sun * d;
                if (q.x < s.X0 || q.x > s.X1 || q.z < s.Z0 || q.z > s.Z1) return true;
                if (s.Height(q.x, q.z) > q.y) return false;
                d = d * 1.06f + 3f;
            }
            return true;
        }

        /// <summary>Dipten yukarı çapraz iki dikey kart. Normaller kenarlara doğru yatık: güneşe bakan yarı daha aydınlık.</summary>
        static void CrossCard(MeshBuilder b, int s, Vector3 p, float angle, float w, float h)
        {
            var top = Vector3.up * h;
            for (int q = 0; q < 2; q++)
            {
                float a = angle + q * Mathf.PI * 0.5f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var d = dir * (w * 0.5f);
                var nl = (Vector3.up * 0.8f - dir * 0.6f).normalized;
                var nr = (Vector3.up * 0.8f + dir * 0.6f).normalized;
                int i0 = b.Add(p - d, nl, new Vector2(0f, 0f));
                int i1 = b.Add(p + d, nr, new Vector2(1f, 0f));
                int i2 = b.Add(p + d + top, nr, new Vector2(1f, 1f));
                int i3 = b.Add(p - d + top, nl, new Vector2(0f, 1f));
                b.Tri(s, i0, i2, i1);
                b.Tri(s, i0, i3, i2);
            }
        }

        static MeshBuilder FirTree(System.Random rnd, float spacing)
        {
            float R() => (float)rnd.NextDouble();
            var b = new MeshBuilder(3);
            var id = Matrix4x4.identity;
            float H = 9f + R() * 6f;
            float maxR = H * (0.2f + R() * 0.05f);
            b.Cylinder(0, id, -0.4f, H * 0.75f, 0.03f * H, 0.05f, 7);
            b.Cone(1, id, 1.2f, maxR * 0.22f, H - 4f, 7, rnd, 0.15f, 0f, false);

            float y = 0.8f + R() * 0.3f, phase = R() * 360f;
            while (y < H - 0.7f)
            {
                float f = Mathf.Clamp01((y - 0.8f) / (H - 1.5f));
                float L = Mathf.Lerp(maxR, 0.35f, Mathf.Pow(f, 0.85f));
                int n = f > 0.85f ? 4 : 5 + rnd.Next(2);
                for (int k = 0; k < n; k++)
                {
                    float az = phase + k * 360f / n + (R() - 0.5f) * 30f;
                    float droop = Mathf.Lerp(30f, 8f, f) + R() * 10f;
                    BranchCard(b, 2, y + (R() - 0.5f) * spacing * 0.35f, az, L * (0.82f + 0.36f * R()), droop, 16f);
                }
                phase += 180f / n + R() * 25f;
                y += spacing * Mathf.Lerp(1f, 0.7f, f);
            }
            // Tepe sürgünü: dik, çapraz iki kart.
            BranchCard(b, 2, H - 1.4f, 0f, 1.6f, -90f, 0f, 0.3f);
            BranchCard(b, 2, H - 1.4f, 90f, 1.6f, -90f, 0f, 0.3f);
            return b;
        }

        /// <summary>
        /// Gövdeden dışarı uzanan dal kartı: ortası sap, iki yarısı fold derecesi aşağı kırık (çatı gibi).
        /// Normaller kart normali ile ağaç ekseninden dışarı yönün karışımıdır: ağaç hacimli gölgelenir.
        /// </summary>
        static void BranchCard(MeshBuilder b, int s, float y, float azimuth, float length, float droopDeg, float foldDeg, float widthScale = 1f)
        {
            float az = azimuth * Mathf.Deg2Rad, dr = droopDeg * Mathf.Deg2Rad;
            var dirH = new Vector3(Mathf.Sin(az), 0f, Mathf.Cos(az));
            var axis = dirH * Mathf.Cos(dr) + Vector3.down * Mathf.Sin(dr);
            var side = new Vector3(Mathf.Cos(az), 0f, -Mathf.Sin(az));
            var up = Vector3.Cross(axis, side).normalized;
            if (up.y < 0f || (Mathf.Abs(up.y) < 1e-3f && Vector3.Dot(up, dirH) < 0f)) up = -up;
            float w = (0.4f * length + 0.12f) * widthScale;
            float fold = foldDeg * Mathf.Deg2Rad;
            var eR = (side * Mathf.Cos(fold) - up * Mathf.Sin(fold)) * w;
            var eL = (-side * Mathf.Cos(fold) - up * Mathf.Sin(fold)) * w;
            var B = dirH * 0.06f + Vector3.up * y;
            var T = B + axis * length;
            var radial = droopDeg < -80f ? Vector3.up : dirH;
            Vector3 N(Vector3 e)
            {
                var cn = Vector3.Cross(axis, e).normalized;
                if (cn.y < 0f) cn = -cn;
                return (cn * 0.55f + radial * 0.55f + Vector3.up * 0.25f).normalized;
            }
            var nL = N(eL); var nR = N(eR);
            int a0 = b.Add(B + eL, nL, new Vector2(0f, 0f)), a1 = b.Add(B, nL, new Vector2(0.5f, 0f)),
                a2 = b.Add(T, nL, new Vector2(0.5f, 1f)), a3 = b.Add(T + eL, nL, new Vector2(0f, 1f));
            b.Tri(s, a0, a1, a2); b.Tri(s, a0, a2, a3);
            int c0 = b.Add(B, nR, new Vector2(0.5f, 0f)), c1 = b.Add(B + eR, nR, new Vector2(1f, 0f)),
                c2 = b.Add(T + eR, nR, new Vector2(1f, 1f)), c3 = b.Add(T, nR, new Vector2(0.5f, 1f));
            b.Tri(s, c0, c1, c2); b.Tri(s, c0, c2, c3);
        }
        // ------------------------------------------------------------------ Bitiş alanı

        public struct FinishMaterials
        {
            public Material[] jackets;   // 8 mont rengi
            public Material skin, stand, frame, screen;
            public Material led;         // LED sonuç ekranı (ışıksız, doku çalışma zamanında)
            public Material[] boards;    // 3 reklam panosu rengi (logo yok)
        }

        internal const int SubSkin = 8, SubStand = 9, SubBoard0 = 10, SubFrame = 13, SubScreen = 14, SubCount = 15;

        /// <summary>İnsan figürlü örgülerin malzeme dizisi (alt örgü sırasıyla).</summary>
        internal static Material[] CrewMaterials(FinishMaterials m)
        {
            var list = new List<Material>(m.jackets) { m.skin, m.stand };
            list.AddRange(m.boards);
            list.Add(m.frame);
            list.Add(m.screen);
            return list.ToArray();
        }

        /// <summary>
        /// Tribünler, oturan ve ayakta seyirciler, A panolar, sonuç ekranı. Tribünün biçimi ve kalabalık merkeze göre:
        /// bölgesel yarışta yalnız ağ kenarında birkaç sıra insan, büyük yarışta sonu kapalı at nalı.
        /// </summary>
        public static int BuildFinishArea(TerrainShape s, Transform parent, FinishMaterials mats, Venue venue)
        {
            var t = s.Track;
            var rnd = new System.Random(23);
            var b = new MeshBuilder(SubCount);
            // Seyirciler ayrı gruplarda (oturan 3, ayakta 3): her grup kendi ritmiyle zıplar (CrowdCheer).
            const int Groups = 3;
            var seated = new MeshBuilder[Groups];
            var standing = new MeshBuilder[Groups];
            for (int i = 0; i < Groups; i++) { seated[i] = new MeshBuilder(SubCount); standing[i] = new MeshBuilder(SubCount); }
            float hw = t.trackWidth * 0.5f;
            int people = 0;
            bool narrowArch = venue.arch == Venue.Arch.Sisme || venue.arch == Venue.Arch.Ahsap; // zaman tablosu sağda, ayrı direkte
            const float Depth = 0.85f, Rise = 0.5f;

            // Bir tribün bölümü (10 m). o: ön alt orta nokta, yerel +z arkaya doğru; seyirciler yerel -z'ye bakar.
            void Section(Vector3 o, Quaternion q, int rows, Vector3 look)
            {
                float g0 = s.Height(o.x, o.z);
                Vector3 At(float x, float y, float z) { var p = o + q * new Vector3(x, 0f, z); p.y = y; return p; }
                for (int i = 0; i < rows; i++)
                {
                    float zi = (i + 0.5f) * Depth, top = g0 + 0.45f + i * Rise;
                    var c = At(0f, 0f, zi);
                    float bottom = Mathf.Min(g0, s.Height(c.x, c.z)) - 2.5f;
                    b.Box(SubStand, At(0f, (top + bottom) * 0.5f, zi), new Vector3(10f, top - bottom, Depth), q);
                    for (int k = 0; k < 16; k++)
                    {
                        if (rnd.NextDouble() > 0.78 * Mathf.Min(venue.crowd, 1.2f)) continue;
                        float x = -4.6f + k * 0.6f + ((float)rnd.NextDouble() - 0.5f) * 0.12f;
                        SeatedPerson(seated[rnd.Next(Groups)], At(x, top, zi + 0.12f), Quaternion.LookRotation(look), rnd);
                        people++;
                    }
                }
                float back = rows * Depth + 0.15f, backTop = g0 + 0.45f + rows * Rise + 1.1f;
                b.Box(SubFrame, At(0f, (backTop + g0 - 2.5f) * 0.5f, back), new Vector3(10f, backTop - g0 + 2.5f, 0.3f), q);
                if (!venue.roofedStands) return;
                // Sundurma: arka direklerden öne uzanan, hafif yukarı kalkık çatı, kenarında renkli şerit, üstünde kar.
                float span = rows * Depth + 1.6f, ry = backTop + 1.5f;
                var tilt = q * Quaternion.Euler(5f, 0f, 0f);
                foreach (float px in new[] { -4.8f, 0f, 4.8f }) b.Box(SubFrame, At(px, (ry + backTop) * 0.5f, back), new Vector3(0.18f, ry - backTop + 0.6f, 0.18f), q);
                var mid = At(0f, ry + 0.35f, back - span * 0.5f);
                b.Box(SubFrame, mid, new Vector3(10f, 0.18f, span), tilt);
                b.Box(SubBoard0 + 1, mid + tilt * new Vector3(0f, 0.2f, 0.1f), new Vector3(10f, 0.24f, span - 0.3f), tilt);
                b.Box(SubBoard0, mid + tilt * new Vector3(0f, 0.05f, -span * 0.5f), new Vector3(10f, 0.55f, 0.08f), tilt);
            }

            int bigSide = -venue.liftSide;
            foreach (float side in new[] { -1f, 1f })
            {
                int sections = 0, rows = 0;
                switch (venue.stands)
                {
                    case Venue.Stands.Alcak: sections = 3; rows = 4; break;
                    case Venue.Stands.TekYan: sections = side == bigSide ? 6 : 2; rows = side == bigSide ? 13 : 4; break;
                    case Venue.Stands.IkiYan: sections = 5; rows = 8; break;
                    case Venue.Stands.AtNali: sections = 6; rows = 10; break;
                }
                float first = narrowArch && side > 0f ? 18f : 12f;
                for (int j = 0; j < sections; j++)
                    Section(new Vector3(side * (hw + 6f), 0f, t.finishZ + first + (j + 0.5f) * 10f), Quaternion.Euler(0f, side * 90f, 0f), rows, new Vector3(-side, 0f, -0.25f));

                // Bitiş eğimi boyunca ayakta seyirciler (ağların ve panoların arkasında). Tribün yoksa bitişin ötesine de yayılırlar.
                float to = t.finishZ + (venue.stands == Venue.Stands.Yok ? 34f : 8f);
                for (float z = t.finishZ - 90f; z < to; z += 0.8f)
                {
                    // Küçük yarışta seyirci bitişe yakın toplanır, yukarıda seyrelir.
                    float near = Mathf.Lerp(1f, Mathf.InverseLerp(t.finishZ - 95f, t.finishZ - 20f, z), Mathf.Clamp01(1.4f - 1.4f * venue.crowd));
                    for (int row = 0; row < 3; row++)
                    {
                        if (rnd.NextDouble() > 0.55 * venue.crowd * near) continue;
                        float x = side * (hw + 2.8f + row * 0.85f + (float)rnd.NextDouble() * 0.3f);
                        float zz = z + ((float)rnd.NextDouble() - 0.5f) * 0.4f;
                        if (narrowArch && side > 0f && zz > t.finishZ + 7f && zz < t.finishZ + 13f) continue; // zaman tablosunun önü boş
                        var face = Quaternion.LookRotation(new Vector3(-side, 0f, -0.5f + ((float)rnd.NextDouble() - 0.5f) * 0.4f));
                        StandingPerson(standing[rnd.Next(Groups)], new Vector3(x, s.Height(x, zz), zz), face, rnd);
                        people++;
                    }
                }

                // A panolar (düz renkli, logo yok).
                int bi = side > 0f ? 1 : 0;
                for (float z = t.finishZ - 90f; z < t.finishZ + 72f; z += 2.5f, bi++)
                {
                    float x = side * (hw + 1.1f);
                    float y = t.GetHeight(z + 1.25f);
                    // Pano eğimi izler, üst kenarı pistten dışarı yaslanır.
                    var rot = Quaternion.Euler(t.GetPitch(z + 1.25f), 0f, 0f) * Quaternion.Euler(0f, 0f, -side * 15f);
                    b.Box(SubBoard0 + bi % 3, new Vector3(x, y + 0.45f, z + 1.25f), new Vector3(0.05f, 0.9f, 2.45f), rot);
                }
            }

            // At nalının kapalı ucu: vadi tarafında, yukarı bakan tribün.
            float endZ = t.finishZ + 80f;
            if (venue.stands == Venue.Stands.AtNali)
            {
                int n = Mathf.Max(2, Mathf.FloorToInt(2f * hw / 10f));
                for (int j = 0; j < n; j++) Section(new Vector3((j + 0.5f - n * 0.5f) * 10f, 0f, endZ), Quaternion.identity, 9, new Vector3(0f, 0f, -1f));
            }

            // Sonuç ekranı: tribünün arkasında, bitiş çizgisine dönük; at nalında kapalı ucun üstünde, büyük. Çerçeve birleşik meshte; LED yüzü ayrı (canlı sıralama).
            Vector3 screenPos; Quaternion screenRot; float screenScale;
            {
                bool center = venue.stands == Venue.Stands.AtNali;
                float side = narrowArch || (venue.stands == Venue.Stands.TekYan && bigSide > 0) ? -1f : 1f;
                screenScale = center ? 1.7f : 1f;
                var pos = center ? new Vector3(0f, 0f, endZ + 11f) : new Vector3(side * (hw + 15f), 0f, t.finishZ + 28f);
                float g = s.Height(pos.x, pos.z);
                // Ekranın ön yüzü (-z yerel) piste ve bitiş çizgisine bakar.
                var rot = center ? Quaternion.identity : Quaternion.LookRotation(new Vector3(side * 0.55f, 0f, 1f));
                var mid = new Vector3(pos.x, g + (center ? 13.5f : 6.4f), pos.z);
                float legTop = mid.y - 2f * screenScale;
                foreach (float lx in new[] { -2.6f, 2.6f })
                    b.Box(SubFrame, new Vector3(pos.x, (legTop + g - 1f) * 0.5f, pos.z) + rot * new Vector3(lx * screenScale, 0f, 0f), new Vector3(0.35f, legTop - g + 1f, 0.35f), rot);
                b.Box(SubFrame, mid, new Vector3(8.6f * screenScale, 4.9f * screenScale, 0.45f), rot);
                screenPos = mid + rot * new Vector3(0f, 0f, -0.235f);
                screenRot = rot;
                if (mats.led == null) b.Box(SubScreen, screenPos, new Vector3(7.9f * screenScale, 4.2f * screenScale, 0.04f), rot);
            }

            var mesh = SaveMesh(b.ToMesh($"{t.name}_BitisAlani"), $"Assets/Generated/{t.name}_BitisAlani.asset");
            var go = new GameObject("BitisAlani");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var list = CrewMaterials(mats);
            go.AddComponent<MeshRenderer>().sharedMaterials = list;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);

            if (mats.led != null)
            {
                // Quad'ın ön yüzü yerel -z: çerçevenin ön yüzüyle aynı yöne bakar. 6 satır × 17 karakter = 104 × 56 nokta (1,86:1).
                var scr = GameObject.CreatePrimitive(PrimitiveType.Quad);
                scr.name = "SonucEkrani";
                Object.DestroyImmediate(scr.GetComponent<Collider>());
                scr.transform.SetParent(parent, false);
                scr.transform.SetPositionAndRotation(screenPos, screenRot);
                scr.transform.localScale = new Vector3(7.8f * screenScale, 4.2f * screenScale, 1f);
                var smr = scr.GetComponent<MeshRenderer>();
                smr.sharedMaterial = mats.led;
                smr.shadowCastingMode = ShadowCastingMode.Off;
                var tb = scr.AddComponent<TimingBoard>();
                tb.screen = smr;
                tb.kind = TimingBoard.Kind.SonucEkrani;
                tb.lines = 6;
                tb.chars = 17;
            }

            for (int i = 0; i < Groups * 2; i++)
            {
                bool sit = i < Groups;
                var gb = sit ? seated[i] : standing[i - Groups];
                var gm = SaveMesh(gb.ToMesh($"{t.name}_Seyirci_{i}"), $"Assets/Generated/{t.name}_Seyirci_{i}.asset");
                var sg = new GameObject($"Seyirci_{i}");
                sg.transform.SetParent(go.transform, false);
                sg.AddComponent<MeshFilter>().sharedMesh = gm;
                var smr = sg.AddComponent<MeshRenderer>();
                smr.sharedMaterials = list;
                var cheer = sg.AddComponent<CrowdCheer>();
                cheer.finishZ = t.finishZ;
                cheer.amplitude = sit ? 0.045f : 0.09f;
                cheer.frequency = 1.6f + 0.25f * (i % Groups) + (float)rnd.NextDouble() * 0.1f;
                cheer.phase = (float)rnd.NextDouble() * Mathf.PI;
            }
            return people;
        }

        // Seyirci figürleri: kabarık mont, pantolon, kafa ve bere yuvarlak yüzeylerle; kollar poza göre (aşağıda, biri
        // ya da ikisi havada, bayrak sallayan). Mont renkleri gerçek bir kalabalık gibi çoğunlukla koyu tonlarda.
        // Mont dizisi: 0 kırmızı, 1 lacivert, 2 sarı, 3 yeşil, 4 beyaz, 5 siyah, 6 turuncu, 7 gri.
        static readonly int[] JacketWeights = { 13, 18, 6, 7, 10, 22, 7, 17 };
        static readonly int[] PantsColors = { 5, 5, 5, 1, 7 };

        static int PickJacket(System.Random rnd)
        {
            int total = 0;
            foreach (int w in JacketWeights) total += w;
            int r = rnd.Next(total);
            for (int i = 0; i < JacketWeights.Length; i++)
            {
                r -= JacketWeights[i];
                if (r < 0) return i;
            }
            return 5;
        }

        /// <summary>Omuzdan verilen yöne uzanan kol (yerel +Y → yön).</summary>
        static void Arm(MeshBuilder b, int sub, Matrix4x4 m, Vector3 shoulder, Vector3 dir, float length, float bulk)
        {
            var am = m * Matrix4x4.TRS(shoulder, Quaternion.FromToRotation(Vector3.up, dir.normalized), Vector3.one);
            b.Loft(sub, am, 0f, length, 1, 5, t => Vector2.one * Mathf.Lerp(0.068f, 0.052f, t) * bulk, null, null, false, true);
        }

        static void HeadAndHat(MeshBuilder b, Matrix4x4 m, float y, int hat, System.Random rnd)
        {
            b.Loft(SubSkin, m, y, y + 0.26f, 3, 6, t => Vector2.one * 0.1f * MeshBuilder.RoundEnds(t, 0.5f, 0.5f));
            // Bere: kafanın üst yarısını örten kubbe, bazılarında ponpon.
            b.Loft(hat, m, y + 0.14f, y + 0.29f, 2, 6, t => Vector2.one * 0.108f * MeshBuilder.RoundEnds(t, 0f, 1f), null, null, true);
            if (rnd.NextDouble() < 0.4) b.Box(4, m * Matrix4x4.Translate(new Vector3(0f, y + 0.31f, 0f)), Vector3.one * 0.06f);
        }

        /// <summary>Kaldırılmış kolun ucunda sopa ve üç şeritli bayrak (renkler rastgele; gerçek bir ülkeye işaret etmez).</summary>
        static void Flag(MeshBuilder b, Matrix4x4 m, Vector3 hand, System.Random rnd)
        {
            b.Box(5, m * Matrix4x4.Translate(hand + new Vector3(0f, 0.45f, 0f)), new Vector3(0.025f, 0.95f, 0.025f));
            int c0 = PickJacket(rnd), c1 = rnd.NextDouble() < 0.6 ? 4 : PickJacket(rnd);
            bool vertical = rnd.NextDouble() < 0.5;
            var top = hand + new Vector3(0f, 0.92f, 0f);
            for (int k = 0; k < 3; k++)
            {
                int c = k == 1 ? c1 : c0;
                Vector3 center = vertical
                    ? top + new Vector3(0.12f + k * 0.24f, -0.2f, 0f)
                    : top + new Vector3(0.36f, -0.067f - k * 0.133f, 0f);
                Vector3 size = vertical ? new Vector3(0.24f, 0.4f, 0.01f) : new Vector3(0.72f, 0.133f, 0.01f);
                b.Box(c, m * Matrix4x4.Translate(center), size);
            }
        }

        internal static void SeatedPerson(MeshBuilder b, Vector3 seat, Quaternion face, System.Random rnd)
        {
            int jacket = PickJacket(rnd), hat = PickJacket(rnd), pants = PantsColors[rnd.Next(PantsColors.Length)];
            float bulk = 0.92f + (float)rnd.NextDouble() * 0.22f;
            var m = Matrix4x4.TRS(seat, face, Vector3.one * (0.92f + (float)rnd.NextDouble() * 0.16f));
            b.Box(pants, m * Matrix4x4.Translate(new Vector3(0f, 0.09f, 0.17f)), new Vector3(0.36f, 0.16f, 0.4f));
            b.Loft(jacket, m * Matrix4x4.Translate(new Vector3(0f, 0f, -0.04f)), 0.06f, 0.68f, 3, 7,
                t => new Vector2(0.21f, 0.135f) * bulk * MeshBuilder.RoundEnds(t, 0f, 0.3f) * (1f + 0.06f * Mathf.Sin(t * Mathf.PI)));
            HeadAndHat(b, m, 0.64f, hat, rnd);
            bool cheer = rnd.NextDouble() < 0.18;
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                var sh = new Vector3(sgn * 0.19f * bulk, 0.57f, -0.03f);
                if (cheer) Arm(b, jacket, m, sh, new Vector3(sgn * 0.3f, 1f, 0.12f), 0.58f, bulk);
                else Arm(b, jacket, m, sh, new Vector3(sgn * 0.12f, -0.75f, 0.65f), 0.44f, bulk);
            }
        }

        static void StandingPerson(MeshBuilder b, Vector3 feet, Quaternion face, System.Random rnd)
        {
            int jacket = PickJacket(rnd), hat = PickJacket(rnd), pants = PantsColors[rnd.Next(PantsColors.Length)];
            float sc = 0.9f + (float)rnd.NextDouble() * 0.2f, bulk = 0.9f + (float)rnd.NextDouble() * 0.25f;
            var m = Matrix4x4.TRS(feet, face, Vector3.one * sc);
            b.Loft(pants, m, 0f, 0.86f, 2, 6, t => new Vector2(Mathf.Lerp(0.15f, 0.18f, t), Mathf.Lerp(0.11f, 0.12f, t)) * bulk, null, null, true);
            b.Loft(jacket, m, 0.8f, 1.53f, 3, 7,
                t => new Vector2(0.22f, 0.14f) * bulk * MeshBuilder.RoundEnds(t, 0f, 0.28f) * (1f + 0.05f * Mathf.Sin(t * Mathf.PI)));
            HeadAndHat(b, m, 1.5f, hat, rnd);

            // Poz: %55 kollar aşağıda, %25 bir kol havada, %12 iki kol havada, %8 bayrak sallıyor.
            double pose = rnd.NextDouble();
            int raised = pose < 0.55 ? 0 : pose < 0.8 ? 1 : 2;
            bool flag = pose >= 0.92;
            int raisedSide = rnd.Next(2) * 2 - 1;
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                var sh = new Vector3(sgn * 0.2f * bulk, 1.42f, 0f);
                bool up = raised == 2 || (raised == 1 && sgn == raisedSide);
                if (up)
                {
                    var dir = new Vector3(sgn * 0.35f, 1f, 0.15f).normalized;
                    Arm(b, jacket, m, sh, dir, 0.62f, bulk);
                    if (flag && sgn == 1) Flag(b, m, sh + dir * 0.62f, rnd);
                }
                else Arm(b, jacket, m, sh, new Vector3(sgn * 0.25f, -1f, 0.08f), 0.62f, bulk);
            }
        }

        // ------------------------------------------------------------------ Pist görevlileri

        /// <summary>
        /// Pist boyunca ağların dışında: kapı hakemleri (her 4 kapıda bir, turuncu mont, kayakları yamaca çapraz, piste
        /// dönük), antrenör grupları (koyu mont, biri kamerayla çekiyor) ve TV kamera kuleleri (iskele, kameraman,
        /// sehpalı kamera). Bitiş alanıyla aynı malzeme dizisini kullanır (mont renkleri, ten, çerçeve).
        /// </summary>
        public static int BuildCourseCrew(TerrainShape s, Transform parent, FinishMaterials mats)
        {
            var t = s.Track;
            var rnd = new System.Random(57);
            var b = new MeshBuilder(SubCount);
            float hw = t.trackWidth * 0.5f;
            int people = 0;
            const int Orange = 6, Navy = 1, Black = 5, Grey = 7;

            Quaternion FaceCourse(float side, float yawJitter) =>
                Quaternion.LookRotation(new Vector3(-side, 0f, -0.15f + yawJitter));

            // Kapı hakemleri.
            for (int i = 1; i < t.gates.Count; i += 4)
            {
                var g = t.gates[i];
                float side = g.innerX >= 0f ? 1f : -1f;
                float x = side * (hw + 2.3f + (float)rnd.NextDouble() * 0.8f);
                float z = g.z - 2f - (float)rnd.NextDouble() * 3f;
                CrewPerson(b, new Vector3(x, s.Height(x, z), z), FaceCourse(side, ((float)rnd.NextDouble() - 0.5f) * 0.3f), Orange, 0, true, rnd);
                people++;
            }

            // Antrenör grupları: dönüş çıkışlarını görebilecek yerlerde, 2–3 kişi; biri kamerayla çekiyor.
            for (int k = 0; k < 4; k++)
            {
                int gi = Mathf.Clamp(3 + k * Mathf.Max(1, t.gates.Count / 4), 0, t.gates.Count - 1);
                var g = t.gates[gi];
                float side = (k % 2 == 0) ? 1f : -1f;
                int n = 2 + rnd.Next(2);
                for (int j = 0; j < n; j++)
                {
                    float x = side * (hw + 2.6f + j * 0.7f + (float)rnd.NextDouble() * 0.3f);
                    float z = g.z + 6f + j * 0.9f + (float)rnd.NextDouble() * 0.6f;
                    int jacket = j == 0 ? Navy : (rnd.NextDouble() < 0.5 ? Black : Grey);
                    CrewPerson(b, new Vector3(x, s.Height(x, z), z), FaceCourse(side, -0.35f), jacket, j == 0 ? 1 : 0, true, rnd);
                    people++;
                }
            }

            // TV kamera kuleleri: iskele, korkuluk, kameraman, sehpalı kamera (piste ve yukarıya bakar).
            foreach (float frac in new[] { 0.3f, 0.68f })
            {
                float z = t.finishZ * frac;
                float side = frac < 0.5f ? -1f : 1f;
                float x = side * (hw + 4.5f);
                float gy = s.Height(x, z);
                float h = 3.2f;
                var face = Quaternion.LookRotation(new Vector3(-side, 0f, -0.6f));
                var tower = Matrix4x4.TRS(new Vector3(x, gy, z), face, Vector3.one);
                for (int cx = -1; cx <= 1; cx += 2)
                    for (int cz = -1; cz <= 1; cz += 2)
                        b.Box(SubFrame, tower * Matrix4x4.TRS(new Vector3(cx * 0.8f, (h - 1.2f) * 0.5f, cz * 0.8f), Quaternion.identity, Vector3.one), new Vector3(0.07f, h + 1.2f, 0.07f));
                b.Box(SubFrame, tower * Matrix4x4.TRS(new Vector3(0f, h, 0f), Quaternion.identity, Vector3.one), new Vector3(1.9f, 0.1f, 1.9f));
                // Çapraz bağlantılar ve korkuluk.
                for (int cx = -1; cx <= 1; cx += 2)
                    b.Box(SubFrame, tower * Matrix4x4.TRS(new Vector3(cx * 0.8f, h * 0.45f, 0f), Quaternion.Euler(52f, 0f, 0f), Vector3.one), new Vector3(0.05f, h * 1.15f, 0.05f));
                b.Box(SubFrame, tower * Matrix4x4.TRS(new Vector3(0f, h + 1f, 0.8f), Quaternion.identity, Vector3.one), new Vector3(1.7f, 0.05f, 0.05f));
                b.Box(SubFrame, tower * Matrix4x4.TRS(new Vector3(0f, h + 1f, -0.8f), Quaternion.identity, Vector3.one), new Vector3(1.7f, 0.05f, 0.05f));
                b.Box(SubFrame, tower * Matrix4x4.TRS(new Vector3(-0.8f, h + 1f, 0f), Quaternion.identity, Vector3.one), new Vector3(0.05f, 0.05f, 1.7f));
                // Kamera ve sehpa (kameramanın önünde).
                var cam = tower * Matrix4x4.TRS(new Vector3(0.1f, h + 1.38f, 0.35f), Quaternion.identity, Vector3.one);
                b.Box(Black, cam * Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one), new Vector3(0.24f, 0.26f, 0.5f));
                b.Box(Black, cam * Matrix4x4.TRS(new Vector3(0f, 0.02f, 0.38f), Quaternion.identity, Vector3.one), new Vector3(0.16f, 0.16f, 0.32f));
                b.Box(SubBoard0 + 1, cam * Matrix4x4.TRS(new Vector3(0f, 0.17f, -0.05f), Quaternion.identity, Vector3.one), new Vector3(0.05f, 0.08f, 0.3f));
                for (int leg = 0; leg < 3; leg++)
                {
                    float a = leg * 120f;
                    var dir = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, -1f, 0.38f);
                    b.Box(SubFrame, cam * Matrix4x4.TRS(dir.normalized * 0.65f - new Vector3(0f, 0.12f, 0f), Quaternion.FromToRotation(Vector3.up, dir), Vector3.one), new Vector3(0.03f, 1.3f, 0.03f));
                }
                CrewPerson(b, tower.MultiplyPoint3x4(new Vector3(0.1f, h + 0.05f, -0.3f)), face, Black, 2, false, rnd);
                people++;
            }

            var mesh = SaveMesh(b.ToMesh($"{t.name}_PistGorevlileri"), $"Assets/Generated/{t.name}_PistGorevlileri.asset");
            var go = new GameObject("PistGorevlileri");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var list = CrewMaterials(mats);
            go.AddComponent<MeshRenderer>().sharedMaterials = list;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return people;
        }

        /// <summary>
        /// Görevli: koyu pantolon, verilen renkte mont, bere. pose 0 kollar aşağıda, 1 kamerayla çekiyor (eller yüzde,
        /// küçük kamera), 2 sehpalı kamerayı kullanıyor (eller önde). onSkis: ayaklarının altında yamaca çapraz kayaklar.
        /// </summary>
        internal static void CrewPerson(MeshBuilder b, Vector3 feet, Quaternion face, int jacket, int pose, bool onSkis, System.Random rnd)
        {
            float sc = 0.95f + (float)rnd.NextDouble() * 0.12f, bulk = 0.95f + (float)rnd.NextDouble() * 0.15f;
            var m = Matrix4x4.TRS(feet, face, Vector3.one * sc);
            if (onSkis)
            {
                // Kayaklar baktığı yöne (yamaca çapraz); kayak ayağı 4 cm yükseltir.
                for (int sgn = -1; sgn <= 1; sgn += 2)
                    b.Box(SubFrame, m * Matrix4x4.TRS(new Vector3(sgn * 0.13f, 0.015f, 0.1f), Quaternion.identity, Vector3.one), new Vector3(0.075f, 0.03f, 1.75f));
                m = m * Matrix4x4.Translate(new Vector3(0f, 0.04f, 0f));
            }
            b.Loft(5, m, 0f, 0.86f, 2, 6, t => new Vector2(Mathf.Lerp(0.15f, 0.18f, t), Mathf.Lerp(0.11f, 0.12f, t)) * bulk, null, null, true);
            b.Loft(jacket, m, 0.8f, 1.53f, 3, 7,
                t => new Vector2(0.22f, 0.14f) * bulk * MeshBuilder.RoundEnds(t, 0f, 0.28f) * (1f + 0.05f * Mathf.Sin(t * Mathf.PI)));
            HeadAndHat(b, m, 1.5f, rnd.NextDouble() < 0.5 ? jacket : 5, rnd);
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                var sh = new Vector3(sgn * 0.2f * bulk, 1.42f, 0f);
                if (pose == 0)
                    Arm(b, jacket, m, sh, new Vector3(sgn * 0.2f, -1f, 0.1f), 0.62f, bulk);
                else if (pose == 1)
                {
                    // Üst kol öne-aşağı, ön kol yukarı: eller yüz hizasında.
                    var elbow = sh + new Vector3(sgn * 0.02f, -0.22f, 0.22f);
                    Arm(b, jacket, m, sh, elbow - sh, 0.31f, bulk);
                    Arm(b, jacket, m, elbow, new Vector3(-sgn * 0.08f, 0.22f, 0.12f), 0.28f, bulk);
                }
                else
                    Arm(b, jacket, m, sh, new Vector3(sgn * 0.12f, -0.55f, 0.8f), 0.6f, bulk);
            }
            if (pose == 1) b.Box(5, m * Matrix4x4.TRS(new Vector3(0f, 1.62f, 0.26f), Quaternion.identity, Vector3.one), new Vector3(0.14f, 0.1f, 0.12f));
        }

        // ------------------------------------------------------------------ Yarış çizgisi

        /// <summary>
        /// Mavi boya çizgileri (gerçek yarışlarda düz ışıkta derinliği ve kapı yerini okutur): her kapıda iç direkten pist
        /// ortasına doğru kesik bir çizgi (yarışçıların geçmediği taraf, boya silinmez), direk diplerinde boya lekeleri,
        /// eğimin sertleştiği yerlerde pisti enine kesen kesik çizgiler. Çizgiler pistin 3 cm üstünde, yarış izinin altında.
        /// </summary>
        public static void BuildDyeLines(TrackLayout t, Transform parent, Material dye)
        {
            var b = new MeshBuilder(1);
            var rnd = new System.Random(31);
            float R() => (float)rnd.NextDouble();

            // Merkezi (cx, cz), yönü a (radyan, +x'ten +z'ye) olan dikdörtgen leke; köşe yükseklikleri pist profilinden.
            void Quad(float cx, float cz, float a, float len, float width)
            {
                var u = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (len * 0.5f);
                var v = new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * (width * 0.5f);
                if (v.y < 0f) v = -v; // v pist aşağı bakar: üçgen yönü üstten görünür kalsın
                if (u.x * v.y - u.y * v.x < 0f) u = -u;
                var c = new Vector2(cx, cz);
                Vector3 P(Vector2 p) => new Vector3(p.x, t.GetHeight(p.y) + 0.03f, p.y);
                int i0 = b.Add(P(c - u - v), Vector3.up, new Vector2(0f, 0f));
                int i1 = b.Add(P(c + u - v), Vector3.up, new Vector2(1f, 0f));
                int i2 = b.Add(P(c + u + v), Vector3.up, new Vector2(1f, 1f));
                int i3 = b.Add(P(c - u + v), Vector3.up, new Vector2(0f, 1f));
                b.Tri(0, i0, i2, i1);
                b.Tri(0, i0, i3, i2);
            }
            // Elle püskürtülmüş kesik çizgi: birkaç derece eğik.
            void Dash(float x0, float x1, float z, float width) =>
                Quad((x0 + x1) * 0.5f, z, (R() - 0.5f) * 0.07f, Mathf.Abs(x1 - x0), width);
            // Direk dibindeki boya: farklı açılarda üst üste iki kısa püskürtme.
            void Dot(float x, float z)
            {
                float a0 = R() * Mathf.PI;
                Quad(x, z, a0, 0.6f + R() * 0.15f, 0.32f);
                Quad(x + (R() - 0.5f) * 0.1f, z + (R() - 0.5f) * 0.1f, a0 + 1.2f + R() * 0.6f, 0.5f + R() * 0.15f, 0.28f);
            }

            foreach (var g in t.gates)
            {
                float side = g.innerX >= 0f ? 1f : -1f;
                float x = g.innerX - side * 1.4f;
                for (int k = 0; k < 3; k++)
                {
                    float len = 1.1f + R() * 0.35f;
                    Dash(x, x - side * len, g.z, 0.24f + R() * 0.06f);
                    x -= side * (len + 0.4f + R() * 0.15f);
                }
                Dot(g.innerX, g.z);
                Dot(g.OuterX, g.z);
            }

            // Eğim kırıkları: 25 m içinde 4°'den fazla sertleşen yerlerde pisti enine kesen çizgi.
            float hwTrack = t.trackWidth * 0.5f - 2f;
            for (float z = 30f; z < t.finishZ - 40f; z += 5f)
            {
                if (t.GetPitch(z) - t.GetPitch(z - 25f) < 4f) continue;
                for (float x = -hwTrack; x < hwTrack - 1f; x += 2.6f + R() * 0.3f)
                    Dash(x, Mathf.Min(x + 1.5f + R() * 0.3f, hwTrack), z, 0.28f);
                z += 60f;
            }

            // Parçacık shader'ı köşe rengini çarpar: renk kanalı olmayan mesh görünmez kalır. Her lekenin boya yoğunluğu
            // biraz farklı (püskürtmenin kalınlığı).
            var raw = b.ToMesh($"{t.name}_MaviBoya");
            var cols = new Color32[raw.vertexCount];
            for (int q = 0; q < cols.Length; q += 4)
            {
                byte a = (byte)(205 + rnd.Next(51));
                for (int k = q; k < Mathf.Min(q + 4, cols.Length); k++) cols[k] = new Color32(255, 255, 255, a);
            }
            raw.colors32 = cols;
            var mesh = SaveMesh(raw, $"Assets/Generated/{t.name}_MaviBoya.asset");
            var go = new GameObject("MaviBoya");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = dye;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Kapıların iç direklerinin hemen yanından geçen, buzlanmış kazınma şeridi (yarış çizgisini okutur).</summary>
        public static void BuildRacingLine(TrackLayout t, Transform parent, Material ice)
        {
            var pts = new List<Vector2> { new Vector2(0f, -4f), new Vector2(0f, 3f) };
            foreach (var g in t.gates)
            {
                float side = g.innerX >= 0f ? 1f : -1f;
                pts.Add(new Vector2(g.innerX + side * 0.9f, g.z + 0.8f));
            }
            pts.Add(new Vector2(0f, t.finishZ));
            pts.Add(new Vector2(0f, t.finishZ + 40f));

            var samples = new List<Vector2>();
            for (int i = 1; i < pts.Count - 2; i++)
            {
                Vector2 p0 = pts[i - 1], p1 = pts[i], p2 = pts[i + 1], p3 = pts[i + 2];
                int steps = Mathf.Max(2, Mathf.CeilToInt(Vector2.Distance(p1, p2)));
                for (int k = 0; k < steps; k++) samples.Add(CatmullRom(p0, p1, p2, p3, (float)k / steps));
            }
            samples.Add(pts[pts.Count - 2]);

            var b = new MeshBuilder(1);
            // Yarış izi 5 m genişliğinde (koşucuların hattı birkaç metre içinde değişir); doku 5 m'de bir tekrar eder.
            const float halfW = 2.5f;
            float dist = 0f;
            for (int k = 0; k < samples.Count; k++)
            {
                Vector2 prev = samples[Mathf.Max(0, k - 1)], next = samples[Mathf.Min(samples.Count - 1, k + 1)];
                Vector2 d = (next - prev).normalized;
                Vector2 right = new Vector2(d.y, -d.x);
                if (k > 0) dist += Vector2.Distance(samples[k - 1], samples[k]);
                Vector2 l = samples[k] - right * halfW, r = samples[k] + right * halfW;
                b.Add(new Vector3(l.x, t.GetHeight(l.y) + 0.035f, l.y), Vector3.up, new Vector2(0f, dist / 5f));
                b.Add(new Vector3(r.x, t.GetHeight(r.y) + 0.035f, r.y), Vector3.up, new Vector2(1f, dist / 5f));
                if (k > 0)
                {
                    int L0 = (k - 1) * 2, R0 = L0 + 1, L1 = k * 2, R1 = L1 + 1;
                    b.Tri(0, L0, L1, R1);
                    b.Tri(0, L0, R1, R0);
                }
            }
            var mesh = b.ToMesh($"{t.name}_YarisCizgisi");
            mesh.RecalculateNormals();
            mesh = SaveMesh(mesh, $"Assets/Generated/{t.name}_YarisCizgisi.asset");
            var go = new GameObject("YarisCizgisi");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = ice;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>
        /// Önceki yarışçıların izleri: oyuncudan önce inen <paramref name="racers"/> yarışçının carving çizgileri. Her
        /// yarışçının hattı biraz farklı (kapı tepesinde iç direğe 0,4–1,6 m, dönüşe erken/geç giriş); çizgiler
        /// kapıların iç direğinde sıklaşıp aralarda yelpaze gibi açılır, dönüş tepesinde (en yüksek basınç) koyulaşır.
        /// Bazı kapı çıkışlarında kısa bir kayma bandı var. Kalıcı iz malzemesiyle (çarpma) çizilir.
        /// </summary>
        public static void BuildPriorTracks(TrackLayout t, Transform parent, Material mark, int racers = 18)
        {
            if (mark == null || t.gates.Count == 0) return;
            var V = new List<Vector3>();
            var C = new List<Color32>();
            var UV = new List<Vector2>();
            var T = new List<int>();
            var rnd = new System.Random(4242);
            float N01() // yaklaşık normal dağılım (σ = 1)
            {
                double s = 0;
                for (int i = 0; i < 4; i++) s += rnd.NextDouble();
                return (float)((s - 2.0) * 1.732);
            }

            for (int r = 0; r < racers; r++)
            {
                float lineBias = N01() * 0.25f;                       // yarışçının genel hattı: biraz daha sıkı/açık
                float strength = 0.55f + (float)rnd.NextDouble() * 0.45f;
                var pts = new List<Vector2> { new Vector2(N01() * 0.15f, -4f), new Vector2(N01() * 0.1f, 3f) };
                var skidAt = new List<float>();
                foreach (var g in t.gates)
                {
                    float side = g.innerX >= 0f ? 1f : -1f;
                    float gap = Mathf.Clamp(0.85f + lineBias + N01() * 0.3f, 0.4f, 1.6f);
                    pts.Add(new Vector2(g.innerX + side * gap, g.z + 0.6f + N01() * 1.2f));
                    if (rnd.NextDouble() < 0.22) skidAt.Add(g.z + 1.5f);
                }
                pts.Add(new Vector2(N01() * 0.6f, t.finishZ));
                pts.Add(new Vector2(N01() * 0.6f, t.finishZ + 40f));

                var samples = new List<Vector2>();
                for (int i = 1; i < pts.Count - 2; i++)
                {
                    Vector2 p0 = pts[i - 1], p1 = pts[i], p2 = pts[i + 1], p3 = pts[i + 2];
                    int steps = Mathf.Max(2, Mathf.CeilToInt(Vector2.Distance(p1, p2) / 0.8f));
                    for (int k = 0; k < steps; k++) samples.Add(CatmullRom(p0, p1, p2, p3, (float)k / steps));
                }
                samples.Add(pts[pts.Count - 2]);
                // Bitişten sonra fren: izler birkaç metre içinde biter.
                float endZ = t.finishZ + 18f + (float)rnd.NextDouble() * 10f;

                for (int ski = 0; ski < 2; ski++)
                {
                    float off = ski == 0 ? -0.15f : 0.15f;
                    int prevL = -1, prevR = -1;
                    float dist = 0f;
                    for (int k = 0; k < samples.Count; k++)
                    {
                        Vector2 s = samples[k];
                        if (s.y > endZ) break;
                        Vector2 prev = samples[Mathf.Max(0, k - 1)], next = samples[Mathf.Min(samples.Count - 1, k + 1)];
                        Vector2 d = (next - prev).normalized;
                        Vector2 right = new Vector2(d.y, -d.x);
                        if (k > 0) dist += Vector2.Distance(samples[k - 1], s);
                        // Eğrilik: dönüş tepesinde kenar basıncı en yüksek, iz koyulaşır; düz geçişte silikleşir.
                        Vector2 d2 = (samples[Mathf.Min(samples.Count - 1, k + 2)] - samples[Mathf.Max(0, k - 2)]).normalized;
                        float bend = Mathf.Clamp01(Vector2.Angle(d, d2) / 6f);
                        float skid = 0f;
                        foreach (float z0 in skidAt)
                        {
                            float u = (s.y - z0) / 7f;
                            if (u > 0f && u < 1f) skid = Mathf.Max(skid, Mathf.Sin(u * Mathf.PI));
                        }
                        float startFade = Mathf.Clamp01((s.y - 1f) / 10f), endFade = Mathf.Clamp01((endZ - s.y) / 6f);
                        float w = Mathf.Lerp(0.05f, 0.3f, skid);
                        float a = strength * Mathf.Lerp(0.45f + 0.55f * bend, 0.45f, skid) * startFade * endFade;
                        var col = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 190f));
                        Vector2 c = s + right * off;
                        float y = t.GetHeight(c.y) + 0.045f;
                        int L = V.Count;
                        V.Add(new Vector3(c.x - right.x * w * 0.5f, y, c.y - right.y * w * 0.5f));
                        V.Add(new Vector3(c.x + right.x * w * 0.5f, y, c.y + right.y * w * 0.5f));
                        C.Add(col); C.Add(col);
                        UV.Add(new Vector2(dist / 2f, 0f)); UV.Add(new Vector2(dist / 2f, 1f));
                        if (prevL >= 0)
                        {
                            T.Add(prevL); T.Add(L); T.Add(L + 1);
                            T.Add(prevL); T.Add(L + 1); T.Add(prevR);
                        }
                        prevL = L; prevR = L + 1;
                    }
                }
            }

            var mesh = new Mesh { name = $"{t.name}_OncekiIzler", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(V);
            mesh.SetColors(C);
            mesh.SetUVs(0, UV);
            mesh.SetTriangles(T, 0);
            var normals = new Vector3[V.Count];
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
            mesh.normals = normals;
            mesh.RecalculateBounds();
            mesh = SaveMesh(mesh, $"Assets/Generated/{t.name}_OncekiIzler.asset");
            var go = new GameObject("OncekiYarisciIzleri");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mark;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float u)
        {
            float u2 = u * u, u3 = u2 * u;
            return 0.5f * (2f * p1 + (-p0 + p2) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2 + (-p0 + 3f * p1 - 3f * p2 + p3) * u3);
        }

        // ------------------------------------------------------------------ Yardımcılar

        /// <summary>Örgüyü kaydeder: parkurun kendi örgüleri tek dosyada toplanır (<see cref="MeshStore"/>).</summary>
        public static Mesh SaveMesh(Mesh mesh, string path) => MeshStore.Save(mesh, path);
    }
}
