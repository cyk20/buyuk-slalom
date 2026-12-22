using System.Collections.Generic;
using UnityEngine;

namespace BuyukSlalom
{
    /// <summary>
    /// Kariyerde seçilen görünüm: ten rengi gözlüğün altındaki yüze, saç kaskın altından ensede ve kulak arkasında
    /// görünür (kısa: ince bant, orta: enseye iner, uzun: yakaya dökülür, kıvırcık: kabarık, kazınmış: yok). Yüz için
    /// kayakçıya özel bir malzeme kopyası kullanılır (seyircilerin ten malzemesi değişmez); saç başın alt nesnesidir,
    /// böylece hayalet ve tekrar kopyalarında da görünür.
    /// </summary>
    public class SkierAppearance : MonoBehaviour
    {
        public static readonly Color[] SkinTones =
        {
            new Color(0.93f, 0.76f, 0.64f), new Color(0.86f, 0.66f, 0.5f), new Color(0.74f, 0.53f, 0.38f),
            new Color(0.58f, 0.4f, 0.28f), new Color(0.36f, 0.24f, 0.17f)
        };
        public static readonly Color[] HairColors =
        {
            new Color(0.04f, 0.035f, 0.03f), new Color(0.22f, 0.13f, 0.07f), new Color(0.42f, 0.3f, 0.18f),
            new Color(0.78f, 0.64f, 0.38f), new Color(0.55f, 0.2f, 0.08f), new Color(0.6f, 0.6f, 0.6f)
        };

        const int SkinSubmesh = 3, HelmetSubmesh = 0;
        GameObject hair;
        Material skinMat, hairMat;

        public void Apply(int skinTone, int hairStyle, int hairColor)
        {
            var rig = GetComponent<SkierRig>();
            if (rig == null || rig.head == null) return;
            var head = rig.head.GetComponent<Renderer>();
            if (head == null) return;

            var mats = head.sharedMaterials;
            if (mats.Length > SkinSubmesh && mats[SkinSubmesh] != null)
            {
                if (skinMat == null) skinMat = new Material(mats[SkinSubmesh]) { name = "KayakciTen" };
                skinMat.SetColor("_BaseColor", SkinTones[Mathf.Clamp(skinTone, 0, SkinTones.Length - 1)]);
                mats[SkinSubmesh] = skinMat;
                head.sharedMaterials = mats;
            }

            if (hair != null) Destroy(hair);
            hair = null;
            var mesh = HairMesh(hairStyle);
            if (mesh == null || mats.Length <= HelmetSubmesh) return;
            if (hairMat == null) hairMat = new Material(mats[HelmetSubmesh]) { name = "KayakciSac" };
            hairMat.SetColor("_BaseColor", HairColors[Mathf.Clamp(hairColor, 0, HairColors.Length - 1)]);
            hairMat.SetFloat("_Smoothness", 0.28f);
            hair = new GameObject("Sac");
            hair.transform.SetParent(rig.head, false);
            hair.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = hair.AddComponent<MeshRenderer>();
            mr.sharedMaterial = hairMat;
        }

        void OnDestroy()
        {
            if (skinMat != null) Destroy(skinMat);
            if (hairMat != null) Destroy(hairMat);
        }

        /// <summary>
        /// Başın arka yarısını saran saç kabuğu (baş yerel uzayında; kaskın alt kenarı y ≈ 0,06, ön +z). Üst kenar kaskın
        /// içinde kalır; alt kenar stile göre enseye iner. 0 kısa, 1 orta, 2 uzun, 3 kazınmış (yok), 4 kıvırcık.
        /// </summary>
        static Mesh HairMesh(int style)
        {
            if (style == 3) return null;
            float yBottom = style switch { 0 => 0.035f, 1 => 0.0f, 2 => -0.07f, _ => 0.015f };
            float puff = style == 4 ? 0.022f : style == 2 ? 0.012f : 0.008f;
            const float yTop = 0.1f;
            const int rings = 6, segs = 16;
            float a0 = 212f * Mathf.Deg2Rad, a1 = 328f * Mathf.Deg2Rad; // kulak arkasından kulak arkasına
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var tri = new List<int>();
            for (int i = 0; i <= rings; i++)
            {
                float t = (float)i / rings;
                float y = Mathf.Lerp(yBottom, yTop, t);
                for (int j = 0; j <= segs; j++)
                {
                    float a = Mathf.Lerp(a0, a1, (float)j / segs);
                    float back = Mathf.Clamp01(-Mathf.Sin(a));
                    // Baş (yüz loft'u 0,072 × 0,078, merkez z +0,035) biraz dışında; uzun saç aşağıda yakaya doğru açılır.
                    float r = puff + (style == 2 ? Mathf.Lerp(0.02f, 0f, t) * back : 0f);
                    if (style == 4) r += 0.006f * Mathf.Sin(a * 9f) * Mathf.Sin(t * 7f);
                    float rx = 0.074f + r, rz = 0.08f + r;
                    // Alt kenar arkada en aşağıda, kulak arkasına doğru yükselir.
                    float yy = Mathf.Lerp(Mathf.Lerp(yTop - 0.02f, yBottom, back), yTop, t);
                    var p = new Vector3(Mathf.Cos(a) * rx, i == 0 ? Mathf.Lerp(0.05f, yBottom, back) : yy, Mathf.Sin(a) * rz + 0.035f);
                    v.Add(p);
                    n.Add(new Vector3(Mathf.Cos(a) / rx, 0f, Mathf.Sin(a) / rz).normalized);
                }
            }
            int w = segs + 1;
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < segs; j++)
                {
                    int q = i * w + j;
                    tri.Add(q); tri.Add(q + w); tri.Add(q + 1);
                    tri.Add(q + 1); tri.Add(q + w); tri.Add(q + w + 1);
                }
            var mesh = new Mesh { name = "Sac" };
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
