using UnityEngine;
using UnityEngine.Rendering;

namespace BuyukSlalom
{
    /// <summary>
    /// Hız hissi (rapor G13): yüksek hızda kameranın önünde havada asılı, seyrek ince kar tanecikleri. Tanecikler dünyada
    /// durur; kamera içlerinden geçerken hızıyla orantılı kısa çizgilere uzar. Ekranın ortası (kayakçı) boş bırakılır.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class SpeedFlakes : MonoBehaviour
    {
        public Material material;
        public SkierController skier;
        [Tooltip("Taneciklerin belirmeye başladığı ve en yoğun olduğu hızlar (m/s)")]
        public Vector2 speedRange = new Vector2(17f, 30f);
        [Tooltip("En yüksek hızda saniyedeki tanecik")] public float maxRate = 90f;

        ParticleSystem ps;
        Camera cam;
        float pending;

        void Start()
        {
            cam = GetComponent<Camera>();
            if (skier == null) skier = FindAnyObjectByType<SkierController>();
            if (material == null) return;

            var go = new GameObject("HizTanecikleri");
            go.transform.SetParent(transform, false);
            ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            main.startLifetime = 0.9f;
            main.startSpeed = 0f;
            main.startSize = 0.02f;
            main.gravityModifier = 0.03f;
            var em = ps.emission;
            em.rateOverTime = 0f;
            var sh = ps.shape;
            sh.enabled = false;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 1f;
            r.velocityScale = 0f;
            r.cameraVelocityScale = 0.012f;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
        }

        void LateUpdate()
        {
            if (ps == null || skier == null) return;
            if (skier.State != SkierState.Racing) { pending = 0f; return; }
            float k = Mathf.InverseLerp(speedRange.x, speedRange.y, skier.Speed);
            if (k <= 0f) return;
            pending += maxRate * k * k * Time.deltaTime;
            int n = Mathf.Min((int)pending, 12);
            pending -= n;

            var t = transform;
            float tanHalf = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            for (int i = 0; i < n; i++)
            {
                float d = Random.Range(4f, 16f);
                Vector2 o = Random.insideUnitCircle.normalized * Random.Range(0.35f, 1.05f);
                float half = d * tanHalf;
                var p = new ParticleSystem.EmitParams
                {
                    position = t.position + t.forward * d + t.right * (o.x * half * cam.aspect) + t.up * (o.y * half),
                    velocity = Random.insideUnitSphere * 0.4f,
                    startSize = Random.Range(0.012f, 0.03f),
                    startLifetime = Random.Range(0.5f, 1f),
                    startColor = new Color(1f, 1f, 1f, Random.Range(0.45f, 0.85f)),
                    applyShapeToPosition = false
                };
                ps.Emit(p, 1);
            }
        }
    }
}
