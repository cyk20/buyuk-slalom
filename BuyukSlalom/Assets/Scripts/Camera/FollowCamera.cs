using UnityEngine;
using UnityEngine.InputSystem;

namespace BuyukSlalom
{
    /// <summary>
    /// Kayakçıyı arkadan ve hafif yüksekten takip eden kamera.
    /// Hız arttıkça görüş açısı genişler ve hafif titreşim eklenir (hız hissi).
    /// İleri bakış hızla uzar ve sıradaki kapılara doğru kayar: oyuncu dönüşü kapıdan önce planlayabilir.
    /// C tuşu: Takip / Yakın / Yüksek kamera (tercih saklanır).
    /// </summary>
    public class FollowCamera : MonoBehaviour
    {
        public SkierController skier;
        public TrackLayout track;
        public float distance = 7.5f;
        public float height = 3.2f;
        public float lookAhead = 8f;
        public float followSharpness = 10f;
        public float minGroundClearance = 2.2f;
        [Tooltip("0: kayakçının yönünü takip eder, 1: hep vadiye bakar")]
        [Range(0f, 1f)] public float fallLineBias = 0.55f;

        [Header("İleri bakış")]
        [Tooltip("Tam hızda ileri bakış mesafesi (m); yavaşta lookAhead kullanılır")] public float lookAheadFast = 15f;
        [Tooltip("Bakış noktasının sıradaki iki kapının ortasına kayma oranı")]
        [Range(0f, 1f)] public float gateBias = 0.35f;

        public enum Mode { Takip, Yakin, Yuksek }
        public Mode mode = Mode.Takip;
        const string ModePrefKey = "BuyukSlalom.KameraModu";

        [Header("Hız hissi")]
        public float baseFov = 58f;
        public float maxFov = 70f;
        [Tooltip("Görüş açısının genişlemeye başladığı ve en geniş olduğu hızlar (m/s)")]
        public Vector2 fovSpeedRange = new Vector2(12f, 30f);
        [Tooltip("Tam hızda kamera titreşimi (m)")] public float shake = 0.03f;

        [Tooltip("Kapı temasında kısa sarsıntı (m)")] public float gateKick = 0.045f;

        Vector3 smoothDir = Vector3.forward;
        float kick, kickSeed;
        Vector3 basePos;
        Quaternion baseRot = Quaternion.identity;
        float fov;
        Camera cam;

        void OnEnable() => GateFlex.Hit += OnGateHit;
        void OnDisable() => GateFlex.Hit -= OnGateHit;

        void OnGateHit(GateFlex.Contact c)
        {
            kick = Mathf.Max(kick, (c.pole ? 1f : 0.45f + 0.55f * c.closeness));
            kickSeed = Random.Range(0f, 100f);
        }

        void Awake()
        {
            cam = GetComponent<Camera>();
            mode = (Mode)Mathf.Clamp(PlayerPrefs.GetInt(ModePrefKey, 0), 0, 2);
            basePos = transform.position;
            baseRot = transform.rotation;
            fov = baseFov;
        }

        void LateUpdate()
        {
            if (skier == null) return;
            var kb = Keyboard.current;
            if (kb != null && kb.cKey.wasPressedThisFrame)
            {
                mode = (Mode)(((int)mode + 1) % 3);
                PlayerPrefs.SetInt(ModePrefKey, (int)mode);
                PlayerPrefs.Save();
            }
            float dt = Time.deltaTime;
            Vector3 v = skier.Velocity;
            v.y = 0f;
            Vector3 want = v.sqrMagnitude > 4f ? v.normalized : Vector3.forward;
            smoothDir = Vector3.Slerp(smoothDir, want, 1f - Mathf.Exp(-3f * dt));
            Place(1f - Mathf.Exp(-followSharpness * dt), 1f - Mathf.Exp(-12f * dt));

            float k = Mathf.InverseLerp(fovSpeedRange.x, fovSpeedRange.y, skier.Speed);
            k = k * k * (3f - 2f * k);
            fov = Mathf.Lerp(fov, Mathf.Lerp(baseFov, maxFov, k), 1f - Mathf.Exp(-2f * dt));
            if (cam != null) cam.fieldOfView = fov;

            float amp = shake * k + (skier.IsSkidding ? 0.02f : 0f);
            float time = Time.time * 11f;
            var off = new Vector3(Mathf.PerlinNoise(time, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, time) - 0.5f, 0f) * (2f * amp);
            // Kapı teması: ~0,15 s'de sönen hızlı sarsıntı ve hafif yuvarlanma.
            float roll = 0f;
            if (kick > 1e-3f)
            {
                float kt = Time.time * 38f + kickSeed;
                off += new Vector3(Mathf.PerlinNoise(kt, 1.7f) - 0.5f, Mathf.PerlinNoise(2.3f, kt) - 0.5f, 0f) * (2f * gateKick * kick);
                roll = (Mathf.PerlinNoise(kt, 4.1f) - 0.5f) * 2.4f * kick;
                kick *= Mathf.Exp(-dt / 0.15f);
            }
            transform.position = basePos + baseRot * off;
            transform.rotation = baseRot * Quaternion.Euler(off.y * 6f, off.x * 6f, roll);
        }

        public void SnapNow()
        {
            smoothDir = Vector3.forward;
            Place(1f, 1f);
            fov = baseFov;
            if (cam != null) cam.fieldOfView = fov;
            transform.position = basePos;
            transform.rotation = baseRot;
        }

        void Place(float posT, float rotT)
        {
            Vector3 dir = (smoothDir * (1f - fallLineBias) + Vector3.forward * fallLineBias).normalized;
            Vector3 tp = skier.transform.position;
            float sk = Mathf.Clamp01((skier.Speed - 8f) / 22f);
            float dist = distance, h = height, ahead = Mathf.Lerp(lookAhead, lookAheadFast, sk);
            switch (mode)
            {
                case Mode.Yakin: dist = distance * 0.6f; h = height * 0.55f; ahead *= 0.8f; break;
                case Mode.Yuksek: dist = distance * 1.6f; h = height * 2.2f; ahead *= 1.4f; break;
                default: dist = distance + 1.2f * sk; break;
            }
            Vector3 desired = tp - dir * dist + Vector3.up * h;
            if (track != null) desired.y = Mathf.Max(desired.y, track.GetHeight(desired.z) + minGroundClearance * (mode == Mode.Yakin ? 0.6f : 1f));
            basePos = Vector3.Lerp(basePos, desired, posT);

            Vector3 look = tp + dir * ahead;
            if (track != null)
            {
                // Sıradaki iki kapının ortası: dönüşün nereye açılacağını gösterir. Kapıya çok yaklaşınca etkisi azalır
                // (geçilen kapıya bakıp kalmasın).
                int gi = 0;
                while (gi < track.gates.Count && track.gates[gi].z < tp.z + 2f) gi++;
                if (gi < track.gates.Count)
                {
                    var g0 = track.gates[gi];
                    var g1 = gi + 1 < track.gates.Count ? track.gates[gi + 1] : g0;
                    float gx = (g0.innerX + g1.innerX) * 0.5f;
                    float near = Mathf.Clamp01((g0.z - tp.z - 2f) / 10f);
                    look.x = Mathf.Lerp(look.x, gx, gateBias * near);
                }
                look.y = track.GetHeight(look.z) + 0.8f;
            }
            Vector3 f = look - basePos;
            if (f.sqrMagnitude > 1e-4f)
                baseRot = Quaternion.Slerp(baseRot, Quaternion.LookRotation(f), rotT);
        }
    }
}
