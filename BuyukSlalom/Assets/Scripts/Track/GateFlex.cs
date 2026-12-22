using System.Collections.Generic;
using UnityEngine;

namespace BuyukSlalom
{
    /// <summary>
    /// GS iç paneli tabanından menteşelidir: kayakçı direğe yakın geçerken kaval kemiği/kolu ile iter, panel yatar ve
    /// yay-sönüm hareketiyle sallanarak geri gelir. Pivot bu nesnenin kendisidir (direğin kar yüzeyindeki tabanı).
    /// Temas tek yerden bildirilir (<see cref="Hit"/>): ses, titreşim, kamera, kar savrulması, kayakçının kolu ve
    /// yarış ekranı hepsi bu olayı dinler, böylece aynı temasa birlikte tepki verirler.
    /// </summary>
    public class GateFlex : MonoBehaviour
    {
        /// <summary>Bir kapı temasının bilgisi.</summary>
        public struct Contact
        {
            /// <summary>0 = temas mesafesinin sınırında hafif sürtünme, 1 = direğe tam çarpma.</summary>
            public float closeness;
            /// <summary>Panelin değdiği nokta (dünya) ve kayakçının hızı.</summary>
            public Vector3 point, velocity;
            /// <summary>İç direğin yanı (+1 sağ, -1 sol).</summary>
            public float side;
            /// <summary>Direğin kendisine çarptı (panelin bezine değil): daha sert tepki.</summary>
            public bool pole;
        }

        /// <summary>Panel kayakçı tarafından itildiğinde; geri bildirimler (ses, titreşim, kamera, ekran) dinler.</summary>
        public static event System.Action<Contact> Hit;

        /// <summary>Sahnedeki etkin paneller (kayakçının kapıyı kolla itmeye hazırlanması için).</summary>
        public static readonly List<GateFlex> All = new List<GateFlex>();

        [Tooltip("İç direğin x konumu ve kapı çizgisinin z konumu (pist uzayı)")] public float innerX, gateZ;
        [Tooltip("+1: iç direk sağda, -1: solda")] public float side = 1f;
        [Tooltip("Kayakçı direğe bu mesafeden yakın geçerse panele çarpar (gövde dönüşün içine eğik)")] public float contactRange = 0.9f;
        [Tooltip("Bu mesafenin altında direğin kendisine çarpar (m)")] public float poleRange = 0.15f;
        [Tooltip("Yatma yayı sertliği (1/s²) ve sönüm oranı")] public float tiltSpring = 60f, tiltDamping = 0.16f;
        [Tooltip("En büyük yatma açısı (°)")] public float tiltMax = 72f;
        [Tooltip("Bezin dikey eksende savrulması: yay sertliği (1/s²) ve sönüm oranı")] public float twistSpring = 150f, twistDamping = 0.12f;
        [Tooltip("Direğe tam çarpmada kaybedilen hız oranı; hafif sürtünmede bunun ~%25'i")] public float speedLoss = 0.008f;

        SkierController skier;
        Quaternion rest;
        float angle, angVel, twist, twistVel;
        Vector3 axis = Vector3.right;
        float prevZ;
        bool armed = true;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Start()
        {
            skier = FindAnyObjectByType<SkierController>();
            rest = transform.localRotation;
            if (skier != null) prevZ = skier.transform.position.z;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (skier != null)
            {
                Vector3 p = skier.transform.position;
                // Kayakçı start rampasına geri dönünce (yeniden başlatma) panel yeniden çarpılabilir.
                if (p.z < gateZ - 5f) armed = true;
                if (armed && prevZ < gateZ + 0.6f && p.z >= gateZ - 0.6f && skier.State != SkierState.Idle)
                {
                    float dx = (p.x - innerX) * side; // > 0: kapının içinden (iç–dış direk arası) geçiyor
                    if (dx > -0.3f && dx < contactRange)
                        Strike(dx);
                }
                prevZ = p.z;
            }

            if (Mathf.Abs(angle) < 0.01f && Mathf.Abs(angVel) < 0.01f && Mathf.Abs(twist) < 0.01f && Mathf.Abs(twistVel) < 0.01f) return;
            float c = 2f * tiltDamping * Mathf.Sqrt(tiltSpring);
            angVel += (-tiltSpring * angle - c * angVel) * dt;
            angle += angVel * dt;
            if (angle > tiltMax) { angle = tiltMax; angVel = -angVel * 0.3f; }
            if (angle < -tiltMax * 0.4f) { angle = -tiltMax * 0.4f; angVel = -angVel * 0.3f; }
            float ct = 2f * twistDamping * Mathf.Sqrt(twistSpring);
            twistVel += (-twistSpring * twist - ct * twistVel) * dt;
            twist += twistVel * dt;
            if (Mathf.Abs(angle) < 0.01f && Mathf.Abs(angVel) < 0.05f) { angle = 0f; angVel = 0f; }
            if (Mathf.Abs(twist) < 0.01f && Mathf.Abs(twistVel) < 0.05f) { twist = 0f; twistVel = 0f; }
            transform.localRotation = Quaternion.AngleAxis(angle, axis) * Quaternion.AngleAxis(twist, Vector3.up) * rest;
        }

        void Strike(float dx)
        {
            Vector3 v = skier.Velocity;
            v.y = 0f;
            float speed = v.magnitude;
            // İtme yönü: kayakçının gidişi ve panelin uzandığı yan (pist merkezine doğru).
            Vector3 push = ((speed > 0.1f ? v / speed : Vector3.forward) + new Vector3(-side * 0.6f, 0f, 0f)).normalized;
            axis = Vector3.Cross(Vector3.up, push);
            float closeness = 1f - Mathf.Clamp01(dx / contactRange);
            bool pole = dx < poleRange;
            // Gerçek GS panelleri çarpınca neredeyse yere yatar: hıza ve yakınlığa göre ~30–70°.
            angVel += Mathf.Clamp(speed * 24f * (0.5f + 0.5f * closeness), 150f, 720f) * (pole ? 1.15f : 1f);
            // Bez itildiği yöne savrulur (dış ucu geride kalır), sonra çırpınarak durulur.
            twistVel += side * Mathf.Clamp(speed * 9f, 60f, 260f) * (0.4f + 0.6f * closeness);
            armed = false;

            skier.GateImpact(speedLoss * (0.25f + 0.75f * closeness * closeness) * (pole ? 1.4f : 1f));

            Hit?.Invoke(new Contact
            {
                closeness = closeness,
                point = transform.position + new Vector3(-side * 0.18f, 0.75f, 0f),
                velocity = skier.Velocity,
                side = side,
                pole = pole
            });
        }
    }
}
