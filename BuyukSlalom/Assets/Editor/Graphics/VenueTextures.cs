using UnityEditor;
using UnityEngine;

namespace BuyukSlalom.EditorTools
{
    /// <summary>Start ve bitiş yapılarının dokuları: ahşap kaplama, taş duvar ve üstünde yazı olan pankartlar.</summary>
    public static class VenueTextures
    {
        /// <summary>Bir ahşap karosu 2 m (on tahta), bir taş karosu 2,4 m kaplar.</summary>
        public const float PlankTile = 2f, StoneTile = 2.4f;

        static Texture2D Load(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{ProceduralTextures.Folder}/{name}.png");

        /// <summary>Yatay ahşap tahtalar: her tahtanın tonu farklı, damar boyunca uzanır, aralarda koyu derz.</summary>
        public static void Planks(out Texture2D albedo, out Texture2D normal)
        {
            albedo = Load("Ahsap_Renk"); normal = Load("Ahsap_Normal");
            if (albedo != null && normal != null) return;
            const int N = 512, Boards = 10;
            var col = new Color[N * N];
            var hgt = new float[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float v = (float)y / N * Boards;
                    int b = (int)v;
                    float f = v - b, u = (float)x / N;
                    float tone = 0.78f + 0.3f * Frac(Mathf.Sin(b * 78.233f + 4.1f) * 4375.85f);
                    float grain = ProceduralTextures.TilePerlin(u * 6f + b * 1.7f, (float)y / N * 160f, 6, 160, 5) * 0.6f
                                + ProceduralTextures.TilePerlin(u * 14f, (float)y / N * 256f, 14, 256, 9) * 0.4f;
                    float edge = Mathf.Min(f, 1f - f);
                    float gap = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.015f, 0.07f, edge));
                    // Tahta ekleri: her sırada bir dikey derz, yeri sıraya göre değişir.
                    float joint = Mathf.Abs(Mathf.Repeat(u - Frac(b * 0.37f) + 0.5f, 1f) - 0.5f);
                    gap *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.0015f, 0.005f, joint));
                    float c = tone * (0.92f + 0.22f * grain) * Mathf.Lerp(0.28f, 1f, gap);
                    col[y * N + x] = new Color(Mathf.Clamp01(c), Mathf.Clamp01(c * 0.985f), Mathf.Clamp01(c * 0.96f), 1f);
                    hgt[y * N + x] = gap * 1.6f + grain * 0.25f;
                }
            albedo = ProceduralTextures.Save("Ahsap_Renk", N, N, col, ProceduralTextures.Kind.Color);
            normal = ProceduralTextures.Save("Ahsap_Normal", N, N, ProceduralTextures.NormalsFromHeight(hgt, N, N, 1.6f), ProceduralTextures.Kind.Normal);
        }

        /// <summary>Moloz taş duvar: düzensiz taşlar (Voronoi hücreleri), aralarında açık harç.</summary>
        public static void Stone(out Texture2D albedo, out Texture2D normal)
        {
            albedo = Load("Tas_Renk"); normal = Load("Tas_Normal");
            if (albedo != null && normal != null) return;
            const int N = 512, Cx = 6, Cy = 10;
            var col = new Color[N * N];
            var hgt = new float[N * N];
            Vector2 Seed(int cx, int cy)
            {
                int wx = ((cx % Cx) + Cx) % Cx, wy = ((cy % Cy) + Cy) % Cy;
                return new Vector2(cx + 0.5f + (Frac(Mathf.Sin(wx * 127.1f + wy * 311.7f) * 43758.55f) - 0.5f) * 0.62f,
                                   cy + 0.5f + (Frac(Mathf.Sin(wx * 269.5f + wy * 183.3f) * 43758.55f) - 0.5f) * 0.5f);
            }
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    var p = new Vector2((float)x / N * Cx, (float)y / N * Cy);
                    float d1 = 9f, d2 = 9f; int id = 0;
                    for (int j = -1; j <= 1; j++)
                        for (int i = -1; i <= 1; i++)
                        {
                            int cx = Mathf.FloorToInt(p.x) + i, cy = Mathf.FloorToInt(p.y) + j;
                            var q = Seed(cx, cy) - p;
                            float d = Mathf.Max(Mathf.Abs(q.x) * 0.9f, Mathf.Abs(q.y)) * 0.65f + q.magnitude * 0.35f;
                            if (d < d1) { d2 = d1; d1 = d; id = (((cx % Cx) + Cx) % Cx) * 31 + (((cy % Cy) + Cy) % Cy) * 17; }
                            else if (d < d2) d2 = d;
                        }
                    float stone = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.02f, 0.13f, d2 - d1));
                    float n = ProceduralTextures.TileFbm((float)x / N, (float)y / N, 16, 4, 77);
                    float tone = 0.36f + 0.26f * Frac(Mathf.Sin(id * 12.9898f) * 43758.55f) + n * 0.09f;
                    float warm = Frac(id * 0.317f) * 0.05f;
                    var sc = new Color(tone + warm, tone + warm * 0.4f, tone * 0.97f);
                    var mortar = new Color(0.62f, 0.61f, 0.58f) * (0.9f + 0.2f * n);
                    var c = Color.Lerp(mortar, sc, stone);
                    c.a = 1f;
                    col[y * N + x] = c;
                    hgt[y * N + x] = stone * 2.6f + n * 0.7f;
                }
            albedo = ProceduralTextures.Save("Tas_Renk", N, N, col, ProceduralTextures.Kind.Color);
            normal = ProceduralTextures.Save("Tas_Normal", N, N, ProceduralTextures.NormalsFromHeight(hgt, N, N, 1.3f), ProceduralTextures.Kind.Normal);
        }

        /// <summary>
        /// Pankart: düz zemin, alt ve üstte ince şerit, ortada yazı. Yazı bilgisayardaki bir yazı tipiyle çizilir ve doku
        /// dosyasına işlenir; oyunun yazı tipine ihtiyacı olmaz.
        /// </summary>
        public static Texture2D Banner(string name, string text, Color back, Color stripe, Color ink, int w, int h)
        {
            var mask = TextMask(text, w, h, 0.56f);
            var col = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / h;
                bool line = (v > 0.055f && v < 0.12f) || (v > 0.88f && v < 0.945f);
                for (int x = 0; x < w; x++)
                {
                    var c = Color.Lerp(line ? stripe : back, ink, mask[y * w + x]);
                    c.a = 1f;
                    col[y * w + x] = c;
                }
            }
            return ProceduralTextures.Save(name, w, h, col, ProceduralTextures.Kind.Color, clamp: true, aniso: 8);
        }

        /// <summary>Metnin 0–1 kaplama maskesi, ortalanmış; satır yüksekliği dokunun fill katı (sığmazsa daralır).</summary>
        static float[] TextMask(string text, int w, int h, float fill)
        {
            var mask = new float[w * h];
            var font = Font.CreateDynamicFontFromOSFont(new[] { "Bahnschrift", "Segoe UI", "Arial" }, 160);
            if (font == null || string.IsNullOrEmpty(text)) return mask;
            const int Size = 160;
            font.RequestCharactersInTexture(text, Size, FontStyle.Bold);
            float width = 0f, cap = 0f;
            foreach (char ch in text)
                if (font.GetCharacterInfo(ch, out var ci, Size, FontStyle.Bold)) width += ci.advance;
            if (font.GetCharacterInfo('E', out var e, Size, FontStyle.Bold) || font.GetCharacterInfo(text[0], out e, Size, FontStyle.Bold)) cap = e.maxY;
            if (width <= 0f || cap <= 0f) return mask;
            float k = Mathf.Min(h * fill / cap, w * 0.94f / width);

            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0f, w, 0f, h);
            GL.Clear(true, true, Color.clear);
            font.material.SetPass(0);
            GL.Begin(GL.QUADS);
            GL.Color(Color.white);
            float x = (w - width * k) * 0.5f, y0 = (h - cap * k) * 0.5f;
            foreach (char ch in text)
            {
                if (!font.GetCharacterInfo(ch, out var ci, Size, FontStyle.Bold)) continue;
                float l = x + ci.minX * k, r = x + ci.maxX * k, b = y0 + ci.minY * k, t = y0 + ci.maxY * k;
                void V(Vector2 uv, float px, float py) { GL.TexCoord2(uv.x, uv.y); GL.Vertex3(px, py, 0f); }
                V(ci.uvBottomLeft, l, b); V(ci.uvTopLeft, l, t); V(ci.uvTopRight, r, t); V(ci.uvBottomRight, r, b);
                x += ci.advance * k;
            }
            GL.End();
            GL.PopMatrix();
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var px2 = tex.GetPixels32();
            for (int i = 0; i < px2.Length; i++) mask[i] = px2[i].a / 255f;
            Object.DestroyImmediate(tex);
            return mask;
        }

        static float Frac(float v) => v - Mathf.Floor(v);
    }
}
