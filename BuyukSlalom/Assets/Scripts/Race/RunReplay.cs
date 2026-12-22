using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BuyukSlalom
{
    /// <summary>
    /// Yayın tarzı tekrar (rapor 3.3): son bitirilen iniş, pist kenarındaki sabit "TV kameralarından" izlenir.
    /// Kameralar pist boyunca ~105 m arayla iki yana sırayla dizilir, sonuncusu bitiş çizgisine bakar. Kayakçı
    /// yaklaştığı kameraya 6 m kalınca bir sonrakine kesilir. Görüş açısı mesafeyle daralır (tele): kayakçı karede
    /// hep benzer boyda kalır. Hafif gecikmeli takip ve el titremesi kameraman hissi verir. Gerçek kayakçının bedeni
    /// gizlenir, yerine kaydı oynatan bir kopya görünür; takip kamerası tekrar bitince geri gelir.
    /// </summary>
    public class RunReplay : MonoBehaviour
    {
        public bool Active { get; private set; }
        public float Time { get; private set; }
        public float Duration { get; private set; }
        /// <summary>Oynatma hızı: 1 normal, Shift (gamepad: sağ tetik) basılıyken ağır çekim.</summary>
        public float Rate { get; private set; } = 1f;

        float[] frames;
        int cursor;
        GameObject body;
        SkierRig bodyRig, realRig;
        Camera cam;
        FollowCamera follow;
        TrackLayout track;
        readonly List<Vector3> cams = new List<Vector3>();
        int camIndex;
        float fov;
        Vector3 lookPos;

        public bool Begin(float[] recording, SkierController skier, Camera camera, FollowCamera followCam, TrackLayout layout)
        {
            if (Active || recording == null || camera == null || skier == null) return false;
            realRig = skier.GetComponent<SkierRig>();
            if (realRig == null || realRig.rigRoot == null) return false;
            frames = recording;
            Duration = GhostRun.Duration(frames);
            if (Duration <= 0f) return false;
            Time = 0f;
            cursor = 0;
            cam = camera;
            follow = followCam;
            track = layout;
            if (follow != null) follow.enabled = false;
            // Önce kopyala, sonra gizle: gizli nesnenin kopyası da gizli doğar.
            body = GhostRun.CloneBody(realRig, "Tekrar", null, out bodyRig);
            realRig.rigRoot.gameObject.SetActive(false);
            BuildCameras();
            camIndex = -1;
            Active = true;
            Step(0f);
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

        void BuildCameras()
        {
            cams.Clear();
            float half = track.trackWidth * 0.5f + 7f;
            int i = 0;
            for (float z = 40f; z < track.finishZ - 70f; z += 105f, i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                cams.Add(new Vector3(side * half, track.GetHeight(z) + 3.5f, z));
            }
            // Bitiş: ağların içinde, çizginin hemen ardında, yamaca bakan alçak kamera.
            float fz = track.finishZ + 6f;
            cams.Add(new Vector3(track.trackWidth * 0.5f - 4f, track.GetHeight(fz) + 2.2f, fz));
        }

        int Choose(float z)
        {
            for (int i = 0; i < cams.Count; i++)
                if (cams[i].z > z + 6f) return i;
            return cams.Count - 1;
        }

        void LateUpdate()
        {
            if (!Active) return;
            var kb = Keyboard.current;
            var gp = Gamepad.current;
            bool slow = (kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed)) || (gp != null && gp.rightTrigger.ReadValue() > 0.4f);
            Rate = Mathf.MoveTowards(Rate, slow ? 0.3f : 1f, 4f * UnityEngine.Time.unscaledDeltaTime);
            Step(UnityEngine.Time.deltaTime * Rate);
        }

        void Step(float dt)
        {
            Time += dt;
            if (Time > Duration + 1.5f) { End(); return; }
            if (!GhostRun.SampleAt(frames, Time, ref cursor, out var pos, out var rot, out var pose)) { End(); return; }
            body.transform.SetPositionAndRotation(pos, rot);
            bodyRig.Pose(pose.x, pose.y, pose.z, 0f);

            int ci = Choose(pos.z);
            Vector3 camPos = cams[ci];
            Vector3 target = pos + Vector3.up * 0.9f;
            float dist = Mathf.Max(1f, Vector3.Distance(camPos, target));
            // Kare yüksekliği ~6,4 m: kayakçı (1,6 m) ekranın dörtte biri kadar.
            float wantFov = Mathf.Clamp(2f * Mathf.Atan(3.2f / dist) * Mathf.Rad2Deg, 3.5f, 45f);
            if (ci != camIndex)
            {
                camIndex = ci;
                lookPos = target;
                fov = wantFov;
            }
            lookPos = Vector3.Lerp(lookPos, target, 1f - Mathf.Exp(-12f * dt));
            fov = Mathf.Lerp(fov, wantFov, 1f - Mathf.Exp(-4f * dt));
            // El titremesi: açıyla orantılı (tele çekimde de aynı ekran oranında); ağır çekimde de gerçek zamanda titrer.
            float tw = UnityEngine.Time.time * 0.7f;
            var wobble = new Vector3(Mathf.PerlinNoise(tw, 3.1f) - 0.5f, Mathf.PerlinNoise(7.7f, tw) - 0.5f, 0f) * (0.0035f * dist * fov / 20f);
            cam.transform.position = camPos;
            cam.transform.rotation = Quaternion.LookRotation(lookPos + wobble - camPos, Vector3.up);
            cam.fieldOfView = fov;
        }
    }
}
