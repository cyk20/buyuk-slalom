#ifndef BUYUKSLALOM_KAR_FORWARD_INCLUDED
#define BUYUKSLALOM_KAR_FORWARD_INCLUDED

// Kar kristali parıltısı.
// Yüzey dünya uzayında küçük hücrelere bölünür; hücrelerin bir kısmında rastgele yönlü minik bir buz yüzeyi (kristal) vardır.
// Güneşi kameraya yansıtacak açıda duran kristal kısa ve çok parlak bir nokta olarak görünür. Kamera ya da kayakçı
// hareket ettikçe yansıma açısı değiştiği için noktalar yanıp söner (gerçek karda güneşe karşı görülen ışıltı).
// Uzakta hücreler pikselden küçülünce titreşim yapmaması için söner. Yalnız açık renkli (karlı) yüzeylerde çalışır,
// gölgede (güneş görmeyen yerde) parıltı yoktur.

#define KAR_CELL        0.02    // en küçük hücre boyu (m)
#define KAR_DENSITY     0.35    // en küçük hücrede kristal bulunma olasılığı
#define KAR_POWER       420.0   // tek kristalin yansıma lobunun darlığı
#define KAR_INTENSITY   150.0   // parıltı parlaklığı: kristal güneşi yansıtır, iğne ucu kadar ama çok parlak (HDR, bloom)
#define KAR_FADE_START  8.0
#define KAR_FADE_END    70.0

float3 KarHash32(float2 p)
{
    float3 p3 = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
    p3 += dot(p3, p3.yxz + 33.33);
    return frac((p3.xxy + p3.yzz) * p3.zyx);
}

half3 KarGlint(InputData inputData, Light light, half3 albedo, float3 geomNormalWS)
{
    float3 pw = inputData.positionWS;
    float dist = distance(GetCameraPositionWS(), pw);
    float fade = 1.0 - smoothstep(KAR_FADE_START, KAR_FADE_END, dist);
    float snow = saturate((dot(albedo, half3(0.333, 0.333, 0.334)) - 0.62) * 6.0);
    float lit = light.shadowAttenuation * light.distanceAttenuation * saturate(dot(geomNormalWS, light.direction) * 4.0);
    if (fade * snow * lit <= 0.0)
        return 0;

    // Eğimli yamaçlarda da hücreler kare kalsın diye baskın eksene göre izdüşüm.
    float3 an = abs(geomNormalWS);
    float2 pm = an.y > 0.6 ? pw.xz : (an.x > an.z ? pw.zy : pw.xy);
    // Hücre LOD'u: yüzeye yatık bakıldığında 2 cm'lik hücreler pikselden küçülür. Hücre boyu, bir hücre yaklaşık bir piksel
    // kaplayacak şekilde 2'nin kuvvetleriyle büyütülür; büyük hücrede birden çok kristal olduğu için yoğunluk artar,
    // tek kristalin piksele düşen payı azaldığı için parlaklık düşer. Böylece uzakta da sönük, titremeyen parıltı kalır.
    float2 fw = fwidth(pm);
    float foot = sqrt(max(fw.x * fw.y, 1e-10));
    float level = max(0.0, ceil(log2(foot * 1.3 / KAR_CELL)));
    // Hücre büyüdükçe içindeki kristal sayısı artar. Tek bir rastgele yüzey, lobu kristal sayısıyla genişletilerek
    // "hücredeki herhangi bir kristal güneşi yansıtıyor mu" olasılığını temsil eder; parlaklık ise sayıyla azalır
    // (uzakta parıltı ortalamaya, yani zaten hesaplanan normal yansımaya karışır). 3 kademeden sonra söner.
    float crystals = KAR_DENSITY * exp2(2.0 * level);
    float levelFade = saturate(1.0 - (level - 2.0) * 0.5);
    if (levelFade <= 0.0)
        return 0;
    float power = crystals < 1.0 ? KAR_POWER : max(KAR_POWER / crystals, 6.0);
    float energy = exp2(-0.9 * level) * rsqrt(max(1.0, crystals)) * levelFade;
    float cellSize = KAR_CELL * exp2(level);
    float2 uv = pm / cellSize;

    float2 cell = floor(uv);
    float2 key = fmod(cell, 4096.0) + 0.5 + level * 911.0;
    float3 h = KarHash32(key);
    float present = crystals < 1.0 ? step(h.x, crystals) : 1.0;
    // Kristal hücrenin içinde rastgele konumda bir benek. Benek her eksende yaklaşık bir piksel boyunda tutulur
    // (yatık bakışta hücre yatayda birkaç piksel, dikeyde pikselden az kaplar; aksi hâlde parıltılar çizgi gibi görünür).
    // Yakında en küçük boyu ~2 mm (gerçek kar kristali).
    float2 f = frac(uv) - (0.25 + 0.5 * h.yz);
    float2 pxc = fwidth(uv);
    float speck = saturate(1.0 - length(f / max(pxc * 0.75, 0.1)));

    // Kristal yüzeyinin yönü: yüzey normali etrafındaki yarım kürede eşit dağılımlı (kar kristalleri her yöne bakar).
    float3 r = KarHash32(key + 137.17);
    float3 N = inputData.normalWS;
    float3 T = normalize(cross(N, abs(N.y) < 0.99 ? float3(0, 1, 0) : float3(1, 0, 0)));
    float3 B = cross(N, T);
    float cz = r.x, sz = sqrt(saturate(1.0 - cz * cz)), phi = 6.2831853 * r.y;
    float3 n = T * (cos(phi) * sz) + B * (sin(phi) * sz) + N * cz;
    float3 hv = normalize(light.direction + inputData.viewDirectionWS);
    // Yalnız güçlü hizalanmalar parlar: zayıf yansımalar uzakta gri bir pus oluşturmasın.
    float s = saturate((pow(saturate(dot(n, hv)), power) - 0.25) * 1.3333);

    return light.color * (s * present * speck * fade * energy * snow * lit * KAR_INTENSITY);
}

