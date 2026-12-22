using UnityEditor;
using UnityEditor.Rendering.Universal.ShaderGUI;
using UnityEngine;

namespace BuyukSlalom.EditorTools
{
    /// <summary>
    /// URP malzemelerini koddan kurar. Özellikler ayarlandıktan sonra URP'nin kendi anahtar kelime mantığı
    /// (BaseShaderGUI.SetMaterialKeywords) çağrılır; böylece malzeme Inspector'dan ayarlanmış gibi doğru derlenir.
    /// </summary>
    public static class GfxMaterials
    {
        public const string Folder = "Assets/Materials";
        const string LitShader = "Universal Render Pipeline/Lit";
        public const string SnowShader = "BuyukSlalom/Kar";
        const string ParticleShader = "Universal Render Pipeline/Particles/Unlit";

        public static Material Get(string name, string shaderName)
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "Materials");
            string path = $"{Folder}/{name}.mat";
            var shader = Shader.Find(shaderName) ?? Shader.Find("Standard");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != shader) m.shader = shader;
            return m;
        }

        /// <summary>Düz renkli opak Lit malzeme.</summary>
        public static Material Lit(string name, Color c, float smoothness, float metallic = 0f)
        {
            var m = Get(name, LitShader);
            ResetSurface(m);
            m.SetTexture("_BaseMap", null);
            m.SetTexture("_BumpMap", null);
            m.SetTexture("_DetailAlbedoMap", null);
            m.SetTexture("_DetailNormalMap", null);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            return Finish(m);
        }

        /// <summary>
        /// Işıktan etkilenmeyen, kendi parlayan malzeme (LED ekran). HDR renk bloom'da parlar; doku çalışma zamanında
        /// verilebilir. Lit + emisyon yerine: URP'nin malzeme işleyicisi kod ile açılan _EMISSION anahtarını kapatıyordu.
        /// </summary>
        public static Material Unlit(string name, Color hdrColor, Texture2D baseMap = null)
        {
            var m = Get(name, "Universal Render Pipeline/Unlit");
            m.SetFloat("_Surface", 0f);
            m.SetFloat("_Cull", 2f);
            m.SetTexture("_BaseMap", baseMap);
            m.SetColor("_BaseColor", hdrColor);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Dokulu Lit malzeme. tiling: UV başına tekrar (UV metre ise 1/karo boyu).</summary>
        public static Material LitTextured(string name, Color tint, float smoothness, Texture2D albedo, Texture2D normal,
            Vector2 tiling, float normalScale = 1f, Vector2? offset = null)
        {
            var m = Get(name, LitShader);
            ResetSurface(m);
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", 0f);
            m.SetTexture("_BaseMap", albedo);
            m.SetTextureScale("_BaseMap", tiling);
            m.SetTextureOffset("_BaseMap", offset ?? Vector2.zero);
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", normalScale);
            m.SetTexture("_DetailAlbedoMap", null);
            m.SetTexture("_DetailNormalMap", null);
            return Finish(m);
        }

        /// <summary>
        /// Malzemeyi kar shader'ına (BuyukSlalom/Kar: Lit + kar kristali parıltısı) geçirir. Özellikler Lit ile aynı olduğu için
        /// dokular ve ayarlar korunur; anahtar kelimeler (detay haritası dahil) geri yüklenir. Shader bulunamazsa Lit kalır.
        /// </summary>
        public static Material UseSnowShader(Material m)
        {
            var sh = Shader.Find(SnowShader);
            if (sh == null) { Debug.LogWarning("[BuyukSlalom] Kar shader'ı bulunamadı, Lit kullanılıyor."); return m; }
            if (m.shader != sh)
            {
                var keywords = m.shaderKeywords;
                m.shader = sh;
                m.shaderKeywords = keywords;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Normal haritası ve pürüzsüzlük haritası (A kanalı) ekler; pürüzsüzlük = harita × 1.</summary>
        public static Material AddNormalAndGloss(Material m, Texture2D normal, float normalScale, Texture2D gloss)
        {
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", normalScale);
            m.SetTexture("_MetallicGlossMap", gloss);
            m.SetFloat("_SmoothnessTextureChannel", 0f);
            m.SetFloat("_Smoothness", 1f);
            m.SetFloat("_Metallic", 0f);
            return Finish(m);
        }

        /// <summary>Detay haritası ekler (URP: detay UV'si = ana UV × detay ölçeği).</summary>
        public static void AddDetail(Material m, Texture2D detailAlbedo, Texture2D detailNormal, Vector2 tiling, float normalScale = 1f)
        {
            m.SetTexture("_DetailAlbedoMap", detailAlbedo);
            m.SetTextureScale("_DetailAlbedoMap", tiling);
            m.SetTexture("_DetailNormalMap", detailNormal);
            m.SetFloat("_DetailNormalMapScale", normalScale);
            m.SetFloat("_DetailAlbedoMapScale", 1f);
            Finish(m);
            // LitDetailGUI dahili (internal) olduğu için detay anahtar kelimesi burada açılır.
            m.DisableKeyword("_DETAIL_SCALED");
            m.EnableKeyword("_DETAIL_MULX2");
            EditorUtility.SetDirty(m);
        }

        /// <summary>Saydam (alfa karışımlı) Lit malzeme.</summary>
        public static Material LitTransparent(string name, Color c, float smoothness, Texture2D albedo = null, Vector2? tiling = null)
        {
            var m = Get(name, LitShader);
            ResetSurface(m);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", 0f);
            m.SetTexture("_BaseMap", albedo);
            m.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
            m.SetTexture("_BumpMap", null);
            m.SetTexture("_DetailAlbedoMap", null);
            m.SetTexture("_DetailNormalMap", null);
            return Finish(m);
        }

        /// <summary>Alfa kesmeli, çift yüzlü Lit malzeme (ağlar gibi).</summary>
        public static Material LitCutout(string name, Color c, float smoothness, Texture2D albedo, Vector2 tiling, float cutoff = 0.5f)
        {
            var m = Get(name, LitShader);
            ResetSurface(m);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", cutoff);
            m.SetFloat("_Cull", 0f);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", 0f);
            m.SetTexture("_BaseMap", albedo);
            m.SetTextureScale("_BaseMap", tiling);
            m.SetTexture("_BumpMap", null);
            m.SetTexture("_DetailAlbedoMap", null);
            m.SetTexture("_DetailNormalMap", null);
            return Finish(m);
        }

        /// <summary>Parçacık ve iz (TrailRenderer) için saydam, ışıksız malzeme; köşe rengini (vertex color) kullanır.</summary>
        /// <summary>Çarpma (multiply) karışımlı parçacık malzemesi: altındaki rengi koyulaştırır; vertex alfa etkiyi azaltır.</summary>
        public static Material ParticleMultiply(string name, Texture2D tex, Color tint)
        {
            var m = Get(name, ParticleShader);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 3f); // BaseShaderGUI.BlendMode.Multiply
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", tint);
            BaseShaderGUI.SetMaterialKeywords(m, null, ParticleGUI.SetMaterialKeywords);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material ParticleAlpha(string name, Texture2D tex, Color tint)
        {
            var m = Get(name, ParticleShader);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", tint);
            BaseShaderGUI.SetMaterialKeywords(m, null, ParticleGUI.SetMaterialKeywords);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void ResetSurface(Material m)
        {
            m.SetFloat("_Surface", 0f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_AlphaClip", 0f);
            m.SetFloat("_Cull", 2f);
            m.SetFloat("_ReceiveShadows", 1f);
            m.SetFloat("_EnvironmentReflections", 1f);
            m.SetFloat("_SpecularHighlights", 1f);
            m.SetFloat("_DetailAlbedoMapScale", 1f);
            m.DisableKeyword("_DETAIL_MULX2");
            m.DisableKeyword("_DETAIL_SCALED");
        }

        static Material Finish(Material m)
        {
            if (m.HasProperty("_Color")) m.SetColor("_Color", m.GetColor("_BaseColor"));
            BaseShaderGUI.SetMaterialKeywords(m, LitGUI.SetMaterialKeywords);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
