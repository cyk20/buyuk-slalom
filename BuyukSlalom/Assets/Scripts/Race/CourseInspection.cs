using UnityEngine;
using UnityEngine.InputSystem;

namespace BuyukSlalom
{
    /// <summary>
    /// Parkur keşfi (rapor 3.3): yarıştan önce gerçek yarışçılar gibi parkurdan yan kayarak inip kapıları incelemek.
    /// Kayakçının bir kopyası, iç direklerin pist ortası tarafından (kapılardan geçmeden) kayaklar yamaca çapraz
    /// yavaşça iner; her kapıda yüzünü kapının dış tarafına çevirir (düşey hattan geçen bir pivot). Kamera kopyanın
    /// çevresinde serbestçe çevrilir. Fiziğe dokunmaz: gerçek kayakçı startta bekler, keşif bitince her şey yerinde.
    /// </summary>
    public class CourseInspection : MonoBehaviour
    {
        public bool Active { get; private set; }
        public float Z { get; private set; }
        public int NextGate { get; private set; }
        public float Speed { get; private set; }

        const float SlowSpeed = 2.5f, CruiseSpeed = 7f, FastSpeed = 22f;

        TrackLayout track;
        Camera cam;
        FollowCamera follow;
        SkierRig realRig, bodyRig;
        GameObject body;
        float facing;          // -1: -x'e (sola) bakıyor, +1: sağa; 0: düşey hat
        float yaw, pitch = 9f;  // kamera: düşey hattan sapma ve yamaca göre aşağı bakış (derece)
        float slopeDeg;
        Vector3 camPos;
        float startZ;

