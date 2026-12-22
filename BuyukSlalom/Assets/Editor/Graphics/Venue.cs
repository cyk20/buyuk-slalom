using System.Collections.Generic;
using UnityEngine;

namespace BuyukSlalom.EditorTools
{
    /// <summary>
    /// Bir kayak merkezinin görünüşü: start binası, bitiş kemeri, tribünler, lift, köy ve renkler. Parkurun sürüşünü
    /// etkilemez. Adlar ve renkler kurgusaldır. Katalogda olmayan pistler (test pisti) sade düzeni kullanır.
    /// </summary>
    public sealed class Venue
    {
        public enum StartHouse { Kulube, DagEvi, Cadir, Tas, Modern }
        public enum Arch { Kiris, Sisme, Ahsap, Kule, Kafes }
        public enum Stands { Yok, Alcak, TekYan, IkiYan, AtNali }
        public enum Lift { Yok, Teleski, Telesiyej, Gondol }
        public enum Village { Yok, Yayla, Koy, Otel, Kasaba }

        public StartHouse start = StartHouse.Kulube;
        public Arch arch = Arch.Kiris;
        public Stands stands = Stands.IkiYan;
        public Lift lift = Lift.Yok;
        public Village village = Village.Yok;
        public int liftSide = 1;
        /// <summary>Merkezin iki rengi: pankartlar, panolar, kabinler, kepenkler.</summary>
        public Color main = new Color(0.8f, 0.05f, 0.1f), accent = new Color(0.05f, 0.12f, 0.35f);
        public Color ink = Color.white;
        /// <summary>Seyirci yoğunluğu (1 = Dünya Kupası).</summary>
        public float crowd = 1f;
        public bool roofedStands;

        static readonly Dictionary<string, Venue> All = new Dictionary<string, Venue>
        {
            ["Parkur_01_Acilis"] = new Venue
            {
                start = StartHouse.DagEvi, arch = Arch.Kiris, stands = Stands.IkiYan, lift = Lift.Telesiyej, liftSide = 1, village = Village.Kasaba,
                main = new Color(0.07f, 0.2f, 0.55f), accent = new Color(0.85f, 0.1f, 0.1f)
            },
            ["Parkur_02_BuzDuvari"] = new Venue
            {
                start = StartHouse.Modern, arch = Arch.Kule, stands = Stands.TekYan, lift = Lift.Gondol, liftSide = -1, village = Village.Otel,
                main = new Color(0.02f, 0.42f, 0.58f), accent = new Color(0.03f, 0.09f, 0.2f)
            },
            ["Parkur_03_OrmanKoridoru"] = new Venue
            {
                start = StartHouse.Kulube, arch = Arch.Ahsap, stands = Stands.Alcak, lift = Lift.Yok, village = Village.Koy,
                main = new Color(0.05f, 0.27f, 0.14f), accent = new Color(0.72f, 0.5f, 0.12f), crowd = 0.85f
            },
            ["Parkur_04_UzunDuzluk"] = new Venue
            {
                start = StartHouse.Cadir, arch = Arch.Kafes, stands = Stands.IkiYan, lift = Lift.Telesiyej, liftSide = -1, village = Village.Kasaba,
                main = new Color(0.86f, 0.36f, 0.04f), accent = new Color(0.1f, 0.11f, 0.14f)
            },
            ["Parkur_05_KirikEgim"] = new Venue
            {
                start = StartHouse.Tas, arch = Arch.Kule, stands = Stands.TekYan, lift = Lift.Telesiyej, liftSide = 1, village = Village.Yayla,
                main = new Color(0.55f, 0.04f, 0.09f), accent = new Color(0.83f, 0.82f, 0.78f), crowd = 0.95f
            },
            ["Parkur_06_GeceYarisi"] = new Venue
            {
                start = StartHouse.Modern, arch = Arch.Kafes, stands = Stands.AtNali, lift = Lift.Gondol, liftSide = 1, village = Village.Otel,
                main = new Color(0.26f, 0.08f, 0.45f), accent = new Color(0.9f, 0.62f, 0.08f), crowd = 1.15f, roofedStands = true
            },
            ["Parkur_07_RuzgarliZirve"] = new Venue
            {
                start = StartHouse.Tas, arch = Arch.Kiris, stands = Stands.Alcak, lift = Lift.Telesiyej, liftSide = -1, village = Village.Yok,
                main = new Color(0.9f, 0.62f, 0.02f), accent = new Color(0.08f, 0.1f, 0.13f), ink = new Color(0.06f, 0.07f, 0.09f), crowd = 0.7f
            },
            ["Parkur_08_Final"] = new Venue
            {
                start = StartHouse.DagEvi, arch = Arch.Kafes, stands = Stands.AtNali, lift = Lift.Gondol, liftSide = -1, village = Village.Kasaba,
                main = new Color(0.04f, 0.07f, 0.2f), accent = new Color(0.8f, 0.6f, 0.18f), crowd = 1.2f, roofedStands = true
            },
            ["Parkur_B1_Yayla"] = new Venue
            {
                start = StartHouse.Cadir, arch = Arch.Sisme, stands = Stands.Yok, lift = Lift.Teleski, liftSide = 1, village = Village.Yayla,
                main = new Color(0.16f, 0.5f, 0.14f), accent = new Color(0.95f, 0.75f, 0.06f), crowd = 0.45f
            },
            ["Parkur_B2_KayinTepe"] = new Venue
            {
                start = StartHouse.Kulube, arch = Arch.Ahsap, stands = Stands.Yok, lift = Lift.Teleski, liftSide = -1, village = Village.Koy,
                main = new Color(0.5f, 0.22f, 0.07f), accent = new Color(0.9f, 0.82f, 0.62f), crowd = 0.5f
            },
            ["Parkur_B3_KuzeyYamaci"] = new Venue
            {
                start = StartHouse.Tas, arch = Arch.Sisme, stands = Stands.Alcak, lift = Lift.Telesiyej, liftSide = 1, village = Village.Yayla,
                main = new Color(0.08f, 0.35f, 0.72f), accent = new Color(0.88f, 0.9f, 0.93f), crowd = 0.6f
            },
        };

