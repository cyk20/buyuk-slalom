using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace BuyukSlalom.EditorTools
{
    /// <summary>
    /// Üretilen örgülerin saklanması. Parkur kurulurken (Begin … End) o parkurun örgüleri tek bir ikili dosyada toplanır
    /// (Assets/Generated/{parkur}_Orguler.asset) ve köşe verisi sıkıştırılır: normaller 12 yerine 4–8, doku koordinatları 8
    /// yerine 4 bayt. Yeniden kurulumda aynı adlı örgü yerinde güncellenir, böylece kaydedilmiş sahnedeki bağlantılar bozulmaz.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class MeshStore
    {
        const string Folder = "Assets/Generated";

        static string track;
        static MeshBundle bundle;
        static Dictionary<string, Mesh> stored;
        static HashSet<string> used;

        public static string PathOf(string trackId) => $"{Folder}/{trackId}_Orguler.asset";

        public static void Begin(string trackId)
        {
            track = trackId;
            string path = PathOf(trackId);
            bundle = AssetDatabase.LoadAssetAtPath<MeshBundle>(path);
            if (bundle == null)
            {
                bundle = ScriptableObject.CreateInstance<MeshBundle>();
                AssetDatabase.CreateAsset(bundle, path);
            }
            stored = new Dictionary<string, Mesh>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is Mesh m) stored[m.name] = m;
            used = new HashSet<string>();
        }

        /// <summary>Kurulumu bitirir. Başarılıysa bu kurulumda yazılmayan eski örgüler dosyadan çıkarılır.</summary>
        public static void End(bool success)
        {
            if (bundle != null)
            {
                if (success)
                    foreach (var kv in stored)
                        if (!used.Contains(kv.Key)) Object.DestroyImmediate(kv.Value, true);
                EditorUtility.SetDirty(bundle);
            }
            track = null; bundle = null; stored = null; used = null;
        }

        /// <summary>Örgüyü kaydeder ve saklanan nesneyi döndürür. Açık parkura ait olmayanlar (kayakçı) kendi dosyasına yazılır.</summary>
        public static Mesh Save(Mesh mesh, string path)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            if (bundle == null || !name.StartsWith(track + "_", StringComparison.Ordinal))
            {
                var own = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (own == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
                Overwrite(mesh, own);
                return own;
            }
            // Çarpışma zemini sıkıştırılmaz: fizik köşeleri olduğu gibi okur.
            if (!name.EndsWith("_Zemin", StringComparison.Ordinal)) mesh = Compact(mesh, name.EndsWith("_Arazi", StringComparison.Ordinal));
            mesh.name = name;
            if (!used.Add(name)) Debug.LogWarning($"[BuyukSlalom] {name} aynı kurulumda iki kez yazıldı.");
            if (stored.TryGetValue(name, out var existing) && existing != null)
            {
                Overwrite(mesh, existing);
                return existing;
            }
            AssetDatabase.AddObjectToAsset(mesh, bundle);
            stored[name] = mesh;
            return mesh;
        }

        static void Overwrite(Mesh from, Mesh to)
        {
            to.Clear();
            EditorUtility.CopySerialized(from, to);
            Object.DestroyImmediate(from);
            EditorUtility.SetDirty(to);
        }

        /// <summary>
        /// Eski düzende her örgü ayrı bir metin dosyasıydı. Bir pist sahnesi kaydedilince o pistin eski dosyaları silinir,
        /// yalnız hiçbir kayıtlı sahne artık onları kullanmıyorsa.
        /// </summary>
        [InitializeOnLoadMethod]
        static void CleanAfterSave()
        {
            EditorSceneManager.sceneSaved += scene =>
            {
                foreach (var root in scene.GetRootGameObjects())
                {
                    var rm = root.GetComponentInChildren<RaceManager>(true);
                    if (rm != null && rm.track != null) DeleteLegacy(rm.track.name);
                }
            };
        }

        static void DeleteLegacy(string trackId)
        {
            if (bundle != null || !File.Exists(PathOf(trackId))) return;
            var old = new Dictionary<string, string>(); // kimlik → dosya
            foreach (var f in Directory.GetFiles(Folder, trackId + "_*.asset"))
            {
                string p = $"{Folder}/{Path.GetFileName(f)}";
                if (AssetDatabase.GetMainAssetTypeAtPath(p) == typeof(Mesh)) old[AssetDatabase.AssetPathToGUID(p)] = p;
            }
            if (old.Count == 0) return;
            // Bağlantılar doğrudan sahne dosyalarından okunur: az önce kaydedilen sahnenin içe aktarma bilgisi henüz eski.
            foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }))
            {
                string scenePath = AssetDatabase.GUIDToAssetPath(guid);
                foreach (Match m in Regex.Matches(File.ReadAllText(scenePath), "guid: ([0-9a-f]{32})"))
                {
                    if (!old.ContainsKey(m.Groups[1].Value)) continue;
                    Debug.Log($"[BuyukSlalom] {trackId}: eski örgü dosyaları duruyor, {scenePath} hâlâ kullanıyor.");
                    return;
                }
            }
            var paths = new string[old.Count];
            old.Values.CopyTo(paths, 0);
            var failed = new List<string>();
            AssetDatabase.DeleteAssets(paths, failed);
            Debug.Log($"[BuyukSlalom] {trackId}: {paths.Length - failed.Count} eski örgü dosyası silindi.");
        }

        /// <summary>Aynı örgünün az yer tutan köşe biçimiyle kopyası; kaynak yok edilir. fine: normaller 16 bit (parlak kar yüzeyi).</summary>
        static Mesh Compact(Mesh src, bool fine)
        {
            int n = src.vertexCount;
            if (n == 0) return src;
            var pos = src.vertices;
            var nrm = src.normals;
            var tan = src.tangents;
            var col = src.colors32;
            var uv = src.uv;
            bool hasN = nrm.Length == n, hasT = tan.Length == n, hasC = col.Length == n, hasU = uv.Length == n;
            bool unitUv = hasU;
            for (int i = 0; i < n && unitUv; i++)
                unitUv = uv[i].x >= 0f && uv[i].x <= 1f && uv[i].y >= 0f && uv[i].y <= 1f;

            var layout = new List<VertexAttributeDescriptor> { new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3) };
            int stride = 12;
            if (hasN) { layout.Add(new VertexAttributeDescriptor(VertexAttribute.Normal, fine ? VertexAttributeFormat.SNorm16 : VertexAttributeFormat.SNorm8, 4)); stride += fine ? 8 : 4; }
            if (hasT) { layout.Add(new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4)); stride += 4; }
            if (hasC) { layout.Add(new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4)); stride += 4; }
            if (hasU) { layout.Add(new VertexAttributeDescriptor(VertexAttribute.TexCoord0, unitUv ? VertexAttributeFormat.UNorm16 : VertexAttributeFormat.Float32, 2)); stride += unitUv ? 4 : 8; }

            var data = new byte[n * stride];
            int o = 0;
            void F(float v) { BitConverter.TryWriteBytes(new Span<byte>(data, o, 4), v); o += 4; }
            void S8(float v) => data[o++] = (byte)(sbyte)Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * 127f);
            void S16(float v) { BitConverter.TryWriteBytes(new Span<byte>(data, o, 2), (short)Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * 32767f)); o += 2; }
            void U16(float v) { BitConverter.TryWriteBytes(new Span<byte>(data, o, 2), (ushort)Mathf.RoundToInt(v * 65535f)); o += 2; }
            for (int i = 0; i < n; i++)
            {
                F(pos[i].x); F(pos[i].y); F(pos[i].z);
                if (hasN && fine) { S16(nrm[i].x); S16(nrm[i].y); S16(nrm[i].z); S16(0f); }
                else if (hasN) { S8(nrm[i].x); S8(nrm[i].y); S8(nrm[i].z); S8(0f); }
                if (hasT) { S8(tan[i].x); S8(tan[i].y); S8(tan[i].z); S8(tan[i].w); }
                if (hasC) { data[o++] = col[i].r; data[o++] = col[i].g; data[o++] = col[i].b; data[o++] = col[i].a; }
                if (hasU && unitUv) { U16(uv[i].x); U16(uv[i].y); }
                else if (hasU) { F(uv[i].x); F(uv[i].y); }
            }

            var dst = new Mesh { name = src.name, indexFormat = n > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            dst.SetVertexBufferParams(n, layout.ToArray());
            dst.SetVertexBufferData(data, 0, 0, data.Length);
            dst.subMeshCount = src.subMeshCount;
            for (int s = 0; s < src.subMeshCount; s++) dst.SetTriangles(src.GetTriangles(s), s, false);
            dst.bounds = src.bounds;
            Object.DestroyImmediate(src);
            return dst;
        }
    }
}
