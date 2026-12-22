using System.Collections.Generic;
using UnityEngine;

namespace BuyukSlalom
{
    /// <summary>
    /// Elle tasarlanan parkurlar (M3). Her tanım eğim profilini, kapı dizilimini (bölüm bölüm aralık ve dönüş
    /// genişliği), pist genişliğini, kar koşulunu ve havayı içerir. Editördeki "Parkurlar: Tümünü Kur" komutu bu
    /// tanımlardan Assets/Tracks altında pist dosyalarını ve Assets/Scenes/Parkurlar altında sahneleri üretir.
    /// Mekan adları kurgusaldır. Sahne adı parkur kimliğiyle aynıdır.
    /// </summary>
    public static class TrackCatalog
    {
        public enum Tier { Bolgesel, DunyaKupasi }

        /// <summary>Bir kapı bölümü: [from, to) aralığında kapılar arası mesafe ve iç direğin merkezden uzaklığı.</summary>
        public struct Section
        {
            public float from, to, spacingMin, spacingMax, offsetMin, offsetMax;
            /// <summary>Her N kapıda bir geciktirme kapısı (daha geniş ve uzun dönüş); 0 = yok.</summary>
            public int delayEvery;
        }

        public class Def
        {
            public string id, name, venue, character;
            public Tier tier;
            public float finishZ, trackWidth = 50f;
            public float snowGrip = 1f, snowFriction = 1f;
            public bool night;
            public int weatherBias = -1, scenerySeed, gateSeed;
            public float forestDensity = 1f, valleyWalls = 1f, ridgeRoughness = 1f;
            public float firstGate = 45f;
            public ProfilePoint[] profile;
            public Section[] sections;
            /// <summary>
            /// Bot ölçümünden referans süreler: en zor seviyenin kazananı, test pistinin ölçeğinde (ReferenceTimeBot.ClassicScale).
            /// 0 = kurulumda ölçülür. Kolay seviyenin süresi bundan değil kapı ritminden gelir (TrackLayout.EasyTime).
            /// Yeniden ölçmek için: BuyukSlalom → Parkurlar: Tümünü Kur ve Referans Sürelerini Yeniden Ölç (sonra buraya yaz).
            /// </summary>
            public float referenceTime, referenceTimeRealistic;
        }

        static ProfilePoint P(float z, float pitch) => new ProfilePoint { z = z, pitchDeg = pitch };

        static Section S(float from, float to, float spMin, float spMax, float offMin, float offMax, int delayEvery = 0) =>
            new Section { from = from, to = to, spacingMin = spMin, spacingMax = spMax, offsetMin = offMin, offsetMax = offMax, delayEvery = delayEvery };

        /// <summary>Start öncesi düzlük ve start rampası (tüm parkurlarda aynı), ardından parkurun profili ve bitiş düzlüğü.</summary>
        static ProfilePoint[] Profile(float finishZ, params ProfilePoint[] body)
        {
            var list = new List<ProfilePoint> { P(-100, 3), P(-10, 4), P(0, 10) };
            list.AddRange(body);
            list.Add(P(finishZ + 20f, 6));
            list.Add(P(finishZ + 80f, 2));
            list.Add(P(finishZ + 320f, 1));
            return list.ToArray();
        }

