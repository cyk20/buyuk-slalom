using UnityEngine;
using UnityEngine.InputSystem;

namespace BuyukSlalom
{
    /// <summary>
    /// Kodla üretilen sesler (dış ses dosyası yok), ses iş parçacığında örnek örnek sentezlenir:
    /// - rüzgâr: hızla yükselen, alçak geçirgen süzülmüş gürültü ve hafif ıslık (hızın en etkili ipucu),
    /// - carving: kenar yüküyle artan ince, tiz kar hışırtısı,
    /// - kayma ve fren: tanecikli, kaba kazıma,
    /// - kapı teması: gövdenin panele çarptığı boğuk "tak", plastik bezin şaplaması ve panel sallanırken kısa çırpınma,
    /// - düşüş: boğuk darbe,
    /// - bitişe yaklaşırken seyirci uğultusu; bitiş çizgisinde kısa bir coşku kabarması,
    /// - start saati: geri sayımda kısa bipler, çıkışta uzun ve tiz bip (<see cref="Beep"/>).
    /// Bitiş alanındaki müzik ayrı: <see cref="FinishMusic"/>.
    /// M tuşu sesi açar/kapatır (tercih saklanır).
    /// </summary>
    public class SkierAudio : MonoBehaviour
    {
        public SkierController skier;
        [Range(0f, 1f)] public float masterVolume = 0.7f;

        const string MutePrefKey = "BuyukSlalom.SesKapali";

        // Ana iş parçacığından ses iş parçacığına aktarılan hedef değerler.
        volatile float tWind, tCarve, tSkid, tCrowd, tGain;
        volatile int thumpCount, beepCount;
        volatile bool beepLong;
        volatile float patStrength = 1f, hitStrength = 1f;
        volatile int hitCount;

        TrackLayout track;
        FinishMusic music;
        float prevZ, prevX;
        bool muted;
        float finishedAt = -100f;
        SkierState prevState;
        int sampleRate = 48000;

        // --- Ses iş parçacığı durumu ---
        uint rng = 0x9E3779B9u;
        float wind, carve, skid, crowd, gain;
        float windLp, windLp2, gust = 1f, gustTarget = 1f;
        Biquad whistle, hiss, scrape, crowdBand;
        float grain = 1f; int grainLeft;
        float thumpEnv, thumpPhase;
        int lastThump, lastHit;
        Biquad slapBand, flapBand;
        float hitEnv, slapEnv, flapEnv, hitPhase, flapPhase;
        float crowdMod, crowdModTarget = 0.6f; int crowdModLeft;
        int lastBeep, beepLeft, beepLen;
        float beepPhase, beepFreq;

        void Awake()
        {
            if (skier == null) skier = GetComponent<SkierController>();
            sampleRate = AudioSettings.outputSampleRate;
            muted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;

            whistle.SetBandPass(sampleRate, 1250f, 6f);
            hiss.SetBandPass(sampleRate, 3600f, 0.8f);
            scrape.SetBandPass(sampleRate, 950f, 0.9f);
            crowdBand.SetBandPass(sampleRate, 650f, 0.6f);
            slapBand.SetBandPass(sampleRate, 2400f, 1.4f);
            flapBand.SetBandPass(sampleRate, 3200f, 2.2f);

            // Ses kaynağı ayrı bir alt nesnede: önce AudioSource, sonra süzgeç (süzgeç zinciri sırası garanti).
            var go = new GameObject("Ses");
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            var clip = AudioClip.Create("SesTasiyici", sampleRate, 1, sampleRate, false);
            var ones = new float[sampleRate];
            for (int i = 0; i < ones.Length; i++) ones[i] = 1f;
            clip.SetData(ones, 0);
            src.clip = clip;
            src.loop = true;
            src.spatialBlend = 0f;
            src.playOnAwake = true;
            src.volume = 1f;
            go.AddComponent<AudioFilterRelay>().owner = this;
            src.Play();
        }

        void Start()
        {
            var rm = FindAnyObjectByType<RaceManager>();
            if (rm != null) track = rm.track;
            music = FinishMusic.Create(track);
            if (music != null) music.muted = muted;
            if (skier != null)
            {
                skier.Fell += OnFell;
                prevZ = skier.transform.position.z;
                prevX = skier.transform.position.x;
            }
            GateFlex.Hit += OnGateHit;
        }

        void OnDestroy()
        {
            if (skier != null) skier.Fell -= OnFell;
            GateFlex.Hit -= OnGateHit;
        }

        void OnGateHit(GateFlex.Contact c)
        {
            float v = new Vector2(c.velocity.x, c.velocity.z).magnitude;
            hitStrength = Mathf.Clamp(v / 18f, 0.5f, 1.3f) * (0.55f + 0.45f * c.closeness) * (c.pole ? 1.25f : 1f);
            hitCount++;
        }

