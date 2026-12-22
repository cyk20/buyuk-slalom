using BuyukSlalom.Core;
using UnityEngine;

namespace BuyukSlalom
{
    /// <summary>
    /// Bitiş alanındaki hoparlörler: menünün şarkıları (Resources/MenuMuzik) yarış boyunca bitişte çalar, dinleyici
    /// yaklaştıkça duyulur. Açık hava etkisi <see cref="OutdoorSpeaker"/> içinde. Şarkı yarışla birlikte ilerler; ikinci
    /// manşta ya da sonuç tablosunda baştan başlamaz. Menüdeki müzik düzeyi ve kapatma tercihi burada da geçerlidir;
    /// M tuşu yarış sesleriyle birlikte bunu da kapatır. Sahne kurulumu gerekmez, <see cref="SkierAudio"/> kurar.
    /// </summary>
    public class FinishMusic : MonoBehaviour
    {
        const float SpeakerHeight = 6f;
        static int lastClip = -1; // üst üste iki yarışta aynı şarkı açılmasın

        public bool muted;

        AudioClip[] clips;
        AudioSource source;
        OutdoorSpeaker speaker;
        TrackLayout track;
        Camera listener;
        int[] order;
        int position;
        float startedAt, volume;

        public string CurrentName => source != null && source.clip != null ? source.clip.name : "";

        /// <summary>Şarkı yoksa null döner.</summary>
        public static FinishMusic Create(TrackLayout track)
        {
            if (track == null) return null;
            var clips = Resources.LoadAll<AudioClip>(MenuMusic.ResourceFolder);
            if (clips.Length == 0) return null;
            var go = new GameObject("BitisHoparlorleri");
            var fm = go.AddComponent<FinishMusic>();
            fm.track = track;
            fm.clips = clips;
            fm.Begin();
            return fm;
        }

        void Begin()
        {
            speaker = new OutdoorSpeaker(AudioSettings.outputSampleRate) { Gain = 0f };
            volume = PlayerPrefs.GetInt(MenuMusic.MuteKey, 0) == 1 ? 0f : PlayerPrefs.GetFloat(MenuMusic.VolumeKey, MenuMusic.DefaultVolume) / MenuMusic.DefaultVolume;
            // Önce kaynak, sonra süzgeç: süzgeç zincirinin sırası garanti.
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.priority = 8;
            source.volume = 1f;
            gameObject.AddComponent<FinishMusicFilter>().speaker = speaker;

            order = new int[clips.Length];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            for (int i = order.Length - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (order[i], order[j]) = (order[j], order[i]); }
            // İlk şarkı ne önceki yarışınki ne de menüde hâlâ kısılmakta olan şarkı olur (aynı akış iki yerden çalınamaz).
            string menuSong = MenuMusic.Instance != null ? MenuMusic.Instance.CurrentName : "";
            for (int i = 0; i < order.Length; i++)
                if (order[i] != lastClip && clips[order[i]].name != menuSong) { (order[0], order[i]) = (order[i], order[0]); break; }
            // Alan, kayakçı gelmeden çok önce açılmış: ilk şarkı ortalarından bir yerden başlar.
            Play(0, Random.Range(0.1f, 0.4f));
        }

        void Play(int i, float from)
        {
            position = i % order.Length;
            lastClip = order[position];
            source.clip = clips[lastClip];
            source.Play();
            source.time = source.clip.length * from;
            startedAt = Time.unscaledTime;
        }

        void Update()
        {
            // Akışla yüklenen şarkı ilk anlarda çalmıyor görünebilir.
            if (!source.isPlaying && Time.unscaledTime - startedAt > 3f && !AudioListener.pause) Play(position + 1, 0f);

            if (listener == null) listener = Camera.main;
            if (listener == null) return;
            var cam = listener.transform;
            var at = new Vector3(0f, track.GetHeight(track.finishZ) + SpeakerHeight, track.finishZ);
            var to = at - cam.position;
            speaker.Distance = to.magnitude;
            var flat = new Vector2(to.x, to.z);
            // Hoparlörlerin arasındayken yön anlamsızlaşır: 30 m içinde ortaya toplanır.
            speaker.Pan = Vector3.Dot(to.normalized, cam.right) * Mathf.Clamp01(flat.magnitude / 30f);
            speaker.Gain = muted || Time.timeScale <= 0f ? 0f : volume;
        }
    }

    /// <summary>AudioSource'un ardındaki süzgeç: şarkıyı açık hava hoparlöründen geçirir.</summary>
    public class FinishMusicFilter : MonoBehaviour
    {
        public OutdoorSpeaker speaker;

        void OnAudioFilterRead(float[] data, int channels)
        {
            var s = speaker;
            if (s == null) { System.Array.Clear(data, 0, data.Length); return; }
            s.Process(data, channels);
        }
    }
}
