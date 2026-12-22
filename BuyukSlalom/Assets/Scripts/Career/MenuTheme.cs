using System.Collections.Generic;
using UnityEngine;

namespace BuyukSlalom
{
    /// <summary>
    /// Menünün görünümü ve denetimleri (IMGUI). Düzen, kayak yarışlarının basılı start listesine benzer: kar beyazı
    /// zemin, koyu lacivert yazı, sütunlar. Vurgu tek biçimde yapılır: seçili satır bir büyük slalom kapısının paneli
    /// olur ve kapılar gibi sırayla kırmızı ve mavi yanar; üzerine gelinen satırda bez beyaz kalır. Satırlar fare, klavye (ok tuşları + Enter) ve gamepad ile seçilir.
    /// Yazı tipi Windows'un Bahnschrift ailesi (yol ve zaman tabelalarının DIN harfleri), yoksa Segoe UI.
    /// </summary>
    public class MenuTheme
    {
        public static readonly Color Paper = new Color32(0xF4, 0xF7, 0xFA, 0xFF);
        public static readonly Color Sheet = new Color32(0xE6, 0xEC, 0xF2, 0xFF);
        public static readonly Color Snow = Color.white;
        public static readonly Color Ink = new Color32(0x13, 0x20, 0x3A, 0xFF);
        public static readonly Color Soft = new Color32(0x4E, 0x5E, 0x78, 0xFF);
        public static readonly Color Rule = new Color32(0xC3, 0xCE, 0xDB, 0xFF);
        public static readonly Color Red = new Color32(0xCE, 0x1F, 0x2B, 0xFF);
        public static readonly Color Blue = new Color32(0x1D, 0x3F, 0xA6, 0xFF);

        public GUIStyle name, page, nav, strong, row, note, field;
        readonly Dictionary<(GUIStyle, TextAnchor, bool), GUIStyle> variants = new Dictionary<(GUIStyle, TextAnchor, bool), GUIStyle>();
        readonly List<Texture2D> textures = new List<Texture2D>();
        Texture2D white;

        public bool Ready => name != null;
        public static Color Gate(int i) => i % 2 == 0 ? Red : Blue;

        /// <summary>OnGUI içinde çağrılmalı (GUI.skin yalnız orada kullanılabilir).</summary>
        public void Build()
        {
            if (Ready) return;
            var bold = Font.CreateDynamicFontFromOSFont(new[] { "Bahnschrift SemiBold", "Bahnschrift", "Segoe UI Semibold", "Arial" }, 64);
            var text = Font.CreateDynamicFontFromOSFont(new[] { "Bahnschrift", "Segoe UI", "Arial" }, 24);
            GUIStyle Label(Font f, int size)
            {
                var s = new GUIStyle(GUI.skin.label)
                {
                    font = f, fontSize = size, alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Overflow,
                    padding = new RectOffset(0, 0, 0, 0), richText = false
                };
                s.normal.textColor = s.hover.textColor = Color.white;
                return s;
            }
            name = Label(bold, 112);
            page = Label(bold, 46);
            nav = Label(text, 33);
            strong = Label(bold, 27);
            row = Label(text, 24);
            note = Label(text, 21);
            white = Solid(Color.white);

            field = new GUIStyle(GUI.skin.textField)
            {
                font = text, fontSize = 26, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(16, 16, 0, 0), border = new RectOffset(0, 0, 0, 3)
            };
            field.normal.background = Underlined(Snow, Rule);
            field.hover.background = Underlined(Snow, Soft);
            field.focused.background = Underlined(Snow, Blue);
            field.normal.textColor = field.hover.textColor = field.focused.textColor = Ink;
            GUI.skin.settings.cursorColor = Ink;
            GUI.skin.settings.selectionColor = new Color(Blue.r, Blue.g, Blue.b, 0.3f);
        }

        Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            textures.Add(t);
            return t;
        }

        /// <summary>Düz zemin, altta 3 piksellik çizgi.</summary>
        Texture2D Underlined(Color fill, Color line)
        {
            var t = new Texture2D(1, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < 8; y++) t.SetPixel(0, y, y < 3 ? line : fill);
            t.Apply();
            textures.Add(t);
            return t;
        }

        /// <summary>Hizalı ya da satır kaydıran kopya (önbellekli, her karede yeni stil üretmez).</summary>
        public GUIStyle As(GUIStyle s, TextAnchor a, bool wrap = false)
        {
            if (variants.TryGetValue((s, a, wrap), out var v)) return v;
            v = new GUIStyle(s) { alignment = a, wordWrap = wrap };
            variants[(s, a, wrap)] = v;
            return v;
        }

