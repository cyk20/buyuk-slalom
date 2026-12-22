using UnityEngine;

namespace BuyukSlalom
{
    /// <summary>
    /// Kayakçının önlüğündeki start numarası: göğüs ve sırttaki önlük bölgesine (gövde mesh'inin UV'sinde) üstte koyu
    /// bir bant ve siyah rakamlar. Doku çalışma anında 5×7'lik bir piksel yazı tipinden yumuşatılarak çizilir.
    /// Logo veya sponsor yazısı yok. Gövde UV'si: u = çevre açısı (0..1, +X'ten +Z'ye), v = yükseklik (0..1).
    /// </summary>
    public class BibNumber : MonoBehaviour
    {
        public Renderer torso;
        public int bibSubmesh = 2;
        [Tooltip("Önlüğün gövde UV'sindeki dikey aralığı (v): alt, üst")] public Vector2 bibV = new Vector2(0.224f, 0.62f);
        [Tooltip("Ön ve arka önlüğün yatay merkezleri (u)")] public Vector2 bibU = new Vector2(0.25f, 0.75f);
        public Color band = new Color(0.08f, 0.14f, 0.36f);

        const int W = 1024, H = 512;
        Texture2D tex;
        int shown = -1;

        void Start()
        {
            if (shown < 0) SetNumber(1);
        }

        public void SetNumber(int n)
        {
            n = Mathf.Clamp(n, 1, 99);
            if (torso == null || n == shown) return;
            if (tex == null)
            {
                var mats = torso.sharedMaterials;
                if (bibSubmesh >= mats.Length || mats[bibSubmesh] == null) return;
                tex = new Texture2D(W, H, TextureFormat.RGBA32, true)
                {
                    name = "OnlukNumara", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4
                };
                var m = new Material(mats[bibSubmesh]) { name = "Onluk (numarali)" };
                m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", Vector2.one);
                m.SetTextureOffset("_BaseMap", Vector2.zero);
                mats[bibSubmesh] = m;
                torso.sharedMaterials = mats;
            }
            shown = n;
            Draw(n);
        }

        void Draw(int n)
        {
            var px = new Color32[W * H];
            var paper = new Color32(244, 245, 247, 255);
            for (int i = 0; i < px.Length; i++) px[i] = paper;

            int y0 = Mathf.RoundToInt(bibV.x * H), y1 = Mathf.RoundToInt(bibV.y * H);
            int bibH = y1 - y0, bandH = Mathf.RoundToInt(bibH * 0.16f), halfBib = W / 10;
            Color32 bandC = band;
            string s = n.ToString();
            float digitH = bibH * 0.5f, digitW = digitH * 0.64f, gap = digitH * 0.2f;
            float totalW = s.Length * digitW + (s.Length - 1) * gap;
            float cy = y0 + (bibH - bandH) * 0.5f;

            foreach (float uc in new[] { bibU.x, bibU.y })
            {
                int cx = Mathf.RoundToInt(uc * W);
                for (int y = Mathf.Max(0, y1 - bandH); y < Mathf.Min(H, y1 + 2); y++)
                    for (int x = Mathf.Max(0, cx - halfBib); x < Mathf.Min(W, cx + halfBib); x++)
                        px[y * W + x] = bandC;
                float left = cx - totalW * 0.5f;
                for (int k = 0; k < s.Length; k++)
                    DrawDigit(px, s[k] - '0', left + k * (digitW + gap), cy - digitH * 0.5f, digitW, digitH);
            }
            tex.SetPixels32(px);
            tex.Apply(true);
        }