        public static readonly Def[] All =
        {
            // ---------------------------------------------------------------- Dünya Kupası
            new Def
            {
                id = "Parkur_01_Acilis", name = "Açılış Pisti", venue = "Akyamaç", tier = Tier.DunyaKupasi,
                character = "Orta eğim, düzenli ritim: sezonun açılışı, öğretici",
                finishZ = 820f, scenerySeed = 101, gateSeed = 11,
                referenceTime = 41.1f, referenceTimeRealistic = 43.6f,
                profile = Profile(820f, P(40, 15), P(200, 17), P(250, 15), P(420, 16), P(470, 19), P(640, 18), P(690, 14), P(810, 13)),
                sections = new[] { S(0, 2000, 28.5f, 29.5f, 4.0f, 4.6f) }
            },
            new Def
            {
                id = "Parkur_02_BuzDuvari", name = "Buz Duvarı", venue = "Buzkaya", tier = Tier.DunyaKupasi,
                character = "Dik ve buzlu: ortadaki 28 derecelik duvarda geniş dönüşlerle hız kontrolü",
                finishZ = 900f, scenerySeed = 202, gateSeed = 22, snowGrip = 0.9f, snowFriction = 0.85f, forestDensity = 0.7f,
                valleyWalls = 1.4f, ridgeRoughness = 1.45f,
                referenceTime = 46.4f, referenceTimeRealistic = 59.0f,
                profile = Profile(900f, P(40, 17), P(160, 19), P(200, 27), P(420, 28), P(460, 20), P(600, 18), P(640, 24), P(780, 23), P(820, 15), P(890, 13)),
                sections = new[]
                {
                    S(0, 190, 29f, 31f, 4.2f, 5.2f),
                    S(190, 450, 26f, 28f, 5.0f, 6.0f),
                    S(450, 630, 29f, 32f, 4.0f, 5.0f),
                    S(630, 2000, 27f, 29f, 5.2f, 6.2f)
                }
            },
            new Def
            {
                id = "Parkur_03_OrmanKoridoru", name = "Orman Koridoru", venue = "Çamlıgeçit", tier = Tier.DunyaKupasi,
                character = "Dar pist, dalgalı eğim, düzensiz aralıklar: dönüşler tümseklerin arkasında",
                finishZ = 860f, trackWidth = 34f, scenerySeed = 303, gateSeed = 33, weatherBias = 1, forestDensity = 2.2f,
                valleyWalls = 0.8f, ridgeRoughness = 0.75f,
                referenceTime = 40.9f, referenceTimeRealistic = 44.9f,
                profile = Profile(860f, P(40, 16), P(140, 19), P(180, 14), P(260, 20), P(340, 15), P(420, 22), P(520, 17), P(600, 21), P(700, 15), P(850, 13)),
                sections = new[] { S(0, 2000, 23f, 34f, 2.8f, 5.0f) }
            },
            new Def
            {
                id = "Parkur_04_UzunDuzluk", name = "Uzun Düzlük", venue = "Ovalıtepe", tier = Tier.DunyaKupasi,
                character = "400 m'lik yatık orta bölüm: açık kapılar, tuck ve aerodinamik belirleyici",
                finishZ = 1100f, scenerySeed = 404, gateSeed = 44, valleyWalls = 0.55f, ridgeRoughness = 0.8f,
                referenceTime = 55.2f, referenceTimeRealistic = 58.1f,
                profile = Profile(1100f, P(40, 18), P(200, 20), P(240, 9), P(640, 8), P(680, 16), P(860, 19), P(900, 12), P(1090, 11)),
                sections = new[]
                {
                    S(0, 230, 28f, 30f, 4.5f, 5.8f),
                    S(230, 660, 36f, 40f, 2.2f, 3.0f),
                    S(660, 890, 27f, 29f, 4.8f, 6.0f),
                    S(890, 2000, 33f, 36f, 2.8f, 3.6f)
                }
            },
            new Def
            {
                id = "Parkur_05_KirikEgim", name = "Kırık Eğim", venue = "Kırıksırt", tier = Tier.DunyaKupasi,
                character = "Ani eğim kırılmaları: dikten yatığa geçişler, kırılmanın hemen ardında kör kapılar",
                finishZ = 900f, scenerySeed = 505, gateSeed = 55, forestDensity = 0.8f, valleyWalls = 1.15f, ridgeRoughness = 1.3f,
                referenceTime = 44.4f, referenceTimeRealistic = 52.0f,
                profile = Profile(900f, P(40, 15), P(120, 15), P(132, 25), P(230, 25), P(242, 11), P(320, 11), P(332, 24), P(430, 23), P(442, 9),
                    P(520, 10), P(532, 22), P(660, 21), P(672, 12), P(760, 12), P(772, 20), P(870, 19), P(895, 14)),
                sections = new[] { S(0, 2000, 26f, 33f, 3.5f, 6.0f, 5) }
            },
            new Def
            {
                id = "Parkur_06_GeceYarisi", name = "Gece Yarışı", venue = "Ayışığı", tier = Tier.DunyaKupasi,
                character = "Projektör ışığında sert, hızlı kar; sık ve ritmik kapılar",
                finishZ = 820f, scenerySeed = 606, gateSeed = 66, snowGrip = 1.06f, snowFriction = 0.9f, night = true,
                referenceTime = 41.8f, referenceTimeRealistic = 52.0f,
                profile = Profile(820f, P(40, 16), P(220, 19), P(420, 21), P(600, 18), P(800, 15)),
                sections = new[] { S(0, 2000, 25f, 27f, 4.6f, 5.6f) }
            },
            new Def
            {
                id = "Parkur_07_RuzgarliZirve", name = "Rüzgârlı Zirve", venue = "Rüzgârtepe", tier = Tier.DunyaKupasi,
                character = "Yüksek ve açık: dik üst bölüm, yumuşak taze kar, sık kar yağışı; değişken ritim",
                finishZ = 950f, scenerySeed = 707, gateSeed = 77, snowGrip = 0.95f, snowFriction = 1.08f, weatherBias = 2, forestDensity = 0.3f,
                valleyWalls = 0.4f, ridgeRoughness = 0.6f,
                referenceTime = 47.4f, referenceTimeRealistic = 54.8f,
                profile = Profile(950f, P(40, 20), P(200, 23), P(240, 15), P(400, 14), P(440, 21), P(600, 20), P(640, 13), P(940, 12)),
                sections = new[]
                {
                    S(0, 230, 27f, 29f, 4.8f, 6.0f),
                    S(230, 430, 31f, 35f, 3.0f, 4.2f, 3),
                    S(430, 630, 26f, 29f, 4.8f, 6.2f),
                    S(630, 2000, 31f, 35f, 3.0f, 4.5f, 4)
                }
            },
            new Def
            {
                id = "Parkur_08_Final", name = "Final Pisti", venue = "Büyükzirve", tier = Tier.DunyaKupasi,
                character = "Sezon finali, en uzun parkur: dik giriş, düzlük, ikinci duvar ve dalgalı bitiş",
                finishZ = 1250f, scenerySeed = 808, gateSeed = 88, valleyWalls = 1.25f, ridgeRoughness = 1.15f,
                referenceTime = 57.5f, referenceTimeRealistic = 71.8f,
                profile = Profile(1250f, P(40, 20), P(180, 24), P(220, 26), P(340, 26), P(380, 12), P(560, 10), P(600, 22), P(760, 22),
                    P(800, 15), P(960, 16), P(1000, 21), P(1100, 20), P(1140, 14), P(1240, 13)),
                sections = new[]
                {
                    S(0, 360, 27f, 29f, 5.2f, 6.4f, 5),
                    S(360, 580, 34f, 38f, 2.4f, 3.2f),
                    S(580, 790, 26f, 28f, 5.4f, 6.5f),
                    S(790, 990, 29f, 33f, 3.6f, 5.0f),
                    S(990, 2000, 27f, 30f, 4.6f, 5.8f, 4)
                }
            },

            // ---------------------------------------------------------------- Bölgesel (alt lig): kısa, yumuşak eğimli
            new Def
            {
                id = "Parkur_B1_Yayla", name = "Yayla Pisti", venue = "Gökyayla", tier = Tier.Bolgesel,
                character = "Kısa ve yumuşak: ilk yarışlar için",
                finishZ = 620f, scenerySeed = 911, gateSeed = 91, forestDensity = 1.2f, valleyWalls = 0.6f, ridgeRoughness = 0.55f,
                referenceTime = 36.1f, referenceTimeRealistic = 34.6f,
                profile = Profile(620f, P(40, 11), P(200, 13), P(400, 14), P(610, 12)),
                sections = new[] { S(0, 2000, 27f, 30f, 3.0f, 4.4f) }
            },
            new Def
            {
                id = "Parkur_B2_KayinTepe", name = "Kayın Tepe", venue = "Kayınbelen", tier = Tier.Bolgesel,
                character = "Ormanlık, hafif dalgalı; birkaç geniş dönüş",
                finishZ = 660f, trackWidth = 42f, scenerySeed = 922, gateSeed = 92, forestDensity = 1.6f, valleyWalls = 0.7f, ridgeRoughness = 0.65f,
                referenceTime = 37.5f, referenceTimeRealistic = 36.8f,
                profile = Profile(660f, P(40, 12), P(160, 15), P(220, 11), P(380, 16), P(460, 12), P(650, 12)),
                sections = new[] { S(0, 2000, 26f, 31f, 3.2f, 4.8f, 6) }
            },
            new Def
            {
                id = "Parkur_B3_KuzeyYamaci", name = "Kuzey Yamacı", venue = "Karlıbayır", tier = Tier.Bolgesel,
                character = "Gölgeli kuzey yamacı, sert kar; ortasında kısa bir dik bölüm",
                finishZ = 700f, scenerySeed = 933, gateSeed = 93, snowGrip = 1.03f, snowFriction = 0.95f, valleyWalls = 0.9f, ridgeRoughness = 0.85f,
                referenceTime = 37.3f, referenceTimeRealistic = 37.9f,
                profile = Profile(700f, P(40, 13), P(220, 15), P(260, 19), P(400, 19), P(440, 13), P(690, 12)),
                sections = new[] { S(0, 2000, 27f, 30f, 3.4f, 5.0f) }
            },
        };

