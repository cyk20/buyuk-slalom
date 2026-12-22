using UnityEngine;

namespace BuyukSlalom
{
    /// <summary>
    /// Kayakçının kar püskürtmesi: kayarak (skid) dönerken yoğun, carving'de hafif, düşüşte patlama.
    /// Kar, dönüşün dış tarafına savrulur. İki katman: (1) iri kar parçaları ve öbekler (yerçekimiyle hızla düşer),
    /// (2) ince toz bulutu (büyük, saydam, havada asılı kalıp yayılır). Kamera güneşe karşı bakarken toz arkadan
    /// aydınlanıp parlar (ileri saçılma). Parçacık sistemleri pist kurucuda ayarlanır.
    /// </summary>
    public class SkierEffects : MonoBehaviour
    {
        public SkierController skier;
        public ParticleSystem spray;
        [Tooltip("İnce toz bulutu (düşük yerçekimi, uzun ömür)")] public ParticleSystem powder;
        [Tooltip("Toz bulutu parçacığı / püskürtme parçacığı oranı")] public float powderRatio = 0.3f;
        [Tooltip("Kayma sırasında saniyedeki parçacık (tam hızda)")] public float skidRate = 240f;
        [Tooltip("Sert carving dönüşünde saniyedeki parçacık")] public float carveRate = 70f;
        public Color snowColor = new Color(0.93f, 0.95f, 1f, 1f);

        float pending, pendingPowder;
        Light sun;
        Camera cam;
        MaterialPropertyBlock block;
        Color baseTint = Color.white;
        bool tintRead;

        void OnEnable() { if (skier != null) skier.Fell += OnFell; GateFlex.Hit += OnGateHit; }
        void OnDisable() { if (skier != null) skier.Fell -= OnFell; GateFlex.Hit -= OnGateHit; }

        void LateUpdate()
        {
            if (skier == null || spray == null) return;
            var state = skier.State;
            UpdateBacklight();
            if (state == SkierState.Idle || state == SkierState.Fallen) { pending = 0f; pendingPowder = 0f; return; }

            float speed = skier.Speed;
            float steer = Mathf.Abs(skier.Steer);
            float rate = 0f;
            if (skier.IsSkidding) rate += skidRate * Mathf.Clamp01(speed / 14f);
            rate += carveRate * steer * Mathf.Clamp01((speed - 6f) / 16f);
            if (skier.IsTucking) rate *= 0.3f;

            pending += rate * Time.deltaTime;
            pendingPowder += rate * powderRatio * Time.deltaTime;
            int n = Mathf.Min((int)pending, 40);
            int np = Mathf.Min((int)pendingPowder, 15);
            pending -= n;
            pendingPowder -= np;
            if (n <= 0 && np <= 0) return;

            float intensity = Mathf.Clamp01(rate / skidRate);
            float side = skier.Steer >= 0f ? -1f : 1f; // dönüşün dışı
            for (int i = 0; i < n; i++) Emit(side, intensity, 1f);
            for (int i = 0; i < np; i++) EmitPowder(side, intensity, 1f);
        }

