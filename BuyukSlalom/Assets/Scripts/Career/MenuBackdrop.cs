using System.Collections.Generic;
using UnityEngine;

namespace BuyukSlalom
{
    /// <summary>
    /// Menü arka planı: parkurlardan oyun içinde çekilmiş görseller (Resources/MenuArka/{parkur kimliği}.jpg).
    /// Görsel değişince yumuşak geçiş yapar, arka plan çok yavaş yakınlaşıp uzaklaşır. Paneller için görselin bulanık
    /// bir kopyası tutulur (buzlu cam): panelin altındaki görüntü bulanık göründüğü için üstündeki yazı okunur.
    /// Görsel yoksa kodla üretilen düz bir gökyüzü/dağ çizimine düşer.
    /// </summary>
    public class MenuBackdrop
    {
        public const string ResourceFolder = "MenuArka";
        const float FadeTime = 0.9f;

        class Entry { public Texture2D tex; public RenderTexture blur; }

        readonly Dictionary<string, Entry> cache = new Dictionary<string, Entry>();
        Entry current, previous;
        string currentId;
        float fadeStart = -100f;
        Texture2D fallback;

        /// <summary>
        /// Gösterilecek parkur görseli. Yoksa yedek kimlik, o da yoksa mevcut görsel kalır.
        /// OnGUI dışında (Update) çağrılmalı: ilk yüklemede bulanık kopya render texture ile üretilir.
        /// </summary>
        public void Show(string id, string fallbackId = null)
        {
            if (current != null && (current.blur == null || !current.blur.IsCreated())) current.blur = MakeBlur(current.tex);
            if (id == currentId && current != null) return;
            var e = Get(id) ?? Get(fallbackId);
            currentId = id;
            if (e == null || e == current) return;
            previous = current;
            current = e;
            fadeStart = previous == null ? -100f : Time.unscaledTime;
        }

        Entry Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (cache.TryGetValue(id, out var e)) return e;
            var tex = Resources.Load<Texture2D>(ResourceFolder + "/" + id);
            e = tex == null ? null : new Entry { tex = tex, blur = MakeBlur(tex) };
            cache[id] = e;
            return e;
        }

        float Blend(out float t)
        {
            t = Time.unscaledTime;
            if (previous == null) return 1f;
            float a = Mathf.Clamp01((t - fadeStart) / FadeTime);
            return a * a * (3f - 2f * a);
        }

        /// <summary>Görselin ekranı kırpmadan dolduran (ScaleAndCrop) ve yavaşça yakınlaşan doku koordinatları.</summary>
        static Rect Uv(Texture tex, float W, float H, float t)
        {
            float ta = (float)tex.width / tex.height, sa = W / H;
            float uw = 1f, uh = 1f;
            if (sa > ta) uh = ta / sa; else uw = sa / ta;
            float z = 1.045f + 0.03f * Mathf.Sin(t * 0.045f);
            uw /= z; uh /= z;
            float cx = 0.5f + 0.01f * Mathf.Sin(t * 0.031f), cy = 0.5f + 0.006f * Mathf.Sin(t * 0.023f + 1f);
            return new Rect(cx - uw * 0.5f, cy - uh * 0.5f, uw, uh);
        }

