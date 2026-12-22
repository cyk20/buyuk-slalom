using System.Collections.Generic;
using UnityEngine;

namespace BuyukSlalom
{
    /// <summary>
    /// LED tablo: bitiş kemerinin üstündeki zaman tablosu (2 satır × 13 karakter, 80 × 20 nokta) ya da bitiş alanındaki
    /// sonuç ekranı (6 satır × 17 karakter). Her karakter 5 × 7 nokta, aralarda bir boş sütun ve satırlar arası iki boş satır.
    /// Yanmayan LED'ler de soluk görünür (gerçek tablolardaki nokta dokusu). Doku yalnız içerik değişince yeniden
    /// çizilir; ışıksız (Unlit) HDR malzemeye MaterialPropertyBlock ile verilir (bloom'da hafif parlar).
    /// </summary>
    [ExecuteAlways]
    public class TimingBoard : MonoBehaviour
    {
        public enum Kind { ZamanTablosu, SonucEkrani }

        public Renderer screen;
        public Kind kind = Kind.ZamanTablosu;
        [Min(1)] public int lines = 2;
        [Min(1)] public int chars = 13;

        public const int Chars = 13;
        const int Px = 4;
        public static readonly Color Amber = new Color(1f, 0.62f, 0.12f);
        public static readonly Color Dim = new Color(0.86f, 0.86f, 0.8f);

        int Cols => 2 + chars * 6;
        int Rows => 2 + lines * 9;

        Texture2D tex;
        Color32[] px;
        MaterialPropertyBlock mpb;
        string[] shown;
        Color[] shownColors;

        void Start()
        {
            if (shown == null) Show(new string[lines], new Color[lines]);
        }

        void OnDestroy() => DestroyTex();

        void DestroyTex()
        {
            if (tex == null) return;
            if (Application.isPlaying) Destroy(tex);
            else DestroyImmediate(tex);
            tex = null;
        }

        bool Same(string[] t, Color[] c)
        {
            if (shown.Length != t.Length) return false;
            for (int i = 0; i < t.Length; i++)
                if (shown[i] != t[i] || shownColors[i] != c[i]) return false;
            return true;
        }

        /// <summary>Soldaki ve sağdaki metni <paramref name="width"/> karakterlik satıra yerleştirir (arası boşluk).</summary>
        public static string Row(string left, string right, int width = Chars)
        {
            left ??= ""; right ??= "";
            int gap = Mathf.Max(1, width - left.Length - right.Length);
            string s = left + new string(' ', gap) + right;
            return s.Length > width ? s.Substring(0, width) : s;
        }

        public void Show(string l1, Color c1, string l2, Color c2) => Show(new[] { l1, l2 }, new[] { c1, c2 });

        public void Show(string[] text, Color[] colors)
        {
            var t = new string[lines];
            var c = new Color[lines];
            for (int i = 0; i < lines; i++)
            {
                t[i] = Normalize(text != null && i < text.Length ? text[i] : "", chars);
                c[i] = colors != null && i < colors.Length ? colors[i] : Amber;
            }
            if (tex != null && shown != null && Same(t, c)) return;
            shown = t;
            shownColors = c;
            if (tex == null || tex.width != Cols * Px || tex.height != Rows * Px)
            {
                if (tex != null) DestroyTex();
                tex = new Texture2D(Cols * Px, Rows * Px, TextureFormat.RGBA32, true) { name = "LedTablo", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
                px = new Color32[Cols * Px * Rows * Px];
                mpb ??= new MaterialPropertyBlock();
            }
            var on = new bool[Cols, Rows];
            var color = new Color[Rows];
            for (int i = 0; i < lines; i++)
            {
                Lay(on, t[i], 2 + i * 9);
                for (int r = 1 + i * 9; r < Mathf.Min(Rows, 10 + i * 9); r++) color[r] = c[i];
            }
            Draw(on, color);
            tex.SetPixels32(px);
            tex.Apply(true);
            if (screen != null)
            {
                screen.GetPropertyBlock(mpb);
                mpb.SetTexture("_BaseMap", tex);
                screen.SetPropertyBlock(mpb);
            }
        }

        static string Normalize(string s, int width)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.ToUpperInvariant().Replace('Ç', 'C').Replace('Ğ', 'G').Replace('İ', 'I').Replace('Ö', 'O').Replace('Ş', 'S').Replace('Ü', 'U').Replace(',', '.')
                 .Replace('Á', 'A').Replace('À', 'A').Replace('Ä', 'A').Replace('Å', 'A').Replace('É', 'E').Replace('È', 'E').Replace('Ê', 'E').Replace('Í', 'I')
                 .Replace('Ñ', 'N').Replace('Ó', 'O').Replace('Ø', 'O').Replace('Ú', 'U').Replace('Ž', 'Z').Replace('Š', 'S').Replace('Č', 'C').Replace('Ć', 'C')
                 .Replace('Ł', 'L').Replace('Ý', 'Y').Replace('Ř', 'R').Replace('Ě', 'E').Replace('Ň', 'N').Replace('Ť', 'T').Replace('Ď', 'D').Replace('Ô', 'O').Replace('Ã', 'A');
            return s.Length > width ? s.Substring(0, width) : s;
        }

        void Lay(bool[,] on, string s, int row0)
        {
            for (int i = 0; i < s.Length && i < chars; i++)
            {
                if (!Font.TryGetValue(s[i], out var g)) continue;
                int c0 = 1 + i * 6;
                for (int y = 0; y < 7; y++)
                    for (int x = 0; x < 5; x++)
                        if (g[y][x] == '1') on[c0 + x, row0 + y] = true;
            }
        }