        /// <summary>
        /// Püskürtmenin parlaklığı sahnenin ışığından: parçacık malzemesi ışıksız (Unlit), sabit 0,92 renkle güneşteki
        /// kardan (doğrusal ~1,6) yarı yarıya karanlık kalıyor, gri duman gibi görünüyordu. Kar kristalleri ışığı her
        /// yöne saçar: güneşin ~%62'si ve ortam ışığı. İleri saçılma: kamera güneşe doğru bakarken toz daha da parlak
        /// (HDR, bloom'a girer). Güneş ve ortam ışığı okunduğu için kapalı ve karlı havada kendiliğinden sönükleşir.
        /// Malzeme paylaşıldığı için renk, parçacık oluşturucunun özellik bloğuyla değiştirilir.
        /// </summary>
        void UpdateBacklight()
        {
            if (cam == null) cam = Camera.main;
            if (sun == null)
            {
                sun = RenderSettings.sun;
                if (sun == null)
                    foreach (var l in FindObjectsByType<Light>())
                        if (l.type == LightType.Directional) { sun = l; break; }
            }
            if (cam == null || sun == null) return;
            float fs = Mathf.Clamp01(Vector3.Dot(cam.transform.forward, -sun.transform.forward));
            float sunI = sun.isActiveAndEnabled ? sun.intensity * Mathf.Max(sun.color.r, Mathf.Max(sun.color.g, sun.color.b)) : 0f;
            var amb = (RenderSettings.ambientSkyColor.linear + RenderSettings.ambientEquatorColor.linear) * 0.5f;
            float ambL = (amb.r + amb.g + amb.b) / 3f;
            float forward = WeatherLook.Current == Weather.Gunesli ? 0.5f * fs * fs * fs : 0f;
            // Karın biraz altında (~%90): tam karla aynı parlaklıkta püskürtme önden ışıkta görünmez oluyordu.
            float lit = sunI * (0.55f + forward) + ambL * 0.75f;
            // Gece: püskürtme projektör ışığında parlar.
            if (WeatherLook.Night) lit = Mathf.Max(lit, WeatherLook.NightFloodLevel);
            Apply(spray, lit);
            Apply(powder, lit);
        }

        /// <summary>litLinear: parçacığın doğrusal uzaydaki hedef parlaklığı (beyaz kar için).</summary>
        void Apply(ParticleSystem ps, float litLinear)
        {
            if (ps == null) return;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            if (r == null || r.sharedMaterial == null) return;
            if (!tintRead) { baseTint = r.sharedMaterial.GetColor("_BaseColor"); tintRead = true; }
            block ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            // Renk doğrusal uzayda ölçeklenir; SetColor doğrusal projede gamadan çevirdiği için gamaya geri yazılır.
            var lin = baseTint.linear * litLinear;
            var c = lin.gamma;
            c.a = baseTint.a;
            block.SetColor("_BaseColor", c);
            r.SetPropertyBlock(block);
        }

        void Emit(float side, float intensity, float sizeMul)
        {
            Transform t = skier.transform;
            Vector3 fwd = skier.Heading, up = t.up;
            Vector3 right = Vector3.Cross(up, fwd).normalized;
            // %30 iri kar parçası (küçük, opak, hızlı ve yukarı fırlar), kalanı kar öbeği.
            bool chunk = Random.value < 0.3f;
            var p = new ParticleSystem.EmitParams
            {
                position = t.position + right * (side * Random.Range(0.05f, 0.35f)) + fwd * Random.Range(-0.9f, 0.3f) + up * 0.05f,
                velocity = skier.Velocity * Random.Range(0.35f, 0.65f)
                           + right * (side * Random.Range(1.2f, 4.5f) * (0.5f + intensity) * (chunk ? 1.3f : 1f))
                           + up * Random.Range(0.6f, 2.4f) * (chunk ? 1.4f : 1f),
                startSize = (chunk ? Random.Range(0.04f, 0.1f) : Random.Range(0.14f, 0.34f) * (0.6f + 0.6f * intensity)) * sizeMul,
                startLifetime = chunk ? Random.Range(0.5f, 0.8f) : Random.Range(0.45f, 0.95f),
                startColor = Shade(chunk ? Random.Range(0.85f, 1f) : Random.Range(0.4f, 0.75f)),
                applyShapeToPosition = false
            };
            spray.Emit(p, 1);
        }

        void EmitPowder(float side, float intensity, float sizeMul)
        {
            if (powder == null) return;
            Transform t = skier.transform;
            Vector3 fwd = skier.Heading, up = t.up;
            Vector3 right = Vector3.Cross(up, fwd).normalized;
            var p = new ParticleSystem.EmitParams
            {
                position = t.position + right * (side * Random.Range(0.2f, 0.6f)) + fwd * Random.Range(-1.2f, 0f) + up * Random.Range(0.1f, 0.4f),
                velocity = skier.Velocity * Random.Range(0.2f, 0.45f)
                           + right * (side * Random.Range(0.6f, 2.2f) * (0.5f + intensity))
                           + up * Random.Range(0.3f, 1.2f),
                // İnce kar tozu: küçük ve saydam; iri, uzun ömürlü kümeler kayakçının arkasında duman izi gibi kalıyordu.
                startSize = Random.Range(0.35f, 0.75f) * (0.6f + 0.6f * intensity) * sizeMul,
                startLifetime = Random.Range(0.8f, 1.4f),
                startColor = Shade(Random.Range(0.09f, 0.18f)),
                rotation = Random.Range(0f, 360f),
                applyShapeToPosition = false
            };
            powder.Emit(p, 1);
        }

