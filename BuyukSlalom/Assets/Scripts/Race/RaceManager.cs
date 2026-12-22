using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BuyukSlalom
{
    /// <summary>Zorluk: kazanan sürenin referans süreye oranı. Çaylak sonradan eklendi (kayıtlı değerler değişmesin diye sonda).</summary>
    /// <summary>Kayıtlı değerler değişmez (kariyer kayıtları); yeni seviyeler sona eklenir. Sıralı liste: DifficultyOrder.</summary>
    public enum Difficulty { Kolay = 0, Normal = 1, Zor = 2, Gercekci = 3, Caylak = 4, CokZor = 5, Uzman = 6 }

    /// <summary>
    /// Bir büyük slalom yarışını yönetir: 2 manş, start sırası, kapı kontrolü (kaçırılan kapı = zaman cezası),
    /// ara zamanlar, AI süreleri, sonuç tabloları. M1 arayüzü IMGUI ile çizilir.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public partial class RaceManager : MonoBehaviour
    {
        public TrackLayout track;
        public SkierController skier;
        public FollowCamera followCamera;

        [Header("Oyuncu")]
        public string playerName = "Oyuncu";
        public string playerCountry = "TUR";

        [Header("Yarış")]
        public Difficulty difficulty = Difficulty.Normal;
        [Tooltip("Kaçırılan kapı başına eklenen süre (s). Gerçek GS'de kaçırılan kapı diskalifiyedir; oyunda manş devam eder.")]
        public float gateMissPenalty = 2f;
        public int fieldSize = 30;
        [Tooltip("0 = her yarışta rastgele")] public int seed = 0;
        public float countdownTime = 3f;
        public float startSpeed = 4f;

        enum Phase { PreRun, Countdown, Running, PostRun, Final }

        class Entry
        {
            public string name, country;
            public bool isPlayer;
            public Athlete athlete;
            public int bib;
            public float[] time = { -1f, -1f };
            public bool[] dnf = new bool[2];
            public int[] misses = new int[2];
            public float[][] splits = new float[2][];
            public float Total => time[0] >= 0f && time[1] >= 0f ? time[0] + time[1] : -1f;
        }

        Phase phase;
        int run;
        readonly List<Entry> entries = new List<Entry>();
        Entry player;
        List<Entry> order = new List<Entry>();
        int playerOrderIndex;
        float runTimer, countdown, postRunDelay;
        float runPenalty;   // bu manşta kaçırılan kapıların toplam cezası (s)
        int runMisses;
        // Kapı temasları: bu manştaki sayı; ekranda kısa işaret (temas noktası, kalan süre, direğe mi çarptı).
        int runContacts;
        float contactFlash;
        Vector3 contactPoint;
        bool contactPole;
        /// <summary>Manşın geçerli süresi: geçen süre + kapı cezaları.</summary>
        float RunTime => runTimer + runPenalty;
        int nextGate, splitIndex;
        float[] playerSplits;
        Vector3 prevPos;
        System.Random rng;

        string message; Color messageColor = Color.white; float messageTimer;
        string splitText; Color splitColor; float splitTimer;
        string resultText; Color resultColor;

        /// <summary>
        /// En zor seviyenin kazananı botun süresinde iner, Kolay'ınki oyuncunun ritminde (TrackLayout.EasyTime); aradaki seviyeler
        /// eşit adımlarla dizilir. Test pistinde adım 5,1 s (44,5 → 70 s); kısa ve yumuşak pistlerde 2,5 s'ye iner, Final'de 7 s.
        /// 30 kişilik alanda iki manş toplamıyla (simülasyon) kazanan süresinde inen oyuncu ortalama 2. olur (1–4).
        /// </summary>
        float DifficultyStep => (track.EasyRatio - 1f) / DifficultySteps(Difficulty.Kolay);
        const int DifficultyMax = 6;

        /// <summary>Gerçekçi'den (dünya kupası, bot = 0) uzaklık, adım cinsinden.</summary>
        static int DifficultySteps(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Caylak: return 6;
                case Difficulty.Kolay: return 5;
                case Difficulty.Normal: return 4;
                case Difficulty.Zor: return 3;
                case Difficulty.CokZor: return 2;
                case Difficulty.Uzman: return 1;
                default: return 0;
            }
        }

        /// <summary>Kazanan süresinin referans (bot) süresine oranı.</summary>
        float DifficultyMultiplier => 1f + DifficultyStep * DifficultySteps(difficulty);

        /// <summary>Seçili fizik modeline göre referans (kazanan) süre: gerçekçi model için ayrı ölçüm varsa o kullanılır.</summary>
        float ReferenceTime => skier.physicsModel == PhysicsModel.Gercekci && track.referenceTimeRealistic > 0f
            ? track.referenceTimeRealistic : track.referenceTime;

        /// <summary>Kolaydan zora sıralı zorluklar (seçim döngüsü için).</summary>
        static readonly Difficulty[] DifficultyOrder =
            { Difficulty.Caylak, Difficulty.Kolay, Difficulty.Normal, Difficulty.Zor, Difficulty.CokZor, Difficulty.Uzman, Difficulty.Gercekci };

        public static string DifficultyName(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Caylak: return "Çaylak";
                case Difficulty.CokZor: return "Çok Zor";
                case Difficulty.Gercekci: return "Gerçekçi";
                default: return d.ToString();
            }
        }

        /// <summary>Hızlı yarışta son seçilen zorluk (Z). İlk açılışta Kolay.</summary>
        const string DifficultyPrefKey = "BuyukSlalom.HizliYarisZorluk";

        string PhysicsName => skier.physicsModel == PhysicsModel.Gercekci ? "Gerçekçi" : "Klasik";

        bool career;
        string raceTitle;
        List<Athlete> careerRivals;

        void Start()
        {
            if (followCamera == null && Camera.main != null) followCamera = Camera.main.GetComponent<FollowCamera>();
            rng = seed == 0 ? new System.Random() : new System.Random(seed);
            skier.Fell += OnSkierFell;
            GateFlex.Hit += OnGateContact;
            skier.physicsModel = SkierController.PreferredModel;
            skier.ApplySnow(track.snowGrip, track.snowFriction);

            raceTitle = track.DisplayName;
            difficulty = (Difficulty)Mathf.Clamp(PlayerPrefs.GetInt(DifficultyPrefKey, (int)Difficulty.Kolay), 0, DifficultyMax);
            var cs = CareerSession.Current;
            if (CareerSession.InRace && cs != null && !cs.SeasonFinished)
            {
                career = true;
                playerName = cs.player.name;
                playerCountry = cs.player.country;
                difficulty = (Difficulty)Mathf.Clamp(cs.difficulty, 0, DifficultyMax);
                careerRivals = CareerSession.BuildRivals();
                fieldSize = careerRivals.Count + 1;
                raceTitle = $"{cs.CurrentRace.name}, {track.DisplayName}, {Core.SeasonName.Of(cs.season)}";
            }

            // Görünüm: kariyerde karakter yaratmadaki seçimler; hızlı yarışta varsayılan (buğday ten, kısa kahverengi saç).
            var look = skier.GetComponent<SkierAppearance>();
            if (look == null) look = skier.gameObject.AddComponent<SkierAppearance>();
            if (career) look.Apply(cs.player.skinTone, cs.player.hairStyle, cs.player.hairColor);
            else look.Apply(1, 0, 1);
            // Yetenekler ve dolap yalnız kariyerde: hızlı yarış herkes için aynı fizikle koşulur.
            if (career)
            {
                skier.ApplySkills(cs.progress.Effects);
                var wear = skier.GetComponent<SkierCosmetics>();
                if (wear == null) wear = skier.gameObject.AddComponent<SkierCosmetics>();
                wear.Wear(cs.progress.suit, cs.progress.helmet, cs.progress.goggles);
            }

            foreach (var tb in FindObjectsByType<TimingBoard>())
            {
                if (tb.kind == TimingBoard.Kind.SonucEkrani) resultsBoard = tb;
                else board = tb;
            }
            replay = gameObject.AddComponent<RunReplay>();
            inspection = gameObject.AddComponent<CourseInspection>();
            ghost = skier.GetComponent<GhostRun>();
            if (ghost == null) ghost = skier.gameObject.AddComponent<GhostRun>(); // ?? Unity'nin sahte null'ını görmez
            ghost.Init(skier, track.trackName, skier.physicsModel);

            weather = WeatherLook.Ensure();
            weather.SetNight(track.night);
            weather.Apply(career ? WeatherLook.ForRace(raceTitle, track.weatherBias) : WeatherLook.Current);

            CreateField();
            BeginRun(0);
        }

        void OnDestroy()
        {
            ui?.Release();
            Cursor.visible = true;
            if (skier != null) skier.Fell -= OnSkierFell;
            GateFlex.Hit -= OnGateContact;
        }

        void OnGateContact(GateFlex.Contact c)
        {
            if (phase != Phase.Running) return;
            runContacts++;
            contactFlash = 0.75f;
            contactPoint = c.point;
            contactPole = c.pole;
        }

        // ---------------------------------------------------------------- Yarış akışı

        void CreateField()
        {
            entries.Clear();
            player = new Entry { name = playerName, country = playerCountry, isPlayer = true };
            entries.Add(player);
            var rivals = career ? careerRivals : AthleteSimulator.CreatePlaceholderField(fieldSize - 1, rng);
            foreach (var a in rivals)
                entries.Add(new Entry { name = a.name, country = a.country, athlete = a });
        }

        void ResetResults()
        {
            foreach (var e in entries)
            {
                e.time = new[] { -1f, -1f };
                e.dnf = new bool[2];
                e.misses = new int[2];
                e.splits = new float[2][];
            }
        }

        Renderer raceWear;
        MaterialPropertyBlock wearBlock;

        /// <summary>
        /// Yarış izi (kapı hattındaki oluklar ve buz): 1. manşta ön koşucuların izi, 2. manşta 30 kişinin daha geçtiği
        /// için belirgin. Pist kurucunun "YarisCizgisi" nesnesine malzeme özelliği bloğuyla uygulanır.
        /// </summary>
        SkierAudio startAudio;
        WeatherLook weather;
        GhostRun ghost;

        RunReplay replay;
        CourseInspection inspection;
        TimingBoard board, resultsBoard;
        float resultsBoardTimer;
        string boardLine2 = ""; Color boardColor2 = Color.white; // bitişte: sıra ve lidere fark
        int boardSplitIndex = -1; float boardSplitDiff;
        float[] replayFrames; // son bitirilen inişin kaydı (DNF'de yok)

        // İniş analizi (bitiş ekranında sağdaki panel).
        float runMaxSpeed, runSkidTime;
        readonly List<(string text, Color color)> analysis = new List<(string, Color)>();

        /// <summary>Start saati: geri sayımın her saniyesinde kısa bip, çıkışta uzun bip.</summary>
        void StartBeep(bool final)
        {
            if (startAudio == null && skier != null) startAudio = skier.GetComponent<SkierAudio>();
            if (startAudio != null) startAudio.Beep(final);
        }

        void SetRaceWear(int r)
        {
            if (raceWear == null)
            {
                var go = GameObject.Find("YarisCizgisi");
                if (go == null) return;
                raceWear = go.GetComponent<Renderer>();
                wearBlock = new MaterialPropertyBlock();
            }
            if (raceWear == null) return;
            raceWear.GetPropertyBlock(wearBlock);
            wearBlock.SetColor("_BaseColor", new Color(1f, 1f, 1f, r == 0 ? 0.75f : 1f));
            raceWear.SetPropertyBlock(wearBlock);
        }

        void BeginRun(int r)
        {
            run = r;
            if (ghost != null) ghost.CancelRun();
            if (replay != null) replay.End();
            replayFrames = null;
            SetRaceWear(r);
            if (r == 0)
            {
                order = entries.OrderBy(_ => rng.Next()).ToList();
                order.Remove(player);
                int n = order.Count;
                order.Insert(n < 4 ? rng.Next(0, n + 1) : rng.Next(n / 4, (n * 3) / 4 + 1), player);
                for (int i = 0; i < order.Count; i++) order[i].bib = i + 1;
            }
            else
            {
                // 2. manş: 1. manşı bitirenler ters sırayla (en yavaş ilk, lider son)
                order = Qualifiers();
            }
            playerOrderIndex = order.IndexOf(player);
            // Baskı: 2. manşta önde start alan oyuncunun denge göstergesi daha hızlı dolar (Zihinsel yeteneği azaltır).
            skier.BalancePressure = career && r == 1 ? CareerSession.Current.progress.Effects.PressureFor(Rank(0, player)) : 0f;
            var bibNo = skier != null ? skier.GetComponentInChildren<BibNumber>() : null;
            if (bibNo != null) bibNo.SetNumber(player.bib);
            SimulateAi(r, order);
            resultText = null;
            ResetSkier();
            phase = Phase.PreRun;
        }

        List<Entry> Qualifiers() =>
            Core.RaceRules.SecondRunOrder(entries, e => e.time[0]);

        /// <summary>Oyuncu 1. manşı bitirdi ama ilk 30 dışında kaldı: 2. manşta start almaz.</summary>
        bool MissedCut => !player.dnf[0] && player.time[0] >= 0f && Rank(0, player) > Core.RaceRules.SecondRunSize;

        void SimulateAi(int r, List<Entry> list)
        {
            float winner = ReferenceTime * DifficultyMultiplier;
            foreach (var e in list)
            {
                if (e.isPlayer) continue;
                float? t = AthleteSimulator.SimulateRun(e.athlete, winner, rng, r);
                if (t.HasValue)
                {
                    e.time[r] = t.Value;
                    e.splits[r] = MakeSplits(t.Value);
                }
                else
                {
                    e.dnf[r] = true;
                }
            }
        }

        float[] MakeSplits(float total)
        {
            var s = new float[track.splitGates.Length];
            float last = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                int gi = Mathf.Clamp(track.splitGates[i], 0, track.gates.Count - 1);
                float frac = track.TimeFraction(track.gates[gi].z);
                float v = total * frac * (1f + AthleteSimulator.Gaussian(rng) * 0.002f);
                s[i] = last = Mathf.Max(last + 0.01f, v);
            }
            return s;
        }

        void ResetSkier()
        {
            Vector3 start = new Vector3(0f, track.GetHeight(2f), 2f);
            skier.ResetTo(start, Vector3.forward);
            if (followCamera != null) followCamera.SnapNow();
            nextGate = 0;
            splitIndex = 0;
            runTimer = 0f;
            runPenalty = 0f;
            runMisses = 0;
            runContacts = 0;
            playerSplits = new float[track.splitGates.Length];
            prevPos = skier.transform.position;
            splitTimer = 0f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var kb = Keyboard.current;
            var gp = Gamepad.current;
            bool confirm = clickNext || (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                           || (gp != null && gp.startButton.wasPressedThisFrame);
            bool replayKey = clickReplay || (kb != null && kb.tKey.wasPressedThisFrame);
            clickNext = clickReplay = false;
            // Kariyer yarışında yeniden başlatma yok (sonucu iyileştirmek için kullanılamasın).
            bool restart = !career && kb != null && kb.rKey.wasPressedThisFrame;
            // Keşif sürerken K / ESC / SPACE yalnız keşfi bitirir (ESC kariyerden çıkmaz, SPACE yarışı başlatmaz).
            if (inspection != null && inspection.Active)
            {
                if (phase != Phase.PreRun || confirm || (kb != null && (kb.kKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
                    || (gp != null && gp.buttonEast.wasPressedThisFrame))
                    inspection.End();
                if (messageTimer > 0f) messageTimer -= dt;
                return;
            }
            if (career && phase == Phase.PreRun && run == 0 && kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                CareerSession.AbandonRace();
                return;
            }
            // Hızlı yarış: start ekranında ve sonuç tablosunda ESC hızlı yarış menüsüne döner.
            if (!career && (phase == Phase.PreRun || phase == Phase.Final) && kb != null && kb.escapeKey.wasPressedThisFrame && CareerSession.LeaveQuickRace()) return;

            if (messageTimer > 0f) messageTimer -= dt;
            if (splitTimer > 0f) splitTimer -= dt;
            if (contactFlash > 0f) contactFlash -= dt;

            switch (phase)
            {
                case Phase.PreRun:
                    // K: parkur keşfi (her manştan önce).
                    if ((kb != null && kb.kKey.wasPressedThisFrame) || (gp != null && gp.buttonNorth.wasPressedThisFrame))
                    {
                        if (inspection.Begin(skier, followCamera != null ? followCamera.GetComponent<Camera>() : Camera.main, followCamera, track))
                            break;
                    }
                    // F: fizik modelini değiştir (yalnız 1. manş başlamadan; rakip süreleri yeni referansla yeniden hesaplanır).
                    if (run == 0 && kb != null && kb.fKey.wasPressedThisFrame)
                    {
                        skier.physicsModel = skier.physicsModel == PhysicsModel.Gercekci ? PhysicsModel.Klasik : PhysicsModel.Gercekci;
                        SkierController.PreferredModel = skier.physicsModel;
                        ghost.Init(skier, track.trackName, skier.physicsModel); // her fizik modelinin kendi hayaleti
                        ResetResults();
                        SimulateAi(0, order);
                        ShowMessage($"Fizik: {PhysicsName}", MenuTheme.Ink, 1.2f);
                    }
                    // G: hayalet aç/kapat.
                    if (kb != null && kb.gKey.wasPressedThisFrame)
                    {
                        GhostRun.Enabled = !GhostRun.Enabled;
                        ShowMessage(GhostRun.Enabled ? "Hayalet: açık" : "Hayalet: kapalı", MenuTheme.Ink, 1.2f);
                    }
                    // L: hava (yalnız hızlı yarışta, 1. manştan önce; kariyerde her yarışın havası belli).
                    if (!career && run == 0 && kb != null && kb.lKey.wasPressedThisFrame && weather != null)
                    {
                        weather.Apply(WeatherLook.Next(WeatherLook.Current));
                        ShowMessage($"Hava: {WeatherLook.Name(WeatherLook.Current)}", MenuTheme.Ink, 1.2f);
                    }
                    // Z: zorluk (yalnız hızlı yarışta, 1. manştan önce; kariyerde zorluk kariyer ayarıdır).
                    if (!career && run == 0 && kb != null && kb.zKey.wasPressedThisFrame)
                    {
                        int k = System.Array.IndexOf(DifficultyOrder, difficulty);
                        difficulty = DifficultyOrder[(k + 1) % DifficultyOrder.Length];
                        PlayerPrefs.SetInt(DifficultyPrefKey, (int)difficulty);
                        PlayerPrefs.Save();
                        ResetResults();
                        SimulateAi(0, order);
                        ShowMessage($"Zorluk: {DifficultyName(difficulty)}", MenuTheme.Ink, 1.2f);
                    }
                    if (confirm)
                    {
                        phase = Phase.Countdown;
                        countdown = countdownTime;
                        StartBeep(false);
                    }
                    break;

                case Phase.Countdown:
                    int shownBefore = Mathf.CeilToInt(countdown);
                    countdown -= dt;
                    if (countdown > 0f && Mathf.CeilToInt(countdown) < shownBefore) StartBeep(false);
                    if (countdown <= 0f)
                    {
                        StartBeep(true);
                        skier.Launch(startSpeed);
                        ghost.BeginRun();
                        runMaxSpeed = 0f;
                        runSkidTime = 0f;
                        analysis.Clear();
                        phase = Phase.Running;
                        runTimer = 0f;
                        runPenalty = 0f;
                        runMisses = 0;
                        runContacts = 0;
                        prevPos = skier.transform.position;
                        ShowMessage("Çık!", Green, 0.8f);
                    }
                    break;

                case Phase.Running:
                    runTimer += dt;
                    runMaxSpeed = Mathf.Max(runMaxSpeed, skier.Speed);
                    if (skier.IsSkidding) runSkidTime += dt;
                    CheckProgress(dt);
                    if (restart && phase == Phase.Running)
                    {
                        ghost.CancelRun();
                        ResetSkier();
                        phase = Phase.PreRun;
                    }
                    break;

                case Phase.PostRun:
                    // T: son inişin tekrarı (yayın kameraları). Tekrar sürerken T / SPACE / ESC yalnız tekrarı bitirir.
                    if (replay.Active)
                    {
                        if (confirm || replayKey || (kb != null && kb.escapeKey.wasPressedThisFrame)) replay.End();
                        break;
                    }
                    if (replayKey && replayFrames != null && postRunDelay <= 0f)
                    {
                        ghost.StopPlayback();
                        replay.Begin(replayFrames, skier, followCamera != null ? followCamera.GetComponent<Camera>() : Camera.main, followCamera, track);
                        break;
                    }
                    postRunDelay -= dt;
                    if (postRunDelay <= 0f && confirm)
                    {
                        if (run == 0 && !player.dnf[0] && !MissedCut) BeginRun(1);
                        else GoToFinal();
                    }
                    break;

                case Phase.Final:
                    if (career && confirm)
                    {
                        CareerSession.CompleteRace(entries.Select(e => new Core.Career.RaceResultEntry(
                            e.isPlayer ? Core.Career.CareerState.PlayerId : e.athlete.id ?? e.name,
                            e.name, e.country, e.isPlayer, e.Total)).ToList(), player.misses[0] + player.misses[1], MissedCut);
                    }
                    else if (!career && (confirm || restart))
                    {
                        ResetResults();
                        BeginRun(0);
                    }
                    break;
            }
        }

        void CheckProgress(float dt)
        {
            Vector3 p = skier.transform.position;
            float dz = p.z - prevPos.z;

            while (nextGate < track.gates.Count && p.z >= track.gates[nextGate].z)
            {
                var g = track.gates[nextGate];
                float t = dz > 1e-5f ? Mathf.InverseLerp(prevPos.z, p.z, g.z) : 1f;
                float x = Mathf.Lerp(prevPos.x, p.x, t);
                if (!g.Contains(x))
                {
                    // Kaçırılan kapı: manş devam eder, süreye ceza eklenir.
                    runMisses++;
                    runPenalty += gateMissPenalty;
                    ShowMessage($"{nextGate + 1}. kapı kaçırıldı: +{gateMissPenalty:0.#} s", Orange, 1.6f);
                }
                if (splitIndex < track.splitGates.Length && track.splitGates[splitIndex] == nextGate)
                {
                    float st = runTimer - dt * (1f - t) + runPenalty;
                    playerSplits[splitIndex] = st;
                    ShowSplit(splitIndex, st);
                    splitIndex++;
                }
                nextGate++;
            }

            if (p.z >= track.finishZ)
            {
                float t = dz > 1e-5f ? Mathf.InverseLerp(prevPos.z, p.z, track.finishZ) : 1f;
                PlayerFinish(runTimer - dt * (1f - t) + runPenalty);
                return;
            }
            prevPos = p;
        }

        void OnSkierFell(bool severe)
        {
            if (phase != Phase.Running) return;
            if (severe) PlayerDnf("Ağır düşüş");
            else ShowMessage("Düştün!", Orange, 1.5f);
        }

        void PlayerDnf(string reason)
        {
            player.dnf[run] = true;
            skier.Disqualify();
            ghost.CancelRun();
            resultText = $"{reason}, manş bitti";
            resultColor = MenuTheme.Red;
            ShowMessage(resultText, resultColor, 2.5f);
            EndPlayerRun();
        }

        void PlayerFinish(float t)
        {
            player.time[run] = t;
            player.misses[run] = runMisses;
            player.splits[run] = playerSplits;
            skier.Finish();

            float prev = run == 1 ? player.time[0] : 0f;
            float mine = prev + t;
            var rivals = RevealedFinishers(run).Where(e => !e.isPlayer).ToList();
            int rank = 1 + rivals.Count(e => Cumulative(e, run) < mine);
            CrowdCheer.FinishMood = CrowdCheer.MoodForRank(rank);
            float prevBest = ghost.BestTime;
            bool personalBest = ghost.EndRun(true, t);
            replayFrames = ghost.LastRun;
            if (rivals.Count > 0)
            {
                float best = rivals.Min(e => Cumulative(e, run));
                float d = mine - best;
                resultText = $"{FormatTime(t)}, {rank}. sıradasın, {(rank == 1 ? "en yakın rakibe" : "lidere")} {FormatDiff(d)}";
                resultColor = d <= 0f ? Green : MenuTheme.Red;
                boardLine2 = TimingBoard.Row($"{rank}.", FormatDiff(d));
                boardColor2 = d <= 0f ? Good : Bad;
            }
            else
            {
                resultText = $"{FormatTime(t)}, şimdilik lidersin";
                resultColor = Green;
                boardLine2 = TimingBoard.Row("1.", "LIDER");
                boardColor2 = Good;
            }
            BuildAnalysis(t);
            if (runMisses > 0)
                resultText += $". {runMisses} kapı kaçırdın, {runPenalty:0.#} saniye ceza eklendi";
            if (personalBest)
                resultText += prevBest > 0f ? $". Kişisel rekor ({FormatDiff(t - prevBest)})" : "";
            ShowMessage(resultText, resultColor, 3f);
            Debug.Log($"[BuyukSlalom] {run + 1}. manş süresi: {t:0.00} s (ceza {runPenalty:0.0} s, {runMisses} kapı, {runContacts} temas; referans {ReferenceTime:0.0} s, zorluk {difficulty}, fizik {PhysicsName})");
            EndPlayerRun();
        }

        void EndPlayerRun()
        {
            phase = Phase.PostRun;
            postRunDelay = 1.5f;
        }

        void GoToFinal()
        {
            if (run == 0)
            {
                // Oyuncu 1. manşta DNF oldu ya da ilk 30'a giremedi: 2. manşı AI'lar için tamamla.
                run = 1;
                order = Qualifiers();
                playerOrderIndex = -1;
                SimulateAi(1, order);
            }
            phase = Phase.Final;
        }

        // ---------------------------------------------------------------- Sıralama yardımcıları

        bool IsRevealed(Entry e, int r)
        {
            if (r < run) return true;
            if (r > run) return false;
            if (phase >= Phase.PostRun) return true;
            int i = order.IndexOf(e);
            return i >= 0 && i < playerOrderIndex;
        }

        float Cumulative(Entry e, int r) => r == 1 ? e.time[0] + e.time[1] : e.time[0];

        IEnumerable<Entry> RevealedFinishers(int r) =>
            entries.Where(e => e.time[r] >= 0f && (r == 0 || e.time[0] >= 0f) && IsRevealed(e, r));

        void LateUpdate()
        {
            // İniş sırasında fare imleci görünmez; tablolar tıklanabildiği için öteki ekranlarda geri gelir.
            Cursor.visible = phase != Phase.Countdown && phase != Phase.Running;
            UpdateBoard();
            resultsBoardTimer -= Time.deltaTime;
            if (resultsBoardTimer <= 0f)
            {
                resultsBoardTimer = 0.5f;
                UpdateResultsBoard();
            }
        }

        /// <summary>
        /// Bitiş alanındaki sonuç ekranı: başlık (manş ya da toplam) ve o ana kadar açıklanan ilk 5 (sıra, isim, süre).
        /// Oyuncu ilk 5'te değilse ve bitirdiyse son satırda kendi sırasıyla görünür; satırı yeşil yanar.
        /// </summary>
        void UpdateResultsBoard()
        {
            if (resultsBoard == null || entries == null) return;
            int w = resultsBoard.chars, n = resultsBoard.lines;
            var text = new string[n];
            var cols = new Color[n];
            bool final = phase == Phase.Final;
            int r = final ? 1 : run;
            text[0] = final ? "SONUC" : $"{r + 1}. MANS";
            cols[0] = TimingBoard.Amber;
            var list = (final ? entries.Where(e => e.Total >= 0f) : RevealedFinishers(r))
                .OrderBy(e => final ? e.Total : Cumulative(e, r)).ToList();
            int shownRows = n - 1;
            int playerIdx = list.IndexOf(player);
            for (int i = 0; i < shownRows; i++)
            {
                int k = i;
                if (i == shownRows - 1 && playerIdx >= shownRows) k = playerIdx; // oyuncu son satırda
                if (k >= list.Count) { text[i + 1] = ""; continue; }
                var e = list[k];
                string time = FormatTime(final ? e.Total : Cumulative(e, r));
                string left = k + 1 < 10 ? $"{k + 1}. " : $"{k + 1}.";
                int nameMax = Mathf.Max(3, w - left.Length - time.Length - 1);
                string nm = BoardName(e.name);
                if (nm.Length > nameMax) nm = nm.Substring(0, nameMax);
                text[i + 1] = TimingBoard.Row(left + nm, time, w);
                cols[i + 1] = e == player ? Good : TimingBoard.Dim;
            }
            resultsBoard.Show(text, cols);
        }

        /// <summary>Tablolarda soyadı (gerçek tablolar gibi); "Rakip 07" gibi numaralı adlar olduğu gibi kalır.</summary>
        static string BoardName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "";
            name = name.Trim();
            int sp = name.LastIndexOf(' ');
            if (sp <= 0) return name;
            string last = name.Substring(sp + 1);
            return last.Length > 0 && char.IsDigit(last[0]) ? name : last;
        }

        /// <summary>
        /// Bitiş tablosu: startta lider süresi ve sıradaki start numarası; inişte numara ve akan süre (onda bir),
        /// ara zamanda lidere fark; bitişte süre, sıra ve fark (ya da DNF). Final ekranında son durum kalır.
        /// </summary>
        void UpdateBoard()
        {
            if (board == null || player == null) return;
            string bib = player.bib.ToString();
            switch (phase)
            {
                case Phase.PreRun:
                case Phase.Countdown:
                {
                    var lead = RevealedFinishers(run).Where(e => !e.isPlayer).OrderBy(e => Cumulative(e, run)).FirstOrDefault();
                    board.Show(lead != null ? TimingBoard.Row("1.", FormatTime(Cumulative(lead, run))) : "", TimingBoard.Amber,
                        TimingBoard.Row("START", bib), TimingBoard.Amber);
                    break;
                }
                case Phase.Running:
                {
                    string ft = FormatTime(Mathf.Floor(RunTime * 10f) / 10f);
                    string l1 = TimingBoard.Row(bib, ft.Substring(0, ft.Length - 1));
                    if (splitTimer > 0f && boardSplitIndex >= 0)
                        board.Show(l1, TimingBoard.Amber, TimingBoard.Row($"ARA {boardSplitIndex + 1}", FormatDiff(boardSplitDiff)), boardSplitDiff <= 0f ? Good : Bad);
                    else
                        board.Show(l1, TimingBoard.Amber, "", TimingBoard.Amber);
                    break;
                }
                case Phase.PostRun:
                    if (player.dnf[run]) board.Show(TimingBoard.Row(bib, ""), TimingBoard.Amber, TimingBoard.Row("DNF", ""), Bad);
                    else board.Show(TimingBoard.Row(bib, FormatTime(player.time[run])), TimingBoard.Amber, boardLine2, boardColor2);
                    break;
            }
        }

        void ShowSplit(int i, float st)
        {
            float prev = run == 1 ? player.time[0] : 0f;
            float mine = prev + st;
            var rivals = RevealedFinishers(run).Where(e => !e.isPlayer && e.splits[run] != null && e.splits[run].Length > i).ToList();
            boardSplitIndex = -1;
            if (rivals.Count == 0)
            {
                splitText = $"{i + 1}. ara zaman {FormatTime(st)}";
                splitColor = MenuTheme.Ink;
            }
            else
            {
                float best = rivals.Min(e => (run == 1 ? e.time[0] : 0f) + e.splits[run][i]);
                float d = mine - best;
                splitText = $"{i + 1}. ara zaman {FormatTime(st)}, {FormatDiff(d)}";
                splitColor = d <= 0f ? Green : MenuTheme.Red;
                boardSplitIndex = i;
                boardSplitDiff = d;
            }
            splitTimer = 3f;
        }

        void ShowMessage(string m, Color c, float duration)
        {
            message = m;
            messageColor = c;
            messageTimer = duration;
        }

        static string FormatTime(float t)
        {
            if (t < 0f) return "-";
            int m = (int)(t / 60f);
            float s = t - m * 60;
            // Saat tabelası gibi her dilde noktalı.
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            return m > 0 ? $"{m}:{s.ToString("00.00", inv)}" : s.ToString("0.00", inv);
        }

        static string FormatDiff(float d) => (d >= 0f ? "+" : "-") + Mathf.Abs(d).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
    }
}
