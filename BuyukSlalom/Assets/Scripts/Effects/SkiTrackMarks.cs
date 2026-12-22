using System.Collections.Generic;
using UnityEngine;

namespace BuyukSlalom
{
    /// <summary>
    /// Manş boyunca kalan kayak izleri. Carving'de her kayak ince, keskin bir kenar çizgisi bırakır; kaymada (skid)
    /// izler genişleyip sıyrılmış bir banda dönüşür. İz, kar rengini çarparak (multiply) koyulaştırır; böylece güneşte de
    /// gölgede de aynı oranda seçilir. Mesh parçalar hâlinde büyür: her karede yalnız son parça güncellenir.
    /// Yeni manş başladığında (kayakçı Idle'dan çıkınca) izler silinir.
    /// </summary>
    public class SkiTrackMarks : MonoBehaviour
    {
        public SkierController skier;
        public Material material;
        [Tooltip("İki iz noktası arasındaki en küçük mesafe (m)")] public float minStep = 0.4f;
        [Tooltip("Carving izinin genişliği (m)")] public float carveWidth = 0.07f;
        [Tooltip("Kayma bandının her kayak için genişliği (m)")] public float skidWidth = 0.3f;
        [Tooltip("Kayakların merkezden yana uzaklığı (m)")] public float skiOffset = 0.12f;

        const int SamplesPerChunk = 400;
        const float SurfaceOffset = 0.035f;

        class Strip
        {
            public bool hasPrev;
            public Vector3 prevPos;
            public float dist;
        }

        class Chunk
        {
            public Mesh mesh;
            public GameObject go;
            public readonly List<Vector3> verts = new List<Vector3>();
            public readonly List<Color32> colors = new List<Color32>();
            public readonly List<Vector2> uvs = new List<Vector2>();
            public readonly List<int> tris = new List<int>();
            public int samples;
            public bool dirty;
        }

        readonly List<Chunk> chunks = new List<Chunk>();
        readonly Strip[] strips = { new Strip(), new Strip() };
        // Her şerit için son eklenen kenar köşelerinin parçadaki indeksleri (-1: bağlantı yok).
        readonly int[] lastL = { -1, -1 }, lastR = { -1, -1 };
        Transform root;
        SkierState prevState = SkierState.Idle;
        Vector3 lastSample;
        bool hasLast;

        void Start()
        {
            var go = new GameObject("KaliciKayakIzleri");
            root = go.transform;
        }

        void OnDestroy()
        {
            if (root != null) Destroy(root.gameObject);
            foreach (var c in chunks) if (c.mesh != null) Destroy(c.mesh);
        }

        void Clear()
        {
            foreach (var c in chunks)
            {
                if (c.mesh != null) Destroy(c.mesh);
                if (c.go != null) Destroy(c.go);
            }
            chunks.Clear();
            for (int i = 0; i < 2; i++) { strips[i].hasPrev = false; lastL[i] = lastR[i] = -1; }
            hasLast = false;
        }

        void LateUpdate()
        {
            var sk = skier;
            if (sk == null || material == null || root == null) return;
            var state = sk.State;
            if (prevState == SkierState.Idle && state != SkierState.Idle) Clear();
            prevState = state;

            bool onSnow = state == SkierState.Racing || state == SkierState.Finished || state == SkierState.Disqualified;
            if (!onSnow || sk.Speed < 1f)
            {
                BreakStrips();
                Flush();
                return;
            }

            Vector3 p = sk.transform.position;
            if (hasLast && (p - lastSample).sqrMagnitude < minStep * minStep)
            {
                Flush();
                return;
            }
            // Büyük sıçrama (yeniden başlatma, ışınlama): izi kopar.
            if (hasLast && (p - lastSample).sqrMagnitude > 25f) BreakStrips();
            lastSample = p;
            hasLast = true;

            Vector3 fwd = sk.Heading;
            Vector3 up = Vector3.up;
            Vector3 right = Vector3.Cross(up, fwd).normalized;
            bool skid = sk.IsSkidding;
            float w = skid ? skidWidth : carveWidth;
            byte alpha = (byte)(skid ? 120 : 235);
            // Kayarken kayaklar yana süpürür: band hız vektörü yönünde değil, kayak yönüne dik uzanır.
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f;
                Vector3 c = p + right * (side * skiOffset);
                c = Ground(c);
                AddSample(s, c, right, w, alpha);
            }
            Flush();
        }

