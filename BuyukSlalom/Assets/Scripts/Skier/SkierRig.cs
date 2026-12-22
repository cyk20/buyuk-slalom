using UnityEngine;

namespace BuyukSlalom
{
    /// <summary>
    /// Kayakçının prosedürel duruşu. Uzuvlar ayrı mesh parçaları; her karede eklem konumları hesaplanır:
    /// - Dönüşte gövde, yanal ivmeye göre içe yatar (inclination = atan(v·ω / g)); kayaklar kenara basar.
    /// - Üst gövde alt gövdeden daha dik kalır (kalçadan açılanma), dizler dönüşün içine kırılır.
    /// - Bacaklar ve kollar iki kemikli IK ile çözülür: ayaklar bağlamalarda, eller önde kalır.
    /// - Tuck'ta kalça alçalır, gövde yataylaşır, eller yüzün önüne, batonlar koltuk altına gelir.
    /// - Düşüşte tüm beden yana yatar.
    /// Parça meshleri yerel +Y boyunca uzanır, ön yüzleri +Z'ye bakar.
    /// </summary>
    public class SkierRig : MonoBehaviour
    {
        public SkierController skier;
        [Tooltip("İskeletin kökü (SkierController'ın altında). Düşüşte bu döner.")] public Transform rigRoot;

        public Transform pelvis, torso, head;
        public Transform thighL, shinL, thighR, shinR;
        public Transform upperArmL, foreArmL, handL, upperArmR, foreArmR, handR;
        public Transform poleL, poleR, skiL, skiR;

        [Header("Ölçüler (m)")]
        public float thighLength = 0.44f;
        public float shinLength = 0.45f;
        public float upperArmLength = 0.29f;
        public float foreArmLength = 0.27f;
        public float torsoLength = 0.5f;
        public float poleLength = 1.22f;
        public float stanceHalfWidth = 0.12f;
        public float ankleHeight = 0.2f;
        public float skiHalfWidth = 0.035f;

        [Header("Duruş")]
        [Tooltip("Üst gövdenin eğimden geri aldığı oran (kalçadan açılanma)")] public float angulation = 0.38f;
        [Tooltip("En büyük içe yatma açısı (derece)")] public float maxInclination = 60f;
        public float carveEdgeFactor = 1.12f;
        public float skidEdgeFactor = 0.6f;

        // Yumuşatılmış durum
        float incl, flex = 0.25f, edge, yawRate, fallBlend;

        /// <summary>Son uygulanan duruş (hayalet kaydı için): içe yatma, kenar açısı (derece), esneme (0..1).</summary>
        public float Inclination => incl;
        public float EdgeAngle => edge;
        public float Flex => flex;
        Vector3 prevHeading;
        bool hasPrev;

        // Kapıyı kolla itme: yaklaşırken iç el öne kalkar (clearSide: kolun yanı, -1 sol / +1 sağ), temasta panele vurur.
        float clearWeight, clearSide = 1f, punch;

        void OnEnable() => GateFlex.Hit += OnGateHit;
        void OnDisable() => GateFlex.Hit -= OnGateHit;

        void OnGateHit(GateFlex.Contact c)
        {
            if (skier == null) return;
            punch = c.pole ? 1f : 0.6f + 0.4f * c.closeness;
        }

        /// <summary>
        /// Sıradaki kapının iç direğine ne kadar yakın geçileceğini kayakçının gidişinden kestirir. Yakın geçilecekse
        /// direğin olduğu yandaki el kapıdan ~0,4 s önce öne ve yukarı kalkar (GS'de paneli ön kol/omuzla itme), kapı
        /// geçilince iner.
        /// </summary>
        void UpdateGateClear(float dt)
        {
            float want = 0f;
            Vector3 p = skier.transform.position, h = skier.Heading;
            Vector3 right = Vector3.Cross(Vector3.up, h);
            for (int i = 0; i < GateFlex.All.Count; i++)
            {
                var g = GateFlex.All[i];
                float dz = g.gateZ - p.z;
                if (dz < -1.2f || dz > 7f) continue;
                float px = dz > 0f && h.z > 0.2f ? p.x + h.x / h.z * dz : p.x;
                float dx = (px - g.innerX) * g.side;
                if (dx < -0.4f || dx > g.contactRange + 0.35f) continue;
                float near = 1f - Mathf.InverseLerp(g.contactRange - 0.2f, g.contactRange + 0.35f, dx);
                float timing = dz > 0f ? Mathf.InverseLerp(7f, 2.5f, dz) : Mathf.InverseLerp(-1.2f, -0.2f, dz);
                float w = near * timing;
                if (w > want)
                {
                    want = w;
                    float s = Vector3.Dot(new Vector3(g.innerX - p.x, 0f, 0f), right);
                    clearSide = s >= 0f ? 1f : -1f;
                }
            }
            clearWeight = Mathf.MoveTowards(clearWeight, want, dt * (want > clearWeight ? 6f : 3f));
            punch = Mathf.MoveTowards(punch, 0f, dt / 0.22f);
        }