        /// <summary>Start saati bibi: kısa (geri sayım) ya da uzun ve tiz (çıkış).</summary>
        public void Beep(bool final)
        {
            beepLong = final;
            beepCount++;
        }

        void OnFell(bool severe)
        {
            patStrength = severe ? 1.3f : 1f;
            thumpCount++;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.mKey.wasPressedThisFrame)
            {
                muted = !muted;
                PlayerPrefs.SetInt(MutePrefKey, muted ? 1 : 0);
                PlayerPrefs.Save();
                if (music != null) music.muted = muted;
            }
            if (skier == null) return;

            var state = skier.State;
            if (state == SkierState.Finished && prevState != SkierState.Finished) finishedAt = Time.time;
            prevState = state;
            bool moving = state == SkierState.Racing || state == SkierState.Finished || state == SkierState.Disqualified || state == SkierState.Fallen;
            float v = moving ? skier.Speed : 0f;
            float sv = Mathf.Clamp01(v / 30f);
            tWind = 0.32f * sv * sv;

            bool onSnow = moving && state != SkierState.Fallen;
            float load = Mathf.Clamp01(skier.EdgeLoad);
            tCarve = onSnow && !skier.IsSkidding ? 0.075f * Mathf.Clamp01(v / 20f) * (0.35f + 0.65f * load) : 0f;
            tSkid = onSnow && skier.IsSkidding ? (skier.IsBraking ? 0.42f : 0.3f) * Mathf.Clamp01(v / 14f) : 0f;
            if (state == SkierState.Fallen) tSkid = 0.25f * Mathf.Clamp01(v / 10f);

            Vector3 p = skier.transform.position;
            if (track != null)
            {
                float toFinish = track.finishZ - p.z;
                tCrowd = 0.16f * (1f - Mathf.Clamp01((toFinish - 20f) / 220f));
                // Bitişte coşku: uğultu ~3 saniyede eski seviyesine iner.
                float mood = CrowdCheer.FinishMood;
                tCrowd *= 1f + 1.1f * mood * Mathf.Exp(-(Time.time - finishedAt) / (1.5f + 1.5f * mood));
            }
            prevZ = p.z;
            prevX = p.x;
            tGain = muted || Time.timeScale <= 0f ? 0f : masterVolume;
        }

        uint NextU() { rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5; return rng; }
        float Noise() => (NextU() & 0xFFFFFF) / 8388608f - 1f;