        // ------------------------------------------------------------ Çizim

        public void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * old.a);
            GUI.DrawTexture(r, white);
            GUI.color = old;
        }

        public void Line(float x, float y, float w) => Fill(new Rect(x, y, w, 2), Rule);

        public void Text(Rect r, string s, GUIStyle st, Color c)
        {
            var old = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * old.a);
            GUI.Label(r, s, st);
            GUI.color = old;
        }

        public void Text(float x, float y, float w, float h, string s, GUIStyle st, Color c) => Text(new Rect(x, y, w, h), s, st, c);
        public void Right(float x, float y, float w, float h, string s, GUIStyle st, Color c) => Text(new Rect(x, y, w, h), s, As(st, TextAnchor.MiddleRight), c);

        /// <summary>Satır kaydıran metin; alt kenarını döndürür.</summary>
        public float Paragraph(float x, float y, float w, string s, GUIStyle st, Color c)
        {
            var v = As(st, TextAnchor.UpperLeft, true);
            float h = v.CalcHeight(new GUIContent(s), w);
            Text(new Rect(x, y, w, h), s, v, c);
            return y + h;
        }

        /// <summary>Kapı paneli: iki direk arasında gergin bez. Direkler panelin altından kara saplanır.</summary>
        public void GatePanel(Rect r, Color c)
        {
            Fill(new Rect(r.x, r.y - 5, 5, r.height + 16), Ink);
            Fill(new Rect(r.xMax - 5, r.y - 5, 5, r.height + 16), Ink);
            Fill(new Rect(r.x + 5, r.y, r.width - 10, r.height), c);
        }

        // ------------------------------------------------------------ Klavye ve gamepad odağı

        int focus = -1, counter, lastCount;
        bool activate;
        int nudge;
        Vector2 lastMouse;

        /// <summary>Her OnGUI çağrısının başında. Fare oynayınca klavye odağı bırakılır.</summary>
        public void BeginControls()
        {
            counter = 0;
            var e = Event.current;
            if (e.type == EventType.Repaint)
            {
                if ((e.mousePosition - lastMouse).sqrMagnitude > 4f) { if (lastMouse != default) focus = -1; lastMouse = e.mousePosition; }
            }
            if (e.type != EventType.KeyDown || GUIUtility.keyboardControl != 0) return;
            if (e.keyCode == KeyCode.DownArrow) { Move(1); e.Use(); }
            else if (e.keyCode == KeyCode.UpArrow) { Move(-1); e.Use(); }
            else if (e.keyCode == KeyCode.LeftArrow) { nudge = -1; e.Use(); }
            else if (e.keyCode == KeyCode.RightArrow) { nudge = 1; e.Use(); }
            else if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { activate = focus >= 0; e.Use(); }
        }

        public void EndControls()
        {
            if (Event.current.type != EventType.Repaint) return;
            lastCount = counter;
            activate = false;
            nudge = 0;
        }

        public void Move(int d)
        {
            if (lastCount <= 0) return;
            focus = focus < 0 ? (d > 0 ? 0 : lastCount - 1) : (focus + d + lastCount) % lastCount;
        }
        public void Nudge(int d) => nudge = d;
        public void Activate() => activate = focus >= 0;
        public void ResetFocus() { focus = -1; activate = false; nudge = 0; }

        /// <summary>Tıklanabilir alan: üzerinde mi (fare ya da odak) ve seçildi mi.</summary>
        bool Hit(Rect r, out bool hot, out int step)
        {
            int id = counter++;
            step = 0;
            if (!GUI.enabled) { hot = false; return false; }
            bool focused = id == focus;
            hot = focused || (focus < 0 && r.Contains(Event.current.mousePosition));
            bool click = GUI.Button(r, GUIContent.none, GUIStyle.none);
            if (focused && Event.current.type == EventType.Repaint)
            {
                step = nudge;
                if (activate) { activate = false; return true; }
            }
            return click;
        }

        // ------------------------------------------------------------ Denetimler

        /// <summary>Liste satırı: seçiliyken dolu kapı, üzerindeyken beyaz bezli kapı. right: sağa yaslı kısa bilgi.</summary>
        public bool Item(Rect r, string label, GUIStyle st, int index, bool selected = false, string right = null, GUIStyle rightStyle = null)
        {
            bool click = Hit(r, out bool hot, out _);
            if (selected || hot) GatePanel(r, selected ? Gate(index) : Snow);
            var c = !GUI.enabled ? Rule : selected ? Color.white : hot ? Gate(index) : Ink;
            Text(new Rect(r.x + 24, r.y, r.width - 48, r.height), label, st, c);
            if (!string.IsNullOrEmpty(right))
                Right(r.x + 24, r.y, r.width - 48, r.height, right, rightStyle ?? note, selected ? Color.white : GUI.enabled ? Soft : Rule);
            return click;
        }

        /// <summary>Ekranın ana eylemi: her zaman dolu kapı paneli.</summary>
        public bool Primary(Rect r, string label, string second = null)
        {
            bool click = Hit(r, out bool hot, out _);
            GatePanel(r, !GUI.enabled ? Rule : hot ? Blue : Red);
            if (second == null) Text(new Rect(r.x + 24, r.y, r.width - 48, r.height), label, nav, Color.white);
            else
            {
                Text(new Rect(r.x + 24, r.y + 10, r.width - 48, 44), label, nav, Color.white);
                Text(new Rect(r.x + 24, r.y + 54, r.width - 48, 28), second, note, Color.white);
            }
            return click;
        }

        /// <summary>Satır içi küçük eylem: altı çizili yazı, üzerindeyken dolu.</summary>
        public bool Link(Rect r, string label)
        {
            bool click = Hit(r, out bool hot, out _);
            var c = GUI.enabled ? Blue : Rule;
            if (hot) Fill(r, c);
            else Fill(new Rect(r.x, r.yMax - 3, r.width, 3), c);
            Text(r, label, As(row, TextAnchor.MiddleCenter), hot ? Color.white : GUI.enabled ? Blue : Soft);
            return click;
        }

        /// <summary>Değer seçici satırı: solda ad, sağda değer; oklarla ya da odaktayken sol/sağ tuşlarıyla değişir.</summary>
        public int Choice(Rect r, float labelWidth, string label, string value, int index)
        {
            Text(new Rect(r.x, r.y, labelWidth, r.height), label, row, Soft);
            var v = new Rect(r.x + labelWidth, r.y, r.width - labelWidth, r.height);
            int id = counter;
            bool click = Hit(v, out _, out int step);
            bool focused = id == focus;
            Fill(v, focused ? Gate(index) : Snow);
            Text(new Rect(v.x + 60, v.y, v.width - 120, v.height), value, As(row, TextAnchor.MiddleCenter), focused ? Color.white : Ink);
            var mouse = Event.current.mousePosition;
            for (int s = -1; s <= 1; s += 2)
            {
                var b = new Rect(s < 0 ? v.x : v.xMax - 60, v.y, 60, v.height);
                bool over = focus < 0 && b.Contains(mouse);
                if (over) Fill(b, Gate(index));
                Arrow(b.center, s, over || focused ? Color.white : Ink);
            }
            // Tek tıklama alanı: sol yarı geri, sağ yarı ileri. Odaktayken Enter ileri.
            if (click) step = focused || mouse.x >= v.center.x ? 1 : -1;
            return step;
        }

        /// <summary>Küçük ok: üst üste binen dikey şeritlerle çizilmiş üçgen (yazı tipine bağlı değil).</summary>
        void Arrow(Vector2 c, int dir, Color col)
        {
            for (int i = 0; i < 9; i++)
            {
                float h = 2f * (i + 1);
                float x = dir < 0 ? c.x - 4.5f + i : c.x + 3.5f - i;
                Fill(new Rect(x, c.y - h * 0.5f, 1.5f, h), col);
            }
        }

        /// <summary>Kapılarla ölçü: geçilen kapılar kırmızı ve mavi, kalanlar boş direk çifti.</summary>
        public void Gates(float x, float y, int filled, int total)
        {
            for (int i = 0; i < total; i++)
            {
                float gx = x + i * 36;
                var c = i < filled ? Ink : Color.Lerp(Rule, Soft, 0.35f);
                Fill(new Rect(gx, y, 3, 26), c);
                Fill(new Rect(gx + 23, y, 3, 26), c);
                if (i < filled) Fill(new Rect(gx + 3, y + 2, 20, 14), Gate(i));
            }
        }

        /// <summary>Ses düzeyi: tıklanıp sürüklenen ince çubuk.</summary>
        public float Slider(Rect r, float v)
        {
            v = GUI.HorizontalSlider(r, v, 0f, 1f, GUIStyle.none, GUIStyle.none);
            Fill(new Rect(r.x, r.center.y - 2, r.width, 4), Rule);
            Fill(new Rect(r.x, r.center.y - 2, r.width * v, 4), Ink);
            Fill(new Rect(r.x + (r.width - 6) * v, r.center.y - 10, 6, 20), Ink);
            return v;
        }

        public void Release()
        {
            foreach (var t in textures) if (t != null) Object.Destroy(t);
            textures.Clear();
            variants.Clear();
            name = null;
        }
    }
}