        void LateUpdate()
        {
            if (skier == null) return;
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);

            // Yanal ivmeden içe yatma açısı.
            Vector3 h = skier.Heading;
            float rawYaw = 0f;
            if (hasPrev) rawYaw = Vector3.SignedAngle(prevHeading, h, Vector3.up) * Mathf.Deg2Rad / dt;
            prevHeading = h;
            hasPrev = true;
            yawRate = Mathf.Lerp(yawRate, rawYaw, 1f - Mathf.Exp(-10f * dt));

            bool fallen = skier.State == SkierState.Fallen ||
                          (skier.State == SkierState.Disqualified && fallBlend > 0.5f && skier.Speed > 0.5f);
            bool racing = skier.State == SkierState.Racing;
            if (racing) UpdateGateClear(dt);
            else { clearWeight = Mathf.MoveTowards(clearWeight, 0f, dt * 3f); punch = 0f; }

            float targetIncl = 0f, targetFlex = 0.3f, edgeFactor = carveEdgeFactor;
            if (racing)
            {
                float lat = skier.Speed * yawRate;
                targetIncl = Mathf.Clamp(Mathf.Atan2(lat, 9.81f) * Mathf.Rad2Deg, -maxInclination, maxInclination);
                if (skier.IsSkidding) { targetIncl *= 0.65f; edgeFactor = skidEdgeFactor; }
                targetFlex = skier.IsTucking ? 1f : (skier.IsBraking ? 0.2f : 0.38f + 0.14f * Mathf.Abs(targetIncl) / maxInclination);
            }
            else if (skier.State == SkierState.Finished)
            {
                targetFlex = 0.05f;
            }

            float k = 1f - Mathf.Exp(-8f * dt);
            incl = Mathf.Lerp(incl, targetIncl, k);
            edge = Mathf.Lerp(edge, targetIncl * edgeFactor, k);
            flex = Mathf.Lerp(flex, targetFlex, 1f - Mathf.Exp(-6f * dt));
            fallBlend = Mathf.MoveTowards(fallBlend, fallen ? 1f : 0f, dt * 3f);

            Pose(incl, edge, flex, 0f);
            ApplyFall(fallBlend, skier.FallSide);
        }

        void ApplyFall(float t, float side)
        {
            if (rigRoot == null) return;
            float s = t * t * (3f - 2f * t);
            rigRoot.localRotation = Quaternion.Euler(0f, 0f, -82f * side * s);
            rigRoot.localPosition = new Vector3(0f, 0.18f * s, 0f);
        }

