using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BuyukSlalom.EditorTools
{
    /// <summary>Alt mesh (malzeme) destekli basit mesh oluşturucu: kutu, koni, silindir, birleştirme.</summary>
    public class MeshBuilder
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Vector3> N = new List<Vector3>();
        public readonly List<Vector2> UV = new List<Vector2>();
        public readonly List<int>[] T;

        public MeshBuilder(int submeshes)
        {
            T = new List<int>[submeshes];
            for (int i = 0; i < submeshes; i++) T[i] = new List<int>();
        }

        public int VertexCount => V.Count;

        public int Add(Vector3 p, Vector3 n, Vector2 uv = default)
        {
            V.Add(p); N.Add(n); UV.Add(uv);
            return V.Count - 1;
        }

        /// <summary>Unity'de ön yüz: Cross(b - a, c - a) yönü.</summary>
        public void Tri(int s, int a, int b, int c) { T[s].Add(a); T[s].Add(b); T[s].Add(c); }

        static readonly Vector3[] FaceNormals = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        /// <summary>Merkezli kutu. m yalnızca döndürme, öteleme ve eşit ölçek içermeli.</summary>
        public void Box(int s, Matrix4x4 m, Vector3 size)
        {
            Vector3 h = size * 0.5f;
            foreach (var n in FaceNormals)
            {
                Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 v = Vector3.Cross(u, n);
                Vector3 F = Vector3.Scale(n, h), U = Vector3.Scale(u, h), Vv = Vector3.Scale(v, h);
                Vector3 wn = m.MultiplyVector(n).normalized;
                int i0 = Add(m.MultiplyPoint3x4(F - U - Vv), wn, new Vector2(0, 0));
                int i1 = Add(m.MultiplyPoint3x4(F - U + Vv), wn, new Vector2(0, 1));
                int i2 = Add(m.MultiplyPoint3x4(F + U + Vv), wn, new Vector2(1, 1));
                int i3 = Add(m.MultiplyPoint3x4(F + U - Vv), wn, new Vector2(1, 0));
                Tri(s, i0, i1, i2);
                Tri(s, i0, i2, i3);
            }
        }

        public void Box(int s, Vector3 center, Vector3 size, Quaternion? rot = null) =>
            Box(s, Matrix4x4.TRS(center, rot ?? Quaternion.identity, Vector3.one), size);

        /// <summary>
        /// Düzensiz kenarlı koni (çam katmanı). Taban çemberi baseY'de, tepe baseY+height'te.
        /// jitter: yarıçap oynaması (0-1), droop: dal uçlarının aşağı sarkması (m).
        /// underside: alt yüzü (içbükey disk) de ekler.
        /// </summary>
        public void Cone(int s, Matrix4x4 m, float baseY, float radius, float height, int segments,
            System.Random rnd, float jitter, float droop, bool underside, int undersideSubmesh = -1)
        {
            var ring = new Vector3[segments];
            var dirs = new Vector3[segments];
            float a0 = (float)rnd.NextDouble() * Mathf.PI * 2f;
            for (int k = 0; k < segments; k++)
            {
                float a = a0 + k * Mathf.PI * 2f / segments + ((float)rnd.NextDouble() - 0.5f) * 0.25f;
                float r = radius * (1f - jitter * 0.5f + (float)rnd.NextDouble() * jitter);
                dirs[k] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                ring[k] = dirs[k] * r + Vector3.up * (baseY - droop * (0.4f + 0.6f * (float)rnd.NextDouble()));
            }
            Vector3 tip = new Vector3(0f, baseY + height, 0f);
            for (int k = 0; k < segments; k++)
            {
                int k1 = (k + 1) % segments;
                Vector3 n0 = (dirs[k] * height + Vector3.up * radius).normalized;
                Vector3 n1 = (dirs[k1] * height + Vector3.up * radius).normalized;
                Vector3 nt = ((dirs[k] + dirs[k1]).normalized * height + Vector3.up * radius).normalized;
                int i0 = Add(m.MultiplyPoint3x4(ring[k]), m.MultiplyVector(n0).normalized);
                int it = Add(m.MultiplyPoint3x4(tip), m.MultiplyVector(nt).normalized);
                int i1 = Add(m.MultiplyPoint3x4(ring[k1]), m.MultiplyVector(n1).normalized);
                Tri(s, i0, it, i1);
            }
            if (!underside) return;
            int us = undersideSubmesh < 0 ? s : undersideSubmesh;
            Vector3 down = m.MultiplyVector(Vector3.down).normalized;
            int c = Add(m.MultiplyPoint3x4(new Vector3(0f, baseY + radius * 0.25f, 0f)), down);
            int first = V.Count;
            for (int k = 0; k < segments; k++) Add(m.MultiplyPoint3x4(ring[k]), down);
            for (int k = 0; k < segments; k++)
                Tri(us, first + k, first + (k + 1) % segments, c);
        }

        /// <summary>Kapaksız silindir (gövde, direk). Y ekseni boyunca y0'dan y1'e.</summary>
        public void Cylinder(int s, Matrix4x4 m, float y0, float y1, float r0, float r1, int segments)
        {
            int first = V.Count;
            for (int k = 0; k <= segments; k++)
            {
                float a = k * Mathf.PI * 2f / segments;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 n = m.MultiplyVector(d).normalized;
                Add(m.MultiplyPoint3x4(d * r0 + Vector3.up * y0), n, new Vector2((float)k / segments, 0f));
                Add(m.MultiplyPoint3x4(d * r1 + Vector3.up * y1), n, new Vector2((float)k / segments, 1f));
            }
            for (int k = 0; k < segments; k++)
            {
                int b0 = first + k * 2, t0 = b0 + 1, b1 = b0 + 2, t1 = b0 + 3;
                Tri(s, b0, t0, t1);
                Tri(s, b0, t1, b1);
            }
        }

        /// <summary>
        /// Yerel +Y ekseni boyunca uzanan pürüzsüz yüzey (uzuv, gövde, kask). y = y0 + t·(y1 - y0), t ∈ [0, 1].
        /// radius(t): (x yarıçapı, z yarıçapı); center(t): (x, z) kayması; submesh(t, açı): parça malzemesi.
        /// Açı +X'ten +Z'ye doğru ölçülür (ön yüz açı = 90°). Normaller yüzey türevlerinden hesaplanır.
        /// capBottom / capTop: uçları düz bir diskle kapatır (yarıçap sıfıra inmiyorsa).
        /// </summary>
        public void Loft(int defaultSubmesh, Matrix4x4 m, float y0, float y1, int rings, int segs,
            System.Func<float, Vector2> radius, System.Func<float, Vector2> center = null,
            System.Func<float, float, int> submesh = null, bool capBottom = false, bool capTop = false)
        {
            Vector3 P(float t, float a)
            {
                t = Mathf.Clamp01(t);
                Vector2 r = radius(t);
                Vector2 c = center != null ? center(t) : Vector2.zero;
                return new Vector3(c.x + Mathf.Cos(a) * Mathf.Max(r.x, 1e-4f), y0 + t * (y1 - y0), c.y + Mathf.Sin(a) * Mathf.Max(r.y, 1e-4f));
            }

            int first = V.Count;
            const float e = 1e-3f;
            for (int i = 0; i <= rings; i++)
            {
                float t = (float)i / rings;
                for (int j = 0; j <= segs; j++)
                {
                    float a = j * Mathf.PI * 2f / segs;
                    Vector3 p = P(t, a);
                    // Türevler e'ye bölünür: Unity'nin .normalized'ı 1e-5'ten kısa vektörleri sıfıra çevirir.
                    Vector3 dt = (P(t + e, a) - P(t - e, a)) / (2f * e);
                    Vector3 da = (P(t, a + e) - P(t, a - e)) / (2f * e);
                    Vector3 n = Vector3.Cross(dt, da);
                    if (n.sqrMagnitude < 1e-16f) n = new Vector3(Mathf.Cos(a), t < 0.5f ? -1f : 1f, Mathf.Sin(a));
                    Add(m.MultiplyPoint3x4(p), SafeNormalize(m.MultiplyVector(n)), new Vector2((float)j / segs, t));
                }
            }
            int row = segs + 1;
            for (int i = 0; i < rings; i++)
            {
                float tm = (i + 0.5f) / rings;
                for (int j = 0; j < segs; j++)
                {
                    float am = (j + 0.5f) * Mathf.PI * 2f / segs;
                    int s = submesh != null ? submesh(tm, am) : defaultSubmesh;
                    int v00 = first + i * row + j, v01 = v00 + 1, v10 = v00 + row, v11 = v10 + 1;
                    Tri(s, v00, v10, v01);
                    Tri(s, v01, v10, v11);
                }
            }

            void Cap(float t, bool top)
            {
                Vector3 nn = m.MultiplyVector(top ? Vector3.up : Vector3.down).normalized;
                Vector2 c = center != null ? center(t) : Vector2.zero;
                int ci = Add(m.MultiplyPoint3x4(new Vector3(c.x, y0 + t * (y1 - y0), c.y)), nn, new Vector2(0.5f, t));
                int f = V.Count;
                for (int j = 0; j < segs; j++) Add(m.MultiplyPoint3x4(P(t, j * Mathf.PI * 2f / segs)), nn, new Vector2(0.5f, t));
                int s = submesh != null ? submesh(t, 0f) : defaultSubmesh;
                for (int j = 0; j < segs; j++)
                {
                    int a = f + j, b = f + (j + 1) % segs;
                    if (top) Tri(s, ci, b, a); else Tri(s, ci, a, b);
                }
            }
            if (capBottom) Cap(0f, false);
            if (capTop) Cap(1f, true);
        }

        static Vector3 SafeNormalize(Vector3 v)
        {
            float m2 = v.sqrMagnitude;
            return m2 > 1e-30f ? v / Mathf.Sqrt(m2) : Vector3.up;
        }

        /// <summary>Yuvarlak uç çarpanı: t uçlara yaklaştıkça 1'den 0'a çeyrek daire biçiminde iner.</summary>
        public static float RoundEnds(float t, float startLen, float endLen)
        {
            float f = 1f;
            if (startLen > 0f && t < startLen) { float u = 1f - t / startLen; f *= Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)); }
            if (endLen > 0f && t > 1f - endLen) { float u = 1f - (1f - t) / endLen; f *= Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)); }
            return Mathf.Max(f, 0.02f);
        }

        /// <summary>Başka bir oluşturucunun içeriğini dönüştürerek ekler (alt mesh eşlemesi: aynı indeks veya remap).</summary>
        public void Append(MeshBuilder o, Matrix4x4 m, int[] submeshRemap = null)
        {
            int baseIndex = V.Count;
            for (int i = 0; i < o.V.Count; i++)
                Add(m.MultiplyPoint3x4(o.V[i]), m.MultiplyVector(o.N[i]).normalized, o.UV[i]);
            for (int s = 0; s < o.T.Length; s++)
            {
                int target = submeshRemap != null ? submeshRemap[s] : s;
                var src = o.T[s];
                var dst = T[target];
                for (int i = 0; i < src.Count; i++) dst.Add(src[i] + baseIndex);
            }
        }

        public Mesh ToMesh(string name, bool tangents = false)
        {
            var mesh = new Mesh { name = name };
            if (V.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(V);
            mesh.SetNormals(N);
            mesh.SetUVs(0, UV);
            mesh.subMeshCount = T.Length;
            for (int s = 0; s < T.Length; s++) mesh.SetTriangles(T[s], s, false);
            mesh.RecalculateBounds();
            if (tangents) mesh.RecalculateTangents();
            return mesh;
        }
    }
}
