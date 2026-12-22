using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BuyukSlalom.EditorTools
{
    /// <summary>
    /// Kayak merkezinin yapıları: start binası ve çevresi, bitiş kemeri, bayrak direkleri, lift (hareketli koltuk, kabin ya
    /// da çekme askısı), vadideki köy, ratrak. Ne kurulacağını <see cref="Venue"/> söyler. Yapılar iki birleşik örgüde
    /// toplanır (start tarafı, bitiş tarafı); yalnız liftin taşıyıcıları ayrı nesnedir çünkü hareket ederler.
    /// </summary>
    public sealed class VenueBuilder
    {
        // Alt örgü (malzeme) sırası.
        const int Wood = 0, Stone = 1, Plaster = 2, Roof = 3, Snow = 4, Glass = 5, Glow = 6, Steel = 7, Dark = 8, Main = 9, Accent = 10, White = 11, BannerStart = 12, BannerFinish = 13, Count = 14;

        readonly TrackLayout t;
        readonly TerrainShape s;
        readonly VenueLayout layout;
        readonly Venue v;
        readonly Material[] mats;
        readonly float half;
        readonly float lit;

        VenueBuilder(TerrainShape shape, VenueLayout vl)
        {
            s = shape; t = shape.Track; layout = vl; v = vl.Venue;
            half = t.trackWidth * 0.5f;
            lit = t.night ? 0.62f : 0f;
            mats = Materials();
        }

        /// <summary>Bütün yapıları kurar. Zaman tablosunun merkezini ve dönüşünü döndürür (tablo kemerin biçimine göre yer değiştirir).</summary>
        public static void Build(TerrainShape shape, VenueLayout vl, Transform parent, EnvironmentBuilder.FinishMaterials crew,
            out Vector3 boardPos, out Quaternion boardRot)
        {
            var b = new VenueBuilder(shape, vl);
            var root = new GameObject("Merkez").transform;
            root.SetParent(parent, false);

            var top = new Kit(b.s);
            b.StartArea(top);
            b.Emit(top, "MerkezStart", root);
            b.StartCrew(root, crew);

            var bottom = new Kit(b.s);
            b.FinishArch(bottom, out boardPos, out boardRot);
            b.FinishFlags(bottom);
            b.VillageHouses(bottom);
            if (vl.Venue.lift != Venue.Lift.Yok || vl.Venue.village != Venue.Village.Yok)
                b.Groomer(bottom, -vl.Venue.liftSide * (b.half + 20f), b.t.finishZ + 88f, vl.Venue.liftSide * 62f);
            b.Emit(bottom, "MerkezBitis", root);

            if (vl.Venue.lift != Venue.Lift.Yok) b.Lift(root, crew);
        }

        // ------------------------------------------------------------------ Malzemeler

        Material[] Materials()
        {
            VenueTextures.Planks(out var pa, out var pn);
            VenueTextures.Stone(out var sa, out var sn);
            string id = t.name;
            var plank = Vector2.one / VenueTextures.PlankTile;
            var stone = Vector2.one / VenueTextures.StoneTile;
            string place = string.IsNullOrEmpty(t.venue) ? "" : t.venue.ToUpper(new System.Globalization.CultureInfo("tr-TR"));
            var line = Color.Lerp(v.accent, Color.white, 0.1f);
            var startTex = VenueTextures.Banner($"Pankart_{id}_Start", place == "" ? "START" : $"{place}   START", v.main, line, v.ink, 1536, 128);
            var finishTex = VenueTextures.Banner($"Pankart_{id}_Bitis", place == "" ? "BİTİŞ" : $"{place}   BİTİŞ   BÜYÜK SLALOM", v.main, line, v.ink, 2048, 128);
            var m = new Material[Count];
            m[Wood] = GfxMaterials.LitTextured("Yapi_Ahsap", new Color(0.52f, 0.34f, 0.2f), 0.12f, pa, pn, plank, 0.9f);
            m[Stone] = GfxMaterials.LitTextured("Yapi_Tas", new Color(0.9f, 0.89f, 0.87f), 0.12f, sa, sn, stone, 1f);
            m[Plaster] = GfxMaterials.Lit("Yapi_Siva", new Color(0.83f, 0.79f, 0.7f), 0.1f);
            m[Roof] = GfxMaterials.LitTextured("Yapi_Cati", new Color(0.24f, 0.17f, 0.14f), 0.15f, pa, pn, plank, 0.9f);
            m[Snow] = GfxMaterials.Lit("Yapi_CatiKari", new Color(0.93f, 0.95f, 0.99f), 0.35f);
            m[Glass] = GfxMaterials.Lit("Yapi_Cam", new Color(0.05f, 0.07f, 0.1f), 0.93f);
            m[Glow] = GfxMaterials.Unlit("Yapi_CamIsikli", new Color(2.3f, 1.55f, 0.75f));
            m[Steel] = GfxMaterials.Lit("Yapi_Celik", new Color(0.42f, 0.44f, 0.47f), 0.45f, 0.6f);
            m[Dark] = GfxMaterials.Lit("Yapi_Koyu", new Color(0.05f, 0.05f, 0.06f), 0.35f);
            m[Main] = GfxMaterials.Lit($"Merkez_{id}_1", v.main, 0.4f);
            m[Accent] = GfxMaterials.Lit($"Merkez_{id}_2", v.accent, 0.4f);
            m[White] = GfxMaterials.Lit("Beyaz", new Color(0.92f, 0.93f, 0.95f), 0.3f);
            m[BannerStart] = GfxMaterials.LitTextured($"Merkez_{id}_PankartStart", Color.white, 0.25f, startTex, null, Vector2.one);
            m[BannerFinish] = GfxMaterials.LitTextured($"Merkez_{id}_PankartBitis", Color.white, 0.25f, finishTex, null, Vector2.one);
            return m;
        }

        /// <summary>Boş alt örgüler atılır (her biri boşuna bir çizim çağrısı olurdu), kalanlar tek nesnede toplanır.</summary>
        GameObject Emit(Kit k, string name, Transform parent, bool isStatic = true, Material[] use = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mesh = Pack(k.B, use ?? mats, $"{t.name}_{name}", out var list);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = list;
            if (isStatic) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        Mesh Pack(MeshBuilder b, Material[] all, string name, out Material[] list)
        {
            var keep = new List<int>();
            for (int i = 0; i < b.T.Length; i++) if (b.T[i].Count > 0) keep.Add(i);
            var p = new MeshBuilder(Mathf.Max(1, keep.Count));
            p.V.AddRange(b.V); p.N.AddRange(b.N); p.UV.AddRange(b.UV);
            list = new Material[Mathf.Max(1, keep.Count)];
            list[0] = all[0];
            for (int i = 0; i < keep.Count; i++) { p.T[i].AddRange(b.T[keep[i]]); list[i] = all[keep[i]]; }
            return EnvironmentBuilder.SaveMesh(p.ToMesh(name, true), $"Assets/Generated/{name}.asset");
        }

        // ------------------------------------------------------------------ Start

        void StartArea(Kit k)
        {
            const float gateZ = 2.4f;
            // Kapı arkasındaki bina kameranın (z ≈ -5,5; 3,2 m yukarıda) gerisinde kalır.
            var hut = Matrix4x4.TRS(new Vector3(0f, t.GetHeight(-11f), -11f), Quaternion.identity, Vector3.one);
            switch (v.start)
            {
                case Venue.StartHouse.DagEvi:
                    House(k, hut, new HouseSpec { w = 6.4f, d = 4.4f, wall = 2.6f, pitch = 27f, floors = 1, lower = Wood, upper = Wood, open = true }, 1);
                    House(k, k.At(-17f, -21f, 28f), new HouseSpec { w = 12.5f, d = 11f, wall = 5.6f, pitch = 24f, floors = 2, lower = Stone, upper = Wood, balconies = 1, chimney = true, shutters = Accent }, 2);
                    break;
                case Venue.StartHouse.Cadir:
                    Tent(k, hut, 5.6f, Main, White, true);
                    Tent(k, k.At(-8.5f, -12.5f, 0f), 4.6f, White, Accent, true);
                    Tent(k, k.At(8.5f, -12.5f, 0f), 4.6f, White, Accent, true);
                    break;
                case Venue.StartHouse.Tas:
                    House(k, hut, new HouseSpec { w = 6.6f, d = 4.8f, wall = 2.5f, pitch = 22f, floors = 1, lower = Stone, upper = Wood, open = true, chimney = true }, 3);
                    WeatherMast(k, 9.5f, -10f);
                    WoodPile(k, k.At(-5.6f, -11f, 90f));
                    break;
                case Venue.StartHouse.Modern:
                    ModernStart(k, hut);
                    break;
                default:
                    House(k, hut, new HouseSpec { w = 5.6f, d = 4f, wall = 2.5f, pitch = 30f, floors = 1, lower = Wood, upper = Wood, open = true, shutters = Main }, 4);
                    WoodPile(k, k.At(4.6f, -11f, 90f));
                    break;
            }

            // Start kapısı kayakçının botlarının hemen önünde (kayakçı z = 2'de bekler). Pankart oyun kamerasının görüş
            // alanını kapatmasın diye yüksekte; iki yüzünde de yazı var.
            float gy = t.GetHeight(gateZ), by = t.GetHeight(-3f);
            var id = Matrix4x4.identity;
            foreach (float sx in new[] { -1f, 1f })
            {
                k.Tube(Steel, new Vector3(sx * 0.9f, gy - 0.1f, gateZ), new Vector3(sx * 0.9f, gy + 1f, gateZ), 0.03f, 8);
                k.Tube(Steel, new Vector3(sx * 6f, by - 0.4f, -3f), new Vector3(sx * 6f, by + 6.9f, -3f), 0.07f, 8);
                // Kapıya giden yol: alçak panolar.
                k.Box(Main, id, new Vector3(sx * 2.5f, t.GetHeight(-2.6f) + 0.42f, -2.6f), new Vector3(0.05f, 0.85f, 5.2f), Quaternion.Euler(t.GetPitch(-2.6f), 0f, 0f));
                // Bayraklar başlangıç kamerasının görüş alanının dışında.
                Flag(k, new Vector3(sx * 9.6f, 0f, -7f), 5.2f, sx < 0f ? Main : Accent, 0.4f);
                Flag(k, new Vector3(sx * 9.6f, 0f, -1.5f), 5.2f, sx < 0f ? Accent : Main, 1.9f);
                SkiRack(k, sx * 12.5f, -5f, sx * 90f);
            }
            k.Tube(White, new Vector3(-0.88f, gy + 0.55f, gateZ), new Vector3(0.88f, gy + 0.55f, gateZ), 0.013f, 6);
            Banner(k, BannerStart, new Vector3(0f, by + 6.3f, -3f), 12f, 1f, true);
            LineOnSnow(k, gateZ, 9f);
        }

        void StartCrew(Transform root, EnvironmentBuilder.FinishMaterials crew)
        {
            var b = new MeshBuilder(EnvironmentBuilder.SubCount);
            var rnd = new System.Random(71 + t.scenerySeed);
            void P(float x, float z, float yaw, int jacket, bool skis) =>
                EnvironmentBuilder.CrewPerson(b, new Vector3(x, s.Height(x, z), z), Quaternion.Euler(0f, yaw, 0f), jacket, 0, skis, rnd);
            P(-1.75f, 2.1f, 78f, 6, false);  // start hakemi
            P(1.9f, 1.2f, -70f, 5, false);   // zaman görevlisi
            for (int i = 0; i < 3; i++) P(4.6f + i * 1.7f, -6.6f - (i % 2) * 1.3f, -40f + i * 25f, new[] { 0, 1, 2 }[i], true); // sırasını bekleyenler
            P(-5.2f, -6.2f, 60f, 5, false);
            P(-6.3f, -5.6f, 130f, 7, false); // antrenörler
            var list = EnvironmentBuilder.CrewMaterials(crew);
            var mesh = Pack(b, list, $"{t.name}_StartEkibi", out var used);
            var go = new GameObject("StartEkibi");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = used;
        }

        void ModernStart(Kit k, Matrix4x4 m)
        {
            // Cam ve çelik kutu, geniş saçaklı düz çatı, iki yanında konteynerler.
            k.Box(Dark, m, new Vector3(0f, -1.3f, 0f), new Vector3(9f, 3f, 5f));
            k.Box(Glass, m, new Vector3(0f, 1.65f, 0f), new Vector3(8.4f, 2.9f, 4.4f));
            for (int i = 0; i <= 6; i++) k.Box(Steel, m, new Vector3(-4.2f + i * 1.4f, 1.65f, 2.24f), new Vector3(0.1f, 2.9f, 0.1f));
            k.Box(Dark, m, new Vector3(0f, 1.35f, 2.26f), new Vector3(2.7f, 2.3f, 0.12f));
            k.Box(Steel, m, new Vector3(0f, 3.25f, 0.5f), new Vector3(10f, 0.3f, 6.6f));
            k.Box(Main, m, new Vector3(0f, 3.25f, 3.82f), new Vector3(10f, 0.34f, 0.06f));
            k.Box(Snow, m, new Vector3(0f, 3.55f, 0.4f), new Vector3(9.7f, 0.32f, 6.2f));
            if (t.night) k.Box(Glow, m, new Vector3(0f, 3.05f, 3.6f), new Vector3(8.6f, 0.05f, 0.12f));
            foreach (float sx in new[] { -1f, 1f })
            {
                var c = k.At(sx * 10.5f, -13f, 0f);
                k.Box(sx < 0f ? Main : Accent, c, new Vector3(0f, 1.1f, 0f), new Vector3(6f, 3f, 2.5f));
                k.Box(Glass, c, new Vector3(-0.8f, 1.6f, 1.26f), new Vector3(2.6f, 1f, 0.06f));
                k.Box(White, c, new Vector3(1.9f, 1.15f, 1.26f), new Vector3(0.95f, 2.05f, 0.06f));
                k.Box(Snow, c, new Vector3(0f, 2.72f, 0f), new Vector3(6f, 0.24f, 2.5f));
            }
        }

        void Tent(Kit k, Matrix4x4 m, float w, int cloth, int trim, bool open)
        {
            float h = w * 0.5f;
            for (int cx = -1; cx <= 1; cx += 2)
                for (int cz = -1; cz <= 1; cz += 2)
                    k.Box(Steel, m, new Vector3(cx * h, 0.7f, cz * h), new Vector3(0.09f, 3.6f, 0.09f));
            foreach (float a in new[] { 90f, 180f, 270f })
                k.Box(White, m * Matrix4x4.Rotate(Quaternion.Euler(0f, a, 0f)), new Vector3(0f, 0.9f, h - 0.03f), new Vector3(w, 3.2f, 0.04f));
            if (!open) k.Box(White, m, new Vector3(0f, 0.9f, h - 0.03f), new Vector3(w, 3.2f, 0.04f));
            for (int i = 0; i < 4; i++) // etek şeridi
                k.Box(trim, m * Matrix4x4.Rotate(Quaternion.Euler(0f, i * 90f, 0f)), new Vector3(0f, 2.4f, h + 0.03f), new Vector3(w + 0.12f, 0.42f, 0.05f));
            k.Pyramid(cloth, m, 2.6f, h + 0.08f, h * 0.36f, 0.75f);
            k.Pyramid(cloth, m, 3.35f, h * 0.36f, 0.04f, 1.35f);
        }

        void WeatherMast(Kit k, float x, float z)
        {
            var m = k.At(x, z, 0f);
            k.Tube(Steel, m.MultiplyPoint3x4(new Vector3(0f, -0.5f, 0f)), m.MultiplyPoint3x4(new Vector3(0f, 8.5f, 0f)), 0.06f, 8);
            k.Box(White, m, new Vector3(0f, 4.2f, 0.25f), new Vector3(0.45f, 0.6f, 0.35f));
            k.Box(Steel, m, new Vector3(0f, 7.6f, 0f), new Vector3(1.5f, 0.05f, 0.05f));
            // Rüzgâr tulumu: beş halka, uca doğru incelir ve sarkar.
            var p = m.MultiplyPoint3x4(new Vector3(0f, 8.3f, 0f));
            for (int i = 0; i < 5; i++)
            {
                var a = p + new Vector3(0.1f + i * 0.5f, -0.05f * i * i, 0.06f * i);
                var b = p + new Vector3(0.1f + (i + 1) * 0.5f, -0.05f * (i + 1) * (i + 1), 0.06f * (i + 1));
                k.Tube(i % 2 == 0 ? Main : White, a, b, 0.24f - i * 0.03f, 10, 0.24f - (i + 1) * 0.03f);
            }
        }

        void WoodPile(Kit k, Matrix4x4 m)
        {
            for (int r = 0; r < 5; r++)
                for (int i = 0; i < 9 - r % 2; i++)
                    k.B.Cylinder(Wood, m * Matrix4x4.TRS(new Vector3(-1f + i * 0.25f + (r % 2) * 0.125f, 0.1f + r * 0.21f, 0f), Quaternion.Euler(90f, 0f, 0f), Vector3.one), -0.35f, 0.35f, 0.12f, 0.12f, 7);
            k.Box(Snow, m, new Vector3(0f, 1.2f, 0f), new Vector3(2.4f, 0.16f, 0.75f));
        }

        void SkiRack(Kit k, float x, float z, float yaw)
        {
            var m = k.At(x, z, yaw);
            foreach (float sx in new[] { -1f, 1f }) k.Box(Wood, m, new Vector3(sx * 1.4f, 0.45f, 0f), new Vector3(0.09f, 1.3f, 0.09f));
            k.Box(Wood, m, new Vector3(0f, 1.02f, 0f), new Vector3(2.9f, 0.09f, 0.09f));
            for (int i = 0; i < 9; i++)
                k.Box(i % 3 == 0 ? Main : i % 3 == 1 ? White : Dark, m, new Vector3(-1.2f + i * 0.3f, 0.85f, 0.18f), new Vector3(0.075f, 1.85f, 0.03f), Quaternion.Euler(-9f, 0f, (i % 2 - 0.5f) * 3f));
        }

        // ------------------------------------------------------------------ Bitiş

        void FinishArch(Kit k, out Vector3 boardPos, out Quaternion boardRot)
        {
            float fz = t.finishZ, fy = t.GetHeight(fz), hw = half + 1.6f;
            var o = Matrix4x4.Translate(new Vector3(0f, fy, fz));
            boardRot = Quaternion.identity;
            LineOnSnow(k, fz, t.trackWidth);
            switch (v.arch)
            {
                case Venue.Arch.Kule:
                    // İçe eğik iki sivri kule, aralarında gergi halatlarına asılı pankart.
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        Vector3 foot = o.MultiplyPoint3x4(new Vector3(sx * (hw + 0.6f), -1f, 0f)), tip = o.MultiplyPoint3x4(new Vector3(sx * (hw - 2.6f), 15.5f, 0f));
                        k.Tube(Main, foot, Vector3.Lerp(foot, tip, 0.55f), 0.95f, 4, 0.66f);
                        k.Tube(White, Vector3.Lerp(foot, tip, 0.55f), Vector3.Lerp(foot, tip, 0.62f), 0.66f, 4, 0.61f);
                        k.Tube(Accent, Vector3.Lerp(foot, tip, 0.62f), tip, 0.61f, 4, 0.12f);
                        for (int i = 0; i < 4; i++)
                            k.Tube(Steel, Vector3.Lerp(foot, tip, 0.95f - i * 0.05f), o.MultiplyPoint3x4(new Vector3(sx * (3f + (3 - i) * 5.2f), 8.6f, 0f)), 0.03f, 4);
                    }
                    k.Box(Steel, o, new Vector3(0f, 7.7f, 0f), new Vector3(2f * hw - 1.2f, 1.85f, 0.35f));
                    Banner(k, BannerFinish, new Vector3(0f, fy + 7.7f, fz), 2f * hw - 3f, 1.7f, false, 0.19f);
                    boardPos = new Vector3(0f, fy + 10.05f, fz);
                    break;

                case Venue.Arch.Kafes:
                    // Sahne kurulumlarındaki gibi çelik kafes: kare kesitli iki kule ve kiriş.
                    foreach (float sx in new[] { -1f, 1f })
                        Truss(k, o.MultiplyPoint3x4(new Vector3(sx * hw, -0.8f, 0f)), o.MultiplyPoint3x4(new Vector3(sx * hw, 9.6f, 0f)), 1.1f);
                    Truss(k, o.MultiplyPoint3x4(new Vector3(-hw, 9.1f, 0f)), o.MultiplyPoint3x4(new Vector3(hw, 9.1f, 0f)), 1.1f);
                    k.Box(Accent, o, new Vector3(0f, 7.45f, 0f), new Vector3(2f * hw - 1.6f, 2.05f, 0.2f));
                    Banner(k, BannerFinish, new Vector3(0f, fy + 7.45f, fz), 2f * hw - 2f, 1.75f, false, 0.12f);
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        k.Box(Main, o, new Vector3(sx * hw, 3.2f, -0.62f), new Vector3(1.5f, 5.2f, 0.06f));
                        k.Box(Accent, o, new Vector3(sx * hw, 5.95f, -0.63f), new Vector3(1.5f, 0.3f, 0.06f));
                    }
                    if (t.night) k.Box(Glow, o, new Vector3(0f, 8.56f, -0.62f), new Vector3(2f * hw - 1.6f, 0.07f, 0.07f));
                    boardPos = new Vector3(0f, fy + 11.15f, fz);
                    break;

                case Venue.Arch.Sisme:
                {
                    // Şişme kemer: kalın yuvarlak boru, köşeleri kıvrık; bölme bölme iki renk.
                    float w = 12.5f, h = 6.2f, r = 1.05f, c = 2.6f;
                    var pts = new List<Vector3>();
                    for (int i = 0; i <= 5; i++) pts.Add(new Vector3(-w, Mathf.Lerp(-0.6f, h - c, i / 5f), 0f));
                    for (int i = 1; i <= 5; i++) { float a = Mathf.PI * (1f - i * 0.1f); pts.Add(new Vector3(-w + c + Mathf.Cos(a) * c, h - c + Mathf.Sin(a) * c, 0f)); }
                    for (int i = 1; i <= 12; i++) pts.Add(new Vector3(Mathf.Lerp(-w + c, w - c, i / 12f), h, 0f));
                    for (int i = 1; i <= 5; i++) { float a = Mathf.PI * (0.5f - i * 0.1f); pts.Add(new Vector3(w - c + Mathf.Cos(a) * c, h - c + Mathf.Sin(a) * c, 0f)); }
                    for (int i = 1; i <= 5; i++) pts.Add(new Vector3(w, Mathf.Lerp(h - c, -0.6f, i / 5f), 0f));
                    for (int i = 0; i < pts.Count; i++) pts[i] = o.MultiplyPoint3x4(pts[i]);
                    k.Sausage(pts, r, 16, i => i < 3 || i >= pts.Count - 4 ? Accent : (i / 3) % 2 == 0 ? Main : White);
                    Banner(k, BannerFinish, new Vector3(0f, fy + h, fz), 2f * (w - c) + 1f, 1.35f, false, r + 0.06f);
                    foreach (float sx in new[] { -1f, 1f }) // bağlama ipleri
                        foreach (float dz in new[] { -4f, 4f })
                            k.Tube(White, o.MultiplyPoint3x4(new Vector3(sx * (w + 0.4f), h - 1.6f, 0f)), new Vector3(sx * (w + 3f), s.Height(sx * (w + 3f), fz + dz), fz + dz), 0.02f, 4);
                    Pennants(k, w + 0.6f, 4.6f, hw - 1f);
                    SideBoard(k, out boardPos, out boardRot);
                    break;
                }

                case Venue.Arch.Ahsap:
                {
                    // Tomruk kapı: çift direkler, iki yatay tomruk, payandalar, üstünde karlı küçük çatı.
                    float w = 12.5f;
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        foreach (float dz in new[] { -0.55f, 0.55f })
                            k.Tube(Wood, o.MultiplyPoint3x4(new Vector3(sx * w, -0.8f, dz)), o.MultiplyPoint3x4(new Vector3(sx * w, 7.6f, dz)), 0.3f, 10, 0.27f);
                        k.Tube(Wood, o.MultiplyPoint3x4(new Vector3(sx * w, 3.6f, 0f)), o.MultiplyPoint3x4(new Vector3(sx * (w - 3.2f), 6.6f, 0f)), 0.2f, 8);
                        k.Box(Stone, o, new Vector3(sx * w, 0.1f, 0f), new Vector3(1.5f, 2.2f, 2.3f));
                        k.Box(Snow, o, new Vector3(sx * w, 1.27f, 0f), new Vector3(1.6f, 0.16f, 2.4f));
                    }
                    foreach (float y in new[] { 6.85f, 8.0f })
                        k.Tube(Wood, o.MultiplyPoint3x4(new Vector3(-w - 1.4f, y, 0f)), o.MultiplyPoint3x4(new Vector3(w + 1.4f, y, 0f)), 0.3f, 10);
                    GableRoof(k, o * Matrix4x4.TRS(new Vector3(0f, 8.1f, 0f), Quaternion.Euler(0f, 90f, 0f), Vector3.one), 2.4f, 2f * w + 4f, 32f, 0.25f, 0.1f);
                    k.Box(Wood, o, new Vector3(0f, 5.75f, 0f), new Vector3(2f * w - 7f, 1.6f, 0.14f));
                    Banner(k, BannerFinish, new Vector3(0f, fy + 5.75f, fz), 2f * w - 7.4f, 1.25f, false, 0.09f);
                    foreach (float sx in new[] { -0.7f, 0.7f }) k.Tube(Dark, o.MultiplyPoint3x4(new Vector3(sx * (w - 4f), 6.4f, 0f)), o.MultiplyPoint3x4(new Vector3(sx * (w - 4f), 6.9f, 0f)), 0.03f, 4);
                    Pennants(k, w + 0.6f, 5.2f, hw - 1f);
                    SideBoard(k, out boardPos, out boardRot);
                    break;
                }

                default:
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        k.Box(Steel, o, new Vector3(sx * hw, 3.9f, 0f), new Vector3(1.4f, 9.4f, 1.4f));
                        k.Box(Main, o, new Vector3(sx * hw, 3.4f, -0.72f), new Vector3(1.15f, 6f, 0.05f));
                    }
                    k.Box(Accent, o, new Vector3(0f, 7.6f, 0f), new Vector3(2f * hw + 1.4f, 2f, 0.8f));
                    Banner(k, BannerFinish, new Vector3(0f, fy + 7.6f, fz), 2f * hw - 1f, 1.75f, false, 0.42f);
                    boardPos = new Vector3(0f, fy + 9.95f, fz);
                    break;
            }
        }

        /// <summary>Dar kemerlerde zaman tablosu bitişin hemen ardında, ağın dışında iki direk üstünde; gelen kayakçıya dönük.</summary>
        void SideBoard(Kit k, out Vector3 pos, out Quaternion rot)
        {
            float x = half + 6.2f, z = t.finishZ + 10f, g = s.Height(x, z);
            rot = Quaternion.Euler(0f, 20f, 0f);
            pos = new Vector3(x, g + 5.2f, z);
            foreach (float sx in new[] { -3.4f, 3.4f })
            {
                var p = pos + rot * new Vector3(sx, 0f, 0.35f);
                k.Tube(Steel, new Vector3(p.x, s.Height(p.x, p.z) - 0.5f, p.z), new Vector3(p.x, g + 6f, p.z), 0.12f, 8);
            }
        }

        /// <summary>Kemerin omzundan ağ direğine uzanan üçgen filama dizisi (altından geçilir).</summary>
        void Pennants(Kit k, float x0, float y0, float x1)
        {
            float fz = t.finishZ, fy = t.GetHeight(fz);
            foreach (float sx in new[] { -1f, 1f })
            {
                k.Tube(Steel, new Vector3(sx * x1, fy - 0.4f, fz), new Vector3(sx * x1, fy + 3.9f, fz), 0.05f, 6);
                Vector3 a = new Vector3(sx * x0, fy + y0, fz), b = new Vector3(sx * x1, fy + 3.8f, fz);
                int n = Mathf.Max(3, Mathf.RoundToInt((x1 - x0) / 0.75f));
                Vector3 P(float u) => Vector3.Lerp(a, b, u) + Vector3.down * (0.9f * 4f * u * (1f - u) * 0.5f);
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = P((float)i / n), q = P((i + 1f) / n);
                    k.Tube(White, p, q, 0.012f, 3);
                    k.TwoSidedTri(i % 3 == 0 ? Main : i % 3 == 1 ? White : Accent, Vector3.Lerp(p, q, 0.15f), Vector3.Lerp(p, q, 0.85f), Vector3.Lerp(p, q, 0.5f) + Vector3.down * 0.52f);
                }
            }
        }

        void FinishFlags(Kit k)
        {
            int n = v.stands == Venue.Stands.Yok ? 4 : 7;
            for (int i = 0; i < n; i++)
                foreach (float sx in new[] { -1f, 1f })
                    Flag(k, new Vector3(sx * (half + 3.9f), 0f, t.finishZ + 14f + i * 8.5f), 7.5f, (i + (sx > 0f ? 1 : 0)) % 3 == 0 ? Main : i % 3 == 1 ? White : Accent, i * 1.3f + sx);
        }

        /// <summary>Bayrak direği: kumaş rüzgârda hafif dalgalı (duran biçim), iki yüzlü.</summary>
        void Flag(Kit k, Vector3 at, float h, int color, float phase)
        {
            var p = new Vector3(at.x, s.Height(at.x, at.z), at.z);
            k.Tube(White, p + Vector3.down * 0.4f, p + Vector3.up * h, 0.045f, 6, 0.03f);
            const int Nx = 6;
            float w = 1.7f, fh = h * 0.28f;
            Vector3 P(int i, float y)
            {
                float u = (float)i / Nx;
                return p + new Vector3(u * w, h - 0.12f - y - u * u * 0.16f, Mathf.Sin(u * 5.2f + phase) * 0.17f * u);
            }
            for (int i = 0; i < Nx; i++) k.TwoSidedQuad(color, P(i, fh), P(i, 0f), P(i + 1, 0f), P(i + 1, fh));
        }

        void Banner(Kit k, int sub, Vector3 c, float w, float h, bool both, float off = 0.05f)
        {
            // Yokuş yukarı bakan yüz (-z): inen kayakçı soldan sağa okur.
            k.Quad(sub, c + new Vector3(-w * 0.5f, -h * 0.5f, -off), c + new Vector3(-w * 0.5f, h * 0.5f, -off), c + new Vector3(w * 0.5f, h * 0.5f, -off), c + new Vector3(w * 0.5f, -h * 0.5f, -off));
            if (both) k.Quad(sub, c + new Vector3(w * 0.5f, -h * 0.5f, off), c + new Vector3(w * 0.5f, h * 0.5f, off), c + new Vector3(-w * 0.5f, h * 0.5f, off), c + new Vector3(-w * 0.5f, -h * 0.5f, off));
        }

        void LineOnSnow(Kit k, float z, float width) =>
            k.Box(Main, Matrix4x4.identity, new Vector3(0f, t.GetHeight(z) + 0.02f, z), new Vector3(width, 0.02f, 0.5f), Quaternion.Euler(t.GetPitch(z), 0f, 0f));

        /// <summary>Kare kesitli kafes kiriş: dört boru ve zikzak çaprazlar.</summary>
        void Truss(Kit k, Vector3 a, Vector3 b, float size)
        {
            Vector3 d = (b - a).normalized, u = Mathf.Abs(d.y) > 0.5f ? Vector3.right : Vector3.up, w = Vector3.Cross(d, u);
            float len = Vector3.Distance(a, b), h = size * 0.5f;
            Vector3 C(int i, float at) => a + d * at + u * (i == 0 || i == 3 ? -h : h) + w * (i < 2 ? -h : h);
            for (int i = 0; i < 4; i++) k.Tube(Steel, C(i, 0f), C(i, len), 0.055f, 6);
            int n = Mathf.Max(2, Mathf.RoundToInt(len / size));
            for (int j = 0; j < n; j++)
                for (int i = 0; i < 4; i++)
                {
                    int i2 = (i + 1) % 4;
                    bool flip = (j + i) % 2 == 0;
                    k.Tube(Steel, C(flip ? i : i2, len * j / n), C(flip ? i2 : i, len * (j + 1) / n), 0.028f, 4);
                }
        }

        // ------------------------------------------------------------------ Köy

        void VillageHouses(Kit k)
        {
            int i = 0;
            foreach (var lot in layout.Lots)
            {
                int seed = 9000 + t.scenerySeed * 31 + i++;
                var rnd = new System.Random(seed);
                float R() => (float)rnd.NextDouble();
                var m = Matrix4x4.TRS(lot.pos, Quaternion.Euler(0f, lot.yaw, 0f), Vector3.one);
                switch (lot.kind)
                {
                    case VenueLayout.Building.Otel:
                        House(k, m, new HouseSpec { w = 22f + R() * 4f, d = 13f, wall = 2.9f * 5 + 0.4f, pitch = 20f, floors = 5, lower = Stone, upper = R() < 0.5 ? Plaster : Wood, balconies = 4, chimney = true, shutters = -1 }, seed);
                        break;
                    case VenueLayout.Building.Pansiyon:
                        House(k, m, new HouseSpec { w = 12.5f + R() * 2.5f, d = 11f + R() * 2f, wall = 8.6f, pitch = 24f, floors = 3, lower = Plaster, upper = Wood, balconies = 2, chimney = true, shutters = R() < 0.5 ? Accent : Main }, seed);
                        break;
                    case VenueLayout.Building.SaatKulesi:
                        ClockTower(k, m);
                        break;
                    case VenueLayout.Building.Agil:
                        House(k, m, new HouseSpec { w = 5.5f + R(), d = 6.5f + R() * 2f, wall = 2.7f, pitch = 30f, floors = 1, lower = Wood, upper = Wood, shutters = -1, blind = true }, seed);
                        break;
                    default:
                        House(k, m, new HouseSpec { w = 8.2f + R() * 2f, d = 8f + R() * 2.4f, wall = 5.5f, pitch = 28f + R() * 5f, floors = 2, lower = R() < 0.55 ? Plaster : Stone, upper = Wood, balconies = R() < 0.7 ? 1 : 0, chimney = true, shutters = R() < 0.5 ? Main : Accent }, seed);
                        break;
                }
            }
        }

        void ClockTower(Kit k, Matrix4x4 m)
        {
            k.Box(Stone, m, new Vector3(0f, 6f, 0f), new Vector3(4.6f, 18f, 4.6f));
            k.Box(Wood, m, new Vector3(0f, 15.2f, 0f), new Vector3(5.2f, 0.5f, 5.2f));
            k.Pyramid(Roof, m, 15.4f, 2.9f, 0.05f, 6.5f);
            k.Pyramid(Snow, m, 15.55f, 2.86f, 1.2f, 3.9f);
            for (int i = 0; i < 4; i++)
            {
                var f = m * Matrix4x4.Rotate(Quaternion.Euler(0f, i * 90f, 0f));
                k.Disc(t.night ? Glow : White, f * Matrix4x4.Translate(new Vector3(0f, 12.4f, 2.34f)), 1.35f, 24);
                k.Box(Dark, f, new Vector3(0.28f, 12.6f, 2.38f), new Vector3(0.75f, 0.13f, 0.03f), Quaternion.Euler(0f, 0f, 35f));
                k.Box(Dark, f, new Vector3(0f, 12.9f, 2.38f), new Vector3(0.1f, 1.05f, 0.03f));
                Window(k, f * Matrix4x4.Translate(new Vector3(0f, 7.5f, 2.31f)), 0.9f, 1.6f, -1, false);
            }
        }

        struct HouseSpec
        {
            public float w, d, wall, pitch;
            public int floors, lower, upper, balconies, shutters;
            public bool chimney, open, blind;
        }

        /// <summary>
        /// Kırma çatılı dağ evi. Yerel +z ön cephe (kalkan duvar); taban arazinin 3 m altına iner, eğimde boşluk kalmaz.
        /// open: önünde geniş, karanlık bir açıklık (start kulübesi). blind: penceresiz ahır.
        /// </summary>
        void House(Kit k, Matrix4x4 m, HouseSpec h, int seed)
        {
            var rnd = new System.Random(seed);
            float hw = h.w * 0.5f, hd = h.d * 0.5f, floorH = h.wall / h.floors;
            float ground = h.floors > 1 ? floorH : h.wall;
            k.Box(Stone, m, new Vector3(0f, -1.4f, 0f), new Vector3(h.w + 0.16f, 3.4f, h.d + 0.16f));
            k.Box(h.lower, m, new Vector3(0f, ground * 0.5f, 0f), new Vector3(h.w, ground, h.d));
            if (h.floors > 1) k.Box(h.upper, m, new Vector3(0f, (ground + h.wall) * 0.5f, 0f), new Vector3(h.w + 0.12f, h.wall - ground, h.d + 0.12f));
            float rise = Mathf.Tan(h.pitch * Mathf.Deg2Rad) * hw;
            k.Gable(h.floors > 1 ? h.upper : h.lower == Stone ? Wood : h.lower, m, h.wall, hw + 0.05f, rise, hd + 0.05f);
            float over = Mathf.Clamp(h.w * 0.09f, 0.45f, 1.3f);
            GableRoof(k, m * Matrix4x4.Translate(new Vector3(0f, h.wall, 0f)), h.w, h.d, h.pitch, over, Mathf.Clamp(h.w * 0.028f, 0.16f, 0.42f));

            if (h.chimney)
            {
                float cx = hw * 0.42f, cy = h.wall + rise * 0.58f;
                k.Box(Stone, m, new Vector3(cx, cy + 0.7f, -hd * 0.35f), new Vector3(0.8f, 2f, 0.8f));
                k.Box(Snow, m, new Vector3(cx, cy + 1.77f, -hd * 0.35f), new Vector3(0.92f, 0.16f, 0.92f));
            }
            if (h.open)
            {
                k.Box(Dark, m, new Vector3(0f, 1.1f, hd + 0.02f), new Vector3(2.5f, 2.2f, 0.08f));
                foreach (float sx in new[] { -1f, 1f }) k.Box(Wood, m, new Vector3(sx * 1.32f, 1.1f, hd + 0.06f), new Vector3(0.16f, 2.25f, 0.16f));
                k.Box(Wood, m, new Vector3(0f, 2.27f, hd + 0.06f), new Vector3(2.9f, 0.18f, 0.18f));
                foreach (float sx in new[] { -1f, 1f }) Window(k, m * Matrix4x4.Translate(new Vector3(sx * (hw - 0.75f), 1.45f, hd)), 0.7f, 0.8f, -1, t.night);
                return;
            }
            if (h.blind)
            {
                k.Box(Dark, m, new Vector3(0f, 1f, hd + 0.03f), new Vector3(1.9f, 2f, 0.06f));
                return;
            }

            int cols = Mathf.Max(2, Mathf.FloorToInt((h.w - 1f) / 2.5f)), sideCols = Mathf.Max(1, Mathf.FloorToInt((h.d - 1f) / 2.9f));
            for (int f = 0; f < h.floors; f++)
            {
                float y = f * floorH + floorH * 0.55f, inset = f > 0 ? 0.06f : 0f;
                for (int c = 0; c < cols; c++)
                {
                    float x = (c + 0.5f - cols * 0.5f) * (h.w - 0.8f) / cols;
                    bool door = f == 0 && c == cols / 2;
                    if (door) k.Box(Dark, m, new Vector3(x, 1.05f, hd + 0.03f), new Vector3(1.1f, 2.1f, 0.08f));
                    else Window(k, m * Matrix4x4.Translate(new Vector3(x, y, hd + inset)), 1.05f, 1.25f, h.shutters, rnd.NextDouble() < lit);
                    Window(k, m * Matrix4x4.TRS(new Vector3(x, y, -hd - inset), Quaternion.Euler(0f, 180f, 0f), Vector3.one), 1.05f, 1.25f, h.shutters, rnd.NextDouble() < lit);
                }
                for (int c = 0; c < sideCols; c++)
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        float z = (c + 0.5f - sideCols * 0.5f) * (h.d - 0.8f) / sideCols;
                        Window(k, m * Matrix4x4.TRS(new Vector3(sx * (hw + inset), y, z), Quaternion.Euler(0f, sx * 90f, 0f), Vector3.one), 1.05f, 1.25f, h.shutters, rnd.NextDouble() < lit);
                    }
                if (f > 0 && f <= h.balconies)
                {
                    float bw = h.w * 0.88f, by = f * floorH - 0.05f;
                    k.Box(Wood, m, new Vector3(0f, by, hd + 0.65f), new Vector3(bw, 0.14f, 1.3f));
                    k.Box(Wood, m, new Vector3(0f, by + 0.52f, hd + 1.27f), new Vector3(bw, 0.62f, 0.06f));
                    k.Box(Wood, m, new Vector3(0f, by + 0.95f, hd + 1.27f), new Vector3(bw, 0.1f, 0.14f));
                    k.Box(Snow, m, new Vector3(0f, by + 1.04f, hd + 1.27f), new Vector3(bw, 0.09f, 0.16f));
                }
            }
            if (rise > 1.9f) Window(k, m * Matrix4x4.Translate(new Vector3(0f, h.wall + rise * 0.3f, hd + 0.05f)), 1f, 1.1f, -1, rnd.NextDouble() < lit);
        }

        /// <summary>İki yana eğimli çatı ve üstünde kalın kar. Mahya yerel z boyunca; y = 0 duvarın üst kenarı.</summary>
        void GableRoof(Kit k, Matrix4x4 m, float w, float d, float pitch, float over, float snow)
        {
            float rad = pitch * Mathf.Deg2Rad, run = w * 0.5f + over, len = run / Mathf.Cos(rad), rise = Mathf.Tan(rad) * w * 0.5f;
            foreach (float sx in new[] { -1f, 1f })
            {
                var rot = Quaternion.Euler(0f, 0f, -sx * pitch);
                var mid = new Vector3(sx * run * 0.5f, rise - Mathf.Tan(rad) * run * 0.5f, 0f);
                Vector3 up = rot * Vector3.up;
                k.Box(Roof, m, mid + up * 0.08f, new Vector3(len + 0.05f, 0.16f, d + 2f * over), rot);
                k.Box(Snow, m, mid + up * (0.16f + snow * 0.5f) - rot * new Vector3(sx * 0.06f, 0f, 0f), new Vector3(len - 0.02f, snow, d + 2f * over - 0.14f), rot);
            }
        }

        /// <summary>Pencere: açık renk kasa, cam (gece bir kısmında ışık yanar), iki yanında kepenk. Yerel +z dışarı.</summary>
        void Window(Kit k, Matrix4x4 m, float w, float h, int shutter, bool on)
        {
            k.Box(White, m, Vector3.zero, new Vector3(w, h, 0.1f));
            k.Box(on ? Glow : Glass, m, new Vector3(0f, 0f, 0.02f), new Vector3(w - 0.18f, h - 0.18f, 0.1f));
            k.Box(White, m, new Vector3(0f, 0f, 0.05f), new Vector3(0.05f, h - 0.16f, 0.07f));
            if (shutter < 0) return;
            foreach (float sx in new[] { -1f, 1f }) k.Box(shutter, m, new Vector3(sx * (w * 0.5f + 0.23f), 0f, 0.02f), new Vector3(0.42f, h, 0.07f));
        }

        /// <summary>Park etmiş ratrak: geniş paletler, kabin, önde bıçak, arkada freze.</summary>
        void Groomer(Kit k, float x, float z, float yaw)
        {
            var m = k.OnSlope(x, z, yaw);
            foreach (float sx in new[] { -1f, 1f })
            {
                k.Box(Dark, m, new Vector3(sx * 1.45f, 0.5f, 0f), new Vector3(1.25f, 0.85f, 4.4f));
                k.Box(Dark, m, new Vector3(sx * 1.45f, 0.55f, 0f), new Vector3(1.2f, 0.5f, 5f));
            }
            k.Box(Main, m, new Vector3(0f, 1.15f, -0.4f), new Vector3(2.5f, 0.75f, 4f));
            k.Box(Main, m, new Vector3(0f, 1.9f, 0.7f), new Vector3(2.2f, 0.9f, 1.8f));
            k.Box(Glass, m, new Vector3(0f, 2.55f, 0.7f), new Vector3(2.1f, 0.8f, 1.7f));
            k.Box(White, m, new Vector3(0f, 3f, 0.7f), new Vector3(2.3f, 0.12f, 1.95f));
            k.Box(Accent, m, new Vector3(0f, 0.75f, 3.3f), new Vector3(4.6f, 1.15f, 0.14f), Quaternion.Euler(-12f, 0f, 0f));
            k.Box(Steel, m, new Vector3(0f, 0.7f, 2.7f), new Vector3(1.2f, 0.2f, 1.2f));
            k.Box(Dark, m, new Vector3(0f, 0.45f, -3.1f), new Vector3(4.3f, 0.6f, 0.9f));
            k.Box(Snow, m, new Vector3(0f, 1.58f, -1.4f), new Vector3(2.3f, 0.12f, 1.8f));
        }

        // ------------------------------------------------------------------ Lift

        void Lift(Transform root, EnvironmentBuilder.FinishMaterials crew)
        {
            bool tow = v.lift == Venue.Lift.Teleski, gondola = v.lift == Venue.Lift.Gondol;
            float x = layout.LiftX, z0 = layout.LiftBottom, z1 = layout.LiftTop, g = layout.Gauge;
            float span = tow ? 46f : gondola ? 96f : 62f, mast = tow ? 6.2f : gondola ? 15f : 10f;
            float clear = tow ? 4.4f : gondola ? 8f : 5.6f, station = tow ? 3.6f : gondola ? 5.2f : 4.4f;

            // Destek noktaları: alt istasyon, direkler, üst istasyon. Direkler halat her yerde kardan yeterince yüksek kalana dek uzatılır.
            int n = Mathf.Max(2, Mathf.RoundToInt((z0 - z1) / span));
            var pz = new float[n + 1];
            var ph = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                pz[i] = Mathf.Lerp(z0, z1, (float)i / n);
                ph[i] = s.Height(x, pz[i]) + (i == 0 || i == n ? station : mast);
            }
            const float Sag = 0.016f;
            float Cable(int i, float u) => Mathf.Lerp(ph[i], ph[i + 1], u) - Sag * Mathf.Abs(pz[i] - pz[i + 1]) * 4f * u * (1f - u);
            for (int pass = 0; pass < 6; pass++)
                for (int i = 0; i < n; i++)
                {
                    float need = 0f;
                    for (int q = 1; q < 12; q++)
                    {
                        float u = q / 12f, edge = i == 0 ? u : i == n - 1 ? 1f - u : 1f;
                        need = Mathf.Max(need, Mathf.Lerp(station * 0.7f, clear, edge * 2f) - (Cable(i, u) - s.Height(x, Mathf.Lerp(pz[i], pz[i + 1], u))));
                    }
                    if (need <= 0f) continue;
                    if (i > 0) ph[i] += need * 0.7f;
                    if (i + 1 < n) ph[i + 1] += need * 0.7f;
                }

            var up = new List<Vector3>();
            for (int i = 0; i < n; i++)
                for (int q = 0; q < 8; q++) up.Add(new Vector3(x + g, Cable(i, q / 8f), Mathf.Lerp(pz[i], pz[i + 1], q / 8f)));
            up.Add(new Vector3(x + g, ph[n], pz[n]));

            var k = new Kit(s);
            for (int i = 1; i < up.Count; i++)
                foreach (float sx in new[] { 0f, -2f * g })
                    k.Tube(Dark, up[i - 1] + new Vector3(sx, 0f, 0f), up[i] + new Vector3(sx, 0f, 0f), gondola ? 0.045f : 0.032f, 5);
            for (int i = 1; i < n; i++) Pylon(k, x, pz[i], ph[i], g, tow, gondola);
            Station(k, x, z0, ph[0], g, tow, gondola, 1f);
            Station(k, x, z1, ph[n], g, tow, gondola, -1f);
            Emit(k, "LiftDirekleri", root);

            // Kapalı yol: yukarı, tepede yarım tur, aşağı, altta yarım tur.
            var loop = new List<Vector3>(up);
            for (int q = 1; q < 8; q++) { float a = Mathf.PI * q / 8f; loop.Add(new Vector3(x + Mathf.Cos(a) * g, ph[n], pz[n] - Mathf.Sin(a) * g)); }
            for (int i = up.Count - 1; i >= 0; i--) loop.Add(up[i] + new Vector3(-2f * g, 0f, 0f));
            for (int q = 1; q < 8; q++) { float a = Mathf.PI * (1f + q / 8f); loop.Add(new Vector3(x + Mathf.Cos(a) * g, ph[0], pz[0] - Mathf.Sin(a) * g)); }

            var holder = new GameObject("Lift").transform;
            holder.SetParent(root, false);
            var rnd = new System.Random(53 + t.scenerySeed);
            if (tow)
            {
                // Boş askılar halatla döner; yolcular yerde, kendi izlerinde yukarı çekilir.
                Carriers(holder, "Aski", loop.ToArray(), true, false, 2.2f, 20f, new[] { TowBar() }, rnd);
                var trackPts = new List<Vector3>();
                for (float z = z0 - 5f; z >= z1 + 5f; z -= 4f) trackPts.Add(new Vector3(x + g, s.Height(x + g, z) + 0.02f, z));
                var riders = new[] { TowRider(crew, 1), TowRider(crew, 2), TowRider(crew, 3) };
                Carriers(holder, "Yolcu", trackPts.ToArray(), false, true, 2.2f, 27f, riders, rnd);
            }
            else if (gondola)
                Carriers(holder, "Kabin", loop.ToArray(), true, false, 4.2f, 46f, new[] { Cabin() }, rnd);
            else
                Carriers(holder, "Koltuk", loop.ToArray(), true, false, 2.4f, 17f, new[] { Chair(crew, 0, 5), Chair(crew, 2, 6), Chair(crew, 4, 7) }, rnd);
        }

        void Pylon(Kit k, float x, float z, float top, float g, bool tow, bool gondola)
        {
            float gy = s.Height(x, z), r = tow ? 0.13f : gondola ? 0.55f : 0.32f, head = top + (tow ? 0.25f : 0.45f);
            k.Box(Stone, Matrix4x4.identity, new Vector3(x, gy - 0.4f, z), new Vector3(r * 5f, 1.5f, r * 5f));
            k.Tube(Steel, new Vector3(x, gy - 0.5f, z), new Vector3(x, head, z), r, 12, r * 0.65f);
            k.Box(Steel, Matrix4x4.identity, new Vector3(x, head, z), new Vector3(2f * g + 0.7f, tow ? 0.14f : 0.32f, tow ? 0.14f : 0.32f));
            foreach (float sx in new[] { -1f, 1f })
            {
                k.Box(Dark, Matrix4x4.identity, new Vector3(x + sx * g, top + 0.12f, z), new Vector3(0.14f, 0.2f, tow ? 0.8f : 2.4f));
                k.Box(Accent, Matrix4x4.identity, new Vector3(x + sx * (g + 0.28f), top + 0.28f, z), new Vector3(0.3f, 0.06f, tow ? 0.5f : 2.2f));
            }
            // Merdiven ve direk numarası.
            if (!tow)
                for (float y = gy + 1f; y < head - 0.5f; y += 0.45f) k.Box(Dark, Matrix4x4.identity, new Vector3(x, y, z + r + 0.08f), new Vector3(0.42f, 0.04f, 0.04f));
            k.Box(Main, Matrix4x4.identity, new Vector3(x, gy + 2.6f, z - r - 0.05f), new Vector3(0.6f, 0.6f, 0.04f));
        }

        /// <summary>Dönüş istasyonu: yatay çark, direkler, karlı sundurma. dir: +1 alt istasyon (vadi tarafı), -1 üst.</summary>
        void Station(Kit k, float x, float z, float top, float g, bool tow, bool gondola, float dir)
        {
            float gy = s.Height(x, z);
            var o = Matrix4x4.TRS(new Vector3(x, top, z), Quaternion.identity, Vector3.one);
            k.B.Cylinder(Main, o, -0.1f, 0.1f, g, g, 28);
            k.Disc(Dark, o * Matrix4x4.TRS(new Vector3(0f, -0.1f, 0f), Quaternion.Euler(90f, 0f, 0f), Vector3.one), g, 28);
            k.Disc(Dark, o * Matrix4x4.TRS(new Vector3(0f, 0.1f, 0f), Quaternion.Euler(-90f, 0f, 0f), Vector3.one), g, 28);
            k.Tube(Steel, new Vector3(x, gy - 2f, z), new Vector3(x, top + 0.5f, z), tow ? 0.2f : 0.45f, 12);
            if (!tow)
            {
                float w = 2f * g + 5f, l = gondola ? 14f : 9f, rh = top - gy + 1.5f;
                var c = Matrix4x4.TRS(new Vector3(x, gy, z + dir * 1.2f), Quaternion.identity, Vector3.one);
                foreach (float sx in new[] { -1f, 1f })
                    foreach (float sz in new[] { -1f, 1f })
                        k.Box(Steel, c, new Vector3(sx * (w * 0.5f - 0.2f), rh * 0.5f - 2f, sz * (l * 0.5f - 0.3f)), new Vector3(0.28f, rh + 4f, 0.28f));
                k.Box(Main, c, new Vector3(0f, rh + 0.5f, 0f), new Vector3(w, 1.1f, l));
                k.Box(White, c, new Vector3(0f, rh - 0.12f, 0f), new Vector3(w + 0.1f, 0.14f, l + 0.1f));
                k.Box(Snow, c, new Vector3(0f, rh + 1.2f, 0f), new Vector3(w - 0.2f, 0.34f, l - 0.2f));
                if (gondola)
                {
                    k.Box(Glass, c, new Vector3(0f, rh * 0.5f - 0.6f, dir * (l * 0.5f - 0.35f)), new Vector3(w - 0.5f, rh - 0.6f, 0.1f));
                    if (t.night) k.Box(Glow, c, new Vector3(0f, rh - 0.26f, 0f), new Vector3(w * 0.7f, 0.05f, 0.2f));
                }
            }
            // Görevli kulübesi.
            House(k, k.At(x - Mathf.Sign(x) * (g + (tow ? 3.6f : 6.2f)), z + dir * 2f, dir > 0f ? 180f : 0f),
                new HouseSpec { w = 3f, d = 2.8f, wall = 2.3f, pitch = 26f, floors = 1, lower = Wood, upper = Wood, open = true }, 12);
        }

        void Carriers(Transform holder, string name, Vector3[] path, bool closed, bool slope, float speed, float spacing, Part[] kinds, System.Random rnd)
        {
            var go = new GameObject(name + "lar");
            go.transform.SetParent(holder, false);
            float len = 0f;
            for (int i = 1; i < path.Length; i++) len += Vector3.Distance(path[i - 1], path[i]);
            int count = Mathf.Max(2, Mathf.RoundToInt(len / spacing));
            var line = go.AddComponent<LiftLine>();
            line.path = path; line.closed = closed; line.speed = speed; line.followSlope = slope;
            line.carriers = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                // Çıkan yarıda dolu koltuk çok, inen yarıda hepsi boş görünsün diye karışık dizilir: dolu oranı ~%40.
                var part = kinds.Length == 1 ? kinds[0] : slope ? kinds[rnd.Next(kinds.Length)] : rnd.NextDouble() < 0.6 ? kinds[0] : kinds[1 + rnd.Next(kinds.Length - 1)];
                var c = new GameObject($"{name}_{i:000}");
                c.transform.SetParent(go.transform, false);
                c.AddComponent<MeshFilter>().sharedMesh = part.mesh;
                var mr = c.AddComponent<MeshRenderer>();
                mr.sharedMaterials = part.mats;
                mr.shadowCastingMode = slope ? ShadowCastingMode.On : ShadowCastingMode.Off;
                line.carriers[i] = c.transform;
            }
            line.Place(0f);
        }

        struct Part { public Mesh mesh; public Material[] mats; }

        Part Make(MeshBuilder b, Material[] all, string name)
        {
            var mesh = Pack(b, all, $"{t.name}_{name}", out var list);
            return new Part { mesh = mesh, mats = list };
        }

        /// <summary>Dört kişilik telesiyej koltuğu; başlangıç noktası halattaki kelepçe, +z gidiş yönü.</summary>
        Part Chair(EnvironmentBuilder.FinishMaterials crew, int people, int seed)
        {
            // Koltuk ve yolcular tek örgüde: önce yapı malzemeleri, sonra seyirci malzemeleri.
            var all = new List<Material>(mats);
            all.AddRange(EnvironmentBuilder.CrewMaterials(crew));
            var k = new Kit(s, all.Count);
            var id = Matrix4x4.identity;
            k.Box(Dark, id, new Vector3(0f, -0.05f, 0f), new Vector3(0.16f, 0.22f, 0.5f));
            k.Tube(Steel, new Vector3(0f, -0.1f, 0f), new Vector3(0f, -1.55f, -0.42f), 0.04f, 6);
            k.Tube(Steel, new Vector3(-1f, -1.55f, -0.42f), new Vector3(1f, -1.55f, -0.42f), 0.035f, 6);
            foreach (float sx in new[] { -1f, 1f })
            {
                k.Tube(Steel, new Vector3(sx, -1.55f, -0.42f), new Vector3(sx, -2.65f, -0.28f), 0.03f, 6);
                k.Tube(Steel, new Vector3(sx, -2.62f, -0.28f), new Vector3(sx, -2.62f, 0.28f), 0.03f, 6);
            }
            k.Box(Accent, id, new Vector3(0f, -2.6f, 0.02f), new Vector3(2.05f, 0.09f, 0.52f));
            k.Box(Accent, id, new Vector3(0f, -2.25f, -0.3f), new Vector3(2.05f, 0.55f, 0.07f), Quaternion.Euler(-8f, 0f, 0f));
            if (people > 0)
            {
                k.Tube(Steel, new Vector3(-1f, -2.2f, 0.42f), new Vector3(1f, -2.2f, 0.42f), 0.025f, 6);
                var pb = new MeshBuilder(EnvironmentBuilder.SubCount);
                var rnd = new System.Random(seed);
                for (int i = 0; i < people; i++)
                {
                    float px = (i + 0.5f - people * 0.5f) * 0.5f;
                    EnvironmentBuilder.SeatedPerson(pb, new Vector3(px, -2.55f, -0.08f), Quaternion.identity, rnd);
                    // Sarkan bacaklar ve kayaklar.
                    foreach (float sx in new[] { -0.09f, 0.09f })
                    {
                        pb.Box(5, new Vector3(px + sx, -2.78f, 0.33f), new Vector3(0.13f, 0.5f, 0.15f));
                        pb.Box(new[] { 0, 1, 2, 4 }[rnd.Next(4)], new Vector3(px + sx, -3.06f, 0.42f), new Vector3(0.075f, 0.03f, 1.65f), Quaternion.Euler(9f, 0f, 0f));
                    }
                }
                var remap = new int[EnvironmentBuilder.SubCount];
                for (int i = 0; i < remap.Length; i++) remap[i] = Count + i;
                k.B.Append(pb, Matrix4x4.identity, remap);
            }
            return Make(k.B, all.ToArray(), $"Koltuk{people}");
        }

        Part Cabin()
        {
            var k = new Kit(s);
            var id = Matrix4x4.identity;
            k.Box(Dark, id, new Vector3(0f, -0.05f, 0f), new Vector3(0.2f, 0.28f, 0.9f));
            k.Tube(Steel, new Vector3(0f, -0.1f, 0f), new Vector3(0f, -1.75f, 0f), 0.07f, 8);
            // Yuvarlatılmış gövde: kat kat kesit (alt, cam kuşağı, üst).
            Vector2 Section(float a, float sx, float sz)
            {
                float c = Mathf.Cos(a), q = Mathf.Sin(a), e = 0.32f;
                return new Vector2(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e) * sx, Mathf.Sign(q) * Mathf.Pow(Mathf.Abs(q), e) * sz);
            }
            float[] ys = { -4.1f, -3.95f, -3.2f, -3.15f, -2.2f, -2.15f, -1.9f, -1.78f };
            float[] sc = { 0.8f, 0.96f, 1f, 1f, 0.95f, 0.95f, 0.86f, 0.6f };
            int[] sub = { Main, Main, White, Glass, White, Main, Main };
            const int N = 24;
            for (int i = 0; i < ys.Length - 1; i++)
                for (int j = 0; j < N; j++)
                {
                    float a0 = j * 2f * Mathf.PI / N, a1 = (j + 1) * 2f * Mathf.PI / N;
                    Vector2 p0 = Section(a0, 0.98f * sc[i], 1.12f * sc[i]), p1 = Section(a1, 0.98f * sc[i], 1.12f * sc[i]);
                    Vector2 q0 = Section(a0, 0.98f * sc[i + 1], 1.12f * sc[i + 1]), q1 = Section(a1, 0.98f * sc[i + 1], 1.12f * sc[i + 1]);
                    k.Quad(sub[i], new Vector3(p1.x, ys[i], p1.y), new Vector3(q1.x, ys[i + 1], q1.y), new Vector3(q0.x, ys[i + 1], q0.y), new Vector3(p0.x, ys[i], p0.y));
                }
            k.Box(Main, id, new Vector3(0f, -1.8f, 0f), new Vector3(1.1f, 0.1f, 1.25f));
            k.Box(Dark, id, new Vector3(0f, -4.08f, 0f), new Vector3(1.4f, 0.08f, 1.6f));
            foreach (float sx in new[] { -1f, 1f }) k.Box(Accent, id, new Vector3(sx * 1.02f, -3.5f, 0f), new Vector3(0.05f, 0.75f, 0.4f));
            if (t.night) k.Box(Glow, id, new Vector3(0f, -2.24f, 0f), new Vector3(0.9f, 0.05f, 0.9f));
            return Make(k.B, mats, "Kabin");
        }

        Part TowBar()
        {
            var k = new Kit(s);
            var id = Matrix4x4.identity;
            k.Box(Dark, id, new Vector3(0f, -0.16f, 0f), new Vector3(0.16f, 0.34f, 0.3f));
            k.Tube(Steel, new Vector3(0f, -0.3f, 0f), new Vector3(0f, -2.1f, -0.25f), 0.018f, 5);
            k.Box(Main, id, new Vector3(0f, -2.12f, -0.25f), new Vector3(0.9f, 0.06f, 0.07f));
            return Make(k.B, mats, "Aski");
        }

        /// <summary>Teleskiyle çekilen kayakçı: ayakları karda, arkasında çubuk, ipi önündeki halata uzanır.</summary>
        Part TowRider(EnvironmentBuilder.FinishMaterials crew, int seed)
        {
            var b = new MeshBuilder(EnvironmentBuilder.SubCount);
            var rnd = new System.Random(300 + seed);
            EnvironmentBuilder.CrewPerson(b, Vector3.zero, Quaternion.identity, new[] { 0, 1, 2, 6 }[(seed + t.scenerySeed) % 4], 0, true, rnd);
            var k = new Kit(s, EnvironmentBuilder.SubCount);
            k.Tube(EnvironmentBuilder.SubFrame, new Vector3(0.28f, 0.85f, -0.22f), new Vector3(0f, 4.6f, 2.6f), 0.016f, 5);
            k.Box(EnvironmentBuilder.SubFrame, Matrix4x4.identity, new Vector3(0.1f, 0.85f, -0.22f), new Vector3(0.75f, 0.05f, 0.06f));
            b.Append(k.B, Matrix4x4.identity);
            return Make(b, EnvironmentBuilder.CrewMaterials(crew), $"Yolcu{seed}");
        }

        // ------------------------------------------------------------------ Örgü takımı

        /// <summary>Yapı parçaları: doku koordinatı metre olan kutu, boru, üçgen alınlık, piramit, disk, dörtgen.</summary>
        sealed class Kit
        {
            public readonly MeshBuilder B;
            readonly TerrainShape s;

            public Kit(TerrainShape shape, int subs = Count) { s = shape; B = new MeshBuilder(subs); }

            public Matrix4x4 At(float x, float z, float yaw) => Matrix4x4.TRS(new Vector3(x, s.Height(x, z), z), Quaternion.Euler(0f, yaw, 0f), Vector3.one);

            public Matrix4x4 OnSlope(float x, float z, float yaw)
            {
                var n = new Vector3(s.Height(x - 1.5f, z) - s.Height(x + 1.5f, z), 3f, s.Height(x, z - 1.5f) - s.Height(x, z + 1.5f)).normalized;
                return Matrix4x4.TRS(new Vector3(x, s.Height(x, z), z), Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(0f, yaw, 0f), Vector3.one);
            }

            static readonly Vector3[] Faces = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

            public void Box(int sub, Matrix4x4 m, Vector3 c, Vector3 size, Quaternion? rot = null)
            {
                m *= Matrix4x4.TRS(c, rot ?? Quaternion.identity, Vector3.one);
                Vector3 h = size * 0.5f;
                foreach (var n in Faces)
                {
                    Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up, w = Vector3.Cross(u, n);
                    Vector3 F = Vector3.Scale(n, h), U = Vector3.Scale(u, h), W = Vector3.Scale(w, h);
                    float lu = U.magnitude, lw = W.magnitude;
                    Vector3 wn = m.MultiplyVector(n).normalized;
                    int i0 = B.Add(m.MultiplyPoint3x4(F - U - W), wn, new Vector2(-lw, -lu)), i1 = B.Add(m.MultiplyPoint3x4(F - U + W), wn, new Vector2(lw, -lu));
                    int i2 = B.Add(m.MultiplyPoint3x4(F + U + W), wn, new Vector2(lw, lu)), i3 = B.Add(m.MultiplyPoint3x4(F + U - W), wn, new Vector2(-lw, lu));
                    B.Tri(sub, i0, i1, i2);
                    B.Tri(sub, i0, i2, i3);
                }
            }

            public void Tube(int sub, Vector3 a, Vector3 b, float r, int seg, float r2 = -1f)
            {
                var d = b - a;
                if (d.sqrMagnitude < 1e-8f) return;
                B.Cylinder(sub, Matrix4x4.TRS(a, Quaternion.FromToRotation(Vector3.up, d), Vector3.one), 0f, d.magnitude, r, r2 < 0f ? r : r2, seg);
            }

            /// <summary>Noktalardan geçen kalın boru; kesit her noktada yolun yönüne dik.</summary>
            public void Sausage(List<Vector3> p, float r, int seg, System.Func<int, int> sub)
            {
                int first = B.VertexCount;
                for (int i = 0; i < p.Count; i++)
                {
                    Vector3 d = (p[Mathf.Min(i + 1, p.Count - 1)] - p[Mathf.Max(i - 1, 0)]).normalized, side = Vector3.forward, up = Vector3.Cross(d, side).normalized;
                    for (int j = 0; j <= seg; j++)
                    {
                        float a = j * 2f * Mathf.PI / seg;
                        Vector3 n = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                        B.Add(p[i] + n * r, n, new Vector2(a, i));
                    }
                }
                for (int i = 0; i < p.Count - 1; i++)
                    for (int j = 0; j < seg; j++)
                    {
                        int a = first + i * (seg + 1) + j, b = a + 1, c = a + seg + 1, e = c + 1;
                        B.Tri(sub(i), a, b, c);
                        B.Tri(sub(i), b, e, c);
                    }
            }

            /// <summary>Alınlık: tabanı baseY'de, mahyası z boyunca üçgen prizma (yalnız iki alın yüzü; eğik yüzler çatının altında).</summary>
            public void Gable(int sub, Matrix4x4 m, float baseY, float hw, float rise, float hd)
            {
                foreach (float sz in new[] { -1f, 1f })
                {
                    Vector3 a = new Vector3(-hw, baseY, sz * hd), b = new Vector3(hw, baseY, sz * hd), c = new Vector3(0f, baseY + rise, sz * hd);
                    Vector3 n = m.MultiplyVector(new Vector3(0f, 0f, sz)).normalized;
                    int i0 = B.Add(m.MultiplyPoint3x4(a), n, new Vector2(-hw, 0f)), i1 = B.Add(m.MultiplyPoint3x4(b), n, new Vector2(hw, 0f)), i2 = B.Add(m.MultiplyPoint3x4(c), n, new Vector2(0f, rise));
                    if (sz > 0f) B.Tri(sub, i0, i1, i2); else B.Tri(sub, i0, i2, i1);
                    // Duvarın önüne 15 cm iner: alınlık duvardan biraz öndedir, arada ışık sızdıran bir yarık kalmasın.
                    Vector3 lip = Vector3.down * 0.15f;
                    if (sz > 0f) Quad(sub, m.MultiplyPoint3x4(b + lip), m.MultiplyPoint3x4(b), m.MultiplyPoint3x4(a), m.MultiplyPoint3x4(a + lip), 2f * hw, 0.15f);
                    else Quad(sub, m.MultiplyPoint3x4(a + lip), m.MultiplyPoint3x4(a), m.MultiplyPoint3x4(b), m.MultiplyPoint3x4(b + lip), 2f * hw, 0.15f);
                }
            }

            /// <summary>Kare tabanlı (kesik) piramit.</summary>
            public void Pyramid(int sub, Matrix4x4 m, float y0, float h0, float h1, float height)
            {
                for (int i = 0; i < 4; i++)
                {
                    var f = m * Matrix4x4.Rotate(Quaternion.Euler(0f, i * 90f, 0f));
                    Quad(sub, f.MultiplyPoint3x4(new Vector3(h0, y0, h0)), f.MultiplyPoint3x4(new Vector3(h1, y0 + height, h1)),
                        f.MultiplyPoint3x4(new Vector3(-h1, y0 + height, h1)), f.MultiplyPoint3x4(new Vector3(-h0, y0, h0)), h0 * 2f, height);
                }
            }

            /// <summary>Yerel +z'ye bakan dolu daire.</summary>
            public void Disc(int sub, Matrix4x4 m, float r, int seg)
            {
                Vector3 n = m.MultiplyVector(Vector3.forward).normalized;
                int c = B.Add(m.MultiplyPoint3x4(Vector3.zero), n, new Vector2(0.5f, 0.5f)), f = B.VertexCount;
                for (int i = 0; i < seg; i++)
                {
                    float a = i * 2f * Mathf.PI / seg;
                    B.Add(m.MultiplyPoint3x4(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f)), n, new Vector2(0.5f + 0.5f * Mathf.Cos(a), 0.5f + 0.5f * Mathf.Sin(a)));
                }
                for (int i = 0; i < seg; i++) B.Tri(sub, c, f + i, f + (i + 1) % seg);
            }

            /// <summary>Dörtgen: önden bakınca sol alt, sol üst, sağ üst, sağ alt.</summary>
            public void Quad(int sub, Vector3 bl, Vector3 tl, Vector3 tr, Vector3 br, float us = 1f, float vs = 1f)
            {
                Vector3 n = Vector3.Cross(tl - bl, br - bl);
                n = n.sqrMagnitude > 1e-12f ? n / n.magnitude : Vector3.up;
                int i0 = B.Add(bl, n, new Vector2(0f, 0f)), i1 = B.Add(tl, n, new Vector2(0f, vs)), i2 = B.Add(tr, n, new Vector2(us, vs)), i3 = B.Add(br, n, new Vector2(us, 0f));
                B.Tri(sub, i0, i1, i2);
                B.Tri(sub, i0, i2, i3);
            }

            public void TwoSidedQuad(int sub, Vector3 bl, Vector3 tl, Vector3 tr, Vector3 br) { Quad(sub, bl, tl, tr, br); Quad(sub, br, tr, tl, bl); }

            public void TwoSidedTri(int sub, Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                int i0 = B.Add(a, n), i1 = B.Add(b, n), i2 = B.Add(c, n);
                B.Tri(sub, i0, i1, i2);
                i0 = B.Add(a, -n); i1 = B.Add(b, -n); i2 = B.Add(c, -n);
                B.Tri(sub, i0, i2, i1);
            }
        }
    }
}
