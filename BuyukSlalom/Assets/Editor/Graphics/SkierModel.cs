using UnityEngine;
using UnityEngine.Rendering;

namespace BuyukSlalom.EditorTools
{
    /// <summary>
    /// Kayakçı modeli: pürüzsüz (loft) vücut parçaları, yarış tulumu desenleri, kask ve gözlük, botlar,
    /// yan kesimli ve uç kalkık kayaklar, eğik GS batonları. Parçalar SkierRig bileşeninin
    /// sürdüğü ayrı nesnelerdir (iskelet animasyonu kodla yapılır, deri/bone gerekmez).
    /// Meshler Assets/Generated/Kayakci_*.asset olarak kaydedilir.
    /// </summary>
    public static class SkierModel
    {
        public class Materials
        {
            public Material suit, suitAccent, suitDark, bib, helmet, goggles, strap, skin, glove;
            public Material boot, metal, skiTop, skiAccent, skiDark, pole;
        }

        const string Folder = "Assets/Generated";

        public static SkierRig Build(GameObject skierRoot, SkierController sk, Materials m)
        {
            var rig = skierRoot.AddComponent<SkierRig>();
            rig.skier = sk;
            var root = new GameObject("Beden").transform;
            root.SetParent(skierRoot.transform, false);
            rig.rigRoot = root;

            rig.pelvis = Part("Kalca", root, PelvisMesh(), m.suit);
            rig.torso = Part("Govde", root, TorsoMesh(rig.torsoLength), m.suit, m.suitAccent, m.bib);
            rig.head = Part("Bas", root, HeadMesh(), m.helmet, m.goggles, m.strap, m.skin);
            rig.thighL = Part("UylukSol", root, ThighMesh(rig.thighLength, -1f), m.suit, m.suitAccent);
            rig.thighR = Part("UylukSag", root, ThighMesh(rig.thighLength, 1f), m.suit, m.suitAccent);
            rig.shinL = Part("BaldirSol", root, ShinMesh(rig.shinLength, -1f), m.suit, m.boot, m.metal);
            rig.shinR = Part("BaldirSag", root, ShinMesh(rig.shinLength, 1f), m.suit, m.boot, m.metal);
            rig.upperArmL = Part("UstKolSol", root, ArmMesh("UstKol", rig.upperArmLength, 0.056f, 0.048f, -1f), m.suit, m.suitAccent);
            rig.upperArmR = Part("UstKolSag", root, ArmMesh("UstKol", rig.upperArmLength, 0.056f, 0.048f, 1f), m.suit, m.suitAccent);
            rig.foreArmL = Part("OnKolSol", root, ArmMesh("OnKol", rig.foreArmLength, 0.048f, 0.04f, -1f), m.suit, m.suitAccent);
            rig.foreArmR = Part("OnKolSag", root, ArmMesh("OnKol", rig.foreArmLength, 0.048f, 0.04f, 1f), m.suit, m.suitAccent);
            var gloveMesh = GloveMesh();
            rig.handL = Part("EldivenSol", root, gloveMesh, m.glove);
            rig.handR = Part("EldivenSag", root, gloveMesh, m.glove);
            rig.poleL = Part("BatonSol", root, PoleMesh(rig.poleLength), m.pole, m.glove, m.metal);
            rig.poleR = Part("BatonSag", root, PoleMesh(rig.poleLength), m.pole, m.glove, m.metal);
            var skiMesh = SkiMesh();
            rig.skiL = Part("KayakSol", root, skiMesh, m.skiTop, m.skiAccent, m.skiDark, m.boot, m.metal);
            rig.skiR = Part("KayakSag", root, skiMesh, m.skiTop, m.skiAccent, m.skiDark, m.boot, m.metal);

            // Start numarası: önlük bölgesi gövde loft'unda y = 0,13…0,36 m (v = y / gövde boyu).
            var bibNo = skierRoot.AddComponent<BibNumber>();
            bibNo.torso = rig.torso.GetComponent<Renderer>();
            float top = rig.torsoLength + 0.08f;
            bibNo.bibV = new Vector2(0.13f / top, 0.36f / top);

            rig.Pose(0f, 0f, 0.35f, 0f);
            return rig;
        }

        static Transform Part(string name, Transform parent, Mesh mesh, params Material[] mats)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.On;
            return go.transform;
        }