        public void Draw(float W, float H)
        {
            float a = Blend(out float t);
            if (current == null)
            {
                if (fallback == null) fallback = MakeFallback();
                GUI.DrawTexture(new Rect(0, 0, W, H), fallback, ScaleMode.ScaleAndCrop);
                return;
            }
            if (previous != null && a < 1f) GUI.DrawTextureWithTexCoords(new Rect(0, 0, W, H), previous.tex, Uv(previous.tex, W, H, t));
            var old = GUI.color;
            GUI.color = new Color(old.r, old.g, old.b, old.a * a);
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, W, H), current.tex, Uv(current.tex, W, H, t));
            GUI.color = old;
            if (a >= 1f) previous = null;
        }

        /// <summary>r alanına arka planın bulanık kopyasını, arka planla hizalı olarak çizer.</summary>
        public void DrawFrosted(Rect r, float W, float H)
        {
            if (current == null) return;
            float a = Blend(out float t);
            if (previous != null && a < 1f) FrostedOne(previous, r, W, H, t, 1f);
            FrostedOne(current, r, W, H, t, a);
        }

        static void FrostedOne(Entry e, Rect r, float W, float H, float t, float alpha)
        {
            if (e.blur == null || !e.blur.IsCreated()) return;
            var uv = Uv(e.tex, W, H, t);
            // GUI koordinatı yukarıdan, doku koordinatı aşağıdan başlar.
            var sub = new Rect(uv.x + r.x / W * uv.width, uv.y + (1f - (r.y + r.height) / H) * uv.height,
                               r.width / W * uv.width, r.height / H * uv.height);
            var old = GUI.color;
            GUI.color = new Color(old.r, old.g, old.b, old.a * alpha);
            GUI.DrawTextureWithTexCoords(r, e.blur, sub);
            GUI.color = old;
        }

        /// <summary>Art arda yarıya küçültme: her adım 2x2 ortalama alır, sonuç ~64 px genişlikte yumuşak bir bulanıklık.</summary>
        static RenderTexture MakeBlur(Texture src)
        {
            var active = RenderTexture.active;
            int w = src.width, h = src.height;
            Texture cur = src;
            RenderTexture tmp = null;
            while (w > 96)
            {
                w = Mathf.Max(1, w / 2);
                h = Mathf.Max(1, h / 2);
                var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
                rt.filterMode = FilterMode.Bilinear;
                Graphics.Blit(cur, rt);
                if (tmp != null) RenderTexture.ReleaseTemporary(tmp);
                tmp = rt;
                cur = rt;
            }
            var result = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32)
            {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
            };
            Graphics.Blit(cur, result);
            if (tmp != null) RenderTexture.ReleaseTemporary(tmp);
            RenderTexture.active = active;
            return result;
        }

        public void Release()
        {
            foreach (var e in cache.Values)
                if (e != null && e.blur != null) { e.blur.Release(); Object.Destroy(e.blur); }
            cache.Clear();
            current = previous = null;
            if (fallback != null) Object.Destroy(fallback);
        }

        /// <summary>Görsel bulunmazsa: gökyüzü geçişi, iki kat dağ silueti, karlı yamaç.</summary>
        static Texture2D MakeFallback()
        {
            const int w = 960, h = 540;
            var px = new Color[w * h];
            var skyTop = new Color(0.10f, 0.24f, 0.50f);
            var skyLow = new Color(0.72f, 0.82f, 0.93f);
            var farM = new Color(0.62f, 0.70f, 0.82f);
            var nearM = new Color(0.86f, 0.90f, 0.96f);
            var slope = new Color(0.95f, 0.97f, 1f);
            for (int x = 0; x < w; x++)
            {
                float u = (float)x / w;
                float far = 0.50f + Ridge(u * 3.1f, 1.7f) * 0.22f;
                float near = 0.36f + Ridge(u * 2.2f + 9.3f, 4.1f) * 0.26f;
                float ground = 0.16f + 0.10f * Mathf.Sin(u * 2.6f + 0.6f) + 0.03f * Mathf.Sin(u * 11f);
                for (int y = 0; y < h; y++)
                {
                    float v = (float)y / h;
                    Color c = Color.Lerp(skyLow, skyTop, Mathf.Pow(Mathf.Clamp01((v - 0.3f) / 0.7f), 0.8f));
                    if (v < far) c = Color.Lerp(farM, skyLow, Mathf.Clamp01((v - 0.2f) / (far - 0.2f)) * 0.35f);
                    if (v < near) c = Color.Lerp(nearM * 0.85f, nearM, Mathf.Clamp01((near - v) * 6f));
                    if (v < ground) c = Color.Lerp(slope, new Color(0.82f, 0.87f, 0.95f), v / ground * 0.6f);
                    px[y * w + x] = c;
                }
            }
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static float Ridge(float x, float seed)
        {
            float sum = 0f, amp = 0.5f, f = 1f;
            for (int o = 0; o < 5; o++)
            {
                float n = Mathf.PerlinNoise(x * f + seed, seed * 1.37f + o * 3.1f);
                sum += (1f - Mathf.Abs(2f * n - 1f)) * amp;
                amp *= 0.5f;
                f *= 2.2f;
            }
            return sum;
        }
    }
}
