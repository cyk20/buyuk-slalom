using BuyukSlalom.Core.Career;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BuyukSlalom
{
    /// <summary>Kayakçı fiziği: oyunun ilk ayarı ya da araştırma raporuna dayanan gerçekçi model.</summary>
    public enum PhysicsModel { Klasik = 0, Gercekci = 1 }

    public enum SkierState { Idle, Racing, Fallen, Finished, Disqualified }

    /// <summary>
    /// Yarı gerçekçi kayak fiziği.
    /// - Dönüş isteği carving kapasitesini (hız / yarıçap) aşmazsa kayaklar kenarda tutar: hız korunur.
    /// - Aşarsa kayaklar kayar (skidding): yanal hız sürtünmeyle kaybolur, hız düşer.
    /// - Sert kayma, yüksek hızda tuck'ta dönüş ve ağa çarpma denge göstergesini doldurur. Taşarsa düşülür.
    /// </summary>
    public class SkierController : MonoBehaviour
    {
        [Header("Görsel")]
        public Transform visualRoot;

        [Header("Fizik modeli")]
        [Tooltip("Klasik: oyunun ilk ayarı. Gerçekçi: hıza bağlı yanal ivme sınırı, yerçekimi yardımı, yüke bağlı kar sürtünmesi, " +
                 "ölçülmüş hava direnci (Arastirma/ARASTIRMA_RAPORU.md, bölüm 4)")]
        public PhysicsModel physicsModel = PhysicsModel.Klasik;

        [Header("Gerçekçi model")]
        [Tooltip("Kayak kavis yarıçapı (m). FIS GS kayağı: 30")] public float sidecutRadius = 30f;
        [Tooltip("En yüksek kenar açısı (°): en dar dönüş = kavis yarıçapı × cos(açı)")] public float maxEdgeAngle = 70f;
        [Tooltip("Kenarın taşıyabileceği en yüksek yanal ivme (m/s²). 27 ≈ 2,75 g")] public float maxLateralAccel = 27f;
        [Tooltip("Kar sürtünme katsayısı; dönüş yüküyle çarpılır")] public float realSnowFriction = 0.025f;
        [Tooltip("Hava direnci: dik duruş (fren), orta (normal GS duruşu), tuck. Rüzgâr tüneli CdA 0,65 / 0,52 / 0,24 m²")]
        public float realDragHigh = 0.0034f, realDragMid = 0.0027f, realDragTuck = 0.0013f;
        [Tooltip("Kaymada yanal hızın ileri hıza dönüşme verimi (yanal enerji çoğunlukla ısıya gider)")] public float realSkidEfficiency = 0.1f;
        [Tooltip("Bu kayma açısının üstünde kayaklar kenarı kaçırır")] public float realCarveSlipLimitDeg = 8f;

        /// <summary>Oyuncunun seçtiği fizik modeli (oyunlar arasında saklanır).</summary>
        public static PhysicsModel PreferredModel
        {
            get => (PhysicsModel)Mathf.Clamp(PlayerPrefs.GetInt(PhysicsPrefKey, 0), 0, 1);
            set { PlayerPrefs.SetInt(PhysicsPrefKey, (int)value); PlayerPrefs.Save(); }
        }
        const string PhysicsPrefKey = "BuyukSlalom.FizikModeli";
        bool Realistic => physicsModel == PhysicsModel.Gercekci;

        [Header("Kar ve hava direnci")]
        [Tooltip("Kar sürtünme katsayısı")] public float snowFriction = 0.035f;
        [Tooltip("Ayakta hava direnci katsayısı (0.5·ρ·CdA/m)")] public float dragStanding = 0.0042f;
        [Tooltip("Tuck pozisyonunda hava direnci katsayısı")] public float dragTuck = 0.0019f;

        [Header("Dönüş")]
        [Tooltip("Carving ile mümkün en dar dönüş yarıçapı (m), 15 m/s altında")] public float carveRadiusMin = 9f;
        [Tooltip("15 m/s üstünde her m/s için yarıçap artışı (oran)")] public float carveRadiusSpeedFactor = 0.04f;
        [Tooltip("Tuck pozisyonunda dönüş kabiliyeti çarpanı")] public float tuckTurnFactor = 0.4f;
        [Tooltip("Düşük hızda en yüksek dönüş hızı (rad/s)")] public float maxPivotRate = 1.6f;
        [Tooltip("Klavye: tuş basılı tutuldukça dönüşün sertleşme hızı")] public float steerRampUp = 2.2f;
        public float steerRelease = 7f;
        public float steerMinOnPress = 0.15f;
        [Tooltip("Gamepad: ölü bölge ve tepki eğrisi üssü (1 doğrusal; büyüdükçe merkeze yakın ince ayar kolaylaşır)")]
        public float analogDeadZone = 0.15f, analogExponent = 1.6f;
        public float carveGrip = 10f;
        public float skidGrip = 3.2f;
        [Tooltip("Carving'de yanal hızın ileri hıza dönüşme verimi")] public float carveEfficiency = 0.97f;
        [Tooltip("Kaymada yanal hızın ileri hıza dönüşme verimi")] public float skidEfficiency = 0.3f;
        [Tooltip("Bu kayma açısının üstünde kayaklar kenarı kaçırır")] public float carveSlipLimitDeg = 12f;
        public float brakeDecel = 7f;

        [Header("Denge")]
        public float balanceSkidGain = 0.045f;
        public float balanceTuckTurnGain = 0.6f;
        public float balanceRecovery = 0.35f;
        public float netHitBalance = 0.5f;
        public float fallRecoverTime = 2.2f;
        [Tooltip("Bu hızın üstündeki düşüşler ağır düşüştür (DNF), m/s")] public float severeFallSpeed = 27f;

        [Header("Pist")]
        public float trackHalfWidth = 24f;
        public LayerMask groundMask = ~0;

        public Vector3 Velocity => velocity;
        public Vector3 Heading => heading;
        public float Speed => velocity.magnitude;
        public float Balance { get; private set; }
        public bool IsSkidding { get; private set; }
        public bool IsTucking { get; private set; }
        public float Steer => steer;
        /// <summary>Düşüşte yatılan taraf (+1 / -1), görsel iskelet için.</summary>
        public float FallSide => fallSide;
        public bool IsBraking => brakeInput;
        public SkierState State { get; private set; } = SkierState.Idle;

        /// <summary>Düşünce tetiklenir. Parametre: ağır düşüş mü.</summary>
        public event System.Action<bool> Fell;

        Vector3 velocity;
        Vector3 heading = Vector3.forward;
        Vector3 groundNormal = Vector3.up;
        Vector3 visualNormal = Vector3.up;
        float steer;
        bool brakeInput;
        float fallTimer;
        float fallSide = 1f;
        float visRoll, visPitch, visCrouch = 1f;
        const float MaxSubstep = 1f / 120f;

        void Start()
        {
            if (State == SkierState.Idle) ResetTo(transform.position, Vector3.forward);
        }

        public void ResetTo(Vector3 position, Vector3 direction)
        {
            State = SkierState.Idle;
            velocity = Vector3.zero;
            heading = direction.normalized;
            steer = 0f;
            Balance = 0f;
            fallTimer = 0f;
            IsSkidding = false;
            IsTucking = false;
            if (SampleGround(position, out Vector3 p, out Vector3 n))
            {
                position = p;
                groundNormal = visualNormal = n;
            }
            transform.position = position;
            transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(heading, groundNormal), groundNormal);
            foreach (var t in GetComponentsInChildren<TrailRenderer>()) t.Clear();
        }

        public void Launch(float initialSpeed)
        {
            State = SkierState.Racing;
            velocity = Vector3.ProjectOnPlane(heading, groundNormal).normalized * initialSpeed;
        }

        public void Finish() => State = SkierState.Finished;

        // Kar koşulu uygulanmadan önceki ayarlar (birden çok çağrıda çarpanlar üst üste binmesin).
        bool snowBaseSaved;
        float baseCarveRadiusMin, baseMaxLateralAccel, baseCarveGrip, baseSkidGrip, baseCarveSlip, baseRealCarveSlip, baseSnowFriction, baseRealSnowFriction;
        float baseSkidEff, baseRealSkidEff, baseDragTuck, baseDragStanding, baseRealDragTuck, baseRealDragMid, baseRealDragHigh;
        float baseBalanceSkid, baseBalanceTuck, baseBalanceRecovery, baseNetHit, baseFallTime;

        /// <summary>
        /// Pistin kar koşulunu uygular. grip &lt; 1 (buz): kenar daha az tutar; klasik modelde en dar carving yarıçapı
        /// büyür, gerçekçi modelde yanal ivme sınırı düşer, kayma daha erken başlar. friction: kar sürtünmesi çarpanı
        /// (&lt; 1 hızlı kar). Bot ölçümü de aynı koşulla yapılır, böylece referans süre pistin karına göre ölçülür.
        /// </summary>
        public void ApplySnow(float grip, float friction)
        {
            snowGrip = Mathf.Clamp(grip, 0.5f, 1.5f);
            snowFrictionScale = Mathf.Clamp(friction, 0.3f, 2f);
            ApplyConditions();
        }

        /// <summary>Kariyerdeki sporcu yetenekleri. Seviye 0'da hiçbir değer değişmez; kar koşulunun üstüne çarpılır.</summary>
        public void ApplySkills(SkillEffects fx)
        {
            skills = fx;
            ApplyConditions();
        }

        /// <summary>Yarış baskısı: denge göstergesinin dolma hızına eklenen oran (2. manşta önde start alırken).</summary>
        public float BalancePressure { get; set; }

        float snowGrip = 1f, snowFrictionScale = 1f;
        SkillEffects skills = SkillEffects.None;

        void ApplyConditions()
        {
            if (!snowBaseSaved)
            {
                snowBaseSaved = true;
                baseCarveRadiusMin = carveRadiusMin; baseMaxLateralAccel = maxLateralAccel;
                baseCarveGrip = carveGrip; baseSkidGrip = skidGrip;
                baseCarveSlip = carveSlipLimitDeg; baseRealCarveSlip = realCarveSlipLimitDeg;
                baseSnowFriction = snowFriction; baseRealSnowFriction = realSnowFriction;
                baseSkidEff = skidEfficiency; baseRealSkidEff = realSkidEfficiency;
                baseDragTuck = dragTuck; baseDragStanding = dragStanding;
                baseRealDragTuck = realDragTuck; baseRealDragMid = realDragMid; baseRealDragHigh = realDragHigh;
                baseBalanceSkid = balanceSkidGain; baseBalanceTuck = balanceTuckTurnGain; baseBalanceRecovery = balanceRecovery;
                baseNetHit = netHitBalance; baseFallTime = fallRecoverTime;
            }
            float grip = snowGrip, friction = snowFrictionScale;
            carveRadiusMin = baseCarveRadiusMin / grip * skills.carveRadius;
            maxLateralAccel = baseMaxLateralAccel * grip * skills.lateral;
            carveGrip = baseCarveGrip * grip;
            skidGrip = baseSkidGrip * grip;
            carveSlipLimitDeg = baseCarveSlip * grip * skills.carveSlip;
            realCarveSlipLimitDeg = baseRealCarveSlip * grip * skills.carveSlip;
            snowFriction = baseSnowFriction * friction;
            realSnowFriction = baseRealSnowFriction * friction;
            skidEfficiency = baseSkidEff * skills.skidEfficiency;
            realSkidEfficiency = baseRealSkidEff * skills.skidEfficiency;
            dragTuck = baseDragTuck * skills.dragTuck;
            dragStanding = baseDragStanding * skills.dragStanding;
            realDragTuck = baseRealDragTuck * skills.dragTuck;
            realDragMid = baseRealDragMid * skills.dragStanding;
            realDragHigh = baseRealDragHigh * skills.dragStanding;
            balanceSkidGain = baseBalanceSkid * skills.balanceGain;
            balanceTuckTurnGain = baseBalanceTuck * skills.balanceGain;
            balanceRecovery = baseBalanceRecovery * skills.balanceRecovery;
            netHitBalance = baseNetHit * skills.netHit;
            fallRecoverTime = baseFallTime * skills.fallTime;
        }

        /// <summary>Kapı paneline temas: gövde paneli iterken hızın küçük bir oranı kaybolur (en çok %5).</summary>
        public void GateImpact(float speedLossFraction)
        {
            if (State != SkierState.Racing) return;
            velocity *= 1f - Mathf.Clamp(speedLossFraction, 0f, 0.05f);
        }
        public void Disqualify() => State = SkierState.Disqualified;

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            ReadInput(dt);

            TickFall(dt);
            Advance(dt);
            UpdateVisual(dt);
        }

        /// <summary>
        /// Girdiyi cihazlardan okumadan fiziği ilerletir. Editördeki bot ölçüm aracı kullanır.
        /// </summary>
        public void StepExternal(float dt, float steerValue, bool tuck, bool brake)
        {
            steer = Mathf.Clamp(steerValue, -1f, 1f);
            IsTucking = tuck && !brake && State == SkierState.Racing;
            brakeInput = brake;
            TickFall(dt);
            Advance(dt);
        }

        /// <summary>Kayakçının anlık hareket durumu. Bot ölçümü aynı noktadan birçok hat denemek için saklar ve geri yükler.</summary>
        public struct Motion
        {
            public Vector3 position, velocity, heading, normal;
            public float balance;
        }

        public Motion SaveMotion() => new Motion
        {
            position = transform.position, velocity = velocity, heading = heading, normal = groundNormal, balance = Balance
        };

        public void LoadMotion(in Motion m)
        {
            State = SkierState.Racing;
            transform.position = m.position;
            velocity = m.velocity;
            heading = m.heading;
            groundNormal = m.normal;
            Balance = m.balance;
        }

        /// <summary>Verilen hızda carving ile ve kayarak ulaşılabilecek en yüksek dönüş hızları (rad/s).</summary>
        public void GetTurnLimits(float speed, bool tucking, out float carveMax, out float turnMax)
        {
            float carveRadius = Realistic
                // Gerçekçi: kayak geometrisinin izin verdiği en dar yarıçap ile kenarın taşıyabileceği yanal ivmenin
                // gerektirdiği yarıçaptan büyüğü. Yavaşta dar dönüş korunur, hızlıda dönüş doğal olarak açılır.
                ? Mathf.Max(GeometricRadius, speed * speed / Mathf.Max(1f, maxLateralAccel))
                : carveRadiusMin * (1f + Mathf.Max(0f, speed - 15f) * carveRadiusSpeedFactor);
            carveMax = speed / carveRadius;
            turnMax = Mathf.Max(carveMax * 1.8f, maxPivotRate);
            if (tucking)
            {
                carveMax *= tuckTurnFactor;
                turnMax *= tuckTurnFactor;
            }
        }

        float GeometricRadius => sidecutRadius * Mathf.Cos(maxEdgeAngle * Mathf.Deg2Rad);

        /// <summary>Son adımda kenarın taşıdığı yanal ivmenin sınıra oranı (gerçekçi modelde; HUD göstergesi için).</summary>
        public float EdgeLoad { get; private set; }

        void TickFall(float dt)
        {
            if (State != SkierState.Fallen) return;
            fallTimer -= dt;
            if (fallTimer > 0f) return;
            State = SkierState.Racing;
            Vector3 v = Vector3.ProjectOnPlane(velocity, groundNormal);
            heading = v.sqrMagnitude > 1f ? v.normalized : Vector3.ProjectOnPlane(Vector3.forward, groundNormal).normalized;
        }

        void Advance(float dt)
        {
            if (State == SkierState.Idle) return;
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt / MaxSubstep));
            float h = dt / steps;
            for (int i = 0; i < steps; i++) Simulate(h);
        }

        void ReadInput(float dt)
        {
            float dir = 0f, analog = 0f;
            bool usingAnalog = false, tuck = false, brake = false;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) dir -= 1f;
                if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) dir += 1f;
                tuck |= kb.upArrowKey.isPressed || kb.wKey.isPressed;
                brake |= kb.downArrowKey.isPressed || kb.sKey.isPressed;
            }

            var gp = Gamepad.current;
            if (gp != null)
            {
                float x = gp.leftStick.ReadValue().x;
                if (Mathf.Abs(x) > analogDeadZone)
                {
                    // Ölü bölgeden sonra 0..1'e yeniden ölçeklenir (kenarda sıçrama olmaz), sonra eğri uygulanır.
                    float m = Mathf.Clamp01((Mathf.Abs(x) - analogDeadZone) / (1f - analogDeadZone));
                    analog = Mathf.Sign(x) * Mathf.Pow(m, analogExponent);
                    usingAnalog = true;
                }
                tuck |= gp.rightTrigger.ReadValue() > 0.5f || gp.buttonSouth.isPressed;
                brake |= gp.leftTrigger.ReadValue() > 0.5f;
            }

            bool control = State == SkierState.Racing;
            if (!control)
            {
                dir = 0f;
                usingAnalog = false;
                tuck = false;
                brake = false;
            }

            if (usingAnalog)
            {
                steer = Mathf.MoveTowards(steer, analog, 8f * dt);
            }
            else if (dir != 0f)
            {
                bool reversing = steer * dir < 0f;
                if (!reversing && Mathf.Abs(steer) < steerMinOnPress) steer = steerMinOnPress * dir;
                steer = Mathf.MoveTowards(steer, dir, (reversing ? steerRelease : steerRampUp) * dt);
            }
            else
            {
                steer = Mathf.MoveTowards(steer, 0f, steerRelease * dt);
            }

            IsTucking = tuck && !brake;
            brakeInput = brake;
        }

        void Simulate(float h)
        {
            bool racing = State == SkierState.Racing;
            bool fallen = State == SkierState.Fallen;
            bool stopping = State == SkierState.Finished || State == SkierState.Disqualified;

            Vector3 n = groundNormal;
            Vector3 g = Physics.gravity;
            velocity += Vector3.ProjectOnPlane(g, n) * h;
            float speed = velocity.magnitude;

            heading = Vector3.ProjectOnPlane(heading, n);
            heading = heading.sqrMagnitude > 1e-4f ? heading.normalized : Vector3.ProjectOnPlane(Vector3.forward, n).normalized;

            // --- Dönüş ---
            bool brake = brakeInput || stopping;
            GetTurnLimits(speed, IsTucking, out float carveMax, out float turnMax);
            float yaw = fallen ? 0f : steer * turnMax;
            bool carveCmd;
            if (Realistic)
            {
                // Yerçekimi yardımı: eğim düzlemindeki yerçekiminin dönüş merkezine bakan bileşeni kenarın yükünü
                // azaltır (dönüşün üst yarısı) ya da artırır (alt yarı). "Erken dön, yüksekten gir" bundan doğar.
                Vector3 gp = Vector3.ProjectOnPlane(g, n);
                Vector3 right = Vector3.Cross(n, heading);
                float assist = Mathf.Abs(yaw) > 1e-4f ? Vector3.Dot(gp, right * Mathf.Sign(yaw)) : 0f;
                float aEdge = speed * Mathf.Abs(yaw) - assist;
                EdgeLoad = Mathf.Max(0f, aEdge) / Mathf.Max(1f, maxLateralAccel);
                carveCmd = !brake && !fallen && Mathf.Abs(yaw) <= speed / GeometricRadius * 1.05f
                           && aEdge <= maxLateralAccel * 1.05f;
            }
            else
            {
                EdgeLoad = carveMax > 1e-4f ? Mathf.Abs(yaw) / carveMax : 0f;
                carveCmd = !brake && !fallen && Mathf.Abs(yaw) <= carveMax * 1.05f;
            }
            heading = Quaternion.AngleAxis(yaw * h * Mathf.Rad2Deg, n) * heading;

            // --- Kenar tutuşu: yanal hızın ileri hıza dönüşmesi ---
            float P = Vector3.Dot(velocity, heading);
            Vector3 lat = velocity - heading * P;
            float L = lat.magnitude;
            float slip = Mathf.Atan2(L, Mathf.Abs(P)) * Mathf.Rad2Deg;
            bool carving = carveCmd && slip < (Realistic ? realCarveSlipLimitDeg : carveSlipLimitDeg);
            float grip = carving ? carveGrip : skidGrip;
            float eff = carving ? carveEfficiency : (Realistic ? realSkidEfficiency : skidEfficiency);
            if (brake) eff = 0.05f;
            if (fallen) { grip = 1.5f; eff = 0f; }
            float L2 = L * Mathf.Exp(-grip * h);
            float p2sq = P * P + eff * (L * L - L2 * L2);
            float P2 = (P >= 0f ? 1f : -1f) * Mathf.Sqrt(Mathf.Max(0f, p2sq));
            velocity = heading * P2 + (L > 1e-4f ? lat * (L2 / L) : Vector3.zero);

            IsSkidding = speed > 3f && (brake || (!carving && (Mathf.Abs(steer) > 0.05f || L2 > 1.5f)));

            // --- Sürtünme, fren, hava direnci ---
            speed = velocity.magnitude;
            if (speed > 1e-3f)
            {
                float gN = Mathf.Abs(Vector3.Dot(g, n));
                float dec;
                if (Realistic)
                {
                    // Sürtünme normal kuvvetle orantılı: dönüşte kayak tabanına binen yük artar, sıkı dönüşün bedeli olur.
                    float aLat = Mathf.Min(speed * Mathf.Abs(yaw), maxLateralAccel * 1.3f);
                    dec = realSnowFriction * Mathf.Sqrt(gN * gN + aLat * aLat);
                    dec += (IsTucking ? realDragTuck : (brake ? realDragHigh : realDragMid)) * speed * speed;
                }
                else
                {
                    dec = snowFriction * gN;
                    dec += (IsTucking ? dragTuck : dragStanding) * speed * speed;
                }
                // Güç yeteneği: dönüş ne kadar sertse kayıp o kadar azalır (kapı çıkışında hız korunur).
                dec *= Mathf.Lerp(1f, skills.turnLoss, Mathf.Clamp01(EdgeLoad));
                if (brake) dec += brakeDecel;
                if (fallen) dec += 5f;
                float ns = Mathf.Max(0f, speed - dec * h);
                velocity *= ns / speed;
                speed = ns;
            }

            // --- Denge ---
            if (racing)
            {
                float gain = 0f;
                if (IsSkidding && !brake) gain += balanceSkidGain * L2 * (speed / 15f);
                if (IsTucking) gain += balanceTuckTurnGain * Mathf.Abs(steer) * Mathf.Clamp01(speed / 20f);
                gain *= 1f + BalancePressure;
                Balance = Mathf.Max(0f, Balance + (gain - balanceRecovery) * h);
                if (Balance >= 1f) Fall();
            }

            // --- Konum, ağlar, zemine yapışma ---
            Vector3 pos = transform.position + velocity * h;
            if (Mathf.Abs(pos.x) > trackHalfWidth)
            {
                pos.x = Mathf.Sign(pos.x) * trackHalfWidth;
                if (State == SkierState.Racing && Mathf.Abs(velocity.x) > 4f)
                {
                    velocity *= 0.5f;
                    Balance += netHitBalance;
                    if (Balance >= 1f) Fall();
                }
                velocity.x = 0f;
            }

            if (SampleGround(pos, out Vector3 gpnt, out Vector3 gn))
            {
                pos.y = gpnt.y;
                groundNormal = gn;
                float m = velocity.magnitude;
                velocity = Vector3.ProjectOnPlane(velocity, gn);
                if (velocity.sqrMagnitude > 1e-6f) velocity = velocity.normalized * m;
            }
            transform.position = pos;
        }

        void Fall()
        {
            if (State != SkierState.Racing) return;
            bool severe = Speed > severeFallSpeed;
            fallSide = steer >= 0f ? 1f : -1f;
            State = SkierState.Fallen;
            fallTimer = fallRecoverTime;
            velocity *= 0.4f;
            Balance = 0f;
            steer = 0f;
            Fell?.Invoke(severe);
        }

        void UpdateVisual(float dt)
        {
            visualNormal = Vector3.Slerp(visualNormal, groundNormal, 1f - Mathf.Exp(-12f * dt));
            Vector3 fwd = Vector3.ProjectOnPlane(heading, visualNormal);
            if (fwd.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(fwd, visualNormal);

            if (visualRoot == null) return;
            float roll, pitch, crouch;
            if (State == SkierState.Fallen || (State == SkierState.Disqualified && fallTimer > 0f))
            {
                roll = -80f * fallSide; pitch = 0f; crouch = 0.8f;
            }
            else
            {
                float lean = Mathf.Clamp01(Speed / 18f);
                roll = -steer * 40f * lean;
                pitch = IsTucking ? 38f : 12f;
                crouch = IsTucking ? 0.72f : (brakeInput ? 0.9f : 1f);
            }
            float k = 1f - Mathf.Exp(-10f * dt);
            visRoll = Mathf.Lerp(visRoll, roll, k);
            visPitch = Mathf.Lerp(visPitch, pitch, k);
            visCrouch = Mathf.Lerp(visCrouch, crouch, k);
            visualRoot.localRotation = Quaternion.Euler(visPitch, 0f, visRoll);
            visualRoot.localScale = new Vector3(1f, visCrouch, 1f);
        }

        bool SampleGround(Vector3 p, out Vector3 point, out Vector3 normal)
        {
            if (Physics.Raycast(p + Vector3.up * 10f, Vector3.down, out RaycastHit hit, 60f, groundMask, QueryTriggerInteraction.Ignore))
            {
                point = hit.point;
                normal = hit.normal;
                return true;
            }
            point = p;
            normal = Vector3.up;
            return false;
        }
    }
}