        static Mesh Save(MeshBuilder b, string name)
        {
            var mesh = b.ToMesh("Kayakci_" + name);
            return EnvironmentBuilder.SaveMesh(mesh, $"{Folder}/Kayakci_{name}.asset");
        }

        static float S(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        // ------------------------------------------------------------------ Gövde

        static Mesh PelvisMesh()
        {
            var b = new MeshBuilder(1);
            b.Loft(0, Matrix4x4.identity, -0.13f, 0.1f, 14, 20,
                t => new Vector2(0.165f, 0.118f) * MeshBuilder.RoundEnds(t, 0.45f, 0.4f) * (1f + 0.04f * Mathf.Sin(t * Mathf.PI)),
                t => new Vector2(0f, -0.01f));
            return Save(b, "Kalca");
        }

        /// <summary>Bel → göğüs → omuz → boyun. 0 tulum, 1 yan panel (açık renk), 2 yarış önlüğü.</summary>
        static Mesh TorsoMesh(float len)
        {
            var b = new MeshBuilder(3);
            float top = len + 0.08f;
            b.Loft(0, Matrix4x4.identity, 0f, top, 26, 24,
                t =>
                {
                    float y = t * top;
                    float rx = Mathf.Lerp(0.15f, 0.158f, S(0f, 0.15f, y));
                    rx = Mathf.Lerp(rx, 0.182f, S(0.12f, 0.33f, y));        // göğüs kafesi
                    rx = Mathf.Lerp(rx, 0.198f, S(0.3f, 0.42f, y));         // omuzlar
                    rx = Mathf.Lerp(rx, 0.06f, S(len - 0.06f, len + 0.01f, y)); // omuz üstü → boyun
                    float rz = Mathf.Lerp(0.1f, 0.112f, S(0.05f, 0.3f, y));
                    rz = Mathf.Lerp(rz, 0.1f, S(0.32f, 0.44f, y));
                    rz = Mathf.Lerp(rz, 0.058f, S(len - 0.06f, len + 0.01f, y));
                    return new Vector2(rx, rz);
                },
                t => new Vector2(0f, Mathf.Lerp(0f, 0.012f, S(0.1f, 0.3f, t * top)) - 0.012f * S(0.38f, 0.5f, t * top)),
                (t, a) =>
                {
                    float y = t * top;
                    float sa = Mathf.Sin(a), ca = Mathf.Cos(a);
                    if (y > 0.13f && y < 0.36f && Mathf.Abs(sa) > 0.8f) return 2;            // önlük (ön ve arka)
                    if (Mathf.Abs(ca) > 0.86f && y < len - 0.04f) return 1;                    // yan paneller
                    if (y > len - 0.03f) return 0;
                    return 0;
                },
                capBottom: true, capTop: true);
            return Save(b, "Govde");
        }

        // ------------------------------------------------------------------ Baş

        /// <summary>0 kask, 1 gözlük camı, 2 kayış ve astar, 3 yüz.</summary>
        static Mesh HeadMesh()
        {
            var b = new MeshBuilder(4);
            const float cy = 0.155f, ry = 0.135f, rx = 0.122f, rz = 0.142f;
            float Shell(float y) => Mathf.Sqrt(Mathf.Max(0f, 1f - (y - cy) * (y - cy) / (ry * ry)));

            // Yüz (çene, burun hizası); kaskın altında kalan kısım görünür.
            b.Loft(3, Matrix4x4.identity, 0.0f, 0.16f, 10, 16,
                t => new Vector2(0.072f, 0.078f) * MeshBuilder.RoundEnds(t, 0.4f, 0.5f),
                t => new Vector2(0f, 0.035f));
            // Kask kabuğu: alt kenar kulak hizasında, arkası biraz aşağı iner.
            b.Loft(0, Matrix4x4.identity, 0.06f, cy + ry, 16, 28,
                t =>
                {
                    float y = Mathf.Lerp(0.06f, cy + ry, t);
                    float k = Mathf.Max(Shell(y), 0.02f);
                    return new Vector2(rx * k, rz * k);
                },
                t => new Vector2(0f, -0.012f),
                // Kabuğun gözlük altındaki ön kısmı yüz (yanaklar, burun): kaskın yüz açıklığı gibi görünür.
                (t, a) => Mathf.Lerp(0.06f, cy + ry, t) < 0.116f && Mathf.Sin(a) > 0.5f ? 3 : 0, capBottom: true);
            // Kayış: kaskın çevresinde ince bant.
            b.Loft(2, Matrix4x4.identity, 0.118f, 0.168f, 2, 32,
                t => { float k = Shell(Mathf.Lerp(0.118f, 0.168f, t)); return new Vector2(rx * k + 0.004f, rz * k + 0.004f); },
                t => new Vector2(0f, -0.012f));
            // Gözlük camı: önde kavisli şerit.
            var lens = new MeshBuilder(1);
            const int seg = 18;
            float y0 = 0.112f, y1 = 0.178f;
            for (int j = 0; j <= seg; j++)
            {
                float a = Mathf.Lerp(28f, 152f, (float)j / seg) * Mathf.Deg2Rad;
                for (int i = 0; i <= 1; i++)
                {
                    float y = i == 0 ? y0 : y1;
                    float k = Shell(y);
                    float bulge = 0.012f + 0.006f * Mathf.Sin(Mathf.InverseLerp(y0, y1, y) * Mathf.PI);
                    var p = new Vector3(Mathf.Cos(a) * (rx * k + bulge), y, Mathf.Sin(a) * (rz * k + bulge) - 0.012f);
                    var n = new Vector3(Mathf.Cos(a) / rx, (i == 0 ? -0.6f : 0.6f), Mathf.Sin(a) / rz).normalized;
                    lens.Add(p, n, new Vector2((float)j / seg, i));
                }
            }
            for (int j = 0; j < seg; j++)
            {
                int v = j * 2;
                lens.Tri(0, v, v + 1, v + 2);
                lens.Tri(0, v + 1, v + 3, v + 2);
            }
            b.Append(lens, Matrix4x4.identity, new[] { 1 });
            return Save(b, "Bas");
        }

        // ------------------------------------------------------------------ Uzuvlar

        /// <summary>Diz (y=0) → kalça (y=len). 0 tulum, 1 dış yan şerit.</summary>
        static Mesh ThighMesh(float len, float side)
        {
            var b = new MeshBuilder(2);
            b.Loft(0, Matrix4x4.identity, -0.02f, len + 0.04f, 18, 18,
                // Yarışçı uyluğu: dizde ince, üst üçte birde kalın (ön kas grubu öne doğru şişkin).
                t =>
                {
                    float r = Mathf.Lerp(0.058f, 0.09f, S(0.04f, 0.7f, t));
                    float quad = 0.012f * Mathf.Sin(Mathf.Clamp01((t - 0.1f) / 0.8f) * Mathf.PI);
                    return new Vector2(r, r * 0.97f + quad) * MeshBuilder.RoundEnds(t, 0.12f, 0.16f);
                },
                t => new Vector2(0f, 0.004f + 0.008f * Mathf.Sin(Mathf.Clamp01((t - 0.1f) / 0.8f) * Mathf.PI)),
                (t, a) => Mathf.Cos(a) * side > 0.9f && t > 0.12f && t < 0.9f ? 1 : 0);
            return Save(b, side < 0f ? "UylukSol" : "UylukSag");
        }

        /// <summary>Ayak bileği (y=0) → diz (y=len). Alt kısım bot konçu. 0 tulum, 1 bot, 2 tokalar.</summary>
        static Mesh ShinMesh(float len, float side)
        {
            var b = new MeshBuilder(3);
            // Bacak (tulum): baldır arkada şişkin.
            b.Loft(0, Matrix4x4.identity, 0.1f, len + 0.03f, 14, 16,
                t =>
                {
                    float y = Mathf.Lerp(0.1f, len + 0.03f, t);
                    float r = Mathf.Lerp(0.046f, 0.06f, S(0.15f, 0.32f, y));
                    r = Mathf.Lerp(r, 0.054f, S(0.34f, 0.46f, y));
                    return new Vector2(r, r * 1.04f) * MeshBuilder.RoundEnds(t, 0f, 0.15f);
                },
                t => new Vector2(0f, -0.008f * Mathf.Sin(t * Mathf.PI)));
            // Bot konçu: sert kabuk, dil önde.
            b.Loft(1, Matrix4x4.identity, -0.05f, 0.2f, 8, 20,
                t => new Vector2(Mathf.Lerp(0.062f, 0.066f, t), Mathf.Lerp(0.07f, 0.074f, t)),
                t => new Vector2(0f, 0.004f), capTop: true);
            // Tokalar.
            foreach (float y in new[] { 0.04f, 0.13f })
                b.Box(2, new Vector3(0.05f * side, y, 0.045f), new Vector3(0.03f, 0.016f, 0.05f), Quaternion.Euler(0f, 35f * side, 0f));
            b.Box(2, new Vector3(0f, 0.185f, -0.005f), new Vector3(0.14f, 0.03f, 0.15f)); // güç kayışı
            return Save(b, side < 0f ? "BaldirSol" : "BaldirSag");
        }

        static Mesh ArmMesh(string baseName, float len, float r0, float r1, float side)
        {
            var b = new MeshBuilder(2);
            b.Loft(0, Matrix4x4.identity, -0.025f, len + 0.02f, 12, 14,
                t => new Vector2(Mathf.Lerp(r0, r1, t), Mathf.Lerp(r0, r1, t) * 0.95f) * MeshBuilder.RoundEnds(t, 0.15f, 0.15f),
                null,
                (t, a) => Mathf.Cos(a) * side > 0.88f && t > 0.1f && t < 0.9f ? 1 : 0);
            return Save(b, baseName + (side < 0f ? "Sol" : "Sag"));
        }

        static Mesh GloveMesh()
        {
            var b = new MeshBuilder(1);
            b.Loft(0, Matrix4x4.identity, -0.03f, 0.1f, 10, 14,
                t => new Vector2(0.05f, 0.044f) * MeshBuilder.RoundEnds(t, 0.25f, 0.45f),
                t => new Vector2(0f, 0.008f * t));
            return Save(b, "Eldiven");
        }

        /// <summary>El (y=0) → uç (y=len). GS batonu sapın altından vücudun çevresine doğru eğilir. 0 gövde, 1 sap, 2 pul ve uç.</summary>
        static Mesh PoleMesh(float len)
        {
            var b = new MeshBuilder(3);
            System.Func<float, Vector2> bend = t => new Vector2(0f, 0.075f * S(0.08f, 0.42f, t) - 0.02f * S(0.5f, 1f, t));
            b.Loft(1, Matrix4x4.identity, -0.06f, 0.11f, 4, 10,
                t => new Vector2(0.017f, 0.017f) * MeshBuilder.RoundEnds(t, 0.2f, 0f), t => Vector2.zero, capTop: true);
            b.Loft(0, Matrix4x4.identity, 0.08f, len - 0.05f, 24, 8,
                t => Vector2.one * Mathf.Lerp(0.0085f, 0.0055f, t),
                t => bend(Mathf.Lerp(0.08f, len - 0.05f, t) / len));
            Vector2 tipC = bend((len - 0.06f) / len);
            b.Loft(2, Matrix4x4.identity, len - 0.11f, len - 0.095f, 2, 14,
                t => Vector2.one * 0.034f, t => tipC, capBottom: true, capTop: true);
            b.Loft(2, Matrix4x4.identity, len - 0.06f, len, 3, 6,
                t => Vector2.one * Mathf.Lerp(0.006f, 0.0015f, t), t => tipC);
            return Save(b, "Baton");
        }

        // ------------------------------------------------------------------ Kayak

        /// <summary>
        /// Yan kesimli (uç 10 cm, bel 6,8 cm, kuyruk 8,6 cm), uç ve kuyruğu kalkık 1,88 m kayak,
        /// yarış plakası, bağlama ve bot alt kabuğu. 0 üst yüz, 1 üst desen, 2 yan ve taban, 3 bot, 4 metal.
        /// </summary>
        static Mesh SkiMesh()
        {
            var b = new MeshBuilder(5);
            const int rows = 48;
            const float half = 0.94f;
            float Width(float z)
            {
                float u = z / half; // -1 kuyruk, +1 uç
                float w = u >= 0f ? Mathf.Lerp(0.068f, 0.101f, u * u) : Mathf.Lerp(0.068f, 0.086f, u * u);
                if (u > 0.86f) w *= Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((u - 0.86f) / 0.14f, 2f))) * 0.6f + 0.4f;
                if (u < -0.95f) w *= 0.85f;
                return w;
            }
            float Rise(float z)
            {
                float u = z / half;
                if (u > 0.78f) { float k = (u - 0.78f) / 0.22f; return 0.075f * k * k; }
                if (u < -0.88f) { float k = (-u - 0.88f) / 0.12f; return 0.018f * k * k; }
                return 0f;
            }
            float Thick(float z) => Mathf.Lerp(0.006f, 0.016f, 1f - Mathf.Abs(z / half));