        /// <summary>
        /// Rakamı çizgi olarak çizer: 5×7 ızgaradaki dolu hücreler komşularıyla (yatay, dikey, gerektiğinde çapraz) kalın
        /// kapsül çizgilerle birleştirilir. Böylece çaprazlar basamaksız, köşeler yuvarlak ve kenarlar yumuşak olur.
        /// </summary>
        static void DrawDigit(Color32[] px, int d, float x0, float y0, float w, float h)
        {
            var rows = Font[d];
            bool On(int cx, int cy) => cx >= 0 && cx <= 4 && cy >= 0 && cy <= 6 && rows[cy][cx] == '1';
            var segs = new System.Collections.Generic.List<Vector4>();
            for (int cy = 0; cy < 7; cy++)
                for (int cx = 0; cx < 5; cx++)
                {
                    if (!On(cx, cy)) continue;
                    segs.Add(new Vector4(cx, cy, cx, cy));
                    if (On(cx + 1, cy)) segs.Add(new Vector4(cx, cy, cx + 1, cy));
                    if (On(cx, cy + 1)) segs.Add(new Vector4(cx, cy, cx, cy + 1));
                    if (On(cx + 1, cy + 1) && !On(cx + 1, cy) && !On(cx, cy + 1)) segs.Add(new Vector4(cx, cy, cx + 1, cy + 1));
                    if (On(cx - 1, cy + 1) && !On(cx - 1, cy) && !On(cx, cy + 1)) segs.Add(new Vector4(cx, cy, cx - 1, cy + 1));
                }

            float cellW = w / 5f, cellH = h / 7f;
            const float R = 0.56f;           // çizgi yarı kalınlığı (hücre)
            float aa = 1.3f / cellW;         // ~1 piksellik yumuşak kenar
            for (int y = Mathf.FloorToInt(y0 - cellH); y < Mathf.CeilToInt(y0 + h + cellH); y++)
                for (int x = Mathf.FloorToInt(x0 - cellW); x < Mathf.CeilToInt(x0 + w + cellW); x++)
                {
                    if (x < 0 || x >= W || y < 0 || y >= H) continue;
                    float fx = (x + 0.5f - x0) / cellW - 0.5f;
                    float fy = (y0 + h - (y + 0.5f)) / cellH - 0.5f; // satır 0 üstte
                    float dmin = 99f;
                    foreach (var sg in segs) dmin = Mathf.Min(dmin, SegDist(fx, fy, sg));
                    float a = Mathf.Clamp01((R - dmin) / aa + 0.5f);
                    if (a <= 0f) continue;
                    var c = px[y * W + x];
                    px[y * W + x] = new Color32((byte)Mathf.Lerp(c.r, 16, a), (byte)Mathf.Lerp(c.g, 17, a), (byte)Mathf.Lerp(c.b, 21, a), 255);
                }
        }

        static float SegDist(float px, float py, Vector4 s)
        {
            float dx = s.z - s.x, dy = s.w - s.y;
            float l2 = dx * dx + dy * dy;
            float t = l2 > 0f ? Mathf.Clamp01(((px - s.x) * dx + (py - s.y) * dy) / l2) : 0f;
            float ex = px - (s.x + t * dx), ey = py - (s.y + t * dy);
            return Mathf.Sqrt(ex * ex + ey * ey);
        }

        static readonly string[][] Font =
        {
            new[] { "01110", "10001", "10011", "10101", "11001", "10001", "01110" },
            new[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" },
            new[] { "01110", "10001", "00001", "00010", "00100", "01000", "11111" },
            new[] { "11111", "00010", "00100", "00010", "00001", "10001", "01110" },
            new[] { "00010", "00110", "01010", "10010", "11111", "00010", "00010" },
            new[] { "11111", "10000", "11110", "00001", "00001", "10001", "01110" },
            new[] { "00110", "01000", "10000", "11110", "10001", "10001", "01110" },
            new[] { "11111", "00001", "00010", "00100", "01000", "01000", "01000" },
            new[] { "01110", "10001", "10001", "01110", "10001", "10001", "01110" },
            new[] { "01110", "10001", "10001", "01111", "00001", "00010", "01100" },
        };
    }
}