        public static Venue For(string trackId) => All.TryGetValue(trackId, out var v) ? v : new Venue();
    }

    /// <summary>
    /// Merkezin araziye yerleşimi: lift hattı ve köy evlerinin yerleri. Orman kurulmadan önce hesaplanır, ağaçlar ve
    /// arazi dokusundaki orman lekesi bu yerleri boş bırakır.
    /// </summary>
    public sealed class VenueLayout
    {
        public enum Building { Ev, Pansiyon, Otel, SaatKulesi, Agil }

        public struct Lot
        {
            public Vector3 pos;
            public float yaw, radius;
            public Building kind;
        }

        public readonly Venue Venue;
        public readonly List<Lot> Lots = new List<Lot>();
        public readonly float LiftX, LiftTop = -36f, LiftBottom, Gauge;

        readonly TerrainShape s;
        readonly float finishZ;

        public VenueLayout(Venue v, TerrainShape shape)
        {
            Venue = v;
            s = shape;
            finishZ = shape.Track.finishZ;
            float half = shape.Track.trackWidth * 0.5f;
            LiftX = v.liftSide * (half + (v.lift == Venue.Lift.Teleski ? 24f : 36f));
            LiftBottom = finishZ + 62f;
            Gauge = v.lift == Venue.Lift.Teleski ? 1.5f : v.lift == Venue.Lift.Telesiyej ? 2.6f : 3.1f;
            PlaceVillage();
        }