            var top = new Vector3[rows + 1, 2];
            var bot = new Vector3[rows + 1, 2];
            for (int i = 0; i <= rows; i++)
            {
                float z = Mathf.Lerp(-half, half, (float)i / rows);
                float w = Width(z) * 0.5f, y = Rise(z), th = Thick(z);
                bot[i, 0] = new Vector3(-w, y, z); bot[i, 1] = new Vector3(w, y, z);
                top[i, 0] = new Vector3(-w, y + th, z); top[i, 1] = new Vector3(w, y + th, z);
            }
            for (int i = 0; i < rows; i++)
            {
                float zm = Mathf.Lerp(-half, half, (i + 0.5f) / rows);
                // Üst yüz: ortada desen şeridi ve uçta renkli bölge.
                // Renkli uç ve kuyruk, bağlama bölgesinde renkli bant; geri kalanı beyaz.
                bool accent = zm > 0.5f || zm < -0.8f || (zm > -0.36f && zm < 0.3f);
                Quad(b, accent ? 1 : 0, top[i, 0], top[i + 1, 0], top[i + 1, 1], top[i, 1], Vector3.up);
                Quad(b, 2, bot[i, 1], bot[i + 1, 1], bot[i + 1, 0], bot[i, 0], Vector3.down);
                Quad(b, 2, bot[i, 0], bot[i + 1, 0], top[i + 1, 0], top[i, 0], Vector3.left);
                Quad(b, 2, top[i, 1], top[i + 1, 1], bot[i + 1, 1], bot[i, 1], Vector3.right);
            }
            Quad(b, 2, bot[0, 0], top[0, 0], top[0, 1], bot[0, 1], Vector3.back);
            Quad(b, 2, bot[rows, 1], top[rows, 1], top[rows, 0], bot[rows, 0], Vector3.forward);

