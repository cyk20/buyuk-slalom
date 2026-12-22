using System.Collections.Generic;
using UnityEngine;

namespace BuyukSlalom
{
    /// <summary>
    /// Menüde parkurun çizimi: gerçek ölçekte yandan eğim kesiti ve yukarıdan kapı planı. Oyundaki kapı ve eğim
    /// verisinden bir kez dokuya çizilir; parkurun sayıları da (düşüş, kapı, en dik yer) buradan okunur.
    /// </summary>
    public class TrackSketch
    {
        public string id, name, venue, character;
        public float length, drop, averagePitch, steepest, steepestAt;
        public int gates;
        public string snow;
        public bool night;
        public Texture2D profile, plan;

        /// <summary>Kesitin en/boy oranı gerçek ölçektedir; plan yanlara doğru 3 kat açılmıştır (yoksa çizgi gibi kalır).</summary>
        public const int ProfileWidth = 1000, PlanWidth = 280, PlanHeight = 1600;
        const float PlanStretch = 3f;

        static readonly Dictionary<string, TrackSketch> cache = new Dictionary<string, TrackSketch>();

        public static TrackSketch Of(string trackId)
        {
            if (cache.TryGetValue(trackId ?? "", out var s) && s.profile != null) return s;
            var layout = ScriptableObject.CreateInstance<TrackLayout>();
            layout.hideFlags = HideFlags.HideAndDontSave;
            var def = TrackCatalog.Find(trackId);
            if (def != null) TrackCatalog.Apply(def, layout);
            else layout.CreateDefault();
            s = new TrackSketch
            {
                id = trackId,
                name = def != null ? def.name : "Test Pisti",
                venue = def != null ? def.venue : "",
                character = def != null ? def.character : "Deneme ve ayar pisti",
                length = layout.finishZ,
                drop = layout.GetHeight(0f) - layout.GetHeight(layout.finishZ),
                gates = layout.gates.Count,
                night = layout.night,
                snow = layout.snowGrip < 0.95f ? "Buzlu" : layout.snowFriction > 1.04f ? "Yumuşak" : layout.snowFriction < 0.97f ? "Sert ve hızlı" : "Oturmuş"
            };
            s.averagePitch = Mathf.Atan2(s.drop, s.length) * Mathf.Rad2Deg;
            for (float z = 0f; z <= layout.finishZ; z += 5f)
                if (layout.GetPitch(z) > s.steepest + 0.01f) { s.steepest = layout.GetPitch(z); s.steepestAt = z; }
            s.profile = DrawProfile(layout);
            s.plan = DrawPlan(layout);
            Object.DestroyImmediate(layout);
            cache[trackId ?? ""] = s;
            return s;
        }

        static Texture2D Make(Color[] px, int w, int h, string n)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = n, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        static void Blend(Color[] px, int w, int h, int x, int y, Color c, float a)
        {
            if (x < 0 || y < 0 || x >= w || y >= h || a <= 0f) return;
            int i = y * w + x;
            var o = px[i];
            float outA = a + o.a * (1f - a);
            if (outA <= 0f) return;
            px[i] = new Color((c.r * a + o.r * o.a * (1f - a)) / outA, (c.g * a + o.g * o.a * (1f - a)) / outA, (c.b * a + o.b * o.a * (1f - a)) / outA, outA);
        }