        void Draw(bool[,] on, Color[] rowColor)
        {
            int W = Cols * Px, H = Rows * Px;
            const float R = Px * 0.4f;
            var off = new Color32(14, 14, 16, 255);
            var back = new Color32(4, 4, 5, 255);
            for (int r = 0; r < Rows; r++)
            {
                var lit = (Color32)(rowColor[r]);
                for (int c = 0; c < Cols; c++)
                {
                    var led = on[c, r] ? lit : off;
                    float cx = (c + 0.5f) * Px, cy = (r + 0.5f) * Px;
                    for (int y = 0; y < Px; y++)
                        for (int x = 0; x < Px; x++)
                        {
                            float dx = c * Px + x + 0.5f - cx, dy = r * Px + y + 0.5f - cy;
                            float k = Mathf.Clamp01(R + 0.5f - Mathf.Sqrt(dx * dx + dy * dy));
                            int tx = c * Px + x, ty = H - 1 - (r * Px + y);
                            px[ty * W + tx] = Color32.Lerp(back, led, k);
                        }
                }
            }
        }

        static readonly Dictionary<char, string[]> Font = new Dictionary<char, string[]>
        {
            { '0', new[] { "01110", "10001", "10011", "10101", "11001", "10001", "01110" } },
            { '1', new[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" } },
            { '2', new[] { "01110", "10001", "00001", "00010", "00100", "01000", "11111" } },
            { '3', new[] { "11111", "00010", "00100", "00010", "00001", "10001", "01110" } },
            { '4', new[] { "00010", "00110", "01010", "10010", "11111", "00010", "00010" } },
            { '5', new[] { "11111", "10000", "11110", "00001", "00001", "10001", "01110" } },
            { '6', new[] { "00110", "01000", "10000", "11110", "10001", "10001", "01110" } },
            { '7', new[] { "11111", "00001", "00010", "00100", "01000", "01000", "01000" } },
            { '8', new[] { "01110", "10001", "10001", "01110", "10001", "10001", "01110" } },
            { '9', new[] { "01110", "10001", "10001", "01111", "00001", "00010", "01100" } },
            { 'A', new[] { "01110", "10001", "10001", "11111", "10001", "10001", "10001" } },
            { 'B', new[] { "11110", "10001", "10001", "11110", "10001", "10001", "11110" } },
            { 'C', new[] { "01110", "10001", "10000", "10000", "10000", "10001", "01110" } },
            { 'D', new[] { "11110", "10001", "10001", "10001", "10001", "10001", "11110" } },
            { 'E', new[] { "11111", "10000", "10000", "11110", "10000", "10000", "11111" } },
            { 'F', new[] { "11111", "10000", "10000", "11110", "10000", "10000", "10000" } },
            { 'G', new[] { "01110", "10001", "10000", "10111", "10001", "10001", "01111" } },
            { 'H', new[] { "10001", "10001", "10001", "11111", "10001", "10001", "10001" } },
            { 'I', new[] { "01110", "00100", "00100", "00100", "00100", "00100", "01110" } },
            { 'J', new[] { "00111", "00010", "00010", "00010", "00010", "10010", "01100" } },
            { 'K', new[] { "10001", "10010", "10100", "11000", "10100", "10010", "10001" } },
            { 'L', new[] { "10000", "10000", "10000", "10000", "10000", "10000", "11111" } },
            { 'M', new[] { "10001", "11011", "10101", "10101", "10001", "10001", "10001" } },
            { 'N', new[] { "10001", "10001", "11001", "10101", "10011", "10001", "10001" } },
            { 'O', new[] { "01110", "10001", "10001", "10001", "10001", "10001", "01110" } },
            { 'P', new[] { "11110", "10001", "10001", "11110", "10000", "10000", "10000" } },
            { 'Q', new[] { "01110", "10001", "10001", "10001", "10101", "10010", "01101" } },
            { 'R', new[] { "11110", "10001", "10001", "11110", "10100", "10010", "10001" } },
            { 'S', new[] { "01111", "10000", "10000", "01110", "00001", "00001", "11110" } },
            { 'T', new[] { "11111", "00100", "00100", "00100", "00100", "00100", "00100" } },
            { 'U', new[] { "10001", "10001", "10001", "10001", "10001", "10001", "01110" } },
            { 'V', new[] { "10001", "10001", "10001", "10001", "10001", "01010", "00100" } },
            { 'W', new[] { "10001", "10001", "10001", "10101", "10101", "10101", "01010" } },
            { 'X', new[] { "10001", "10001", "01010", "00100", "01010", "10001", "10001" } },
            { 'Y', new[] { "10001", "10001", "01010", "00100", "00100", "00100", "00100" } },
            { 'Z', new[] { "11111", "00001", "00010", "00100", "01000", "10000", "11111" } },
            { ':', new[] { "00000", "01100", "01100", "00000", "01100", "01100", "00000" } },
            { '.', new[] { "00000", "00000", "00000", "00000", "00000", "01100", "01100" } },
            { '+', new[] { "00000", "00100", "00100", "11111", "00100", "00100", "00000" } },
            { '-', new[] { "00000", "00000", "00000", "11111", "00000", "00000", "00000" } },
            { '/', new[] { "00001", "00010", "00010", "00100", "01000", "01000", "10000" } },
        };
    }
}