        /// <summary>
        /// Tane rengi: bir kısmı kendi gölgesinde (daha koyu, gökyüzünden mavi). Tek düze beyaz püskürtme beyaz karın
        /// üstünde kayboluyor, tek düze gri olanı duman gibi görünüyordu; açık ve gölgeli tanelerin karışımı hacim verir.
        /// </summary>
        Color Shade(float alpha)
        {
            float v = Random.Range(0.62f, 1f);
            return new Color(snowColor.r * v, snowColor.g * Mathf.Lerp(v, 1f, 0.2f), snowColor.b * Mathf.Lerp(v, 1f, 0.55f), alpha);
        }

        /// <summary>
        /// Kapı teması: panelin bezine ve direğe yapışan kar çarpmayla savrulur (yarış panellerinde hep biraz kar olur).
        /// İri parçalar itme yönünde fırlar, ince toz panelin çevresinde kısa bir bulut bırakır.
        /// </summary>
        void OnGateHit(GateFlex.Contact c)
        {
            if (spray == null) return;
            Vector3 v = c.velocity;
            v.y = 0f;
            Vector3 fwd = v.sqrMagnitude > 0.01f ? v.normalized : Vector3.forward;
            Vector3 outward = new Vector3(-c.side, 0f, 0f); // panel pist merkezine doğru uzanır
            int n = Mathf.RoundToInt(Mathf.Lerp(16f, 36f, c.closeness) * (c.pole ? 1.3f : 1f));
            for (int i = 0; i < n; i++)
            {
                bool chunk = Random.value < 0.45f;
                var p = new ParticleSystem.EmitParams
                {
                    position = c.point + outward * Random.Range(0f, 0.6f) + Vector3.up * Random.Range(-0.35f, 0.5f),
                    velocity = v * Random.Range(0.25f, 0.55f) + outward * Random.Range(0.5f, 2.5f) + fwd * Random.Range(0.5f, 2f)
                               + Vector3.up * Random.Range(0.4f, 2.2f),
                    startSize = chunk ? Random.Range(0.04f, 0.09f) : Random.Range(0.12f, 0.28f),
                    startLifetime = chunk ? Random.Range(0.45f, 0.75f) : Random.Range(0.35f, 0.7f),
                    startColor = Shade(chunk ? Random.Range(0.85f, 1f) : Random.Range(0.45f, 0.7f)),
                    applyShapeToPosition = false
                };
                spray.Emit(p, 1);
            }
            if (powder == null) return;
            for (int i = 0; i < 3 + Mathf.RoundToInt(3f * c.closeness); i++)
            {
                var p = new ParticleSystem.EmitParams
                {
                    position = c.point + outward * Random.Range(0.1f, 0.5f) + Vector3.up * Random.Range(-0.2f, 0.4f),
                    velocity = v * Random.Range(0.15f, 0.35f) + outward * Random.Range(0.2f, 1f) + Vector3.up * Random.Range(0.2f, 0.8f),
                    startSize = Random.Range(0.35f, 0.6f),
                    startLifetime = Random.Range(0.6f, 1.1f),
                    startColor = Shade(Random.Range(0.1f, 0.18f)),
                    rotation = Random.Range(0f, 360f),
                    applyShapeToPosition = false
                };
                powder.Emit(p, 1);
            }
        }

        void OnFell(bool severe)
        {
            if (spray == null) return;
            int n = severe ? 90 : 55;
            for (int i = 0; i < n; i++) Emit(Random.value < 0.5f ? -1f : 1f, 1f, 1.6f);
            for (int i = 0; i < n / 3; i++) EmitPowder(Random.value < 0.5f ? -1f : 1f, 1f, 1.5f);
        }
    }
}