        public void Generate(float[] data, int channels)
        {
            int frames = data.Length / channels;
            float inv = 1f / Mathf.Max(1, frames);
            float w0 = wind, c0 = carve, s0 = skid, cr0 = crowd, g0 = gain;
            float w1 = tWind, c1 = tCarve, s1 = tSkid, cr1 = tCrowd, g1 = tGain;
            if (thumpCount != lastThump) { lastThump = thumpCount; thumpEnv = 0.8f * patStrength; thumpPhase = 0f; }
            if (hitCount != lastHit)
            {
                lastHit = hitCount;
                float hs = hitStrength;
                hitEnv = 0.75f * hs; slapEnv = 0.6f * hs; flapEnv = 0.32f * hs;
                hitPhase = 0f; flapPhase = 0f;
            }
            if (beepCount != lastBeep)
            {
                lastBeep = beepCount;
                bool lng = beepLong;
                beepLen = beepLeft = (int)(sampleRate * (lng ? 0.5f : 0.13f));
                beepFreq = lng ? 1250f : 940f;
                beepPhase = 0f;
            }

            float sr = sampleRate;
            float windA = 1f - Mathf.Exp(-2f * Mathf.PI * (160f + 900f * Mathf.Sqrt(w1 / 0.32f)) / sr);
            float hitDecay = Mathf.Exp(-1f / (0.045f * sr)), slapDecay = Mathf.Exp(-1f / (0.03f * sr)), flapDecay = Mathf.Exp(-1f / (0.16f * sr));
            float thumpDecay = Mathf.Exp(-1f / (0.12f * sr));

            for (int i = 0; i < frames; i++)
            {
                float t = i * inv;
                float w = Mathf.Lerp(w0, w1, t), c = Mathf.Lerp(c0, c1, t), s = Mathf.Lerp(s0, s1, t);
                float cr = Mathf.Lerp(cr0, cr1, t), g = Mathf.Lerp(g0, g1, t);

                // Rüzgâr: yavaş değişen esinti zarfı.
                if ((i & 255) == 0)
                {
                    if (Noise() > 0.97f) gustTarget = 0.7f + 0.6f * (Noise() * 0.5f + 0.5f);
                    gust += (gustTarget - gust) * 0.02f;
                }
                float n = Noise();
                windLp += (n - windLp) * windA;
                windLp2 += (windLp - windLp2) * windA;
                float outS = windLp2 * 2.2f * w * gust + whistle.Process(n) * w * w * 1.6f;

                // Carving hışırtısı.
                outS += hiss.Process(Noise()) * c;

                // Kayma: 4–14 ms'lik taneler hâlinde rastgele genlik (kar kırıntısı).
                if (--grainLeft <= 0)
                {
                    grainLeft = (int)(sr * (0.004f + 0.01f * (Noise() * 0.5f + 0.5f)));
                    grain = 0.3f + 0.7f * (Noise() * 0.5f + 0.5f);
                }
                outS += scrape.Process(Noise()) * s * grain * 1.4f;

                // Kapı teması: boğuk gövde darbesi (düşen perdeli ~170→90 Hz), plastik bez şaplaması ve panel sallanırken
                // ~17 Hz'de kesik kesik çırpınma.
                if (hitEnv > 1e-4f)
                {
                    outS += Mathf.Sin(hitPhase) * hitEnv * 0.9f;
                    hitPhase += 2f * Mathf.PI * (90f + 80f * hitEnv) / sr;
                    hitEnv *= hitDecay;
                }
                if (slapEnv > 1e-4f) { outS += slapBand.Process(Noise()) * slapEnv * 2.2f; slapEnv *= slapDecay; }
                if (flapEnv > 1e-4f)
                {
                    flapPhase += 2f * Mathf.PI * 17f / sr;
                    float flutter = Mathf.Sin(flapPhase);
                    outS += flapBand.Process(Noise()) * flapEnv * flutter * flutter * 2f;
                    flapEnv *= flapDecay;
                }
                // Düşüş darbesi.
                if (thumpEnv > 1e-4f) { outS += (Mathf.Sin(thumpPhase) * 0.8f + windLp * 3f) * thumpEnv; thumpEnv *= thumpDecay; thumpPhase += 2f * Mathf.PI * 70f / sr; }

                // Seyirci: dalgalanan uğultu.
                if (cr > 1e-4f)
                {
                    if (--crowdModLeft <= 0) { crowdModLeft = (int)(sr * 0.25f); crowdModTarget = 0.45f + 0.55f * (Noise() * 0.5f + 0.5f); }
                    crowdMod += (crowdModTarget - crowdMod) * 0.0004f;
                    outS += crowdBand.Process(Noise()) * cr * crowdMod * 1.8f;
                }

                // Start bibi: 3. harmoniği hafif sinüs (elektronik saat tınısı), 3 ms açılış, 12 ms kapanış.
                if (beepLeft > 0)
                {
                    int el = beepLen - beepLeft;
                    float env = Mathf.Min(1f, el / (0.003f * sr)) * Mathf.Min(1f, beepLeft / (0.012f * sr));
                    beepPhase += 2f * Mathf.PI * beepFreq / sr;
                    outS += (Mathf.Sin(beepPhase) + 0.22f * Mathf.Sin(3f * beepPhase)) * env * 0.17f;
                    beepLeft--;
                }

                outS *= g * 2.2f;
                // Yumuşak sınırlayıcı: üst üste binen seslerde patlama olmasın.
                outS = outS / (1f + Mathf.Abs(outS));
                for (int ch = 0; ch < channels; ch++) data[i * channels + ch] = outS;
            }
            wind = w1; carve = c1; skid = s1; crowd = cr1; gain = g1;
            if (thumpPhase > 1000f) thumpPhase -= 2f * Mathf.PI * 100f;
            if (beepPhase > 1000f) beepPhase -= 2f * Mathf.PI * 100f;
        }

        /// <summary>RBJ ikinci derece süzgeç (bant geçiren).</summary>
        struct Biquad
        {
            float b0, b1, b2, a1, a2, z1, z2;

            public void SetBandPass(float fs, float f0, float q)
            {
                float w = 2f * Mathf.PI * f0 / fs, alpha = Mathf.Sin(w) / (2f * q), cs = Mathf.Cos(w);
                float a0 = 1f + alpha;
                b0 = alpha / a0; b1 = 0f; b2 = -alpha / a0;
                a1 = -2f * cs / a0; a2 = (1f - alpha) / a0;
            }

            public float Process(float x)
            {
                float y = b0 * x + z1;
                z1 = b1 * x - a1 * y + z2;
                z2 = b2 * x - a2 * y;
                return y;
            }
        }
    }

    /// <summary>AudioSource'un ardındaki süzgeç: taşıyıcı sesi SkierAudio'nun ürettiği örneklerle değiştirir.</summary>
    public class AudioFilterRelay : MonoBehaviour
    {
        public SkierAudio owner;

        void OnAudioFilterRead(float[] data, int channels)
        {
            // Ses iş parçacığı: UnityEngine.Object karşılaştırması (==) burada kullanılamaz, düz referans kontrolü yapılır.
            var o = owner;
            if (ReferenceEquals(o, null)) { System.Array.Clear(data, 0, data.Length); return; }
            o.Generate(data, channels);
        }
    }
}
