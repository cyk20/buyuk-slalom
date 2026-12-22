using UnityEngine;
using UnityEngine.SceneManagement;

namespace BuyukSlalom
{
    /// <summary>
    /// Menü müziği: Resources/MenuMuzik klasöründeki şarkıları karışık sırayla, aralarında yumuşak geçişle çalar.
    /// Menüden yarışa geçerken müzik sahne yüklenirken sürer, yarış sahnesi açılınca yavaşça kısılıp durur.
    /// Menüye dönünce çalma listesinde kalınan yerden devam eder. Ses düzeyi ve açık/kapalı tercihi saklanır.
    /// </summary>
    public class MenuMusic : MonoBehaviour
    {
        public const string ResourceFolder = "MenuMuzik";
        public const string VolumeKey = "BuyukSlalom.MuzikSes";
        public const string MuteKey = "BuyukSlalom.MuzikKapali";
        public const float DefaultVolume = 0.6f;
        const float CrossfadeTime = 3f;
        const float FirstFadeIn = 2f;
        const float LeaveFadeOut = 1.6f;

        public static MenuMusic Instance { get; private set; }

        // Sahneler arasında korunur: menüye dönünce aynı şarkılar baştan tekrar etmesin.
        static int[] order;
        static int position = -1;

        AudioClip[] clips;
        readonly AudioSource[] sources = new AudioSource[2];
        readonly float[] level = new float[2]; // her kaynağın geçiş seviyesi (0..1), genel ses düzeyiyle çarpılır
        readonly float[] target = new float[2];
        float[] fadeSpeed = { 1f, 1f };
        int active;
        float startedAt;
        bool leaving;
        float volume;
        bool muted;

        public bool HasMusic => clips != null && clips.Length > 0;
        public string CurrentName => HasMusic && sources[active].clip != null ? sources[active].clip.name : "";
        public int Count => clips?.Length ?? 0;

        public float Volume
        {
            get => volume;
            set { volume = Mathf.Clamp01(value); PlayerPrefs.SetFloat(VolumeKey, volume); }
        }

        public bool Muted
        {
            get => muted;
            set { muted = value; PlayerPrefs.SetInt(MuteKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Menü sahnesi açılınca çağrılır: çalar yoksa kurar.</summary>
        public static MenuMusic Ensure()
        {
            if (Instance != null) { Instance.leaving = false; return Instance; }
            var go = new GameObject("MenuMuzik");
            DontDestroyOnLoad(go);
            return go.AddComponent<MenuMusic>();
        }

        void Awake()
        {
            Instance = this;
            volume = PlayerPrefs.GetFloat(VolumeKey, DefaultVolume);
            muted = PlayerPrefs.GetInt(MuteKey, 0) == 1;
            for (int i = 0; i < 2; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.loop = false;
                s.spatialBlend = 0f;
                s.priority = 0;
                s.volume = 0f;
                sources[i] = s;
            }
            clips = Resources.LoadAll<AudioClip>(ResourceFolder);
            System.Array.Sort(clips, (a, b) => string.CompareOrdinal(a.name, b.name));
            if (order == null || order.Length != clips.Length) Shuffle();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            if (HasMusic) Next(FirstFadeIn);
        }

        static void Shuffle()
        {
            int n = Instance != null && Instance.clips != null ? Instance.clips.Length : 0;
            order = new int[n];
            for (int i = 0; i < n; i++) order[i] = i;
            var rnd = new System.Random(System.Environment.TickCount);
            for (int i = n - 1; i > 0; i--) { int j = rnd.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); }
            position = -1;
        }

        /// <summary>Sıradaki şarkıya geçer (eskisi kısılırken yenisi açılır).</summary>
        public void Next() => Next(CrossfadeTime * 0.5f);

        void Next(float fade)
        {
            if (!HasMusic) return;
            position++;
            if (position >= order.Length)
            {
                int last = order.Length > 0 ? order[order.Length - 1] : -1;
                Shuffle();
                // Yeni turun ilk şarkısı az önce çalanla aynı olmasın.
                if (order.Length > 1 && order[0] == last) (order[0], order[1]) = (order[1], order[0]);
                position = 0;
            }
            int prev = active;
            active = 1 - active;
            var src = sources[active];
            src.clip = clips[order[position]];
            src.time = 0f;
            src.Play();
            startedAt = Time.unscaledTime;
            level[active] = 0f;
            target[active] = 1f;
            fadeSpeed[active] = 1f / Mathf.Max(0.05f, fade);
            target[prev] = 0f;
            fadeSpeed[prev] = 1f / Mathf.Max(0.05f, fade);
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Menü olmayan bir sahne (yarış) açıldı: müzik kısılıp kapanır.
            if (FindAnyObjectByType<CareerMenu>() == null)
            {
                leaving = true;
                for (int i = 0; i < 2; i++) { target[i] = 0f; fadeSpeed[i] = 1f / LeaveFadeOut; }
            }
        }

        void Update()
        {
            if (!HasMusic) { if (leaving) Destroy(gameObject); return; }
            var cur = sources[active];
            // Şarkının sonuna gelindi: sonrakiyle örtüşerek geç. Akışla yüklenen şarkı ilk anlarda henüz çalmıyor
            // görünebilir; çalmayı bitirmiş sayılması için birkaç saniye geçmiş olmalı.
            if (!leaving && cur.clip != null)
            {
                bool nearEnd = cur.isPlaying && cur.clip.length > 2f * CrossfadeTime && cur.clip.length - cur.time < CrossfadeTime;
                bool stopped = !cur.isPlaying && Time.unscaledTime - startedAt > 3f;
                if (nearEnd || stopped) Next(CrossfadeTime);
            }

            float master = muted ? 0f : volume;
            bool anyAudible = false;
            for (int i = 0; i < 2; i++)
            {
                level[i] = Mathf.MoveTowards(level[i], target[i], fadeSpeed[i] * Time.unscaledDeltaTime);
                var s = sources[i];
                s.volume = level[i] * master;
                if (level[i] <= 0f && target[i] <= 0f && s.isPlaying) s.Stop();
                if (level[i] > 0f) anyAudible = true;
            }
            if (leaving && !anyAudible) Destroy(gameObject);
        }
    }
}
