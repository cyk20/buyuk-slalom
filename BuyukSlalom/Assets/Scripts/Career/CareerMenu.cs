using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BuyukSlalom.Core;
using BuyukSlalom.Core.Career;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace BuyukSlalom
{
    /// <summary>
    /// Oyunun menüsü (IMGUI): ana menü, hızlı yarış, yeni kariyer, sezon (sıradaki yarış, puan durumu, yetenekler,
    /// sponsorlar, dolap) ve sezon sonu. Düzen her ekranda aynı: solda başlık ve seçenekler sütunu, yanında açık
    /// sayfanın içeriği, sağda parkurdan çekilmiş görsel. Görünüm MenuTheme'de, parkur çizimleri TrackSketch'te.
    /// </summary>
    public class CareerMenu : MonoBehaviour
    {
        public string quickRaceScene = "TestTrack";
        const string QuickTrackPrefKey = "BuyukSlalom.HizliYarisParkur";
        const float H = 1080f, ColumnW = 500f, SheetW = 740f, Pad = 48f;
        const float SheetX = ColumnW + Pad, SheetInner = SheetW - 2f * Pad;
        static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

        enum Screen { Main, Quick, Create, Hub, Summary }
        enum Page { Race, Standings, Skills, Sponsors, Wardrobe }
        Screen screen = Screen.Main;
        Page page = Page.Race;

        PlayerProfile draft = new PlayerProfile();
        int draftDifficulty = 0; // yeni kariyerde varsayılan Kolay
        SeasonSummary lastSummary;

        // Kayıtlı değerler: 0 Kolay, 1 Normal, 2 Zor, 3 Gerçekçi, 4 Çaylak, 5 Çok Zor, 6 Uzman (sonradan eklenenler sonda).
        // Seçicide kolaydan zora sıralanır; adımın süresi parkura göre değişir (RaceManager.DifficultyStep).
        static readonly string[] DifficultyNames = { "Kolay", "Normal", "Zor", "Gerçekçi", "Çaylak", "Çok Zor", "Uzman" };
        static readonly int[] DifficultyOrder = { 4, 0, 1, 2, 5, 6, 3 };
        static readonly string[] SkinNames = { "Açık", "Buğday", "Orta", "Esmer", "Koyu" };
        static readonly string[] HairNames = { "Kısa", "Orta", "Uzun", "Kazınmış", "Kıvırcık" };
        static readonly string[] HairColorNames = { "Siyah", "Kahverengi", "Kumral", "Sarı", "Kızıl", "Gri" };

        MenuBackdrop backdrop;
        MenuTheme theme;
        SkierPreview skier;
        TrackSketch sketch;
        string[] quickTracks;
        int quickIndex;
        CosmeticSlot wardrobeSlot;
        string wardrobePick;
        (int, int, int) shownLook = (-1, -1, -1);

        void Awake()
        {
            backdrop = new MenuBackdrop();
            theme = new MenuTheme();
            skier = new SkierPreview();
        }

        void Start()
        {
            if (CareerSession.Current == null) CareerSession.Load();
            // Yarıştan dönünce kalınan yere, oyun açılınca ana menüye.
            screen = CareerSession.Entry == MenuEntry.Season && CareerSession.Current != null ? Screen.Hub
                : CareerSession.Entry == MenuEntry.Quick ? Screen.Quick : Screen.Main;
            CareerSession.Entry = MenuEntry.Main;
            draft.startSeason = Mathf.Clamp(draft.startSeason, MinStartSeason(), MaxStartSeason());

            // Hızlı yarışta seçilebilen sahneler: Build Settings'teki katalog parkurları, en sonda test pisti.
            var list = TrackCatalog.All.Where(d => Application.CanStreamedLevelBeLoaded(d.id)).Select(d => d.id).ToList();
            list.Add(quickRaceScene);
            quickTracks = list.ToArray();
            quickIndex = Mathf.Max(0, System.Array.IndexOf(quickTracks, PlayerPrefs.GetString(QuickTrackPrefKey, "")));
            MenuMusic.Ensure();
        }

        void OnDestroy()
        {
            backdrop?.Release();
            theme?.Release();
            skier?.Release();
        }

        static int MinStartSeason() => CareerSession.Real.HasData ? CareerSession.Real.FirstSeason : 2015;
        static int MaxStartSeason() => CareerSession.Real.HasData ? CareerSession.Real.LastSeason : 2026;
        static string Money(int v) => v.ToString("N0", Tr) + " €";
        static CareerState Career => CareerSession.Current;

        void Go(Screen s, Page p = Page.Race)
        {
            screen = s;
            page = p;
            wardrobePick = null;
            theme.ResetFocus();
            GUIUtility.keyboardControl = 0;
        }

        void Back()
        {
            if (screen == Screen.Quick || screen == Screen.Create) Go(Screen.Main);
            else if (screen == Screen.Hub) { if (page != Page.Race) Go(Screen.Hub); else Go(Screen.Main); }
        }

        // ------------------------------------------------------------ Kare başına

        void Update()
        {
            string track = TrackInView();
            backdrop.Show(TrackCatalog.Find(track) != null ? track : "Parkur_01_Acilis", "Parkur_01_Acilis");
            if (screen == Screen.Quick || (screen == Screen.Hub && page == Page.Race && Career != null && !Career.SeasonFinished)) sketch = TrackSketch.Of(track);

            bool wardrobe = screen == Screen.Hub && page == Page.Wardrobe && Career != null;
            skier.Tick(wardrobe || screen == Screen.Create, screen == Screen.Create, Time.unscaledDeltaTime);
            if (wardrobe)
            {
                var g = Career.progress;
                Look(Career.player);
                var pick = CosmeticCatalog.Find(wardrobePick);
                string Shown(CosmeticSlot s) => pick != null && pick.slot == s ? pick.id : g.Worn(s);
                skier.Wear(Shown(CosmeticSlot.Tulum), Shown(CosmeticSlot.Kask), Shown(CosmeticSlot.Gozluk));
            }
            else if (screen == Screen.Create)
            {
                Look(draft);
                skier.Wear(CosmeticCatalog.DefaultSuit, CosmeticCatalog.DefaultHelmet, CosmeticCatalog.DefaultGoggles);
            }

            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) Back();
            var gp = Gamepad.current;
            if (gp == null) return;
            if (gp.dpad.down.wasPressedThisFrame || gp.leftStick.down.wasPressedThisFrame) theme.Move(1);
            if (gp.dpad.up.wasPressedThisFrame || gp.leftStick.up.wasPressedThisFrame) theme.Move(-1);
            if (gp.dpad.left.wasPressedThisFrame || gp.leftStick.left.wasPressedThisFrame) theme.Nudge(-1);
            if (gp.dpad.right.wasPressedThisFrame || gp.leftStick.right.wasPressedThisFrame) theme.Nudge(1);
            if (gp.buttonSouth.wasPressedThisFrame) theme.Activate();
            if (gp.buttonEast.wasPressedThisFrame) Back();
        }

        void Look(PlayerProfile p)
        {
            var key = (p.skinTone, p.hairStyle, p.hairColor);
            if (!skier.Available || key == shownLook) return;
            shownLook = key;
            skier.Appearance(p.skinTone, p.hairStyle, p.hairColor);
        }

        /// <summary>Arka planda ve sayfada gösterilen parkur.</summary>
        string TrackInView()
        {
            switch (screen)
            {
                case Screen.Create: return "Parkur_B1_Yayla";
                case Screen.Hub:
                    if (Career == null || Career.calendar.Count == 0) return "Parkur_01_Acilis";
                    return Career.SeasonFinished ? Career.calendar[Career.calendar.Count - 1].trackId : Career.CurrentRace.trackId;
                case Screen.Summary:
                    if (lastSummary == null) return "Parkur_08_Final";
                    return lastSummary.tier == LeagueTier.DunyaKupasi ? "Parkur_08_Final"
                         : lastSummary.tier == LeagueTier.KitaKupasi ? "Parkur_07_RuzgarliZirve" : "Parkur_B3_KuzeyYamaci";
                default: return quickTracks[quickIndex];
            }
        }

        void OnGUI()
        {
            theme.Build();
            float s = UnityEngine.Screen.height / H;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float W = UnityEngine.Screen.width / s;

            // Bir metin kutusunda Enter ya da ESC yazmayı bitirir.
            var e = Event.current;
            if (e.type == EventType.KeyDown && GUIUtility.keyboardControl != 0 && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.Escape))
            {
                GUIUtility.keyboardControl = 0;
                e.Use();
            }

            theme.BeginControls();
            backdrop.Draw(W, H);
            if (screen == Screen.Hub && Career == null) screen = Screen.Main;
            if (screen == Screen.Summary && lastSummary == null) screen = Screen.Hub;
            if (screen == Screen.Create || (screen == Screen.Hub && page == Page.Wardrobe)) DrawSkier(W);

            theme.Fill(new Rect(0, 0, ColumnW, H), MenuTheme.Paper);
            if (screen != Screen.Main) theme.Fill(new Rect(ColumnW, 0, SheetW, H), MenuTheme.Sheet);
            switch (screen)
            {
                case Screen.Main: DrawMain(); break;
                case Screen.Quick: DrawQuick(); break;
                case Screen.Create: DrawCreate(); break;
                case Screen.Hub: DrawHub(); break;
                case Screen.Summary: DrawSummary(); break;
            }
            DrawMusic();
            theme.EndControls();

            // M: müziği aç/kapa (bir metin kutusuna yazılırken değil).
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.M && GUIUtility.keyboardControl == 0 && MenuMusic.Instance != null)
            {
                MenuMusic.Instance.Muted = !MenuMusic.Instance.Muted;
                e.Use();
            }
        }

        void DrawSkier(float W)
        {
            float x = ColumnW + SheetW, w = W - x;
            if (!skier.Available || w < 100f) return;
            var area = new Rect(x, 0, w, H);
            backdrop.DrawFrosted(area, W, H);
            theme.Fill(area, new Color(0.9f, 0.93f, 0.96f, 0.35f));
            float tw = H * skier.Texture.width / skier.Texture.height;
            GUI.DrawTexture(new Rect(x + (w - tw) * 0.5f, 0, tw, H), skier.Texture, ScaleMode.StretchToFill, true);
        }

        /// <summary>Sütundaki seçenek satırı.</summary>
        bool Option(ref float y, string label, int index, bool selected = false, string right = null, float h = 58f)
        {
            bool c = theme.Item(new Rect(Pad - 24, y, ColumnW - 2 * Pad + 48, h), label, theme.nav, index, selected, right);
            y += h + 14;
            return c;
        }

        // ------------------------------------------------------------ Ana menü

        void DrawMain()
        {
            theme.Text(Pad - 5, 62, 440, 110, "Büyük", theme.name, MenuTheme.Ink);
            theme.Text(Pad - 5, 160, 440, 110, "Slalom", theme.name, MenuTheme.Ink);

            float y = 340;
            int i = 0;
            if (Career != null)
            {
                if (theme.Primary(new Rect(Pad - 24, y, ColumnW - 2 * Pad + 48, 94), "Kariyere devam et", $"{Career.player.name}, {LeagueTierNames.Of(Career.tier)}")) Go(Screen.Hub);
                y += 118;
                i = 1;
            }
            if (Option(ref y, "Hızlı yarış", i++, false, null, 62)) Go(Screen.Quick);
            if (Option(ref y, "Yeni kariyer", i++, false, null, 62)) Go(Screen.Create);
            if (Option(ref y, "Çıkış", i, false, null, 62)) Application.Quit();
            if (Career == null && CareerSession.HasSave)
                theme.Paragraph(Pad, y + 16, ColumnW - 2 * Pad, "Kariyer kaydı okunamadı. Yeni kariyer başlatırsan üzerine yazılır.", theme.note, MenuTheme.Red);
        }

        // ------------------------------------------------------------ Hızlı yarış

        void DrawQuick()
        {
            theme.Text(Pad, 48, 400, 60, "Hızlı yarış", theme.page, MenuTheme.Ink);
            float y = 126;
            TrackCatalog.Tier? group = null;
            for (int i = 0; i < quickTracks.Length; i++)
            {
                var d = TrackCatalog.Find(quickTracks[i]);
                if (d != null && d.tier != group)
                {
                    if (group != null) y += 14;
                    group = d.tier;
                    theme.Text(Pad, y, 400, 30, d.tier == TrackCatalog.Tier.DunyaKupasi ? "Dünya Kupası pistleri" : "Bölgesel pistler", theme.note, MenuTheme.Soft);
                    y += 38;
                }
                else if (d == null) y += 14;
                var r = new Rect(Pad - 24, y, ColumnW - 2 * Pad + 48, 42);
                if (theme.Item(r, d != null ? d.name : "Test Pisti", theme.row, i, i == quickIndex, d != null ? $"{d.finishZ:0} m" : null)) PickQuick(i);
                y += 51;
            }
            y = Mathf.Max(y + 20, 850);
            if (Option(ref y, "Ana menü", 1)) Back();

            if (sketch == null) return;
            DrawTrackHeader(sketch.name, 48);
            float py = 470;
            Facts(ref py, ("Düşüş", $"{sketch.drop:0} m"), ("Ortalama eğim", $"{sketch.averagePitch:0}°"),
                ("En dik yer", $"{sketch.steepest:0}°, {sketch.steepestAt:0}. metrede"), ("Kapı", $"{sketch.gates}"), ("Kar", sketch.snow),
                ("Işık", sketch.night ? "Gece, projektörlü" : "Gündüz"), ("En iyi manşın", BestRun(sketch.name)));
            if (theme.Primary(new Rect(SheetX, 920, LeftW, 74), "Yarışa başla")) SceneManager.LoadScene(quickTracks[quickIndex]);
        }

        void PickQuick(int i)
        {
            quickIndex = i;
            PlayerPrefs.SetString(QuickTrackPrefKey, quickTracks[i]);
            PlayerPrefs.Save();
        }

        static string BestRun(string trackName)
        {
            float t = GhostRun.ReadBestTime(trackName, SkierController.PreferredModel);
            if (t <= 0f) return "Henüz yok";
            int m = (int)(t / 60f);
            return m > 0 ? $"{m}:{(t - m * 60).ToString("00.00", CultureInfo.InvariantCulture)}" : t.ToString("0.00", CultureInfo.InvariantCulture);
        }

        /// <summary>Kapı planının solunda kalan içerik genişliği.</summary>
        const float PlanW = 126f, LeftW = SheetInner - PlanW - 36f;

        /// <summary>Parkur sayfasının üstü: ad, yer, karakter, eğim kesiti; sağda kapı planı.</summary>
        void DrawTrackHeader(string title, float y)
        {
            theme.Text(SheetX, y, LeftW, 60, title, theme.page, MenuTheme.Ink);
            string where = (sketch.venue.Length > 0 ? sketch.venue + ", " : "") + $"{sketch.length:0} metre, {sketch.gates} kapı";
            theme.Text(SheetX, y + 60, LeftW, 32, where, theme.row, MenuTheme.Ink);
            theme.Paragraph(SheetX, y + 100, LeftW, sketch.character + ".", theme.note, MenuTheme.Soft);

            float ph = LeftW * sketch.profile.height / sketch.profile.width;
            GUI.DrawTexture(new Rect(SheetX, y + 396 - ph, LeftW, ph), sketch.profile);
            GUI.DrawTexture(new Rect(ColumnW + SheetW - Pad - PlanW, y + 12, PlanW, PlanW * sketch.plan.height / sketch.plan.width), sketch.plan);
        }

        void Facts(ref float y, params (string label, string value)[] rows)
        {
            foreach (var (label, value) in rows)
            {
                theme.Text(SheetX, y, LeftW, 48, label, theme.row, MenuTheme.Soft);
                theme.Right(SheetX, y, LeftW, 48, value, theme.row, MenuTheme.Ink);
                theme.Line(SheetX, y + 50, LeftW);
                y += 56;
            }
        }

        // ------------------------------------------------------------ Yeni kariyer

        void DrawCreate()
        {
            float cw = ColumnW - 2 * Pad;
            theme.Text(Pad, 48, 400, 60, "Yeni kariyer", theme.page, MenuTheme.Ink);
            float y = theme.Paragraph(Pad, 126, cw, "Bölgesel Lig'de başlarsın. Sezonu ilk üçte bitirirsen bir üst lige, sonunda Dünya Kupası'na çıkarsın.", theme.row, MenuTheme.Ink);
            string data = CareerSession.Real.HasData
                ? $"Dünya Kupası'nda {SeasonName.Of(CareerSession.Real.FirstSeason)} ile {SeasonName.Of(CareerSession.Real.LastSeason)} arasının gerçek kadroları var."
                : "Gerçek kadro verisi henüz yüklenmedi: Dünya Kupası'nda adsız rakiplerle yarışırsın.";
            y = theme.Paragraph(Pad, y + 22, cw, data, theme.note, MenuTheme.Soft);
            if (CareerSession.HasSave) theme.Paragraph(Pad, y + 22, cw, "Başlatırsan mevcut kariyerin silinir.", theme.note, MenuTheme.Red);

            float fy = 58;
            const float lw = 220, h = 54, step = 70;
            theme.Text(SheetX, fy, lw, h, "Adı", theme.row, MenuTheme.Soft);
            draft.name = GUI.TextField(new Rect(SheetX + lw, fy, SheetInner - lw, h), draft.name ?? "", 24, theme.field);
            fy += step;
            theme.Text(SheetX, fy, lw, h, "Ülke kodu", theme.row, MenuTheme.Soft);
            draft.country = GUI.TextField(new Rect(SheetX + lw, fy, 120, h), draft.country ?? "", 3, theme.field).ToUpperInvariant();
            fy += step;
            draft.startSeason = Pick(ref fy, lw, "İlk sezon", draft.startSeason, MinStartSeason(), MaxStartSeason(), SeasonName.Of(draft.startSeason), 0);
            draft.startAge = Pick(ref fy, lw, "Yaşı", draft.startAge, 17, 22, $"{draft.startAge}", 1);
            draft.skinTone = Pick(ref fy, lw, "Ten rengi", draft.skinTone, 0, SkinNames.Length - 1, SkinNames[draft.skinTone], 2);
            draft.hairStyle = Pick(ref fy, lw, "Saçı", draft.hairStyle, 0, HairNames.Length - 1, HairNames[draft.hairStyle], 3);
            draft.hairColor = Pick(ref fy, lw, "Saç rengi", draft.hairColor, 0, HairColorNames.Length - 1, HairColorNames[draft.hairColor], 4);
            int d = Mathf.Max(0, System.Array.IndexOf(DifficultyOrder, draftDifficulty));
            d = Pick(ref fy, lw, "Zorluk", d, 0, DifficultyOrder.Length - 1, DifficultyNames[draftDifficulty], 5);
            draftDifficulty = DifficultyOrder[d];
            theme.Paragraph(SheetX + lw, fy - 4, SheetInner - lw, "Bir üst zorlukta rakipler manş başına, parkura göre 2 ila 7 saniye daha hızlıdır.", theme.note, MenuTheme.Soft);

            bool named = !string.IsNullOrWhiteSpace(draft.name), country = draft.country != null && draft.country.Length == 3;
            GUI.enabled = named && country;
            if (theme.Primary(new Rect(SheetX, 720, SheetInner, 74), "Kariyere başla"))
            {
                draft.name = draft.name.Trim();
                CareerSession.StartNew(draft, draftDifficulty);
                draft = new PlayerProfile();
                Go(Screen.Hub);
            }
            GUI.enabled = true;
            if (!named || !country)
                theme.Text(SheetX, 814, SheetInner, 30, !named ? "Sporcuna bir ad ver." : "Ülke kodu üç harf olmalı, örneğin TUR.", theme.note, MenuTheme.Red);

            float by = 850;
            if (Option(ref by, "Ana menü", 1)) Back();
        }

        int Pick(ref float y, float lw, string label, int value, int min, int max, string text, int index)
        {
            int step = theme.Choice(new Rect(SheetX, y, SheetInner, 54), lw, label, text, index);
            y += 70;
            if (step == 0) return Mathf.Clamp(value, min, max);
            value += step;
            return value < min ? max : value > max ? min : value;
        }

        // ------------------------------------------------------------ Sezon

        void DrawHub()
        {
            var c = Career;
            var g = c.progress;
            float cw = ColumnW - 2 * Pad;
            float y = theme.Paragraph(Pad, 52, cw, c.player.name, theme.page, MenuTheme.Ink);
            y = theme.Paragraph(Pad, y + 10, cw, $"{c.PlayerAge} yaşında, {c.player.country}. {SeasonName.Of(c.season)} sezonunda {LeagueTierNames.Locative(c.tier)}, " +
                $"{DifficultyNames[Mathf.Clamp(c.difficulty, 0, DifficultyNames.Length - 1)].ToLower(Tr)} zorlukta yarışıyor.", theme.note, MenuTheme.Soft);

            int me = c.SortedStandings().FindIndex(e => e.isPlayer);
            theme.Text(Pad, y + 18, cw, 34, "Kasada", theme.row, MenuTheme.Soft);
            theme.Right(Pad, y + 18, cw, 34, Money(g.money), theme.row, MenuTheme.Ink);

            y = Mathf.Max(y + 84, 300);
            if (Option(ref y, c.SeasonFinished ? "Sezon bitti" : "Sıradaki yarış", 0, page == Page.Race)) Go(Screen.Hub, Page.Race);
            if (Option(ref y, "Puan durumu", 1, page == Page.Standings, me >= 0 ? $"{me + 1}. sıra" : null)) Go(Screen.Hub, Page.Standings);
            if (Option(ref y, "Yetenekler", 2, page == Page.Skills, g.pointsFree > 0 ? $"{g.pointsFree} puan" : null)) Go(Screen.Hub, Page.Skills);
            if (Option(ref y, "Sponsorlar", 3, page == Page.Sponsors, g.contracts.Count < PlayerProgress.MaxContracts && g.offers.Count > 0 ? $"{g.offers.Count} teklif" : null)) Go(Screen.Hub, Page.Sponsors);
            if (Option(ref y, "Dolap", 4, page == Page.Wardrobe)) Go(Screen.Hub, Page.Wardrobe);
            if (Option(ref y, "Ana menü", 5)) { Go(Screen.Main); return; }

            // Geçmiş sezonlar: sığdığı kadar, en yenisi üstte.
            y += 14;
            for (int i = c.history.Count - 1; i >= 0 && y < 900; i--, y += 30)
            {
                var h = c.history[i];
                theme.Text(Pad, y, cw, 28, $"{SeasonName.Of(h.season)} {LeagueTierNames.Of(h.tier)}", theme.note, MenuTheme.Soft);
                theme.Right(Pad, y, cw, 28, h.finalRank > 0 ? $"{h.finalRank}. sıra" : "Derece yok", theme.note, MenuTheme.Soft);
            }

            switch (page)
            {
                case Page.Race: DrawRacePage(c); break;
                case Page.Standings: DrawStandings(c.SortedStandings(), "Puan durumu", 48, 20); break;
                case Page.Skills: DrawSkills(c); break;
                case Page.Sponsors: DrawSponsors(c); break;
                case Page.Wardrobe: DrawWardrobe(c); break;
            }
        }

        void DrawRacePage(CareerState c)
        {
            float y;
            if (c.SeasonFinished)
            {
                int me = c.SortedStandings().FindIndex(e => e.isPlayer) + 1;
                theme.Text(SheetX, 48, SheetInner, 60, "Sezon bitti", theme.page, MenuTheme.Ink);
                theme.Paragraph(SheetX, 116, SheetInner, me > 0 ? $"{LeagueTierNames.Of(c.tier)} sezonunu {me}. sırada tamamladın." : $"{LeagueTierNames.Of(c.tier)} sezonunda puan alamadın.", theme.row, MenuTheme.Ink);
                if (theme.Primary(new Rect(SheetX, 180, SheetInner, 74), "Sezonu kapat"))
                {
                    lastSummary = CareerSession.EndSeason();
                    Go(Screen.Summary);
                    return;
                }
                y = 300;
            }
            else
            {
                if (sketch == null) return;
                DrawTrackHeader($"{c.raceIndex + 1}. yarış: {sketch.name}", 48);
                if (theme.Primary(new Rect(SheetX, 466, LeftW, 70), "Yarışa git")) { CareerSession.GoToNextRace(); return; }
                y = 572;
            }

            string last = LastRaceText(c.lastRace);
            if (last != null) y = theme.Paragraph(SheetX, y, c.SeasonFinished ? SheetInner : LeftW, last, theme.note, MenuTheme.Ink) + 16;

            // Takvim: kalan yere göre satır yüksekliği. Yarış planının altında (sağdaki kapı planı 780'de biter).
            float tableW = LeftW;
            theme.Text(SheetX, y, tableW, 30, "Takvim", theme.note, MenuTheme.Soft);
            theme.Right(SheetX, y, tableW, 30, "Derecen", theme.note, MenuTheme.Soft);
            y += 34;
            theme.Line(SheetX, y, tableW);
            float rowH = Mathf.Min(44f, (H - 40f - y) / Mathf.Max(1, c.calendar.Count));
            for (int i = 0; i < c.calendar.Count; i++, y += rowH)
            {
                var r = c.calendar[i];
                bool next = i == c.raceIndex;
                var def = TrackCatalog.Find(r.trackId);
                var col = next || i > c.raceIndex ? MenuTheme.Ink : MenuTheme.Soft;
                theme.Text(SheetX, y, 40, rowH, $"{i + 1}", theme.row, MenuTheme.Soft);
                theme.Text(SheetX + 44, y, tableW, rowH, def != null ? def.name : "Test Pisti", next ? theme.strong : theme.row, col);
                string res = i < c.raceIndex ? (r.playerRank > 0 ? $"{r.playerRank}." : r.playerRank == -2 ? "İlk 30 dışı" : r.playerRank < 0 ? "Bitiremedin" : "Koşuldu") : next ? "Sırada" : "";
                theme.Right(SheetX, y, tableW, rowH, res, theme.row, next ? MenuTheme.Red : MenuTheme.Ink);
            }
        }

        static string LastRaceText(RaceReport r)
        {
            if (r == null || r.rank == 0) return null;
            var d = TrackCatalog.Find(r.trackId);
            string where = d != null ? d.name : "Son yarış";
            string s = r.rank > 0 ? $"{where} yarışını {r.rank}. bitirdin: {r.racePoints} puan, {r.xp} XP."
                : r.rank == -2 ? $"{where} yarışında ilk 30'a giremedin, ikinci manşa kalamadın. {r.xp} XP aldın."
                : $"{where} yarışını bitiremedin, {r.xp} XP aldın.";
            if (r.skillPoints > 0) s += r.skillPoints == 1 ? " Bir yetenek puanı kazandın." : $" {r.skillPoints} yetenek puanı kazandın.";
            if (r.sponsorsDone.Count > 0) s += $" {string.Join(" ve ", r.sponsorsDone)} hedefi tuttu, kasana {Money(r.sponsorMoney)} girdi.";
            return s;
        }

        void DrawStandings(List<StandingEntry> table, string title, float y, int rows)
        {
            theme.Text(SheetX, y, SheetInner, 60, title, theme.page, MenuTheme.Ink);
            y += 74;
            if (table.Count == 0)
            {
                theme.Paragraph(SheetX, y, SheetInner, "Sezonun ilk yarışı henüz koşulmadı. Tablo ilk yarıştan sonra dolar.", theme.row, MenuTheme.Ink);
                return;
            }
            theme.Text(SheetX + 60, y, 300, 30, "Sporcu", theme.note, MenuTheme.Soft);
            theme.Text(SheetX + 350, y, 80, 30, "Ülke", theme.note, MenuTheme.Soft);
            theme.Right(SheetX, y, 470, 30, "Puan", theme.note, MenuTheme.Soft);
            theme.Right(SheetX, y, 545, 30, "1.lik", theme.note, MenuTheme.Soft);
            theme.Right(SheetX, y, SheetInner, 30, "Podyum", theme.note, MenuTheme.Soft);
            y += 34;
            theme.Line(SheetX, y, SheetInner);
            y += 4;
            int me = table.FindIndex(e => e.isPlayer), shown = Mathf.Min(rows, table.Count);
            for (int i = 0; i < shown; i++, y += 41) StandingRow(y, i, table[i]);
            if (me >= shown)
            {
                theme.Line(SheetX, y + 4, SheetInner);
                StandingRow(y + 10, me, table[me]);
            }
        }

        void StandingRow(float y, int i, StandingEntry e)
        {
            const float h = 40;
            if (e.isPlayer) theme.Fill(new Rect(SheetX - 16, y, SheetInner + 32, h), MenuTheme.Red);
            var strong = e.isPlayer ? Color.white : MenuTheme.Ink;
            var soft = e.isPlayer ? Color.white : MenuTheme.Soft;
            theme.Right(SheetX, y, 40, h, $"{i + 1}", theme.row, soft);
            theme.Text(SheetX + 60, y, 290, h, e.name, theme.row, strong);
            theme.Text(SheetX + 350, y, 80, h, e.country, theme.row, soft);
            theme.Right(SheetX, y, 470, h, $"{e.points}", theme.row, strong);
            theme.Right(SheetX, y, 545, h, e.wins > 0 ? $"{e.wins}" : "", theme.row, soft);
            theme.Right(SheetX, y, SheetInner, h, e.podiums > 0 ? $"{e.podiums}" : "", theme.row, soft);
        }

        // ------------------------------------------------------------ Yetenekler

        void DrawSkills(CareerState c)
        {
            var g = c.progress;
            theme.Text(SheetX, 48, SheetInner, 60, "Yetenekler", theme.page, MenuTheme.Ink);
            string s = g.pointsFree > 0 ? $"Dağıtacak {g.pointsFree} puanın var." : "Dağıtacak puanın yok.";
            s += g.Maxed ? " Bütün yeteneklerin tavanda." : $" Sonraki puana {g.NextPointCost - g.xp} XP kaldı.";
            theme.Text(SheetX, 112, SheetInner, 34, s, theme.row, MenuTheme.Ink);
            theme.Fill(new Rect(SheetX, 156, SheetInner, 8), MenuTheme.Rule);
            theme.Fill(new Rect(SheetX, 156, SheetInner * (g.Maxed ? 1f : Mathf.Clamp01(g.xp / (float)g.NextPointCost)), 8), MenuTheme.Ink);

            float y = 200;
            for (int i = 0; i < SkillInfo.Count; i++, y += 134)
            {
                var k = (Skill)i;
                int level = g.Level(k);
                theme.Text(SheetX, y, 300, 36, SkillInfo.Name(k), theme.strong, MenuTheme.Ink);
                theme.Text(SheetX, y + 36, SheetInner, 28, level == 0 ? SkillInfo.Description(k) : SkillInfo.Effect(k, level), theme.note, MenuTheme.Soft);
                theme.Gates(SheetX, y + 74, level, SkillInfo.MaxLevel);
                if (level >= SkillInfo.MaxLevel) theme.Right(SheetX, y + 70, SheetInner, 36, "Tavanda", theme.note, MenuTheme.Soft);
                else if (g.pointsFree > 0 && theme.Link(new Rect(SheetX + SheetInner - 130, y + 66, 130, 42), "Geliştir"))
                {
                    if (g.Improve(k)) CareerSession.Save();
                }
                theme.Line(SheetX, y + 118, SheetInner);
            }

            int left = PlayerProgress.CampsPerSeason - g.campsThisSeason, cost = PlayerProgress.CampCost(c.tier);
            theme.Text(SheetX, y + 2, 300, 36, "Antrenman kampı", theme.strong, MenuTheme.Ink);
            string camp = left <= 0 ? "Bu sezonki iki kamp hakkını da kullandın."
                : g.money < cost ? $"{Money(cost)} tutuyor, kasanda yeterince para yok."
                : $"{Money(cost)} karşılığında {PlayerProgress.CampXp} XP. Bu sezon {left} hakkın var.";
            theme.Text(SheetX, y + 38, SheetInner, 28, camp, theme.note, MenuTheme.Soft);
            if (g.CanCamp(c.tier) && theme.Link(new Rect(SheetX + SheetInner - 130, y + 10, 130, 42), "Kampa git"))
            {
                g.GoToCamp(c.tier);
                CareerSession.Save();
            }
        }

        // ------------------------------------------------------------ Sponsorlar

        void DrawSponsors(CareerState c)
        {
            var g = c.progress;
            theme.Text(SheetX, 48, SheetInner, 60, "Sponsorlar", theme.page, MenuTheme.Ink);
            float y = theme.Paragraph(SheetX, 112, SheetInner, g.contracts.Count == 0
                ? "Sezon boyunca en çok iki sponsorla çalışabilirsin. Hedefi tutturursan ödül hemen kasana girer, tutturamazsan yalnız imza parası sende kalır."
                : "Hedefler sezon sonuna kadar geçerli.", theme.note, MenuTheme.Soft) + 22;

            foreach (var k in g.contracts)
            {
                SponsorRow(ref y, k);
                bool done = k.state == SponsorState.Tamam;
                theme.Right(SheetX, y - 104, SheetInner, 34, k.ProgressText, done ? theme.strong : theme.row, done ? MenuTheme.Blue : MenuTheme.Ink);
            }
            if (g.offers.Count == 0) return;
            bool full = g.contracts.Count >= PlayerProgress.MaxContracts;
            theme.Text(SheetX, y + 6, SheetInner, 34, full ? "Diğer teklifler (yerin dolu)" : "Teklifler", theme.strong, MenuTheme.Ink);
            y += 54;
            theme.Line(SheetX, y - 8, SheetInner);
            SponsorContract sign = null;
            foreach (var k in g.offers)
            {
                SponsorRow(ref y, k);
                GUI.enabled = !full;
                if (theme.Link(new Rect(SheetX + SheetInner - 110, y - 104, 110, 42), "İmzala")) sign = k;
                GUI.enabled = true;
            }
            if (sign != null && g.Sign(sign)) CareerSession.Save();
        }

        void SponsorRow(ref float y, SponsorContract k)
        {
            theme.Text(SheetX, y, SheetInner - 130, 36, $"{k.brand}, {k.trade}", theme.strong, MenuTheme.Ink);
            theme.Text(SheetX, y + 38, SheetInner - 130, 30, k.GoalText + ".", theme.row, MenuTheme.Ink);
            var item = CosmeticCatalog.Find(k.cosmeticId);
            string pay = $"Ödül {Money(k.reward)}, imza parası {Money(k.signingBonus)}" + (item != null ? $", ayrıca {item.name.ToLower(Tr)}" : "");
            theme.Text(SheetX, y + 70, SheetInner, 28, pay, theme.note, MenuTheme.Soft);
            theme.Line(SheetX, y + 108, SheetInner);
            y += 122;
        }

        // ------------------------------------------------------------ Dolap

        static readonly string[] SlotNames = { "Tulum", "Kask", "Gözlük" };

        void DrawWardrobe(CareerState c)
        {
            var g = c.progress;
            theme.Text(SheetX, 48, SheetInner, 60, "Dolap", theme.page, MenuTheme.Ink);
            for (int i = 0; i < 3; i++)
                if (theme.Item(new Rect(SheetX - 24 + i * 180, 124, 168, 46), SlotNames[i], theme.row, i, (int)wardrobeSlot == i)) { wardrobeSlot = (CosmeticSlot)i; wardrobePick = null; }

            var items = CosmeticCatalog.All.Where(x => x.slot == wardrobeSlot).ToList();
            var pick = CosmeticCatalog.Find(wardrobePick) ?? CosmeticCatalog.Find(g.Worn(wardrobeSlot));
            float y = 204;
            for (int i = 0; i < items.Count; i++, y += 58)
            {
                var it = items[i];
                string state = g.Worn(it.slot) == it.id ? "Üzerinde" : g.Owns(it.id) ? "Senin" : it.source == CosmeticSource.Magaza ? Money(it.price) : "Kazanılır";
                if (theme.Item(new Rect(SheetX - 24, y, SheetInner + 48, 48), "", theme.row, i, it.id == pick.id, state, theme.row)) wardrobePick = it.id;
                Swatch(new Rect(SheetX, y + 8, 60, 32), it);
                theme.Text(SheetX + 80, y, 300, 48, it.name, theme.row, it.id == pick.id ? Color.white : MenuTheme.Ink);
            }

            var act = new Rect(SheetX, 920, SheetInner, 74);
            if (g.Worn(pick.slot) == pick.id) theme.Text(act, "Yarışlara bununla çıkıyorsun.", theme.row, MenuTheme.Soft);
            else if (g.Owns(pick.id)) { if (theme.Primary(act, "Giy")) { g.Wear(pick.id); CareerSession.Save(); } }
            else if (pick.source != CosmeticSource.Magaza) theme.Paragraph(act.x, act.y + 10, act.width, pick.howTo, theme.row, MenuTheme.Ink);
            else if (g.money < pick.price) theme.Text(act, $"{Money(pick.price - g.money)} eksiğin var.", theme.row, MenuTheme.Red);
            else if (theme.Primary(act, $"{Money(pick.price)} öde ve giy")) { if (g.Buy(pick.id)) g.Wear(pick.id); CareerSession.Save(); }
        }

        void Swatch(Rect r, CosmeticItem it)
        {
            theme.Fill(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), MenuTheme.Snow);
            if (it.slot != CosmeticSlot.Tulum) { theme.Fill(r, SkierCosmetics.ToColor(it.main)); return; }
            theme.Fill(new Rect(r.x, r.y, 30, r.height), SkierCosmetics.ToColor(it.main));
            theme.Fill(new Rect(r.x + 30, r.y, 16, r.height), SkierCosmetics.ToColor(it.ink));
            theme.Fill(new Rect(r.x + 46, r.y, 14, r.height), SkierCosmetics.ToColor(it.side));
        }

        // ------------------------------------------------------------ Sezon sonu

        void DrawSummary()
        {
            var s = lastSummary;
            float cw = ColumnW - 2 * Pad;
            float y = theme.Paragraph(Pad, 52, cw, $"{SeasonName.Of(s.season)} sezonu bitti", theme.page, MenuTheme.Ink);
            y = theme.Paragraph(Pad, y + 16, cw, s.rank > 0 ? $"{LeagueTierNames.Of(s.tier)} sezonunu {s.points} puanla {s.rank}. bitirdin." : $"{LeagueTierNames.Of(s.tier)} sezonunda derece alamadın.", theme.row, MenuTheme.Ink);
            string next = s.promoted ? $"{LeagueTierNames.Dative(s.nextTier)} yükseldin."
                : s.tier == LeagueTier.DunyaKupasi ? "Gelecek sezon da Dünya Kupası'ndasın."
                : $"Yükselmek için ilk üç gerekiyordu, {LeagueTierNames.Locative(s.nextTier)} devam ediyorsun.";
            y = theme.Paragraph(Pad, y + 10, cw, next, theme.row, s.promoted ? MenuTheme.Blue : MenuTheme.Ink);
            foreach (var k in s.sponsors)
                y = theme.Paragraph(Pad, y + 14, cw, k.state == SponsorState.Tamam ? $"{k.brand} hedefi tuttu: {Money(k.reward)}." : $"{k.brand} hedefi tutmadı.", theme.note, MenuTheme.Soft);
            foreach (var it in s.unlocked.Select(CosmeticCatalog.Find).Where(x => x != null))
                y = theme.Paragraph(Pad, y + 14, cw, $"Dolabına yeni {SlotNames[(int)it.slot].ToLower(Tr)} geldi: {it.name}.", theme.note, MenuTheme.Blue);
            if (s.promotedGenerated.Count > 0)
                y = theme.Paragraph(Pad, y + 14, cw, $"Seninle birlikte lig atlayanlar: {string.Join(", ", s.promotedGenerated.Take(6))}.", theme.note, MenuTheme.Soft);
            if (theme.Primary(new Rect(Pad - 24, Mathf.Max(y + 40, 560), cw + 48, 74), "Yeni sezona geç")) { Go(Screen.Hub); return; }
            DrawStandings(s.finalStandings, "Son puan durumu", 48, 20);
        }

        // ------------------------------------------------------------ Müzik

        void DrawMusic()
        {
            var m = MenuMusic.Instance;
            if (m == null || !m.HasMusic) return;
            float y = H - 122, cw = ColumnW - 2 * Pad;
            theme.Line(Pad, y, cw);
            string song = m.Muted ? "Müzik kapalı" : m.CurrentName;
            if (song.Length > 34) song = song.Substring(0, 33) + "…";
            theme.Text(Pad, y + 12, cw, 30, song, theme.note, m.Muted ? MenuTheme.Soft : MenuTheme.Ink);
            GUI.enabled = !m.Muted;
            m.Volume = theme.Slider(new Rect(Pad, y + 58, 170, 24), m.Volume);
            GUI.enabled = true;
            if (theme.Link(new Rect(Pad + 200, y + 50, 96, 38), "Sonraki")) m.Next();
            if (theme.Link(new Rect(Pad + 308, y + 50, 96, 38), m.Muted ? "Aç" : "Sustur")) m.Muted = !m.Muted;
        }
    }
}