void KarPassFragment(
    Varyings input
    , out half4 outColor : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

#if defined(REQUIRES_TANGENT_SPACE_VIEW_DIR_INTERPOLATOR)
    half3 viewDirTS = input.viewDirTS;
    ApplyPerPixelDisplacement(viewDirTS, input.uv);
#endif

    SurfaceData surfaceData;
    InitializeStandardLitSurfaceData(input.uv, surfaceData);

    LODFadeCrossFade(input.positionCS);

    InputData inputData;
    InitializeInputData(input, surfaceData.normalTS, inputData);
    SETUP_DEBUG_TEXTURE_DATA(inputData, UNDO_TRANSFORM_TEX(input.uv, _BaseMap));

#if defined(_DBUFFER)
    if (!IsSurfaceTypeTransparent())
        ApplyDecalToSurfaceData(input.positionCS, surfaceData, inputData, IsSpecularSetup());
#endif

    InitializeBakedGIData(input, inputData);

    URP_LIGHT_ACCUM4 color = UniversalFragmentPBR(inputData, surfaceData,
        IsSpecularSetup(), UseSpecularHighlights(), UseAlphaPremultiply(),
        UseClearCoat() || UseClearCoatMap(), ReceiveShadows(), IsSurfaceTypeTransparent(), UseEnvironmentReflections());

    // Kar parıltısı (sise girmeden önce eklenir; uzakta zaten sönük).
    Light mainLight = GetMainLight(inputData.shadowCoord, inputData.positionWS, inputData.shadowMask, ReceiveShadows(), IsSurfaceTypeTransparent());
    color.rgb += KarGlint(inputData, mainLight, surfaceData.albedo, normalize(input.normalWS.xyz));

    color.rgb = ClampExposed(inputData.preExposureMultiplier * BlendDistanceFog(color.rgb, input.positionCS));
#if defined(_TRANSPARENT_RECEIVE_FOG)
    if (IsSurfaceTypeTransparent())
        color.rgb = MixVolumetricFog(color.rgb, color.a, _Blend, UseAlphaPremultiply(), input.positionCS);
#endif
    color.a = OutputAlpha(color.a, IsSurfaceTypeTransparent());

    outColor = color;

#ifdef _WRITE_RENDERING_LAYERS
    outRenderingLayers = EncodeMeshRenderingLayer();
#endif
}

#endif
