using UnityEngine;

namespace BuyukSlalom.EditorTools
{
    /// <summary>
    /// Pistin çevresindeki arazinin yükseklik fonksiyonu. Pist bölgesinde (|x| ≤ 110 m, çarpışma zemini)
    /// birebir eski zeminle aynıdır; dışında vadi duvarları, start arkasında dağ, vadi sonunda sıradağ yükselir.
    /// </summary>
    public sealed class TerrainShape
    {
        public const float InnerHalfWidth = 110f;
        public const float InnerStepX = 4f, InnerStepZ = 2f;

        public readonly TrackLayout Track;
        public readonly float ZStart = -100f, ZEnd;
        public readonly float X0 = -1700f, X1 = 1700f, Z0 = -1000f, Z1;
        /// <summary>Uzak dağ halkasının kapladığı alan (ana arazinin her yönde 11 km dışına kadar).</summary>
        public readonly float RX0, RX1, RZ0, RZ1;
        /// <summary>Ağaç sınırı (dünya yüksekliği): altı ormanlık, üstü kar ve kaya.</summary>
        public readonly float TreeLine;

        readonly float halfTrack, bankEdge, slopeEdge;
        // Manzara kaydırması (pistin scenerySeed'inden): sırtlar ve uzak dağlar her parkurda farklı. Test pistinde 0.
        readonly float sox, soz;
        // Parkura özel vadi biçimi: duvar yüksekliği ve sırt pürüzü çarpanları (test pistinde 1).
        readonly float walls, rough;
        // Pist yakınında alçak duvarlar (vadi sonundaki uzak zirveler ve gökyüzü görünsün), uzaklaştıkça yükselen yamaçlar.
        const float WallHeight = 260f, OuterRise = 380f;

        public TerrainShape(TrackLayout t)
        {
            Track = t;
            ZEnd = t.length + 80f;
            Z1 = ZEnd + 2200f;
            RX0 = X0 - 11000f; RX1 = X1 + 11000f; RZ0 = Z0 - 11000f; RZ1 = Z1 + 11000f;
            halfTrack = t.trackWidth * 0.5f;
            bankEdge = Bank(InnerHalfWidth);
            float ax = InnerHalfWidth - halfTrack - 2f;
            slopeEdge = ax > 0f ? 0.12f * 1.35f * Mathf.Pow(ax, 0.35f) : 0.3f;
            TreeLine = t.GetHeight(t.finishZ * 0.35f);
            walls = Mathf.Clamp(t.valleyWalls, 0.3f, 1.6f);
            rough = Mathf.Clamp(t.ridgeRoughness, 0.3f, 1.6f);
            if (t.scenerySeed != 0)
            {
                var r = new System.Random(t.scenerySeed);
                sox = (float)(r.NextDouble() * 40000.0) - 20000f;
                soz = (float)(r.NextDouble() * 40000.0) - 20000f;
            }
        }

        /// <summary>Pist kenarından itibaren yükselen yan şev (eski zeminle aynı formül).</summary>
        public float Bank(float x)
        {
            float ax = Mathf.Abs(x) - halfTrack - 2f;
            return ax > 0f ? Mathf.Pow(ax, 1.35f) * 0.12f : 0f;
        }

        /// <summary>Pist ekseni boyunca taban yüksekliği.</summary>
        public float Base(float z)
        {
            if (z < ZStart)
            {
                float d = ZStart - z;
                return Track.GetHeight(ZStart) + 0.55f * d * d / (d + 60f);
            }
            if (z <= ZEnd) return Track.GetHeight(z);
            // Bitiş düzlüğünden sonra uzun bir vadi tabanı, ardından vadiyi kapatan alçak bir sırt
            // (arkasında uzak dağ halkasının zirveleri görünür).
            float e = z - ZEnd;
            float r = Mathf.Max(0f, z - (ZEnd + 900f));
            return Track.GetHeight(ZEnd) - e * 0.03f + 0.35f * r * r / (r + 400f);
        }

        public float Lateral(float x)
        {
            float ax = Mathf.Abs(x);
            if (ax <= InnerHalfWidth) return Bank(x);
            float d = ax - InnerHalfWidth;
            // Duvar ölçeği yalnız asimptotu değiştirir: pist bölgesinin kenarında eğim ve yükseklik aynı (dikiş yok).
            float wh = WallHeight * walls;
            return bankEdge + wh * (1f - Mathf.Exp(-d * slopeEdge / wh)) + OuterRise * walls * Smooth(500f, 1500f, d);
        }

        public float Height(float x, float z)
        {
            float lat = Lateral(x);
            // Vadi sonunda dar pist profili (V oluk) dağın içine kadar uzanmasın: orta şerit kademeli olarak
            // duvar yüksekliğine çıkar, vadi tek bir dağ kütlesiyle kapanır.
            float close = Smooth(ZEnd + 600f, ZEnd + 1800f, z);
            if (close > 0f) lat = Mathf.Lerp(lat, Mathf.Max(lat, 200f * Mathf.Max(walls, 0.6f)), close);
            float h = Base(z) + lat;
            float amp = RidgeAmp(x, z);
            if (amp > 0.01f) h += amp * (Ridge(x, z) - 0.3f);
            return h;
        }

