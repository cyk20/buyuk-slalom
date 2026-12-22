using System.Collections.Generic;
using BuyukSlalom.Core.Career;
using UnityEngine;

namespace BuyukSlalom
{
    /// <summary>
    /// Dolaptaki tulum, kask ve gözlüğü kayakçıya giydirir. Paylaşılan malzemelere dokunmaz: kayakçıya özel kopyalar
    /// kullanılır, tulum deseni her vücut parçası için küçük bir dokuya çizilir (u: parçanın çevresi, v: boyu).
    /// </summary>
    public class SkierCosmetics : MonoBehaviour
    {
        /// <summary>Bir vücut parçası: gövde boyunca konumu (0 ayak bileği, 1 omuz) ve desenin sıklığı.</summary>
        struct Part
        {
            public Transform t;
            public float from, to, around, along;
            public bool side;
        }

        readonly List<Object> made = new List<Object>();
        Material suitBase, sideBase, helmetBase, gogglesBase;
        string shown;

        public static Color ToColor(uint rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        public void Wear(string suitId, string helmetId, string gogglesId)
        {
            var rig = GetComponent<SkierRig>();
            if (rig == null || rig.torso == null || rig.head == null) return;
            string key = suitId + "|" + helmetId + "|" + gogglesId;
            if (key == shown) return;

            var torso = rig.torso.GetComponent<Renderer>();
            var head = rig.head.GetComponent<Renderer>();
            if (suitBase == null)
            {
                suitBase = torso.sharedMaterials[0];
                sideBase = torso.sharedMaterials[1];
                helmetBase = head.sharedMaterials[0];
                gogglesBase = head.sharedMaterials[1];
            }
            Clear();
            shown = key;

            var suit = CosmeticCatalog.Find(suitId) ?? CosmeticCatalog.Find(CosmeticCatalog.DefaultSuit);
            var helmet = CosmeticCatalog.Find(helmetId) ?? CosmeticCatalog.Find(CosmeticCatalog.DefaultHelmet);
            var goggles = CosmeticCatalog.Find(gogglesId) ?? CosmeticCatalog.Find(CosmeticCatalog.DefaultGoggles);

            var sideMat = Tinted(sideBase, ToColor(suit.side));
            var parts = new[]
            {
                new Part { t = rig.torso, from = 0.55f, to = 1f, around = 10f, along = 6f, side = true },
                new Part { t = rig.pelvis, from = 0.48f, to = 0.6f, around = 10f, along = 3f },
                new Part { t = rig.thighL, from = 0.27f, to = 0.52f, around = 6f, along = 5f, side = true },
                new Part { t = rig.thighR, from = 0.27f, to = 0.52f, around = 6f, along = 5f, side = true },
                new Part { t = rig.shinL, from = 0f, to = 0.27f, around = 5f, along = 5f },
                new Part { t = rig.shinR, from = 0f, to = 0.27f, around = 5f, along = 5f },
                // Kol parçaları omuzdan ele doğru uzanır.
                new Part { t = rig.upperArmL, from = 0.95f, to = 0.68f, around = 4f, along = 4f, side = true },
                new Part { t = rig.upperArmR, from = 0.95f, to = 0.68f, around = 4f, along = 4f, side = true },
                new Part { t = rig.foreArmL, from = 0.68f, to = 0.42f, around = 4f, along = 4f, side = true },
                new Part { t = rig.foreArmR, from = 0.68f, to = 0.42f, around = 4f, along = 4f, side = true }
            };
            var cache = new Dictionary<(float, float), Material>();
            foreach (var p in parts)
            {
                if (p.t == null) continue;
                if (!cache.TryGetValue((p.from, p.around), out var m))
                {
                    m = Tinted(suitBase, suit.pattern == SuitPattern.Duz ? ToColor(suit.main) : Color.white);
                    if (suit.pattern != SuitPattern.Duz)
                    {
                        m.SetTexture("_BaseMap", Paint(suit, p));
                        m.SetTextureScale("_BaseMap", Vector2.one);
                        m.SetTextureOffset("_BaseMap", Vector2.zero);
                    }
                    cache[(p.from, p.around)] = m;
                }
                Put(p.t, 0, m);
                if (p.side) Put(p.t, 1, sideMat);
            }
            Put(rig.head, 0, Tinted(helmetBase, ToColor(helmet.main)));
            Put(rig.head, 1, Tinted(gogglesBase, ToColor(goggles.main)));
        }

        static void Put(Transform t, int index, Material m)
        {
            var r = t.GetComponent<Renderer>();
            if (r == null) return;
            var mats = r.sharedMaterials;
            if (index >= mats.Length) return;
            mats[index] = m;
            r.sharedMaterials = mats;
        }

        Material Tinted(Material source, Color c)
        {
            var m = new Material(source) { name = source.name + " (dolap)" };
            m.SetColor("_BaseColor", c);
            made.Add(m);
            return m;
        }

        Texture2D Paint(CosmeticItem s, Part p)
        {
            const int w = 128, h = 128;
            Color a = ToColor(s.main), b = ToColor(s.ink);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
                    px[y * w + x] = Color.Lerp(a, b, Ink(s.pattern, u, v, p));
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "TulumDeseni", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            tex.SetPixels(px);
            tex.Apply(true);
            made.Add(tex);
            return tex;
        }

        /// <summary>Desenin mürekkep oranı (0 ana renk, 1 desen rengi).</summary>
        static float Ink(SuitPattern pattern, float u, float v, Part p)
        {
            float body = Mathf.Lerp(p.from, p.to, v);
            switch (pattern)
            {
                case SuitPattern.Bantli: return Stripe(v * p.along * 0.5f, 0.32f, 0.03f);
                case SuitPattern.Capraz: return Stripe(v * p.along * 0.35f + Mathf.Round(p.around * 0.25f) * u, 0.34f, 0.03f);
                case SuitPattern.Ratrak: return 0.85f * Stripe(u * p.around * 3f, 0.35f, 0.12f);
                case SuitPattern.Kademeli: return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.85f, body));
                case SuitPattern.Ag:
                {
                    float q = u * p.around, r = v * p.along;
                    return Mathf.Max(Stripe(q + r, 0.16f, 0.05f), Stripe(q - r, 0.16f, 0.05f));
                }
                default: return 0f;
            }
        }

        /// <summary>Birim aralıklı şerit: genişliği width (oran), kenarı soft kadar yumuşak.</summary>
        static float Stripe(float x, float width, float soft)
        {
            float d = Mathf.Abs(Mathf.Repeat(x, 1f) - 0.5f) * 2f;
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(width - soft, width + soft, d));
        }

        void Clear()
        {
            foreach (var o in made) if (o != null) Destroy(o);
            made.Clear();
        }

        void OnDestroy() => Clear();
    }
}