        public bool Begin(SkierController skier, Camera camera, FollowCamera followCam, TrackLayout layout)
        {
            if (Active || skier == null || camera == null || layout == null || layout.gates.Count == 0) return false;
            realRig = skier.GetComponent<SkierRig>();
            if (realRig == null || realRig.rigRoot == null) return false;
            track = layout;
            cam = camera;
            follow = followCam;
            body = GhostRun.CloneBody(realRig, "Kesif", null, out bodyRig);
            foreach (var c in body.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            realRig.rigRoot.gameObject.SetActive(false);
            if (follow != null) follow.enabled = false;
            startZ = skier.transform.position.z;
            Z = startZ;
            NextGate = 0;
            Speed = CruiseSpeed;
            facing = Mathf.Sign(track.gates[0].innerX);
            yaw = 0f;
            pitch = 9f;
            Active = true;
            Place(0f, true);
            return true;
        }

        public void End()
        {
            if (!Active) return;
            Active = false;
            if (body != null) Destroy(body);
            if (realRig != null && realRig.rigRoot != null) realRig.rigRoot.gameObject.SetActive(true);
            if (follow != null)
            {
                follow.enabled = true;
                follow.SnapNow();
            }
        }

        /// <summary>z'deki keşif hattı: iç direğin 1,8 m pist ortası tarafı, kapılar arasında yumuşak geçiş.</summary>
        float LineX(float z)
        {
            var gs = track.gates;
            float X(int i) => gs[i].innerX - Mathf.Sign(gs[i].innerX) * 1.8f;
            if (z <= gs[0].z) return Mathf.Lerp(0f, X(0), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(startZ, gs[0].z, z)));
            for (int i = 0; i < gs.Count - 1; i++)
                if (z <= gs[i + 1].z)
                    return Mathf.Lerp(X(i), X(i + 1), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(gs[i].z, gs[i + 1].z, z)));
            int l = gs.Count - 1;
            return Mathf.Lerp(X(l), 0f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(gs[l].z, track.finishZ, z)));
        }

        Vector3 Ground(float x, float z, out Vector3 normal)
        {
            float h = track.GetHeight(z);
            if (Physics.Raycast(new Vector3(x, h + 15f, z), Vector3.down, out RaycastHit hit, 40f, ~0, QueryTriggerInteraction.Ignore))
            {
                normal = hit.normal;
                return hit.point;
            }
            normal = Vector3.up;
            return new Vector3(x, h, z);
        }

        void Update()
        {
            if (!Active) return;
            float dt = Time.deltaTime;
            var kb = Keyboard.current;
            var gp = Gamepad.current;
            var mouse = Mouse.current;

            // Hız: W/↑ hızlan, S/↓ yavaşla (sol çubuk dikey de olur).
            float throttle = 0f;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) throttle += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) throttle -= 1f;
            }
            if (gp != null) throttle += gp.leftStick.ReadValue().y;
            throttle = Mathf.Clamp(throttle, -1f, 1f);
            float want = throttle >= 0f ? Mathf.Lerp(CruiseSpeed, FastSpeed, throttle) : Mathf.Lerp(CruiseSpeed, SlowSpeed, -throttle);
            Speed = Mathf.MoveTowards(Speed, want, 12f * dt);

            // Bakış: A/D veya ←/→, sağ fare tuşu basılıyken fare, sağ çubuk.
            float yawIn = 0f, pitchIn = 0f;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) yawIn -= 90f * dt;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) yawIn += 90f * dt;
            }
            if (mouse != null && mouse.rightButton.isPressed)
            {
                Vector2 d = mouse.delta.ReadValue();
                yawIn += d.x * 0.15f;
                pitchIn -= d.y * 0.15f;
            }
            if (gp != null)
            {
                Vector2 r = gp.rightStick.ReadValue();
                yawIn += r.x * 110f * dt;
                pitchIn -= r.y * 80f * dt;
            }
            yaw = Mathf.Repeat(yaw + yawIn + 180f, 360f) - 180f;
            pitch = Mathf.Clamp(pitch + pitchIn, -25f, 45f);

            Z += Speed * dt;
            if (Z >= track.finishZ - 4f) { End(); return; }
            Place(dt, false);
        }

        void Place(float dt, bool snap)
        {
            var gs = track.gates;
            while (NextGate < gs.Count && gs[NextGate].z < Z - 1f) NextGate++;

            // Yüz yönü: sıradaki kapının dış tarafına (kapıya yaklaşırken döner; dönüş düşey hattan geçer).
            float wantFacing = NextGate < gs.Count ? Mathf.Sign(gs[NextGate].innerX) : facing;
            facing = snap ? wantFacing : Mathf.MoveTowards(facing, wantFacing, 1.6f * dt);

            float x = LineX(Z);
            Vector3 p = Ground(x, Z, out Vector3 n);
            float headingDeg = facing * 72f; // 0: düşey hat (+z); ±72°: kayaklar yamaca neredeyse dik
            Vector3 fwd = Vector3.ProjectOnPlane(Quaternion.Euler(0f, headingDeg, 0f) * Vector3.forward, n).normalized;
            body.transform.SetPositionAndRotation(p, Quaternion.LookRotation(fwd, n));
            // Yan kayma duruşu: hafif çömelmiş, yamaç tarafındaki kenarlara az basarak, gövde yamaca yaslı.
            float s = Mathf.Clamp(facing * 1.4f, -1f, 1f);
            float wob = Mathf.Sin(Time.time * 2.1f) * 1.5f;
            bodyRig.Pose(s * 7f + wob * 0.3f, s * 11f + wob, 0.28f, 0f);

            // Kamera: kopyanın yamaç üstü arkasında, düşey hattan yaw kadar dönmüş, yumuşak takip. Aşağı bakış yamaca
            // göre: düşey hatta bakarken eğim açısı eklenir (yoksa 17°'lik yamaçta kamera ufka bakar, kapılar küçülür).
            float sl = Mathf.Atan2(track.GetHeight(Z - 6f) - track.GetHeight(Z + 6f), 12f) * Mathf.Rad2Deg;
            slopeDeg = snap ? sl : Mathf.Lerp(slopeDeg, sl, 1f - Mathf.Exp(-2f * dt));
            Vector3 target = p + Vector3.up * 1.0f;
            Quaternion look = Quaternion.Euler(pitch + slopeDeg * Mathf.Cos(yaw * Mathf.Deg2Rad), yaw, 0f);
            Vector3 want = target - look * Vector3.forward * 7f;
            float gh = Ground(want.x, want.z, out _).y + 0.8f;
            if (want.y < gh) want.y = gh;
            camPos = snap ? want : Vector3.Lerp(camPos, want, 1f - Mathf.Exp(-8f * dt));
            cam.transform.position = camPos;
            // Bakış noktası biraz aşağıya, ileriye: sıradaki kapılar görünsün.
            cam.transform.rotation = Quaternion.LookRotation(target + look * Vector3.forward * 6f - camPos, Vector3.up);
            if (!snap) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 60f, 1f - Mathf.Exp(-3f * dt));
            else cam.fieldOfView = 60f;
        }
    }
}