        static Dictionary<string, Def> byId;

        public static Def Find(string id)
        {
            if (id == null) return null;
            if (byId == null)
            {
                byId = new Dictionary<string, Def>();
                foreach (var d in All) byId[d.id] = d;
            }
            return byId.TryGetValue(id, out var r) ? r : null;
        }

        /// <summary>Menülerde gösterilen ad; katalogda yoksa kimliğin kendisi (test pisti: "Test Pisti").</summary>
        public static string DisplayName(string id)
        {
            var d = Find(id);
            if (d != null) return $"{d.venue}, {d.name}";
            return id == "Track_Test" ? "Test Pisti" : id;
        }

        /// <summary>Tanımı pist dosyasına uygular (profil, kapılar, ara zamanlar, kar, ışık). Referans süreler tanımda varsa yazılır.</summary>
        public static void Apply(Def d, TrackLayout t)
        {
            t.trackName = d.name;
            t.venue = d.venue;
            t.scenerySeed = d.scenerySeed;
            t.finishZ = d.finishZ;
            t.length = d.finishZ + 20f;
            t.trackWidth = d.trackWidth;
            t.snowGrip = d.snowGrip;
            t.snowFriction = d.snowFriction;
            t.night = d.night;
            t.weatherBias = d.weatherBias;
            t.forestDensity = d.forestDensity;
            t.valleyWalls = d.valleyWalls;
            t.ridgeRoughness = d.ridgeRoughness;
            t.profile = new List<ProfilePoint>(d.profile);
            t.InvalidateCache();
            t.gates = GenerateGates(d, t);
            int c = t.gates.Count;
            t.splitGates = new[] { c / 4, c / 2, (3 * c) / 4 };
            if (d.referenceTime > 0f) t.referenceTime = d.referenceTime;
            else if (t.referenceTime <= 0f || Mathf.Approximately(t.referenceTime, 45f)) t.referenceTime = EstimateReference(t);
            if (d.referenceTimeRealistic > 0f) t.referenceTimeRealistic = d.referenceTimeRealistic;
        }