        /// <summary>
        /// Sırt gürültüsünün genliği. Vadi tabanının pürüzsüz kalan orta şeridi uzaktan yapay bir oluk gibi
        /// görünmesin diye bitiş düzlüğünden sonra her yerde gürültü eklenir.
        /// </summary>
        float RidgeAmp(float x, float z) => rough * (
            170f * Smooth(120f, 450f, Mathf.Abs(x))
            + 160f * Smooth(0f, 500f, ZStart - z)
            + 200f * Smooth(ZEnd + 60f, ZEnd + 800f, z));

        /// <summary>
        /// Uzak dağ halkasının yüksekliği. Ana arazinin içinde onun birkaç metre altında kalır (görünmez, dikişi örter);
        /// sınırdan dışarı çıktıkça 2 km içinde uzak sıradağlara karışır.
        /// </summary>
        public float RingHeight(float x, float z)
        {
            float cx = Mathf.Clamp(x, X0, X1), cz = Mathf.Clamp(z, Z0, Z1);
            float dx = x - cx, dz = z - cz;
            float dOut = Mathf.Sqrt(dx * dx + dz * dz);
            if (dOut <= 0f) return Height(x, z) - 6f;
            // Kenar yüksekliği dışarı doğru düz uzatılırsa sınıra dik çizgili, köşeli yamaçlar oluşur. Bu yüzden sırt
            // gürültüsü dış noktada yeniden örneklenir (sınırda fark sıfır, geçiş sürekli).
            float edge = Height(cx, cz) - 6f + RidgeAmp(cx, cz) * (Ridge(x, z) - Ridge(cx, cz));
            float t = Smooth(0f, 2000f, dOut);
            return Mathf.Lerp(edge, Mathf.Max(edge - 200f, FarMountains(x, z, dOut)), t);
        }

        /// <summary>
        /// Uzak sıradağlar: 7 km dalga boylu ana kütleler, üstünde giderek sıklaşan yan sırtlar. Her oktavın yüksekliği dalga
        /// boyuyla orantılı, yani yamaç eğimi sınırlı. Sırt çizgileri yuvarlatılmıştır ve ızgaranın (en çok 120 m) taşıyamadığı
        /// oktavlar yoktur: eskiden tek bir ızgara köşesi komşularından 500 m'ye kadar fırlıyor, gökyüzünde pürüzsüz, sivri
        /// bir koni gibi duruyordu.
        /// </summary>
        float FarMountains(float x, float z, float dOut)
        {
            float px = x + 91000f + sox, pz = z + 47000f + soz;
            // Sırtlar cetvelle çizilmiş gibi düz gitmesin: örnekleme noktası yavaş bir gürültüyle kaydırılır.
            float wx = (Mathf.PerlinNoise(px / 2300f + 61.3f, pz / 2300f + 17.9f) - 0.5f) * 900f;
            float wz = (Mathf.PerlinNoise(px / 2300f + 23.1f, pz / 2300f + 83.7f) - 0.5f) * 900f;
            px += wx; pz += wz;
            float main = SoftRidge(px, pz, 7000f, 0);
            main *= main;
            float detail = 0f, wave = 3300f, weight = 0.35f + 0.65f * main;
            for (int o = 1; o <= 4; o++)
            {
                float r = SoftRidge(px, pz, wave, o);
                detail += (r - 0.5f) * wave * (FarSlope + 0.09f * (o - 1)) * weight;
                weight *= 0.7f + 0.3f * r; // yan sırtlar yüksekte sık, vadi tabanında silik
                wave *= 0.49f;
            }
            float rise = Smooth(800f, 6000f, dOut);
            return Track.GetHeight(ZEnd) + 250f + rise * (350f + FarPeak * main + detail);
        }

        const float FarPeak = 1900f, FarSlope = 0.27f;

        /// <summary>Tepesi yuvarlatılmış sırt gürültüsü (0-1), verilen dalga boyunda tek oktav.</summary>
        static float SoftRidge(float x, float z, float wave, int o)
        {
            const float Crest = 0.045f;
            float a = 2f * Mathf.PerlinNoise(x / wave + 3.7f + o * 13.1f, z / wave + 5.3f + o * 29.7f) - 1f;
            return Mathf.Clamp01(1f + Crest - Mathf.Sqrt(a * a + Crest * Crest));
        }

        static float Smooth(float a, float b, float v)
        {
            float t = Mathf.Clamp01((v - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Sırtlı fbm (0-1): keskin dağ sırtları.</summary>
        float Ridge(float x, float z)
        {
            float sum = 0f, amp = 1f, norm = 0f, f = 1f / 700f;
            float px = x + 2500f + sox, pz = z + 2500f + soz;
            for (int o = 0; o < 5; o++)
            {
                float n = Mathf.PerlinNoise(px * f + 37.1f + o * 19.3f, pz * f + 11.7f + o * 7.9f);
                float r = 1f - Mathf.Abs(2f * n - 1f);
                sum += r * r * amp;
                norm += amp;
                amp *= 0.5f;
                f *= 2.1f;
            }
            return sum / norm;
        }
    }
}
