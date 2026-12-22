using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BuyukSlalom
{
    /// <summary>
    /// Yarış ekranları (IMGUI): start, iniş göstergeleri, sonuç tabloları, tekrar ve parkur keşfi. Menüyle aynı düzen
    /// ve yazılar (MenuTheme): kar beyazı zemin, sütunlar, tek vurgu olarak kapı paneli.
    /// </summary>
    public partial class RaceManager
    {
        // Işıklı tabela renkleri (TimingBoard).
        static readonly Color Good = new Color(0.35f, 1f, 0.45f);
        static readonly Color Bad = new Color(1f, 0.4f, 0.35f);
        // Beyaz zemindeki karşılıkları: yeşil önde, kırmızı geride, turuncu uyarı.
        static readonly Color Green = new Color32(0x0E, 0x79, 0x3D, 0xFF);
        static readonly Color Orange = new Color32(0xB4, 0x55, 0x00, 0xFF);

        const float ScreenH = 1080f, StartW = 560f, Edge = 48f;
        const int MaxTableRows = 30;

        MenuTheme ui;
        GUIStyle timeStyle, countStyle;
        bool clickNext, clickReplay; // ekrandaki düğmeler; Update'te tuşlarla aynı yoldan işlenir

        string RunTitle => $"{track.trackName}, {run + 1}. manş";

        void OnGUI()
        {
            if (track == null || skier == null || player == null) return;
            if (ui == null) ui = new MenuTheme();
            if (!ui.Ready)
            {
                ui.Build();
                timeStyle = new GUIStyle(ui.name) { fontSize = 62 };
                countStyle = new GUIStyle(ui.name) { fontSize = 120, alignment = TextAnchor.MiddleCenter };
            }
            float s = Screen.height / ScreenH;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float W = Screen.width / s;

            switch (phase)
            {
                case Phase.PreRun:
                    if (inspection.Active) DrawInspection();
                    else DrawStart();
                    break;
                case Phase.Countdown:
                    DrawHud(W);
                    int n = Mathf.Max(1, Mathf.CeilToInt(countdown));
                    var c = new Rect(W * 0.5f - 110f, 250f, 220f, 150f);
                    ui.GatePanel(c, MenuTheme.Gate(n));
                    ui.Text(c, n.ToString(), countStyle, Color.white);
                    break;
                case Phase.Running: DrawHud(W); break;
                case Phase.PostRun:
                    if (replay.Active) DrawReplay();
                    else if (postRunDelay <= 0f) DrawRunResults(W);
                    else DrawHud(W);
                    break;
                case Phase.Final: DrawFinal(W); break;
            }

            bool table = phase == Phase.Final || (phase == Phase.PostRun && postRunDelay <= 0f);
            if (messageTimer > 0f && !table) Banner(W, phase == Phase.PreRun ? 60f : 210f, message, messageColor);
        }

        /// <summary>Ortada kısa bildirim: kapı paneli üstünde beyaz yazı.</summary>
        void Banner(float W, float y, string text, Color fill)
        {
            float left = phase == Phase.PreRun && !inspection.Active ? StartW : 0f;
            float w = ui.strong.CalcSize(new GUIContent(text)).x + 72f;
            var r = new Rect(left + (W - left - w) * 0.5f, y, w, 58f);
            ui.GatePanel(r, fill);
            ui.Text(r, text, ui.As(ui.strong, TextAnchor.MiddleCenter), Color.white);
        }

        // ------------------------------------------------------------ Start

        void DrawStart()
        {
            const float w = StartW - 2f * Edge;
            ui.Fill(new Rect(0, 0, StartW, ScreenH), MenuTheme.Paper);
            float y = ui.Paragraph(Edge, 48, w, track.trackName, ui.page, MenuTheme.Ink);
            y = ui.Paragraph(Edge, y + 4, w, career ? $"{CareerSession.Current.CurrentRace.name}, {run + 1}. manş" : $"Hızlı yarış, {run + 1}. manş", ui.row, MenuTheme.Ink) + 20;

            void Fact(string label, string value, string key = null)
            {
                ui.Text(Edge, y, w, 40, label, ui.row, MenuTheme.Soft);
                ui.Right(Edge, y, w - 44, 40, value, ui.row, MenuTheme.Ink);
                if (key != null)
                {
                    var k = new Rect(Edge + w - 30, y + 5, 30, 30);
                    ui.Fill(k, MenuTheme.Rule);
                    ui.Fill(new Rect(k.x + 2, k.y + 2, 26, 26), MenuTheme.Snow);
                    ui.Text(k, key, ui.As(ui.note, TextAnchor.MiddleCenter), MenuTheme.Ink);
                }
                y += 43;
            }
            bool first = run == 0;
            Fact("Start sıran", $"{playerOrderIndex + 1} / {order.Count}");
            if (!first) Fact("1. manşın", $"{FormatTime(player.time[0])}, {Rank(0, player)}. sıra");
            Fact("Zorluk", DifficultyName(difficulty), first && !career ? "Z" : null);
            Fact("Fizik", PhysicsName, first ? "F" : null);
            Fact("Hava", WeatherLook.ShortName(WeatherLook.Current), first && !career ? "L" : null);
            Fact("Hayalet", !GhostRun.Enabled ? "Kapalı" : ghost != null && ghost.HasGhost ? FormatTime(ghost.BestTime) : "İlk inişinden sonra", "G");
            if (skier.BalancePressure > 0f)
                y = ui.Paragraph(Edge, y + 8, w, $"Önde olmanın baskısı var: denge göstergen %{skier.BalancePressure * 100f:0} daha hızlı doluyor.", ui.note, Orange);

            y += 22;
            var done = RevealedFinishers(run).Where(e => !e.isPlayer).OrderBy(e => Cumulative(e, run)).Take(first ? 7 : 6).ToList();
            ui.Text(Edge, y, w, 34, done.Count == 0 ? "Senden önce inen yok" : first ? "Şu ana kadar en iyiler" : "İki manş toplamında en iyiler", ui.note, MenuTheme.Soft);
            y += 36;
            ui.Line(Edge, y, w);
            y += 4;
            for (int i = 0; i < done.Count; i++, y += 34)
            {
                var e = done[i];
                ui.Right(Edge, y, 24, 34, $"{i + 1}", ui.note, MenuTheme.Soft);
                ui.Text(Edge + 40, y, 270, 34, e.name, ui.note, MenuTheme.Ink);
                ui.Text(Edge + 300, y, 60, 34, e.country, ui.note, MenuTheme.Soft);
                ui.Right(Edge, y, w, 34, FormatTime(Cumulative(e, run)), ui.note, MenuTheme.Ink);
            }

            string help = "Sol ve sağ okla (ya da A, D) dön, basılı tuttukça dönüş sertleşir. Yukarı ok tuck, aşağı ok fren. " +
                $"Kaçırdığın her kapı sürene {gateMissPenalty:0.#} saniye ekler. K ile parkuru gezebilir, C ile kamerayı değiştirebilirsin." +
                (career ? first ? " ESC yarışı saymadan menüye döner." : "" : " R manşı baştan başlatır, ESC menüye döner.");
            var st = ui.As(ui.note, TextAnchor.UpperLeft, true);
            float hh = st.CalcHeight(new GUIContent(help), w);
            ui.Paragraph(Edge, 946 - hh, w, help, ui.note, MenuTheme.Soft);
            if (Next(new Rect(Edge - 24, 966, w + 48, 70), "Starta çık")) clickNext = true;
        }

        /// <summary>Ana düğme; sağında klavye karşılığı.</summary>
        bool Next(Rect r, string label)
        {
            bool click = ui.Primary(r, label);
            ui.Right(r.x + 24, r.y, r.width - 48, r.height, "Boşluk", ui.row, Color.white);
            return click;
        }

        // ------------------------------------------------------------ İniş

        void DrawHud(float W)
        {
            const float x = 24, w = 372, p = 20;
            ui.Fill(new Rect(x, 24, w, 184), MenuTheme.Paper);
            ui.Text(x + p, 34, w, 30, RunTitle, ui.note, MenuTheme.Soft);
            ui.Text(x + p, 62, w, 72, FormatTime(RunTime), timeStyle, MenuTheme.Ink);
            if (runMisses > 0) ui.Right(x + p, 72, w - 2 * p, 52, $"{runPenalty:0.#} s ceza", ui.note, MenuTheme.Red);
            // Kapı teması: kapı sayacı kısa bir an turuncuya döner ve değilen panelin üstünde küçük bir işaret yükselir.
            float cf = Mathf.Clamp01(contactFlash / 0.75f);
            ui.Text(x + p, 138, w, 36, $"{skier.Speed * 3.6f:0} km/sa", ui.row, MenuTheme.Ink);
            ui.Right(x + p, 138, w - 2 * p, 36, $"{Mathf.Min(nextGate, track.gates.Count)} / {track.gates.Count} kapı", ui.row, Color.Lerp(MenuTheme.Ink, Orange, cf));
            DrawContactMarker(cf);
            // Kenar yükü: dönüşün kenarın taşıyabileceği sınıra ne kadar yaklaştığı (çizginin ötesi = kayma).
            float load = Mathf.Clamp(skier.EdgeLoad, 0f, 1.25f), bw = w - 2 * p;
            ui.Fill(new Rect(x + p, 184, bw, 8), MenuTheme.Rule);
            ui.Fill(new Rect(x + p, 184, bw * load / 1.25f, 8), load < 0.8f ? MenuTheme.Ink : load < 1.02f ? Orange : MenuTheme.Red);
            ui.Fill(new Rect(x + p + bw * 0.8f - 1f, 180, 3, 16), MenuTheme.Ink);

            // Lider ve (2. manşta) oyuncunun ilk manşı
            var leader = RevealedFinishers(run).Where(e => !e.isPlayer).OrderBy(e => Cumulative(e, run)).FirstOrDefault();
            bool mine = run == 1 && player.time[0] >= 0f;
            const float lw = 440;
            float lx = W - 24 - lw, ly = 24;
            if (leader != null || mine) ui.Fill(new Rect(lx, ly, lw, 20 + (leader != null ? 38 : 0) + (mine ? 38 : 0)), MenuTheme.Paper);
            ly += 10;
            if (leader != null)
            {
                ui.Text(lx + p, ly, lw, 38, $"{leader.name}, {leader.country}", ui.row, MenuTheme.Ink);
                ui.Right(lx + p, ly, lw - 2 * p, 38, FormatTime(Cumulative(leader, run)), ui.row, MenuTheme.Ink);
                ly += 38;
            }
            if (mine)
            {
                ui.Text(lx + p, ly, lw, 38, "Senin 1. manşın", ui.row, MenuTheme.Soft);
                ui.Right(lx + p, ly, lw - 2 * p, 38, FormatTime(player.time[0]), ui.row, MenuTheme.Ink);
            }

            if (splitTimer > 0f) Banner(W, 120f, splitText, splitColor);

            // Denge
            const float dw = 440;
            float dx = (W - dw) * 0.5f, dy = ScreenH - 96;
            ui.Fill(new Rect(dx, dy, dw, 72), MenuTheme.Paper);
            ui.Text(dx + p, dy + 8, dw, 30, "Denge", ui.note, MenuTheme.Soft);
            string edge = skier.IsTucking ? "Tuck" : skier.IsSkidding ? "Kayıyor" : Mathf.Abs(skier.Steer) > 0.1f ? "Kenarda" : "";
            ui.Right(dx + p, dy + 8, dw - 2 * p, 30, edge, ui.note, skier.IsSkidding ? MenuTheme.Red : skier.IsTucking ? MenuTheme.Blue : Green);
            float b = Mathf.Clamp01(skier.Balance);
            ui.Fill(new Rect(dx + p, dy + 44, dw - 2 * p, 12), MenuTheme.Rule);
            ui.Fill(new Rect(dx + p, dy + 44, (dw - 2 * p) * b, 12), b < 0.5f ? Green : b < 0.8f ? Orange : MenuTheme.Red);
        }

        /// <summary>Değilen panelin üstünde ~0,75 s'de yükselip sönen "Temas" (direğe çarpmada "Direk") işareti.</summary>
        void DrawContactMarker(float k)
        {
            if (k <= 0f) return;
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 sp = cam.WorldToScreenPoint(contactPoint + Vector3.up * (1.3f + 0.6f * (1f - k)));
            if (sp.z <= 0.5f) return;
            float s = Screen.height / ScreenH;
            var r = new Rect(sp.x / s - 50f, (Screen.height - sp.y) / s - 18f, 100f, 36f);
            float a = Mathf.Clamp01(k * 1.6f);
            ui.Fill(r, new Color(Orange.r, Orange.g, Orange.b, a));
            ui.Text(r, contactPole ? "Direk" : "Temas", ui.As(ui.note, TextAnchor.MiddleCenter), new Color(1f, 1f, 1f, a));
        }

        void DrawInspection()
        {
            int total = track.gates.Count;
            ui.Fill(new Rect(24, 24, 480, 172), MenuTheme.Paper);
            ui.Text(44, 34, 440, 40, "Parkur keşfi", ui.strong, MenuTheme.Ink);
            ui.Text(44, 76, 440, 34, $"{Mathf.Min(inspection.NextGate + 1, total)} / {total} kapı, bitişe {Mathf.Max(0f, track.finishZ - inspection.Z):0} m", ui.row, MenuTheme.Ink);
            ui.Paragraph(44, 120, 440, "Yukarı ve aşağı ok hızı, yan oklar ve sağ fare bakışı değiştirir. K bitirir.", ui.note, MenuTheme.Soft);
        }

        void DrawReplay()
        {
            ui.Fill(new Rect(24, 24, 440, 116), MenuTheme.Paper);
            ui.Text(44, 34, 400, 48, "Tekrar" + (replay.Rate < 0.9f ? ", ağır çekim" : ""), ui.strong, MenuTheme.Ink);
            ui.Right(44, 34, 400, 48, FormatTime(Mathf.Min(replay.Time, replay.Duration)), ui.strong, MenuTheme.Ink);
            ui.Text(44, 88, 400, 34, "Shift ağır çekim, T bitirir", ui.note, MenuTheme.Soft);
        }

        // ------------------------------------------------------------ Sonuç tabloları

        int Rank(int r, Entry who)
        {
            float mine = Cumulative(who, r);
            return 1 + RevealedFinishers(r).Count(e => e != who && Cumulative(e, r) < mine);
        }

        void DrawRunResults(float W)
        {
            var rows = new List<string[]>();
            int hl = -1;
            var fin = RevealedFinishers(run).OrderBy(e => Cumulative(e, run)).ToList();
            float best = fin.Count > 0 ? Cumulative(fin[0], run) : 0f;
            for (int i = 0; i < fin.Count; i++)
            {
                var e = fin[i];
                if (e.isPlayer) hl = rows.Count;
                string gap = i == 0 ? "" : FormatDiff(Cumulative(e, run) - best);
                rows.Add(run == 0 ? new[] { $"{i + 1}", e.name, e.country, FormatTime(e.time[0]), gap }
                    : new[] { $"{i + 1}", e.name, e.country, FormatTime(e.time[1]), FormatTime(e.Total), gap });
            }
            foreach (var e in order.Where(e => e.dnf[run]))
            {
                if (e.isPlayer) hl = rows.Count;
                rows.Add(run == 0 ? new[] { "", e.name, e.country, "Bitiremedi", "" } : new[] { "", e.name, e.country, "Bitiremedi", "", "" });
            }
            bool second = run == 0 && !player.dnf[0] && !MissedCut;
            string line = resultText + (resultText.EndsWith(".") ? "" : ".");
            if (run == 0 && MissedCut) line += " İkinci manşa ilk 30 kalıyor.";
            float right = DrawTable(W, RunTitle, line, resultColor, run == 0 ? new[] { "1. manş", "Fark" } : new[] { "2. manş", "Toplam", "Fark" },
                rows, hl, second ? "İkinci manşa geç" : "Yarış sonucuna geç", replayFrames != null);
            DrawAnalysis(right + 16f, 24f);
        }

        void DrawFinal(float W)
        {
            var rows = new List<string[]>();
            int hl = -1;
            var fin = entries.Where(e => e.Total >= 0f).OrderBy(e => e.Total).ToList();
            float best = fin.Count > 0 ? fin[0].Total : 0f;
            for (int i = 0; i < fin.Count; i++)
            {
                var e = fin[i];
                if (e.isPlayer) hl = rows.Count;
                rows.Add(new[] { $"{i + 1}", e.name, e.country, FormatTime(e.time[0]), FormatTime(e.time[1]), FormatTime(e.Total), i == 0 ? "" : FormatDiff(e.Total - best) });
            }
            foreach (var e in entries.Where(e => e.Total < 0f).OrderBy(e => e.dnf[0] ? 2 : e.dnf[1] ? 0 : 1).ThenBy(e => e.time[0]))
            {
                if (e.isPlayer) hl = rows.Count;
                rows.Add(new[] { "", e.name, e.country, e.dnf[0] ? "Bitiremedi" : FormatTime(e.time[0]), e.dnf[1] ? "Bitiremedi" : "", "", "" });
            }
            int misses = player.misses[0] + player.misses[1];
            string line = player.Total >= 0f
                ? $"{FormatTime(player.Total)} toplamla {fin.IndexOf(player) + 1}. oldun." + (misses > 0 ? $" Süreye {misses} kapının {misses * gateMissPenalty:0.#} saniyelik cezası dahil." : "")
                : MissedCut ? $"İlk manşta {Rank(0, player)}. oldun, ikinci manşa ilk 30 kaldı." : "Yarışı bitiremedin.";
            DrawTable(W, $"{track.trackName}, yarış sonucu", line, player.Total >= 0f ? MenuTheme.Ink : MenuTheme.Red,
                new[] { "1. manş", "2. manş", "Toplam", "Fark" }, rows, hl, career ? "Kariyere dön" : "Yeni yarış", false);
        }

        /// <summary>Sonuç sayfası; sağ kenarını döndürür. Sayı sütunları sağa yaslıdır, oyuncunun satırı kapı kırmızısıdır.</summary>
        float DrawTable(float W, string title, string line, Color lineColor, string[] numbers, List<string[]> rows, int highlight, string next, bool canReplay)
        {
            // Kalabalık kadrolarda ilk 30 satır ve gerekiyorsa oyuncunun satırı gösterilir.
            if (rows.Count > MaxTableRows)
            {
                string[] More(int n) => new[] { "", $"ve {n} sporcu daha", "" }.Concat(numbers.Select(_ => "")).ToArray();
                var shown = rows.Take(MaxTableRows).ToList();
                int hidden = rows.Count - MaxTableRows;
                if (highlight >= MaxTableRows)
                {
                    if (hidden > 1) shown.Add(More(hidden - 1));
                    shown.Add(rows[highlight]);
                    highlight = shown.Count - 1;
                }
                else shown.Add(More(hidden));
                rows = shown;
            }
            const float rowH = 25.5f, nameX = 50, countryX = 350, numW = 122, top = 16;
            float inner = countryX + 70 + numbers.Length * numW, pw = inner + 2 * Edge;
            float x = Mathf.Max(16f, Mathf.Min((W - pw) * 0.5f, W - pw - 372f)) + Edge;
            float ph = 154 + rows.Count * rowH + 86;
            ui.Fill(new Rect(x - Edge, top, pw, ph), MenuTheme.Paper);
            ui.Text(x, top + 16, inner, 54, title, ui.page, MenuTheme.Ink);
            ui.Text(x, top + 74, inner, 32, line, ui.note, lineColor);

            float y = top + 114;
            ui.Text(x + nameX, y, 300, 28, "Sporcu", ui.note, MenuTheme.Soft);
            ui.Text(x + countryX, y, 70, 28, "Ülke", ui.note, MenuTheme.Soft);
            for (int c = 0; c < numbers.Length; c++) ui.Right(x + countryX + 70 + c * numW, y, numW, 28, numbers[c], ui.note, MenuTheme.Soft);
            y += 30;
            ui.Line(x, y, inner);
            y += 4;
            for (int r = 0; r < rows.Count; r++, y += rowH)
            {
                bool me = r == highlight;
                if (me) ui.Fill(new Rect(x - 16, y, inner + 32, rowH), MenuTheme.Red);
                Color ink = me ? Color.white : MenuTheme.Ink, soft = me ? Color.white : MenuTheme.Soft;
                ui.Right(x, y, 34, rowH, rows[r][0], ui.note, soft);
                ui.Text(x + nameX, y, 300, rowH, rows[r][1], ui.note, ink);
                ui.Text(x + countryX, y, 70, rowH, rows[r][2], ui.note, soft);
                for (int c = 0; c < numbers.Length; c++) ui.Right(x + countryX + 70 + c * numW, y, numW, rowH, rows[r][3 + c], ui.note, ink);
            }
            y += 14;
            if (Next(new Rect(x, y, 400, 56), next)) clickNext = true;
            if (canReplay && ui.Link(new Rect(x + inner - 190, y + 7, 190, 42), "Tekrarı izle (T)")) clickReplay = true;
            else if (!career && phase == Phase.Final) ui.Right(x, y, inner, 56, "ESC menüye döner", ui.note, MenuTheme.Soft);
            return x + inner + Edge;
        }

        /// <summary>
        /// İniş analizi: en yüksek hız, kayma oranı ve kişisel en iyiye göre kapı arası farklar (en çok kazanılan ve
        /// kaybedilen üçer bölüm). Karşılaştırma hayalet kayıtlarından yapılır.
        /// </summary>
        void BuildAnalysis(float t)
        {
            analysis.Clear();
            var dim = MenuTheme.Soft;
            analysis.Add(($"En yüksek hız: {runMaxSpeed * 3.6f:0} km/sa", MenuTheme.Ink));
            analysis.Add(($"Ortalama hız: {track.finishZ / Mathf.Max(t, 0.1f) * 3.6f:0} km/sa", MenuTheme.Ink));
            float skid = t > 0f ? Mathf.Clamp01(runSkidTime / t) : 0f;
            analysis.Add(($"Kayarak geçen süre: %{skid * 100f:0}", skid > 0.25f ? MenuTheme.Red : skid > 0.1f ? Orange : Green));
            analysis.Add(($"Temas edilen kapı: {runContacts} / {track.gates.Count}" + (runMisses > 0 ? $", kaçırılan: {runMisses}" : ""), MenuTheme.Ink));

            var cur = ghost.LastRun;
            var pb = ghost.PreviousBest;
            if (cur == null || pb == null)
            {
                analysis.Add(("", dim));
                analysis.Add(("Kapı kapı karşılaştırma", dim));
                analysis.Add(("sonraki inişinde çıkar.", dim));
                return;
            }
            var zs = new List<float>();
            foreach (var g in track.gates) zs.Add(g.z);
            zs.Add(track.finishZ);
            float[] a = GhostRun.CrossingTimes(cur, zs), b = GhostRun.CrossingTimes(pb, zs);
            var segs = new List<(int idx, float d)>();
            float pa = 0f, pbT = 0f;
            for (int i = 0; i < zs.Count; i++)
            {
                if (float.IsNaN(a[i]) || float.IsNaN(b[i])) break;
                segs.Add((i, (a[i] - pa) - (b[i] - pbT)));
                pa = a[i];
                pbT = b[i];
            }
            if (segs.Count == 0) return;
            string Name(int i) => i < track.gates.Count ? $"{i + 1}. kapı" : "Bitiş";
            analysis.Add(("", dim));
            analysis.Add(("Kişisel en iyiye göre:", dim));
            foreach (var s in segs.Where(s => s.d < -0.005f).OrderBy(s => s.d).Take(3))
                analysis.Add(($"{Name(s.idx)}: {FormatDiff(s.d)} s", Green));
            foreach (var s in segs.Where(s => s.d > 0.005f).OrderByDescending(s => s.d).Take(3))
                analysis.Add(($"{Name(s.idx)}: {FormatDiff(s.d)} s", MenuTheme.Red));
        }

        void DrawAnalysis(float x, float y)
        {
            if (analysis.Count == 0 || player.dnf[run]) return;
            const float w = 340f;
            ui.Fill(new Rect(x, y - 8f, w, 74f + analysis.Count * 30f), MenuTheme.Sheet);
            ui.Text(x + 24, y + 8, w - 48, 38, "İnişin", ui.strong, MenuTheme.Ink);
            for (int i = 0; i < analysis.Count; i++)
                ui.Text(x + 24, y + 52 + i * 30, w - 48, 30, analysis[i].text, ui.note, analysis[i].color);
        }
    }
}