        Vector3 Ground(Vector3 c)
        {
            // Görsel arazi ile çarpışma zemininin üçgenlemesi farklı: aradaki birkaç cm'lik fark için iz yüzeyin biraz üstünde.
            if (Physics.Raycast(c + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 6f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point + hit.normal * SurfaceOffset;
            return c + Vector3.up * SurfaceOffset;
        }

        void BreakStrips()
        {
            for (int i = 0; i < 2; i++) { strips[i].hasPrev = false; lastL[i] = lastR[i] = -1; }
        }

        Chunk Current()
        {
            if (chunks.Count == 0 || chunks[chunks.Count - 1].samples >= SamplesPerChunk)
            {
                if (chunks.Count > 0) Flush(chunks[chunks.Count - 1]);
                var c = new Chunk();
                c.mesh = new Mesh { name = "KayakIzleri" };
                c.mesh.MarkDynamic();
                c.go = new GameObject("IzParcasi");
                c.go.transform.SetParent(root, false);
                c.go.AddComponent<MeshFilter>().sharedMesh = c.mesh;
                var mr = c.go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = material;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                chunks.Add(c);
                // Yeni parçada şeritler bağlantısız başlar; süreklilik için son kenar yeniden eklenir.
                for (int i = 0; i < 2; i++) lastL[i] = lastR[i] = -1;
            }
            return chunks[chunks.Count - 1];
        }

        void AddSample(int s, Vector3 center, Vector3 right, float width, byte alpha)
        {
            var st = strips[s];
            var c = Current();
            if (st.hasPrev) st.dist += Vector3.Distance(st.prevPos, center);

            // Parça yeni başladıysa ve şerit devam ediyorsa önceki noktayı bu parçaya da ekle (boşluk kalmasın).
            if (st.hasPrev && lastL[s] < 0)
                AddEdge(c, s, st.prevPos, right, width, alpha, st.dist - Vector3.Distance(st.prevPos, center));

            int l0 = lastL[s], r0 = lastR[s];
            AddEdge(c, s, center, right, width, alpha, st.dist);
            if (st.hasPrev && l0 >= 0)
            {
                int l1 = lastL[s], r1 = lastR[s];
                c.tris.Add(l0); c.tris.Add(l1); c.tris.Add(r1);
                c.tris.Add(l0); c.tris.Add(r1); c.tris.Add(r0);
            }
            c.samples++;
            c.dirty = true;
            st.prevPos = center;
            st.hasPrev = true;
        }

        void AddEdge(Chunk c, int s, Vector3 center, Vector3 right, float width, byte alpha, float dist)
        {
            float hw = width * 0.5f;
            lastL[s] = c.verts.Count;
            c.verts.Add(center - right * hw);
            lastR[s] = c.verts.Count;
            c.verts.Add(center + right * hw);
            var col = new Color32(255, 255, 255, alpha);
            c.colors.Add(col);
            c.colors.Add(col);
            float u = dist / 2f;
            c.uvs.Add(new Vector2(u, 0f));
            c.uvs.Add(new Vector2(u, 1f));
        }

        void Flush()
        {
            if (chunks.Count > 0) Flush(chunks[chunks.Count - 1]);
        }

        static void Flush(Chunk c)
        {
            if (!c.dirty) return;
            c.dirty = false;
            c.mesh.Clear();
            c.mesh.SetVertices(c.verts);
            c.mesh.SetColors(c.colors);
            c.mesh.SetUVs(0, c.uvs);
            c.mesh.SetTriangles(c.tris, 0, false);
            c.mesh.RecalculateBounds();
        }
    }
}