        /// <summary>
        /// Duruşu uygular. inclination: içe yatma (derece, + sağa), edgeAngle: kayak kenar açısı (derece),
        /// flex: 0 dik duruş, ~0.35 büyük slalom duruşu, 1 tuck. poleSwing: -1..1 baton hareketi.
        /// Editörde önizleme için de çağrılabilir.
        /// </summary>
        public void Pose(float inclination, float edgeAngle, float flex01, float poleSwing)
        {
            float f = Mathf.Clamp01(flex01);
            // f: 0 dik, 0.5 derin büyük slalom duruşu, 1 tuck. u: tuck'a geçiş (eller, batonlar, gövde yataylaşır).
            float g = Mathf.Clamp01(f / 0.5f);
            float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, f));
            float side = Mathf.Sign(inclination);
            float a01 = Mathf.Abs(inclination) / Mathf.Max(1f, maxInclination);
            Quaternion lean = Quaternion.Euler(0f, 0f, -inclination);

            // Kayaklar: dönüşün iç kenarı etrafında kenara basar; iç kayak biraz önde.
            float lead = 0.07f * a01;
            PlaceSki(skiL, -1f, edgeAngle, side < 0f ? lead : 0f);
            PlaceSki(skiR, 1f, edgeAngle, side > 0f ? lead : 0f);
            Vector3 ankleL = AnklePoint(skiL), ankleR = AnklePoint(skiR);

            // Kalça: alçalır, geride kalır, içe yatar.
            float hipH = Mathf.Lerp(Mathf.Lerp(0.9f, 0.72f, g), 0.56f, u);
            float hipZ = Mathf.Lerp(Mathf.Lerp(-0.03f, -0.08f, g), -0.14f, u);
            Vector3 pelvisPos = lean * new Vector3(0f, hipH, hipZ);
            float pelvisPitch = Mathf.Lerp(Mathf.Lerp(10f, 28f, g), 55f, u);
            Quaternion pelvisRot = lean * Quaternion.Euler(pelvisPitch, 0f, 0f);
            Set(pelvis, pelvisPos, pelvisRot);

            // Bacaklar (iki kemikli IK). Diz, ileri ve dönüşün içine doğru kırılır.
            Vector3 kneeHint = lean * (Vector3.forward + Vector3.right * (0.35f * a01 * side));
            Leg(thighL, shinL, pelvisPos + pelvisRot * new Vector3(-0.095f, -0.05f, 0f), ankleL, kneeHint);
            Leg(thighR, shinR, pelvisPos + pelvisRot * new Vector3(0.095f, -0.05f, 0f), ankleR, kneeHint);

            // Gövde: eğimin bir kısmını geri alır (açılanma), öne eğilir, hafifçe vadiye döner.
            Quaternion upperLean = Quaternion.Euler(0f, 0f, -inclination * (1f - angulation));
            float torsoPitch = Mathf.Lerp(Mathf.Lerp(12f, 30f, g), 72f, u);
            Quaternion torsoRot = upperLean * Quaternion.Euler(0f, -inclination * 0.12f, 0f) * Quaternion.Euler(torsoPitch, 0f, 0f);
            Vector3 torsoBase = pelvisPos + pelvisRot * new Vector3(0f, 0.07f, -0.01f);
            Set(torso, torsoBase, torsoRot);

            // Baş: ileriye bakar; tuck'ta gövdeye göre yukarı kalkar.
            Vector3 neck = torsoBase + torsoRot * new Vector3(0f, torsoLength + 0.02f, 0.03f);
            float headPitch = Mathf.Lerp(8f, 22f, u);
            Set(head, neck, Quaternion.Euler(0f, 0f, -inclination * 0.45f) * Quaternion.Euler(headPitch, 0f, 0f));

            // Kollar: eller önde ve yanlarda (tuck'ta yüzün önünde). Dirsek dışarı ve aşağı.
            Quaternion armFrame = upperLean;
            for (int i = 0; i < 2; i++)
            {
                float sx = i == 0 ? -1f : 1f;
                Vector3 shoulder = torsoBase + torsoRot * new Vector3(0.185f * sx, torsoLength - 0.07f, -0.01f);
                Vector3 handStance = new Vector3(0.32f * sx, hipH + 0.22f, hipZ + 0.5f);
                Vector3 handTuck = new Vector3(0.11f * sx, hipH + 0.16f, hipZ + 0.66f);
                // Dönüşün dışındaki el biraz yukarıda ve önde (denge).
                bool outside = sx * side < 0f;
                Vector3 hand = armFrame * Vector3.Lerp(handStance, handTuck, u)
                               + (outside ? new Vector3(0f, 0.06f, 0.05f) : new Vector3(0f, -0.03f, -0.02f)) * a01;
                // Kapıyı itme: direğin yanındaki el omuz hizasına, öne ve dışa kalkar; temasta panele doğru vurur.
                if (clearWeight > 1e-3f && sx == clearSide)
                {
                    Vector3 handClear = new Vector3(0.36f * sx, hipH + 0.42f, hipZ + 0.6f)
                                        + new Vector3(0.12f * sx, 0.04f, 0.06f) * punch;
                    float cw = clearWeight * clearWeight * (3f - 2f * clearWeight) * (1f - u);
                    hand = Vector3.Lerp(hand, armFrame * handClear, cw);
                }
                Vector3 elbowHint = armFrame * new Vector3(0.8f * sx, -0.6f, -0.5f);
                Transform up = i == 0 ? upperArmL : upperArmR, fo = i == 0 ? foreArmL : foreArmR, ha = i == 0 ? handL : handR;
                Vector3 handPos = Arm(up, fo, shoulder, hand, elbowHint);
                if (ha != null) Set(ha, handPos, fo != null ? fo.localRotation : Quaternion.identity);

                // Baton: ucu geride ve dışarıda; tuck'ta koltuk altından geriye.
                Transform pl = i == 0 ? poleL : poleR;
                if (pl == null) continue;
                Vector3 tipStance = new Vector3(0.52f * sx, 0.1f, hipZ - 0.4f + 0.25f * poleSwing);
                Vector3 tipTuck = new Vector3(0.24f * sx, hipH + 0.05f, hipZ - 0.75f);
                Vector3 tip = armFrame * Vector3.Lerp(tipStance, tipTuck, u);
                Vector3 dir = (tip - handPos).normalized;
                Set(pl, handPos, SegmentRotation(dir, armFrame * new Vector3(sx, 0f, 0f)));
            }
        }

        void PlaceSki(Transform ski, float sx, float edgeAngle, float lead)
        {
            if (ski == null) return;
            Vector3 center = new Vector3(stanceHalfWidth * sx, 0f, lead);
            // Kenar, dönüşün içindeki kenar etrafında döner (kar yüzeyinin altına gömülmez).
            float s = edgeAngle >= 0f ? 1f : -1f;
            Vector3 pivot = center + new Vector3(skiHalfWidth * s, 0f, 0f);
            Quaternion r = Quaternion.Euler(0f, 0f, -edgeAngle);
            ski.localPosition = pivot + r * (center - pivot);
            ski.localRotation = r;
        }

        Vector3 AnklePoint(Transform ski)
        {
            if (ski == null) return new Vector3(0f, ankleHeight, 0f);
            return ski.localPosition + ski.localRotation * new Vector3(0f, ankleHeight, -0.03f);
        }

        void Leg(Transform thigh, Transform shin, Vector3 hip, Vector3 ankle, Vector3 hint)
        {
            Vector3 knee = SolveTwoBone(hip, ankle, thighLength, shinLength, hint, out Vector3 end);
            if (thigh != null) Set(thigh, knee, SegmentRotation((hip - knee).normalized, hint));
            if (shin != null) Set(shin, end, SegmentRotation((knee - end).normalized, hint));
        }

        Vector3 Arm(Transform upper, Transform fore, Vector3 shoulder, Vector3 hand, Vector3 hint)
        {
            Vector3 elbow = SolveTwoBone(shoulder, hand, upperArmLength, foreArmLength, hint, out Vector3 end);
            Vector3 fwd = Vector3.forward;
            if (upper != null) Set(upper, shoulder, SegmentRotation((elbow - shoulder).normalized, fwd));
            if (fore != null) Set(fore, elbow, SegmentRotation((end - elbow).normalized, fwd));
            return end;
        }

        /// <summary>a köküne bağlı iki kemik; hedefe ulaşılamıyorsa zincir hedefe doğru uzatılır.</summary>
        static Vector3 SolveTwoBone(Vector3 a, Vector3 target, float l1, float l2, Vector3 hint, out Vector3 end)
        {
            Vector3 d = target - a;
            float dist = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + 1e-3f, l1 + l2 - 1e-4f);
            Vector3 dir = d.sqrMagnitude > 1e-8f ? d.normalized : Vector3.down;
            end = a + dir * dist;
            float x = (l1 * l1 - l2 * l2 + dist * dist) / (2f * dist);
            float y = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x));
            Vector3 bend = Vector3.ProjectOnPlane(hint, dir);
            if (bend.sqrMagnitude < 1e-6f) bend = Vector3.ProjectOnPlane(Vector3.forward, dir);
            return a + dir * x + bend.normalized * y;
        }

        /// <summary>Yerel +Y ekseni dir yönüne, yerel +Z (ön yüz) frontHint'e en yakın yöne bakar.</summary>
        public static Quaternion SegmentRotation(Vector3 dir, Vector3 frontHint)
        {
            Vector3 front = Vector3.ProjectOnPlane(frontHint, dir);
            if (front.sqrMagnitude < 1e-6f) front = Vector3.ProjectOnPlane(Vector3.forward, dir);
            if (front.sqrMagnitude < 1e-6f) front = Vector3.ProjectOnPlane(Vector3.right, dir);
            return Quaternion.LookRotation(front.normalized, dir);
        }

        static void Set(Transform t, Vector3 pos, Quaternion rot)
        {
            if (t == null) return;
            t.localPosition = pos;
            t.localRotation = rot;
        }
    }
}