        void PlaceVillage()
        {
            var rnd = new System.Random(4100 + s.Track.scenerySeed);
            float R() => (float)rnd.NextDouble();
            switch (Venue.village)
            {
                case Venue.Village.Yayla:
                    Scatter(rnd, Building.Ev, 7, 7f, 140f, 330f, 30f, 105f, 9f);
                    Scatter(rnd, Building.Agil, 4, 5f, 140f, 340f, 24f, 110f, 7f);
                    break;
                case Venue.Village.Koy:
                    Scatter(rnd, Building.Pansiyon, 2, 10f, 135f, 210f, 24f, 60f, 8f);
                    Scatter(rnd, Building.Ev, 17, 7f, 135f, 360f, 16f, 105f, 5f);
                    break;
                case Venue.Village.Otel:
                    Scatter(rnd, Building.Otel, 4, 17f, 140f, 340f, 26f, 85f, 8f);
                    Scatter(rnd, Building.Pansiyon, 5, 10f, 135f, 380f, 18f, 105f, 6f);
                    break;
                case Venue.Village.Kasaba:
                    Scatter(rnd, Building.SaatKulesi, 1, 5f, 195f, 225f, 12f, 24f, 4f);
                    Scatter(rnd, Building.Otel, 2, 17f, 150f, 300f, 30f, 85f, 8f);
                    Scatter(rnd, Building.Pansiyon, 7, 10f, 135f, 360f, 18f, 95f, 5f);
                    Scatter(rnd, Building.Ev, 18, 7f, 135f, 400f, 14f, 110f, 4f);
                    break;
            }

            void Scatter(System.Random r, Building kind, int count, float radius, float z0, float z1, float x0, float x1, float gap)
            {
                int placed = 0;
                for (int i = 0; i < 900 && placed < count; i++)
                {
                    float z = finishZ + Mathf.Lerp(z0, z1, R());
                    float side = r.Next(2) == 0 ? -1f : 1f;
                    float x = side * Mathf.Lerp(x0, x1, Mathf.Pow(R(), 1.3f));
                    float lo = float.MaxValue, hi = float.MinValue;
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * Mathf.PI / 4f, h = s.Height(x + Mathf.Cos(a) * radius * 0.7f, z + Mathf.Sin(a) * radius * 0.7f);
                        lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h);
                    }
                    if (hi - lo > (kind == Building.Otel ? 8f : 6f)) continue;
                    bool free = true;
                    foreach (var o in Lots)
                        if (new Vector2(o.pos.x - x, o.pos.z - z).magnitude < o.radius + radius + gap) { free = false; break; }
                    if (!free) continue;
                    // Ön cephe (kalkan duvar) vadi eksenine ve biraz piste döner: inen kayakçı pencereleri görür.
                    float yaw = Mathf.Atan2(-side * 0.75f, -0.8f) * Mathf.Rad2Deg + (R() - 0.5f) * 36f;
                    Lots.Add(new Lot { pos = new Vector3(x, Mathf.Lerp(lo, hi, 0.55f), z), yaw = yaw, radius = radius, kind = kind });
                    placed++;
                }
            }
        }

        /// <summary>Ağaç dikilmeyecek yerler: lift hattı, istasyonlar, start yapıları, köy.</summary>
        public bool Occupied(float x, float z)
        {
            if (Venue.lift != Venue.Lift.Yok && z > LiftTop - 16f && z < LiftBottom + 18f)
            {
                float w = Gauge + 4.5f;
                if (z < LiftTop + 8f || z > LiftBottom - 8f) w += 5f;
                if (Mathf.Abs(x - LiftX) < w) return true;
            }
            foreach (var o in Lots)
            {
                float dx = o.pos.x - x, dz = o.pos.z - z, r = o.radius + 4f;
                if (dx * dx + dz * dz < r * r) return true;
            }
            return false;
        }

        /// <summary>Arazi dokusundaki koyu orman lekesinin çarpanı: köyün çevresinde kar açık kalır (0), uzakta 1.</summary>
        public float ForestTint(float x, float z)
        {
            float k = 1f;
            foreach (var o in Lots)
            {
                float d = new Vector2(o.pos.x - x, o.pos.z - z).magnitude;
                k = Mathf.Min(k, Mathf.InverseLerp(o.radius + 6f, o.radius + 26f, d));
                if (k <= 0f) return 0f;
            }
            return k;
        }
    }
}