            float topY = Thick(0f);
            // Yarış plakası ve bağlama.
            b.Box(4, new Vector3(0f, topY + 0.009f, -0.02f), new Vector3(0.066f, 0.018f, 0.62f));
            b.Box(1, new Vector3(0f, topY + 0.03f, 0.17f), new Vector3(0.07f, 0.03f, 0.1f));   // ön çene
            b.Box(1, new Vector3(0f, topY + 0.034f, -0.2f), new Vector3(0.07f, 0.036f, 0.11f)); // topuk parçası
            b.Box(4, new Vector3(0f, topY + 0.055f, -0.25f), new Vector3(0.04f, 0.03f, 0.05f));

            // Bot alt kabuğu: taban, ayak üstü ve topuk; konç parçası baldır mesh'inde.
            float sole = topY + 0.018f;
            b.Box(2, new Vector3(0f, sole + 0.012f, -0.01f), new Vector3(0.09f, 0.024f, 0.31f));
            b.Loft(3, Matrix4x4.TRS(new Vector3(0f, sole + 0.024f, -0.02f), Quaternion.identity, Vector3.one), 0f, 0.15f, 8, 18,
                t => new Vector2(Mathf.Lerp(0.05f, 0.058f, t), Mathf.Lerp(0.15f, 0.08f, S(0f, 0.8f, t))) * MeshBuilder.RoundEnds(t, 0f, 0.25f),
                t => new Vector2(0f, Mathf.Lerp(0.03f, -0.005f, t)), capBottom: true);
            return Save(b, "Kayak");
        }

        static void Quad(MeshBuilder b, int s, Vector3 a, Vector3 c, Vector3 d, Vector3 e, Vector3 fallback)
        {
            Vector3 n = Vector3.Cross(c - a, e - a);
            n = n.sqrMagnitude > 1e-12f ? n.normalized : fallback;
            int i0 = b.Add(a, n, new Vector2(0, 0)), i1 = b.Add(c, n, new Vector2(0, 1)),
                i2 = b.Add(d, n, new Vector2(1, 1)), i3 = b.Add(e, n, new Vector2(1, 0));
            b.Tri(s, i0, i1, i2);
            b.Tri(s, i0, i2, i3);
        }
    }
}