        static void Dot(Color[] px, int w, int h, float cx, float cy, float r, Color c)
        {
            for (int y = Mathf.FloorToInt(cy - r - 1); y <= cy + r + 1; y++)
                for (int x = Mathf.FloorToInt(cx - r - 1); x <= cx + r + 1; x++)
                    Blend(px, w, h, x, y, c, Mathf.Clamp01(r + 0.5f - Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy))));
        }

        static void Box(Color[] px, int w, int h, float x0, float y0, float x1, float y1, Color c)
        {
            for (int y = Mathf.RoundToInt(y0); y < Mathf.RoundToInt(y1); y++)
                for (int x = Mathf.RoundToInt(x0); x < Mathf.RoundToInt(x1); x++)
                    Blend(px, w, h, x, y, c, 1f);
        }

        static Texture2D DrawProfile(TrackLayout t)
        {
            const int w = ProfileWidth;
            float scale = (w - 20f) / t.finishZ;
            float yEnd = t.GetHeight(t.finishZ);
            int h = Mathf.CeilToInt(24f + (t.GetHeight(0f) - yEnd) * scale + 32f);
            var px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(1f, 1f, 1f, 0f);
            float X(float z) => 10f + z * scale;
            float Y(float z) => 24f + (t.GetHeight(z) - yEnd) * scale;
            for (int x = 10; x < w - 10; x++)
            {
                float y = Y((x - 10f) / scale);
                for (int k = 0; k < y; k++) Blend(px, w, h, x, k, MenuTheme.Snow, Mathf.Clamp01(y - k));
            }
            // Kapılar yamaçta dik duran küçük paneller.
            for (int i = 0; i < t.gates.Count; i++)
            {
                float gx = X(t.gates[i].z), gy = Y(t.gates[i].z);
                Box(px, w, h, gx - 1f, gy, gx + 1f, gy + 26f, MenuTheme.Ink);
                Box(px, w, h, gx + 1f, gy + 12f, gx + 11f, gy + 26f, MenuTheme.Gate(i));
            }
            for (float x = 10f; x <= w - 10f; x += 1f) Dot(px, w, h, x, Y((x - 10f) / scale), 2.6f, MenuTheme.Ink);
            return Make(px, w, h, "ParkurKesiti");
        }

        static Texture2D DrawPlan(TrackLayout t)
        {
            const int w = PlanWidth, h = PlanHeight;
            var px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = MenuTheme.Snow;
            float scale = (h - 60f) / t.finishZ;
            float X(float x) => w * 0.5f + x * scale * PlanStretch;
            float Y(float z) => h - 30f - z * scale;

            // İz: iç direklerin hemen dışından geçen yumuşak hat.
            var pts = new List<Vector2> { new Vector2(0f, -10f), new Vector2(0f, 0f) };
            foreach (var g in t.gates) pts.Add(new Vector2(g.innerX + Mathf.Sign(g.innerX) * 1f, g.z));
            pts.Add(new Vector2(0f, t.finishZ));
            pts.Add(new Vector2(0f, t.finishZ + 10f));
            var line = Color.Lerp(MenuTheme.Rule, MenuTheme.Soft, 0.45f);
            for (int i = 1; i < pts.Count - 2; i++)
                for (int k = 0; k < 60; k++)
                {
                    float u = k / 60f, u2 = u * u, u3 = u2 * u;
                    var p = 0.5f * (2f * pts[i] + (pts[i + 1] - pts[i - 1]) * u + (2f * pts[i - 1] - 5f * pts[i] + 4f * pts[i + 1] - pts[i + 2]) * u2
                                    + (3f * pts[i] - pts[i - 1] - 3f * pts[i + 1] + pts[i + 2]) * u3);
                    Dot(px, w, h, X(p.x), Y(p.y), 2.2f, line);
                }
            for (int i = 0; i < t.gates.Count; i++)
            {
                var g = t.gates[i];
                float a = X(Mathf.Min(g.innerX, g.OuterX)), b = X(Mathf.Max(g.innerX, g.OuterX)), y = Y(g.z);
                Box(px, w, h, a, y - 4f, b, y + 4f, MenuTheme.Gate(i));
            }
            Box(px, w, h, 30f, h - 32f, w - 30f, h - 28f, MenuTheme.Ink);
            Box(px, w, h, 30f, 28f, w - 30f, 32f, MenuTheme.Ink);
            return Make(px, w, h, "KapiPlani");
        }
    }
}
