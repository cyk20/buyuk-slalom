using UnityEngine;
using UnityEngine.InputSystem;

namespace BuyukSlalom
{
    /// <summary>
    /// Gamepad titreşimi (rapor 3.2): kayarken kaba, düşük frekanslı titreşim; carving sınırına yaklaşınca tiz
    /// motorda kenar titremesi (chatter); hızlı carving'de çok hafif kar dokusu; kapı paneline çarpınca kısa vuruş;
    /// düşüşte güçlü darbe. V tuşu titreşimi açar/kapatır (tercih saklanır). Gamepad yoksa hiçbir şey yapmaz.
    /// </summary>
    public class SkierHaptics : MonoBehaviour
    {
        public SkierController skier;
        [Range(0f, 1f)] public float strength = 1f;

        const string OffPrefKey = "BuyukSlalom.TitresimKapali";

        bool off;
        float pulseLow, pulseHigh, tauLow = 0.09f;
        float lastLow = -1f, lastHigh = -1f;
        Gamepad pad;

        void Awake()
        {
            if (skier == null) skier = GetComponent<SkierController>();
            off = PlayerPrefs.GetInt(OffPrefKey, 0) == 1;
        }

        void OnEnable()
        {
            GateFlex.Hit += OnGateHit;
            if (skier != null) skier.Fell += OnFell;
        }

        void OnDisable()
        {
            GateFlex.Hit -= OnGateHit;
            if (skier != null) skier.Fell -= OnFell;
            Stop();
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus) Stop();
        }

        void OnGateHit(GateFlex.Contact c)
        {
            float closeness = c.pole ? 1f : c.closeness;
            pulseHigh = Mathf.Max(pulseHigh, 0.35f + 0.4f * closeness);
            pulseLow = Mathf.Max(pulseLow, 0.12f + 0.15f * closeness + (c.pole ? 0.15f : 0f));
            tauLow = 0.08f;
        }

        void OnFell(bool severe)
        {
            pulseLow = severe ? 1f : 0.75f;
            pulseHigh = Mathf.Max(pulseHigh, 0.45f);
            tauLow = 0.28f;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.vKey.wasPressedThisFrame)
            {
                off = !off;
                PlayerPrefs.SetInt(OffPrefKey, off ? 1 : 0);
                PlayerPrefs.Save();
            }

            var current = Gamepad.current;
            if (current != pad) { Stop(); pad = current; }
            if (pad == null) return;

            float dt = Time.unscaledDeltaTime;
            float low = 0f, high = 0f;
            if (!off && skier != null && Time.timeScale > 0f)
            {
                var st = skier.State;
                bool onSnow = st == SkierState.Racing || st == SkierState.Finished || st == SkierState.Disqualified;
                float v = skier.Speed;
                if (onSnow && v > 1f)
                {
                    if (skier.IsSkidding)
                        low += (skier.IsBraking ? 0.36f : 0.26f) * Mathf.Clamp01(v / 14f);
                    else
                    {
                        // Kenar sınırına yaklaşınca ~12 Hz'lik kesik titreme: "kenar tutmak üzere değil" uyarısı.
                        float near = Mathf.InverseLerp(0.82f, 1f, skier.EdgeLoad);
                        float chatter = Mathf.Sin(Time.time * 2f * Mathf.PI * 12f) > 0f ? 1f : 0.35f;
                        high += near * 0.3f * chatter;
                        high += 0.04f * Mathf.Clamp01(v / 25f);
                    }
                }
                low += pulseLow;
                high += pulseHigh;
            }
            pulseLow *= Mathf.Exp(-dt / tauLow);
            pulseHigh *= Mathf.Exp(-dt / 0.07f);
            if (pulseLow < 0.01f) pulseLow = 0f;
            if (pulseHigh < 0.01f) pulseHigh = 0f;

            low = Mathf.Clamp01(low * strength);
            high = Mathf.Clamp01(high * strength);
            if (Mathf.Abs(low - lastLow) > 0.01f || Mathf.Abs(high - lastHigh) > 0.01f)
            {
                pad.SetMotorSpeeds(low, high);
                lastLow = low;
                lastHigh = high;
            }
        }

        void Stop()
        {
            if (pad != null) pad.SetMotorSpeeds(0f, 0f);
            lastLow = lastHigh = 0f;
        }
    }
}