        /// <summary>
        /// Bölümlere göre kapı dizilimi: kapılar sırayla sağ ve sol; aralık ve dönüş genişliği bölümün aralığında
        /// rastgele (parkura özel tohumla, her kurulumda aynı). Geciktirme kapısı daha geniş ve bir sonraki kapı daha uzakta.
        /// </summary>
        public static List<GateData> GenerateGates(Def d, TrackLayout t)
        {
            var list = new List<GateData>();
            var rnd = new System.Random(d.gateSeed);
            float z = d.firstGate;
            int i = 0, sinceDelay = 0;
            while (z < d.finishZ - 30f)
            {
                var s = d.sections[d.sections.Length - 1];
                foreach (var sec in d.sections)
                    if (z >= sec.from && z < sec.to) { s = sec; break; }
                float off = Mathf.Lerp(s.offsetMin, s.offsetMax, (float)rnd.NextDouble());
                bool delay = false;
                if (s.delayEvery > 0 && ++sinceDelay >= s.delayEvery) { delay = true; sinceDelay = 0; off += 2f; }
                float side = i % 2 == 0 ? 1f : -1f;
                // Dar pistte dış direk ağa yaklaşmasın.
                off = Mathf.Min(off, t.trackWidth * 0.5f - 7f - 2.5f);
                list.Add(new GateData { z = Mathf.Round(z * 10f) / 10f, innerX = Mathf.Round(side * off * 10f) / 10f, width = 7f });
                z += Mathf.Lerp(s.spacingMin, s.spacingMax, (float)rnd.NextDouble()) + (delay ? 4f : 0f);
                i++;
            }
            return list;
        }

        /// <summary>Bot ölçümü yoksa kaba tahmin: test pistinin referansı / basit hız modeli süresi oranıyla.</summary>
        static float EstimateReference(TrackLayout t) => Mathf.Round(t.ModelTime(t.finishZ) * 0.95f * 10f) / 10f;
    }
}
