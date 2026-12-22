using UnityEngine;

namespace BuyukSlalom
{
    /// <summary>
    /// Pistin yanındaki telesiyej, gondol ya da teleski: taşıyıcılar halat boyunca sabit hızla ilerler. Yol, kurulumda
    /// hesaplanan noktalardan oluşur (halatın sarkması dahil). Kapalı yolda koltuklar istasyonlarda döner; açık yolda
    /// (teleskiyle çekilen kayakçılar) sona gelen taşıyıcı istasyonun içinde kaybolup baştan çıkar.
    /// </summary>
    public class LiftLine : MonoBehaviour
    {
        public Vector3[] path;
        public bool closed = true;
        [Tooltip("Halat hızı (m/s)")] public float speed = 2.4f;
        public Transform[] carriers;
        [Tooltip("Taşıyıcılar yamacın eğimine uyar (yerde kayan yolcular); kapalıysa dik asılı kalır")] public bool followSlope;

        float[] dist;
        float length;

        void Start() => Place(Time.time * speed);

        void Update() => Place(Time.time * speed);

        void Measure()
        {
            int n = path.Length, segs = closed ? n : n - 1;
            dist = new float[segs + 1];
            for (int i = 0; i < segs; i++) dist[i + 1] = dist[i] + Vector3.Distance(path[i], path[(i + 1) % n]);
            length = dist[segs];
        }

        /// <summary>Taşıyıcıları yolun verilen ilerlemesine göre eşit aralıkla dizer.</summary>
        public void Place(float travelled)
        {
            if (path == null || path.Length < 2 || carriers == null || carriers.Length == 0) return;
            if (dist == null || dist.Length == 0) Measure();
            for (int i = 0; i < carriers.Length; i++)
            {
                if (carriers[i] == null) continue;
                float d = Mathf.Repeat(travelled + i * length / carriers.Length, length);
                int lo = 0, hi = dist.Length - 1;
                while (hi - lo > 1)
                {
                    int mid = (lo + hi) >> 1;
                    if (dist[mid] <= d) lo = mid; else hi = mid;
                }
                Vector3 a = path[lo], b = path[(lo + 1) % path.Length], dir = b - a;
                if (!followSlope) dir.y = 0f;
                carriers[i].localPosition = Vector3.Lerp(a, b, Mathf.InverseLerp(dist[lo], dist[hi], d));
                if (dir.sqrMagnitude > 1e-6f) carriers[i].localRotation = Quaternion.LookRotation(dir);
            }
        }
    }
}
