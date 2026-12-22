using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BuyukSlalom.EditorTools
{
    /// <summary>
    /// Oyunun tüm dokuları kodla üretilir (dış dosya yok): pist karı, toz kar, arazi rengi, ağ, kar tozu.
    /// PNG olarak Assets/Generated/Textures altına yazılır ve içe aktarma ayarları yapılır.
    /// </summary>
    public static class ProceduralTextures
    {
        public const string Folder = "Assets/Generated/Textures";

        public enum Kind { Color, Linear, Normal, Alpha, ColorAlpha }

        // ------------------------------------------------------------------ Gürültü

        /// <summary>Periyodik (dokuda dikiş yapmayan) gradyan gürültüsü. Sonuç yaklaşık [-1, 1].</summary>
        public static float TilePerlin(float x, float y, int period, int seed = 0) => TilePerlin(x, y, period, period, seed);

        /// <summary>x ve y için ayrı periyot: x ∈ [0, px), y ∈ [0, py) aralığı bir dokuyu kaplar.</summary>
        public static float TilePerlin(float x, float y, int px, int py, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            float u = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f);
            float v = fy * fy * fy * (fy * (fy * 6f - 15f) + 10f);
            float n00 = Grad(Hash(x0, y0, px, py, seed), fx, fy);
            float n10 = Grad(Hash(x0 + 1, y0, px, py, seed), fx - 1f, fy);
            float n01 = Grad(Hash(x0, y0 + 1, px, py, seed), fx, fy - 1f);
            float n11 = Grad(Hash(x0 + 1, y0 + 1, px, py, seed), fx - 1f, fy - 1f);
            return Mathf.Lerp(Mathf.Lerp(n00, n10, u), Mathf.Lerp(n01, n11, u), v) * 1.4f;
        }

        static int Hash(int x, int y, int px, int py, int seed)
        {
            x = ((x % px) + px) % px;
            y = ((y % py) + py) % py;
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                return h ^ (h >> 16);
            }
        }

        static float Grad(int h, float x, float y)
        {
            switch (h & 7)
            {
                case 0: return x + y;
                case 1: return -x + y;
                case 2: return x - y;
                case 3: return -x - y;
                case 4: return x;
                case 5: return -x;
                case 6: return y;
                default: return -y;
            }
        }

        /// <summary>Periyodik fbm. u, v ∈ [0,1) doku koordinatı; baseFreq: doku başına hücre sayısı.</summary>
        public static float TileFbm(float u, float v, int baseFreq, int octaves, int seed, float gain = 0.5f)
        {
            float sum = 0f, amp = 1f, norm = 0f;
            int f = baseFreq;
            for (int o = 0; o < octaves; o++)
            {
                sum += TilePerlin(u * f, v * f, f, seed + o * 101) * amp;
                norm += amp;
                amp *= gain;
                f *= 2;
            }
            return sum / norm;
        }

        // ------------------------------------------------------------------ Kaydetme

        public static Texture2D Save(string name, int w, int h, Color[] pixels, Kind kind, bool clamp = false, int aniso = 8, bool preserveCoverage = false)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Generated")) AssetDatabase.CreateFolder("Assets", "Generated");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Generated", "Textures");

            bool srgb = kind == Kind.Color || kind == Kind.ColorAlpha;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, !srgb);
            tex.SetPixels(pixels);
            tex.Apply();
            string path = $"{Folder}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = kind == Kind.Normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = srgb;
            bool alpha = kind == Kind.Alpha || kind == Kind.ColorAlpha;
            imp.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            imp.alphaIsTransparency = alpha;
            imp.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            imp.mipmapEnabled = true;
            // Alfa kesmeli dokular (ağ) uzakta kaybolmasın: küçük mip seviyelerinde kaplama oranı korunur.
            imp.mipMapsPreserveCoverage = preserveCoverage;
            imp.alphaTestReferenceValue = 0.5f;
            imp.anisoLevel = aniso;
            imp.filterMode = FilterMode.Trilinear;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.maxTextureSize = Mathf.Max(w, h);
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Yükseklik alanından teğet uzayı normal haritası (Unity / OpenGL yönü, yeşil yukarı).</summary>
        public static Color[] NormalsFromHeight(float[] hgt, int w, int h, float strength, bool wrap = true)
        {
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float l = hgt[y * w + Wrap(x - 1, w, wrap)], r = hgt[y * w + Wrap(x + 1, w, wrap)];
                    float d = hgt[Wrap(y - 1, h, wrap) * w + x], u = hgt[Wrap(y + 1, h, wrap) * w + x];
                    var n = new Vector3(-(r - l) * strength, -(u - d) * strength, 1f).normalized;
                    px[y * w + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }
            return px;
        }

        static int Wrap(int i, int n, bool wrap) => wrap ? (i % n + n) % n : Mathf.Clamp(i, 0, n - 1);

        // ------------------------------------------------------------------ Pist karı (ratrak izli)

        /// <summary>Pist dokusu 12 m'lik bir kareyi kaplar: 3 ratrak geçişi (4 m), ince fitil (corduroy) izleri.</summary>
        public const float PisteTileMeters = 12f;

        public static void Piste(out Texture2D albedo, out Texture2D normal)
        {
            const int N = 1024;
            var hgt = new float[N * N];
            var col = new Color[N * N];
            var baseCol = new Color(0.89f, 0.92f, 0.975f);
            for (int y = 0; y < N; y++)
            {
                float v = (float)y / N;
                for (int x = 0; x < N; x++)
                {
                    float u = (float)x / N;
                    // Fitil izleri: aşağı doğru (v yönünde) uzanan sırtlar, her 4 m'de bir ratrak geçişi (u yönünde 3 şerit).
                    float pass = u * 3f;
                    float inPass = pass - Mathf.Floor(pass);
                    // 1024 px / 186 = 5,5 px ≈ 6,5 cm aralıklı fitil (tam sayı periyot: doku dikişsiz tekrar eder).
                    float ridge = Mathf.Sin(u * 186f * Mathf.PI * 2f + TilePerlin(u * 6f, v * 6f, 6, 3) * 0.8f);
                    float seam = Mathf.Exp(-Mathf.Pow(Mathf.Min(inPass, 1f - inPass) * 4f * 100f / 6f, 2f)); // ~6 cm'lik dikiş
                    float grain = TileFbm(u, v, 64, 3, 11);
                    float swell = TileFbm(u, v, 3, 3, 21);
                    // Eski kayak izleri: boyuna uzamış hafif lekeler.
                    float wornLines = Mathf.Max(0f, TilePerlin(u * 24f, v * 3f, 24, 3, 31));
                    // Ratrak geçişleri uzaktan şerit şerit seçilir: her geçişin fitil yönü ve sıkılığı biraz farklı olduğu için
                    // parlaklığı değişir; iki geçişin bindiği yerde ~25 cm'lik hafif kabarık bir bant kalır.
                    int passIdx = Mathf.Min(2, (int)pass);
                    float passShade = passIdx == 0 ? 0.012f : passIdx == 1 ? -0.018f : 0.004f;
                    float overlap = Mathf.Exp(-Mathf.Pow(Mathf.Min(inPass, 1f - inPass) * 4f / 0.25f, 2f));
                    hgt[y * N + x] = ridge * 0.25f * (1f - seam) - seam * 0.9f + grain * 0.45f + swell * 20f + overlap * 0.6f;

                    float shade = 1f + swell * 0.035f + grain * 0.015f + ridge * 0.008f - seam * 0.03f - wornLines * 0.02f
                                  + passShade + overlap * 0.012f;
                    col[y * N + x] = new Color(baseCol.r * shade, baseCol.g * shade, baseCol.b * (shade * 0.5f + 0.5f), 1f);
                }
            }
            albedo = Save("Pist_Renk2", N, N, col, Kind.Color);
            normal = Save("Pist_Normal2", N, N, NormalsFromHeight(hgt, N, N, 0.9f), Kind.Normal);
        }

        // ------------------------------------------------------------------ Toz kar (detay)

        public const float PowderTileMeters = 6f;

        public static void PowderDetail(out Texture2D detailAlbedo, out Texture2D detailNormal)
        {
            const int N = 512;
            var hgt = new float[N * N];
            var col = new Color[N * N];
            for (int y = 0; y < N; y++)
            {
                float v = (float)y / N;
                for (int x = 0; x < N; x++)
                {
                    float u = (float)x / N;
                    float drift = TileFbm(u, v, 4, 4, 41);
                    float sastrugi = TilePerlin(u * 10f + drift * 1.5f, v * 3f, 10, 3, 43); // rüzgâr dalgaları
                    float grain = TileFbm(u, v, 96, 2, 47);
                    hgt[y * N + x] = drift * 8f + sastrugi * 1.2f + grain * 0.35f;
                    // Detay rengi doğrusal uzayda 0.5 = nötr (URP: albedo × 2 × detay).
                    float g = 0.5f + drift * 0.03f + grain * 0.02f;
                    col[y * N + x] = new Color(g, g, g * 1.01f, 1f);
                }
            }
            detailAlbedo = Save("TozKar_Detay", N, N, col, Kind.Linear);
            detailNormal = Save("TozKar_DetayNormal", N, N, NormalsFromHeight(hgt, N, N, 0.6f), Kind.Normal);
        }

        // ------------------------------------------------------------------ Arazi renk haritası

        /// <summary>
        /// Arazi dokusundaki orman örtüsü (0..1): ağaç sınırının altında, çok dik olmayan yerlerde, gürültüyle kümelenmiş.
        /// Pist çevresinde orman gerçek ağaçlarla kurulduğu için oradaki zemin karlı kalır; vadi sonunda bu maske yok.
        /// Uzak orman ağaçları da aynı fonksiyonla dağıtılır, böylece doku ve ağaçlar örtüşür.
        /// </summary>
        public static float ForestCover(float wx, float wz, float hgt, float slopeDeg, float treeLine, float pisteEndZ)
        {
            float n1 = Mathf.PerlinNoise(wx * 0.004f + 13f, wz * 0.004f + 7f);
            float n2 = Mathf.PerlinNoise(wx * 0.02f + 3f, wz * 0.02f + 91f);
            float n3 = Mathf.PerlinNoise(wx * 0.07f + 51f, wz * 0.07f + 17f);
            float f = Mathf.InverseLerp(treeLine + 70f, treeLine - 10f, hgt + (n1 - 0.5f) * 80f);
            f *= 1f - Mathf.InverseLerp(30f, 42f, slopeDeg);
            f *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.55f, n2 * 0.6f + n1 * 0.4f));
            // Ayrıntılı ağaçların bölgesinde (pistten 350 m'ye kadar) zemin karlı kalır; bitişin ötesinde maske gürültülü
            // bir sınırla kalkar (vadi tabanında cetvel gibi düz bir orman kenarı oluşmasın).
            float open = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(pisteEndZ + 100f, pisteEndZ + 260f, wz + (n2 - 0.5f) * 140f));
            f *= Mathf.Lerp(Mathf.InverseLerp(330f, 400f, Mathf.Abs(wx)), 1f, open);
            return Mathf.Clamp01(f) * Mathf.Lerp(0.75f, 1f, n3);
        }

        /// <summary>
        /// Uzak ağaç kartı (128×256, alfa kesmeli): karlı bir ladinin yandan silueti. Katman katman dal etekleri, uçları
        /// sarkan tırtıklı kenarlar, etek üstlerinde kar öbekleri, dipte gövde. Uzak ormanda çapraz iki dikey kartla çizilir.
        /// </summary>
        public static Texture2D FarFirCard(string name = "UzakAgacKarti")
        {
            const int W = 128, H = 256, Tiers = 9;
            var px = new Color[W * H];
            var needle = new Color(0.045f, 0.095f, 0.065f);
            var snowC = new Color(0.84f, 0.88f, 0.95f);
            var bark = new Color(0.2f, 0.14f, 0.1f);
            for (int y = 0; y < H; y++)
            {
                float v = (y + 0.5f) / H;
                float cv = Mathf.InverseLerp(0.07f, 0.995f, v);
                float env = 0.47f * Mathf.Pow(1f - cv, 0.9f);
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W - 0.5f, au = Mathf.Abs(u);
                    float rel = env > 1e-4f ? Mathf.Min(au / env, 1.5f) : 1.5f;
                    // Dal uçları sarkar: aynı katmanın alt kenarı dışa doğru aşağı iner.
                    float tier = cv * Tiers + rel * 0.45f;
                    float tf = tier - Mathf.Floor(tier);
                    float skirt = env * (0.6f + 0.4f * (1f - tf));
                    float jag = (Mathf.PerlinNoise(x * 0.45f + 3f, y * 0.22f + 11f) - 0.5f) * 0.07f * Mathf.Clamp01(env * 4f);
                    bool crown = v >= 0.07f && au < skirt + jag;
                    bool trunkPx = v < 0.12f && au < 0.022f;
                    float n = Mathf.PerlinNoise(x * 0.3f + 40f, y * 0.3f + 7f);
                    Color c;
                    if (crown)
                    {
                        // Hacim: kenara doğru ve katman altında koyulaşır.
                        float shade = Mathf.Lerp(1f, 0.7f, rel * rel) * Mathf.Lerp(0.75f, 1.05f, tf);
                        c = needle * shade * (0.8f + 0.45f * n);
                        // Kar: katmanların üst yüzünde öbekler ve seyrek benekler.
                        float snow = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.85f, tf))
                                     * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.65f, n + 0.15f));
                        float speck = Mathf.PerlinNoise(x * 1.3f + 9f, y * 1.3f + 2f);
                        snow = Mathf.Max(snow, speck > 0.72f ? 0.6f : 0f) * 0.85f;
                        c = Color.Lerp(c, snowC * Mathf.Lerp(0.8f, 1f, tf), snow);
                        c.a = 1f;
                    }
                    else if (trunkPx) { c = bark; c.a = 1f; }
                    else { c = needle; c.a = 0f; }
                    px[y * W + x] = c;
                }
            }
            return Save(name, W, H, px, Kind.ColorAlpha, clamp: true, aniso: 2, preserveCoverage: true);
        }

        /// <summary>
        /// Arazinin büyük ölçekli renk ve kabartma haritası (tüm alan tek doku, ~1,7 m/piksel):
        /// kar, ağaç sınırı altında koyu orman kuşağı, dik yerlerde tabakalı kaya ve kaya çıkıntılarında kar şeritleri.
        /// Ayrıca: (1) kaya çatlakları ve rüzgâr dalgaları için normal haritası (arazi ızgarasının taşıyamadığı ayrıntı),
        /// (2) güneş yönünde yükseklik alanında ışın yürütülerek hesaplanan uzak dağ gölgeleri (gerçek zamanlı gölge
        /// mesafesinin ötesinde kalan yamaçlar için renge işlenir; pist çevresinde gerçek zamanlı gölge kullanılır).
        /// Kaba dokularda (uzak dağ halkası, ~25 m/piksel) kaya deseni, çatlaklar ve tabakalar piksel boyuna göre büyütülür
        /// (k ölçeği): aksi hâlde desen örneklemede bozulur, kaya çıkıntısı hesabı her yeri karla örter ve dağlar
        /// bembeyaz görünür. Kaba dokuda eğim de olduğundan düşük ölçülür, bu yüzden kaya eşiği parametredir.
        /// </summary>
        public static Texture2D TerrainMacro(string name, Func<float, float, float> height, float x0, float x1, float z0, float z1,
            float treeLine, float pisteEndZ, Vector3 sunDir, out Texture2D normalMap, int size = 2048,
            float rockSlopeMin = 33f, float rockSlopeMax = 47f, Func<float, float, float> forestScale = null)
        {
            int N = size;
            float cw = (x1 - x0) / (N - 1), ch = (z1 - z0) / (N - 1);
            float k = Mathf.Max(1f, cw / 1.7f);
            var hs = new float[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                    hs[y * N + x] = height(x0 + x * cw, z0 + y * ch);

            float[] sunVis = SunVisibility(hs, N, x0, z0, cw, ch, sunDir);

            // Kaya çatlakları / rüzgâr dalgaları: metre cinsinden ayrıntı yüksekliği.
            var detail = new float[N * N];
            // Kaba dokuda (uzak halka) tabaka deseni söner: ~130 m'ye büyütülmüş bantlar uzaktan dalgalı ahşap damarı gibi
            // görünüyordu. Yerine iri kaya kabartmasının oluk/sırt deseni renk çeşitliliği verir.
            float strataAmt = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2f, 4.5f, k));
            var cragArr = new float[N * N];
            var forestArr = new float[N * N];
            var rockArr = new float[N * N];
            var altArr = new float[N * N];
            var bigCrag = new float[N * N];
            var baseCol = new Color[N * N];
            var snow = new Color(0.93f, 0.95f, 0.99f);
            var forest = new Color(0.13f, 0.18f, 0.15f);
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    int i = y * N + x;
                    float wx = x0 + x * cw, wz = z0 + y * ch;
                    float hx = hs[y * N + Mathf.Min(x + 1, N - 1)] - hs[y * N + Mathf.Max(x - 1, 0)];
                    float hz = hs[Mathf.Min(y + 1, N - 1) * N + x] - hs[Mathf.Max(y - 1, 0) * N + x];
                    float gx = hx / (2f * cw), gz = hz / (2f * ch);
                    float slope = Mathf.Atan(Mathf.Sqrt(gx * gx + gz * gz)) * Mathf.Rad2Deg;
                    float n1 = Mathf.PerlinNoise(wx * 0.004f + 13f, wz * 0.004f + 7f);
                    float n2 = Mathf.PerlinNoise(wx * 0.02f / k + 3f, wz * 0.02f / k + 91f);
                    float n3 = Mathf.PerlinNoise(wx * 0.07f / k + 51f, wz * 0.07f / k + 17f);
                    float hgt = hs[i];

                    // Kaya keskin kenarlı yamalar hâlinde açılır (dar eşik penceresi + iri gürültü). Rüzgâr süpürmesi: ağaç
                    // sınırının 150–700 m üstünde eşik 10° düşer (yüksek, açık sırtlarda kar tutunmaz); alçak yamaçlarda
                    // yalnız çok dik yerler (~41°+) kayalık.
                    float alt = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(treeLine + 150f, treeLine + 700f, hgt + (n1 - 0.5f) * 160f));
                    altArr[i] = alt;
                    float rLo = rockSlopeMin + 8f - 10f * alt, rWin = (rockSlopeMax - rockSlopeMin) * 0.4f;
                    float rockF = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(rLo, rLo + rWin, slope + (n2 - 0.5f) * 16f + (n1 - 0.5f) * 10f));
                    // Pistin yakın çevresi (kameranın yakından gördüğü yamaçlar) karlı kalır: makro doku orada yakından
                    // bakılınca bulanık kahverengi leke gibi görünür.
                    float zNear = Mathf.InverseLerp(-400f, -250f, wz) * (1f - Mathf.InverseLerp(pisteEndZ + 150f, pisteEndZ + 350f, wz));
                    rockF *= 1f - zNear * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(320f, 620f, Mathf.Abs(wx) + (n1 - 0.5f) * 120f)));
                    float forestF = ForestCover(wx, wz, hgt, slope, treeLine, pisteEndZ);
                    if (forestScale != null && forestF > 0f) forestF *= forestScale(wx, wz); // köyün çevresi açık kalır

                    var c = snow * (0.97f + n1 * 0.05f);
                    // Orman uzaktan dallardaki karla benekli koyu bir kütle.
                    var fc = forest * (0.8f + 0.5f * n3) + new Color(0.25f, 0.26f, 0.28f) * Mathf.Clamp01((n3 - 0.6f) * 2.5f);
                    c = Color.Lerp(c, fc, forestF);
                    baseCol[i] = c;
                    rockArr[i] = rockF;

                    float r1 = Ridged(wx / (85f * k) + 3.1f, wz / (85f * k) + 7.7f);
                    float r2 = Ridged(wx / (33f * k) + 11.3f, wz / (33f * k) + 1.9f);
                    float r3 = Ridged(wx / (13f * k) + 5.5f, wz / (13f * k) + 17.2f);
                    cragArr[i] = (r1 * 0.55f + r2 * 0.3f + r3 * 0.15f) * CragHeight * k;
                    bigCrag[i] = r1;
                    forestArr[i] = forestF * n3;
                }
            }

            // Kayada kar iki yerde tutunur: (1) tabaka çıkıntıları (eş yükselti eğrileri boyunca ince şeritler, kışın
            // katmanlı kaya duvarlarının tipik görünümü), (2) iri kaya kabartmasının çukurları (oluklar, kuloarlar).
            // Kabartma yalnız açık kayaya uygulanır, karla kaplı yamaçlar pürüzsüz kalır (yalnız uzun, yumuşak rüzgâr dalgaları).
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int i = y * N + x;
                    float wx = x0 + x * cw, wz = z0 + y * ch;
                    // Tabakalar eğik düzlemler (yatay eş yükselti çizgisi gibi durmasın) ve yer yer kesilir.
                    float strataL = Mathf.Sin(StrataPhase(hs[i], wx, wz, k));
                    float bandMask = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.48f, 0.8f, Mathf.PerlinNoise(wx * 0.008f / k + 71f, wz * 0.008f / k + 23f)));
                    // İnce kar çizgileri (geniş bantlar uzaktan zebra deseni gibi görünüyordu).
                    float ledgeBand = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.72f, 0.95f, strataL)) * 0.85f * bandMask * strataAmt;
                    float lapC = bigCrag[y * N + Mathf.Min(x + 2, N - 1)] + bigCrag[y * N + Mathf.Max(x - 2, 0)]
                               + bigCrag[Mathf.Min(y + 2, N - 1) * N + x] + bigCrag[Mathf.Max(y - 2, 0) * N + x] - 4f * bigCrag[i];
                    float gully = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.005f, 0.04f, lapC));
                    float rock = rockArr[i] * (1f - ledgeBand) * (1f - 0.7f * gully);
                    // Keskin kenar: kaya ile kar arasında geniş yarı karışık (gri leke) bölgeler kalmasın; eşik ~8 m'lik
                    // gürültüyle kırılır, kenar düz bir eğri olmaz.
                    float edgeN = Mathf.PerlinNoise(wx * 0.12f / k + 7.3f, wz * 0.12f / k + 2.9f) - 0.5f;
                    rock = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.6f, rock + edgeN * 0.24f));
                    rockArr[i] = rock;
                    float dune = Mathf.PerlinNoise(wx / (40f * k) + 41f, wz / (16f * k) + 3f);
                    detail[i] = cragArr[i] * rock + dune * 0.3f * k * (1f - rock) + forestArr[i] * 0.8f * k;
                }

            var col = new Color[N * N];
            var nrm = new Color[N * N];
            var rockDark = new Color(0.2f, 0.18f, 0.165f);
            var rockLight = new Color(0.42f, 0.385f, 0.35f);
            var shadowTint = new Color(0.52f, 0.59f, 0.76f);
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    int i = y * N + x;
                    float wx = x0 + x * cw, wz = z0 + y * ch;
                    float l = detail[y * N + Mathf.Max(x - 1, 0)], r = detail[y * N + Mathf.Min(x + 1, N - 1)];
                    float d = detail[Mathf.Max(y - 1, 0) * N + x], u = detail[Mathf.Min(y + 1, N - 1) * N + x];
                    float dx = (r - l) / (2f * cw), dz = (u - d) / (2f * ch);
                    var n = new Vector3(-dx, -dz, 1f).normalized;
                    nrm[i] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);

                    // Kaya: yükseklikle değişen tabaka bantları, çukurlar koyu, sırtlar açık; düz çıkıntılarda kar tutunur.
                    float rockF = rockArr[i];
                    float hgt = hs[i];
                    float lap = (l + r + u + d - 4f * detail[i]) / (cw * cw);
                    float strata = 0.5f + 0.5f * Mathf.Sin(StrataPhase(hgt, wx, wz, k));
                    float crag = bigCrag[i];
                    var rc = Color.Lerp(rockDark, rockLight, Mathf.Lerp(0.3f + 0.45f * crag, 0.28f + 0.2f * strata + 0.3f * crag, strataAmt));
                    rc *= Mathf.Clamp(1f - lap * 0.9f, 0.6f, 1.2f);
                    var c = Color.Lerp(baseCol[i], rc, rockF);

                    // Uzak gölge: yalnız gerçek zamanlı gölge mesafesinin dışında kalan bölgelerde.
                    float far = Mathf.Max(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(140f, 300f, Mathf.Abs(wx))),
                                          Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(pisteEndZ + 40f, pisteEndZ + 260f, wz)));
                    float shade = Mathf.Lerp(1f, sunVis[i], far);
                    c = Color.Lerp(c * shadowTint, c, shade);
                    // Alfa = pürüzsüzlük çarpanı: kaya mat (yatık bakışta gökyüzünü yansıtıp gümüşi parlamasın), kar parlak.
                    c.a = Mathf.Lerp(1f, 0.25f, rockF);
                    col[i] = c;
                }
            }
            normalMap = Save(name + "_Normal", N, N, nrm, Kind.Normal, clamp: true, aniso: 4);
            return Save(name, N, N, col, Kind.ColorAlpha, clamp: true, aniso: 4);
        }

        const float CragHeight = 4.5f;

        /// <summary>Kaya tabakası fazı: ~20 m kalınlıkta, doğuya ~15° eğik, gürültüyle bükülmüş katmanlar.</summary>
        static float StrataPhase(float h, float wx, float wz, float k) =>
            (h + wx * 0.27f) * 0.32f / k + Mathf.PerlinNoise(wx * 0.01f / k, wz * 0.01f / k) * 7f;

        /// <summary>0..1 sırtlı gürültü (keskin tepeler).</summary>
        static float Ridged(float x, float y)
        {
            float r = 1f - Mathf.Abs(2f * Mathf.PerlinNoise(x, y) - 1f);
            return r * r;
        }

        /// <summary>
        /// Yükseklik alanında her noktadan güneşe doğru ışın yürütür; yumuşak kenarlı görünürlük (0 gölge, 1 güneşte).
        /// Hız için 4 kat seyrek ızgarada hesaplanır ve tam çözünürlüğe çift doğrusal ara değerle büyütülür.
        /// </summary>
        static float[] SunVisibility(float[] hs, int n, float x0, float z0, float cw, float ch, Vector3 sunDir)
        {
            const int S = 4;
            int m = (n - 1) / S + 1;
            float mw = cw * S, mh = ch * S;
            var coarse = new float[m * m];
            for (int y = 0; y < m; y++)
                for (int x = 0; x < m; x++)
                    coarse[y * m + x] = hs[Mathf.Min(y * S, n - 1) * n + Mathf.Min(x * S, n - 1)];

            sunDir = sunDir.normalized;
            var hd = new Vector2(sunDir.x, sunDir.z);
            float hl = hd.magnitude;
            var vis = new float[m * m];
            if (hl < 1e-4f) { for (int i = 0; i < vis.Length; i++) vis[i] = 1f; }
            else
            {
                hd /= hl;
                float rise = sunDir.y / hl;
                float Sample(float px, float pz)
                {
                    float fx = Mathf.Clamp(px / mw, 0f, m - 1.001f), fz = Mathf.Clamp(pz / mh, 0f, m - 1.001f);
                    int ix = (int)fx, iz = (int)fz;
                    float tx = fx - ix, tz = fz - iz;
                    float a = Mathf.Lerp(coarse[iz * m + ix], coarse[iz * m + ix + 1], tx);
                    float b = Mathf.Lerp(coarse[(iz + 1) * m + ix], coarse[(iz + 1) * m + ix + 1], tx);
                    return Mathf.Lerp(a, b, tz);
                }
                float maxX = (m - 1) * mw, maxZ = (m - 1) * mh;
                for (int y = 0; y < m; y++)
                    for (int x = 0; x < m; x++)
                    {
                        float px = x * mw, pz = y * mh, h0 = coarse[y * m + x] + 2f;
                        float minRatio = 1f;
                        for (float s = 12f; s < 4000f; s += 4f + s * 0.025f)
                        {
                            float qx = px + hd.x * s, qz = pz + hd.y * s;
                            if (qx < 0f || qz < 0f || qx > maxX || qz > maxZ) break;
                            float ratio = (h0 + rise * s - Sample(qx, qz)) / s;
                            if (ratio < minRatio) { minRatio = ratio; if (minRatio < -0.1f) break; }
                        }
                        vis[y * m + x] = Mathf.Clamp01(0.5f + minRatio * 5f);
                    }
            }

            var full = new float[n * n];
            for (int y = 0; y < n; y++)
            {
                float fz = (float)y / S; int iz = Mathf.Min((int)fz, m - 2); float tz = fz - iz;
                for (int x = 0; x < n; x++)
                {
                    float fx = (float)x / S; int ix = Mathf.Min((int)fx, m - 2); float tx = fx - ix;
                    float a = Mathf.Lerp(vis[iz * m + ix], vis[iz * m + ix + 1], tx);
                    float b = Mathf.Lerp(vis[(iz + 1) * m + ix], vis[(iz + 1) * m + ix + 1], tx);
                    full[y * n + x] = Mathf.Lerp(a, b, tz);
                }
            }
            return full;
        }

        /// <summary>Güvenlik ağı: beyaz ızgara, delikler saydam (renk malzemeden gelir).</summary>
        /// <summary>
        /// Güvenlik ağı (B ağı): baklava gözlü, ince ipli (~%23 kaplama, gerçek ağlar gibi uzaktan yarı saydam turuncu
        /// bir perde). Doku 4×4 göz; pist kurucuda 10 m'ye 62 kez tekrar eder (≈4 cm göz).
        /// </summary>
        public static Texture2D Net()
        {
            const int N = 64;
            var col = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int d1 = (x + y) % 16, d2 = (x - y + N) % 16;
                    bool line = d1 < 2 || d2 < 2;
                    col[y * N + x] = new Color(1f, 1f, 1f, line ? 1f : 0f);
                }
            return Save("Ag2", N, N, col, Kind.Alpha, aniso: 4, preserveCoverage: true);
        }

        /// <summary>Yumuşak kar tozu bulutu (parçacıklar için).</summary>
        public static Texture2D Puff()
        {
            const int N = 128;
            var col = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float n = TileFbm((float)x / N, (float)y / N, 4, 3, 61) * 0.25f;
                    float a = Mathf.Clamp01(1f - (r + n)) ;
                    a = a * a * (3f - 2f * a);
                    col[y * N + x] = new Color(1f, 1f, 1f, a);
                }
            return Save("KarTozu", N, N, col, Kind.Alpha, clamp: true, aniso: 0);
        }

        /// <summary>Kayak izi: genişlik boyunca (v) yumuşak kenarlı oluk.</summary>
        /// <summary>
        /// Mavi boya izi (128×32, alfa): püskürtme boyanın yumuşak ve dalgalı kenarları, uçlarda düzensiz incelme,
        /// boya yoğunluğunda benekler, kenarda dağınık damlacıklar. u çizgi boyunca, v enine.
        /// </summary>
        public static Texture2D DyeSpray()
        {
            const int W = 128, H = 32;
            var col = new Color[W * H];
            var rnd = new System.Random(5);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W, v = (y + 0.5f) / H;
                    float edgeN = Mathf.PerlinNoise(x * 0.12f + 5f, 3.3f) - 0.5f;
                    float across = Mathf.Abs(v - 0.5f + edgeN * 0.14f) * 2f;
                    float w = 1f - SmoothEdge(0.5f, 1f, across);
                    float endN = Mathf.PerlinNoise(y * 0.2f + 17f, 8.1f) * 0.07f;
                    float ends = SmoothEdge(0f, 0.12f + endN, u) * SmoothEdge(0f, 0.12f + endN, 1f - u);
                    float grain = 0.82f + 0.18f * Mathf.PerlinNoise(x * 0.5f + 31f, y * 0.5f + 7f);
                    float drop = across > 0.75f && rnd.NextDouble() > 0.92 ? 0.55f : 0f;
                    float a = Mathf.Max(w * ends * grain, drop * ends);
                    col[y * W + x] = new Color(1f, 1f, 1f, a);
                }
            return Save("MaviBoya", W, H, col, Kind.Alpha, clamp: true, aniso: 4);
        }

        /// <summary>GLSL smoothstep: x, e0'dan e1'e giderken 0'dan 1'e yumuşak geçiş (Mathf.SmoothStep farklı çalışır).</summary>
        static float SmoothEdge(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        public static Texture2D SkiTrack()
        {
            const int W = 32, H = 32;
            var col = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float v = (y + 0.5f) / H;
                    float a = Mathf.Pow(Mathf.Sin(v * Mathf.PI), 0.8f);
                    col[y * W + x] = new Color(1f, 1f, 1f, a);
                }
            return Save("KayakIzi", W, H, col, Kind.Alpha, aniso: 2);
        }

        /// <summary>
        /// Enlem-boylam (360°) gökyüzü panoraması: zenitten ufka mavi geçiş, ufukta sis rengiyle birleşen pus,
        /// güneş çevresinde parıltı ve güneş diski, kümülüs bulut öbekleri ve yüksek tül bulutlar.
        /// Unity Skybox/Panoramic eşlemesiyle uyumlu: u = 0.5 - atan2(z, x) / 2π, v = 1 - acos(y) / π.
        /// </summary>
        public static Texture2D SkyPanorama(string name, Vector3 sunDir, Color horizon)
        {
            const int W = 4096, H = 2048;
            var col = new Color[W * H];
            sunDir = sunDir.normalized;
            var zenith = new Color(0.16f, 0.36f, 0.74f);
            var below = new Color(horizon.r * 0.9f, horizon.g * 0.92f, horizon.b * 0.95f);
            float sunCos = Mathf.Cos(0.55f * Mathf.Deg2Rad);
            const int P = 8192;
            float N(float x, float y, int seed) => TilePerlin(x + 4096f, y + 4096f, P, P, seed);

            for (int py = 0; py < H; py++)
            {
                float v = (py + 0.5f) / H;
                float lat = (1f - v) * Mathf.PI;
                float cy = Mathf.Cos(lat), sy = Mathf.Sin(lat);
                for (int px = 0; px < W; px++)
                {
                    float u = (px + 0.5f) / W;
                    float lon = (0.5f - u) * 2f * Mathf.PI;
                    var dir = new Vector3(sy * Mathf.Cos(lon), cy, sy * Mathf.Sin(lon));
                    float e = dir.y;

                    Color c;
                    if (e >= 0f)
                    {
                        float t = Mathf.Pow(Mathf.Clamp01(e), 0.42f);
                        c = Color.Lerp(horizon, zenith, t);
                    }
                    else c = Color.Lerp(horizon, below, Mathf.Clamp01(-e * 8f));

                    float sd = Mathf.Max(0f, Vector3.Dot(dir, sunDir));
                    var sunTint = new Color(1f, 0.94f, 0.82f);
                    c += sunTint * (0.22f * Mathf.Pow(sd, 6f) + 0.35f * Mathf.Pow(sd, 60f) + 0.6f * Mathf.Pow(sd, 900f));

                    if (e > 0.004f)
                    {
                        // Bulut düzlemine izdüşüm: ufka yaklaştıkça bulutlar sıkışır ve pusa karışır.
                        float k = 1f / (e + 0.06f);
                        float x = dir.x * k * 1.6f, z = dir.z * k * 1.6f;
                        float n = 0.55f * N(x, z, 3) + 0.3f * N(x * 2.3f, z * 2.3f, 5) + 0.15f * N(x * 5.1f, z * 5.1f, 7);
                        float coverage = 0.08f + 0.18f * N(x * 0.25f, z * 0.25f, 9);
                        float cloud = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.18f - coverage, 0.55f - coverage, n));
                        float fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.015f, 0.14f, e));
                        cloud *= fade;
                        // Işık tarafı parlak, iç ve alt kısım mavi-gri gölgeli; güneşe yakın kenarlar gümüş.
                        float nSun = 0.55f * N(x + sunDir.x * 0.12f, z + sunDir.z * 0.12f, 3) + 0.3f * N((x + sunDir.x * 0.12f) * 2.3f, (z + sunDir.z * 0.12f) * 2.3f, 5);
                        float lit = Mathf.Clamp01(0.75f + (n - nSun) * 2.2f);
                        var cc = Color.Lerp(new Color(0.66f, 0.71f, 0.8f), new Color(1f, 0.99f, 0.97f), lit);
                        cc += sunTint * 0.25f * Mathf.Pow(sd, 12f) * (1f - cloud);
                        c = Color.Lerp(c, cc, cloud * 0.92f);

                        // Yüksek tül bulutlar: bir yönde uzamış ince, yarı saydam çizgiler.
                        float ci = N(x * 0.35f + z * 0.9f, z * 3.2f - x * 0.4f, 11) * 0.6f + N(x * 1.4f, z * 6f, 13) * 0.4f;
                        float cirrus = Mathf.Clamp01((ci - 0.25f) * 2.2f) * 0.28f * fade * (1f - cloud);
                        c = Color.Lerp(c, new Color(0.95f, 0.96f, 0.99f), cirrus);
                    }
                    if (sd > sunCos) c = Color.white;
                    c.a = 1f;
                    col[py * W + px] = c;
                }
            }
            var tex = Save(name, W, H, col, Kind.Color, clamp: false, aniso: 0);
            // Gökyüzü dokusunda mip yok: boylam dikişinde türev sıçraması ince bir çizgi oluşturur.
            string path = $"{Folder}/{name}.png";
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.mipmapEnabled = false;
            imp.wrapModeU = TextureWrapMode.Repeat;
            imp.wrapModeV = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>
        /// Karlı ladin dalı kartı (RGBA, alfa kesmeli). u: dalın enine (0.5 = sap), v: dipten (0) uca (1).
        /// Ortada sap, iki yanda uca doğru eğik sürgünler, sürgünlerde iğne yapraklar, üstte kar öbekleri.
        /// </summary>
        public static Texture2D FirBranch()
        {
            const int W = 256, H = 512;
            var col = new Color[W * H];
            // Saydam piksellerin rengi de koyu yeşil: mip seviyelerinde kenarlarda koyu hale oluşmaz.
            var clear = new Color(0.07f, 0.15f, 0.1f, 0f);
            for (int i = 0; i < col.Length; i++) col[i] = clear;
            var rnd = new System.Random(7);
            float R() => (float)rnd.NextDouble();

            void Stamp(float x, float y, float r, Color c)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt(x - r)), x1 = Mathf.Min(W - 1, Mathf.CeilToInt(x + r));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(y - r)), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(y + r));
                float r2 = r * r;
                for (int py = y0; py <= y1; py++)
                    for (int px = x0; px <= x1; px++)
                    {
                        float dx = px + 0.5f - x, dy = py + 0.5f - y;
                        if (dx * dx + dy * dy <= r2) col[py * W + px] = new Color(c.r, c.g, c.b, 1f);
                    }
            }
            void Line(Vector2 a, Vector2 b, float r, Color c)
            {
                float len = Vector2.Distance(a, b);
                int n = Mathf.Max(1, Mathf.CeilToInt(len / Mathf.Max(0.5f, r * 0.8f)));
                for (int k = 0; k <= n; k++) { var p = Vector2.Lerp(a, b, (float)k / n); Stamp(p.x, p.y, r, c); }
            }
            Vector2 Rot(Vector2 d, float deg)
            {
                float a = deg * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                return new Vector2(d.x * cs - d.y * sn, d.x * sn + d.y * cs);
            }
            float HalfWidth(float v) => 112f * Mathf.Pow(Mathf.Max(0f, 1f - v), 0.6f) * Mathf.SmoothStep(0.25f, 1f, v / 0.14f);
            Vector2 Stem(float v) => new Vector2(128f + 5f * Mathf.Sin(v * 3.3f), 4f + v * (H - 12));
            Color Needle()
            {
                float k = R();
                return Color.Lerp(new Color(0.05f, 0.13f, 0.08f), new Color(0.13f, 0.25f, 0.15f), k * k);
            }

            // Sürgünler ve iğneler.
            var twigPoints = new System.Collections.Generic.List<Vector3>(); // x, y, kalan uzunluk oranı
            for (float v = 0.02f; v < 0.95f; v += 0.024f + R() * 0.012f)
                for (int si = 0; si < 2; si++)
                {
                    float side = si == 0 ? -1f : 1f;
                    Vector2 p = Stem(v);
                    float ang = 40f + R() * 16f;
                    float len = HalfWidth(v) / Mathf.Sin(ang * Mathf.Deg2Rad) * (0.75f + R() * 0.3f);
                    Vector2 dir = new Vector2(side * Mathf.Sin(ang * Mathf.Deg2Rad), Mathf.Cos(ang * Mathf.Deg2Rad));
                    int steps = Mathf.Max(2, Mathf.CeilToInt(len / 3f));
                    for (int k = 0; k < steps; k++)
                    {
                        float t = (float)k / steps;
                        Vector2 d = (dir + new Vector2(0f, 0.3f * t)).normalized;
                        Vector2 q = p + d * (len / steps);
                        Line(p, q, 1.2f, new Color(0.17f, 0.15f, 0.09f));
                        for (int n = 0; n < 3; n++)
                        {
                            float nd = (n % 2 == 0 ? 1f : -1f) * (45f + R() * 35f);
                            float nl = (5f + R() * 6f) * (1f - 0.45f * t);
                            Line(q, q + Rot(d, nd) * nl, 0.85f, Needle());
                        }
                        if (k % 2 == 0) twigPoints.Add(new Vector3(q.x, q.y, 1f - t));
                        p = q;
                    }
                }
            // Sap (sürgünlerin üstünde).
            for (float v = 0f; v < 0.97f; v += 0.004f) { var s = Stem(v); Stamp(s.x, s.y, Mathf.Lerp(3.2f, 1f, v), new Color(0.2f, 0.15f, 0.1f)); }

            // Kar öbekleri: sap boyunca iri, sürgünlerde küçük; kenarı gürültülü, gölgeli.
            void Snow(float cx, float cy, float r, int seed, float stretch = 1f)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - r)), x1 = Mathf.Min(W - 1, Mathf.CeilToInt(cx + r));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - r * stretch)), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(cy + r * stretch));
                for (int py = y0; py <= y1; py++)
                    for (int px = x0; px <= x1; px++)
                    {
                        float dx = (px - cx) / r, dy = (py - cy) / (r * stretch);
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float edge = 1f - 0.3f * (0.5f + 0.5f * TilePerlin(px * 0.11f, py * 0.11f, 1000, seed));
                        if (d > edge) continue;
                        int idx = py * W + px;
                        // Öbeğin dışı yalnızca dal üzerinde kalır (boşlukta kar asılı durmaz).
                        if (d > edge * 0.6f && col[idx].a < 0.5f) continue;
                        float shade = Mathf.Lerp(1f, 0.8f, Mathf.Pow(d / edge, 2f)) - 0.08f * Mathf.Clamp01(dy);
                        col[idx] = new Color(0.9f * shade, 0.93f * shade, 0.99f * shade, 1f);
                    }
            }
            int sd = 0;
            // Sap boyunca birbirine değen uzun kar yastıkları (dalın üst yüzü), uçlara doğru seyrelir.
            for (float v = 0.05f; v < 0.82f; v += 0.035f + R() * 0.03f)
            {
                var s = Stem(v);
                float r = Mathf.Lerp(26f, 10f, v) * (0.7f + R() * 0.5f);
                Snow(s.x + (R() - 0.5f) * HalfWidth(v) * 0.6f, s.y + (R() - 0.5f) * 8f, r, sd++, 1.6f + R() * 0.6f);
            }
            foreach (var tp in twigPoints)
                if (R() < 0.035f * tp.z) Snow(tp.x, tp.y, 7f + R() * 6f, sd++, 1.4f);

            return Save("AgacDal", W, H, col, Kind.ColorAlpha, clamp: true, aniso: 4, preserveCoverage: true);
        }

        /// <summary>Yarış çizgisindeki buzlanmış kazınma şeridi: u genişlik, v boy.</summary>
        /// <summary>
        /// Yarış izi: kapı hattında önceki koşucuların bıraktığı izler. u: hattın enine 5 m'si, v: boyuna 5 m (dikişsiz).
        /// Ortada kayakların sıyırıp buzlandırdığı parlak, mavimsi şerit; üstünde birbirine binen kenar olukları (iki kayak,
        /// kenarlarında kazınmış kar setleri); şeridin iki yanında kazınıp itilmiş gevşek kar. Alfa: izin kapladığı yer.
        /// gloss: R = 0 (metalik değil), A = pürüzsüzlük (buz parlak, gevşek kar mat).
        /// </summary>
        public static void RaceWear(out Texture2D albedo, out Texture2D normal, out Texture2D gloss)
        {
            const int W = 1024, H = 1024;
            const float widthM = 5f;
            var hgt = new float[W * H];
            var cov = new float[W * H];
            var groove = new float[W * H];
            var rnd = new System.Random(4242);
            float Gauss() => (float)(System.Math.Sqrt(-2.0 * System.Math.Log(1.0 - rnd.NextDouble())) * System.Math.Cos(2.0 * System.Math.PI * rnd.NextDouble()));

            for (int t = 0; t < 90; t++)
            {
                float u0 = 0.5f + Gauss() * 0.075f;
                float amp = (float)rnd.NextDouble() * 0.02f;
                int k = rnd.Next(1, 3);
                float ph = (float)(rnd.NextDouble() * System.Math.PI * 2.0);
                float depth = 0.35f + (float)rnd.NextDouble() * 0.65f;
                float sep = (0.17f + (float)rnd.NextDouble() * 0.06f) / widthM;
                float gw = (0.008f + (float)rnd.NextDouble() * 0.008f) / widthM;
                int win = Mathf.CeilToInt(gw * 4f * W);
                for (int y = 0; y < H; y++)
                {
                    float v = (float)y / H;
                    float uc = u0 + amp * Mathf.Sin(2f * Mathf.PI * k * v + ph);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float ug = uc + s * sep * 0.5f;
                        int cx = Mathf.RoundToInt(ug * W);
                        for (int x = cx - win; x <= cx + win; x++)
                        {
                            if (x < 0 || x >= W) continue;
                            float d = ((x + 0.5f) / W - ug) / gw;
                            float prof = -Mathf.Exp(-d * d) + 0.35f * Mathf.Exp(-(Mathf.Abs(d) - 1.9f) * (Mathf.Abs(d) - 1.9f) * 2f);
                            int i = y * W + x;
                            hgt[i] += prof * depth;
                            float c = Mathf.Exp(-d * d * 0.35f) * 0.75f;
                            if (c > cov[i]) cov[i] = c;
                            groove[i] = Mathf.Max(groove[i], Mathf.Exp(-d * d) * depth);
                        }
                    }
                }
            }

            var col = new Color[W * H];
            var gl = new Color[W * H];
            var iceCol = new Color(0.78f, 0.84f, 0.93f);
            var grooveCol = new Color(0.83f, 0.87f, 0.95f);
            var looseCol = new Color(0.97f, 0.98f, 1f);
            for (int y = 0; y < H; y++)
            {
                float v = (float)y / H;
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W;
                    int i = y * W + x;
                    float du = (u - 0.5f) / 0.15f;
                    float center = Mathf.Exp(-du * du);
                    float patch = TileFbm(u, v, 3, 4, 301) * 0.5f + 0.5f;
                    float ice = Mathf.Clamp01(center * 1.35f * (0.45f + 0.75f * patch) - 0.3f);
                    // Sıyrılan yüzey pürüzsüzleşir: oluk kabartısı buzda azalır, ince buz çizikleri kalır.
                    float scratch = TilePerlin(u * 160f, v * 6f, 160, 6, 307) * 0.12f;
                    hgt[i] = hgt[i] * (1f - 0.65f * ice) + scratch * ice;
                    // Şeridin kenarında kazınıp itilmiş gevşek kar: kabarık, mat, daha beyaz.
                    float edgeD = (Mathf.Abs(u - 0.5f) - 0.23f) / 0.07f;
                    float loose = Mathf.Exp(-edgeD * edgeD) * Mathf.Clamp01(TileFbm(u, v, 8, 4, 311) * 1.2f + 0.45f);
                    hgt[i] += loose * (TileFbm(u, v, 48, 3, 313) * 1.6f + 0.6f);
                    float side = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.1f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - u) / 0.1f));
                    float a = Mathf.Max(Mathf.Max(cov[i] * (0.35f + 0.65f * center), ice * 0.9f), loose * 0.55f) * side;

                    var c = Color.Lerp(grooveCol, iceCol, ice);
                    c = Color.Lerp(c, looseCol, Mathf.Clamp01(loose * 1.3f - ice));
                    float g = Mathf.Clamp01(groove[i]);
                    c *= 1f - 0.05f * g;
                    col[i] = new Color(c.r, c.g, c.b, a);
                    float smooth = Mathf.Lerp(0.5f, 0.9f, ice) * (1f - 0.35f * Mathf.Clamp01(loose * 1.5f)) + 0.08f * g;
                    gl[i] = new Color(0f, 0f, 0f, Mathf.Clamp01(smooth));
                }
            }
            albedo = Save("YarisIzi_Renk", W, H, col, Kind.ColorAlpha, aniso: 8);
            normal = Save("YarisIzi_Normal", W, H, NormalsFromHeight(hgt, W, H, 1.4f), Kind.Normal, aniso: 8);
            gloss = Save("YarisIzi_Parlaklik", W, H, gl, Kind.Alpha, aniso: 8);
        }

        public static Texture2D IceLine()
        {
            const int N = 256;
            var col = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N, v = (y + 0.5f) / N;
                    float edge = Mathf.SmoothStep(0f, 1f, Mathf.Min(u, 1f - u) * 3.2f);
                    float streak = TilePerlin(u * 24f, v * 2f, 24, 2, 71) * 0.5f + 0.5f;
                    float patch = TileFbm(u, v, 4, 3, 73) * 0.5f + 0.5f;
                    float a = edge * Mathf.Clamp01(0.25f + streak * 0.55f) * Mathf.Lerp(0.55f, 1f, patch);
                    col[y * N + x] = new Color(1f, 1f, 1f, a);
                }
            return Save("BuzSeridi", N, N, col, Kind.Alpha, aniso: 8);
        }
    }
}
