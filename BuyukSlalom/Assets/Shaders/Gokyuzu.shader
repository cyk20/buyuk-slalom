// Kodla çizilen gökyüzü (skybox). Eski panorama dokusunun (ProceduralTextures.SkyPanorama) aynı modelini her pikselde
// hesaplar, böylece bulutlar ekran çözünürlüğünde keskin kalır ve 6 oktav gürültüyle kenarlarda ince ayrıntı oluşur:
//  - zenitten ufka mavi geçiş, ufukta sis rengiyle aynı ton (uzak dağlar dikişsiz karışır),
//  - güneş çevresinde parıltı ve HDR güneş diski (bloom'a girer, bulutun arkasında kalınca söner),
//  - bulut düzlemine izdüşürülmüş kümülüs öbekleri: güneşe bakan kenarlar parlak, iç kısımlar mavi-gri, güneşe
//    yakın ince kenarlarda gümüş ışık, ufka yaklaştıkça pusa karışma; rüzgârla çok yavaş kayma,
//  - yüksek tül bulutlar,
//  - gece parkurunda (_Stars > 0) yıldızlar: gökyüzü yarımküresinin stereografik izdüşümünde seyrek hücrelere
//    düşen, parlaklığı ve rengi hücre karmasından gelen noktalar; bulutun arkasında ve ufka yakın söner.
// Renkler sRGB değerleriyle (Vector olarak, doğrusala çevrilmeden) gelir; karışım eski dokudaki gibi sRGB'de yapılır,
// sonuç doğrusala çevrilir. Uzakta (ufka yakın) piksel izdüşümü büyüdükçe ince oktavlar söner: titreme olmaz.
Shader "BuyukSlalom/Gokyuzu"
{
    Properties
    {
        _Zenith("Zenit (sRGB)", Vector) = (0.16, 0.36, 0.74, 0)
        _Horizon("Ufuk (sRGB, sis rengi)", Vector) = (0.74, 0.81, 0.91, 0)
        _SunDir("Güneş yönü", Vector) = (0, 0.4, 0.9, 0)
        _SunTint("Güneş tonu (sRGB)", Vector) = (1, 0.94, 0.82, 0)
        _SunIntensity("Güneş diski parlaklığı", Float) = 6
        _Exposure("Pozlama", Float) = 1.05
        _CloudScale("Bulut ölçeği", Float) = 1.6
        _Coverage("Kapsama kayması", Float) = 0
        _Wind("Rüzgâr (düzlem birimi/sn)", Vector) = (0.004, 0.0015, 0, 0)
        _Stars("Yıldız parlaklığı (gece)", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Zenith;
                float4 _Horizon;
                float4 _SunDir;
                float4 _SunTint;
                float _SunIntensity;
                float _Exposure;
                float _CloudScale;
                float _Coverage;
                float4 _Wind;
                float _Stars;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            // ProceduralTextures.TilePerlin ile aynı 8 yönlü gradyan gürültüsü (yaklaşık [-1, 1]), tam sayı karması.
            float Grad(uint h, float2 f)
            {
                switch (h & 7u)
                {
                    case 0u: return f.x + f.y;
                    case 1u: return -f.x + f.y;
                    case 2u: return f.x - f.y;
                    case 3u: return -f.x - f.y;
                    case 4u: return f.x;
                    case 5u: return -f.x;
                    case 6u: return f.y;
                    default: return -f.y;
                }
            }

            uint Hash(int2 p, uint seed)
            {
                uint h = (uint)p.x * 374761393u + (uint)p.y * 668265263u + seed * 1442695041u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return h ^ (h >> 16);
            }

            float Noise(float2 p, uint seed)
            {
                float2 i = floor(p);
                float2 f = p - i;
                float2 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
                int2 ip = (int2)i;
                float n00 = Grad(Hash(ip, seed), f);
                float n10 = Grad(Hash(ip + int2(1, 0), seed), f - float2(1, 0));
                float n01 = Grad(Hash(ip + int2(0, 1), seed), f - float2(0, 1));
                float n11 = Grad(Hash(ip + int2(1, 1), seed), f - float2(1, 1));
                return lerp(lerp(n00, n10, u.x), lerp(n01, n11, u.x), u.y) * 1.4;
            }

            // Kümülüs yoğunluğu: 6 oktav; her oktav biraz döndürülür (ızgara izi kalmaz). fw: pikselin düzlemdeki
            // genişliği; bir oktavın dalga boyu pikselin ~2 katından kısaysa söner.
            float CloudFbm(float2 p, float fw, int octaves)
            {
                const float2x2 rot = float2x2(0.8, -0.6, 0.6, 0.8);
                float sum = 0.0, amp = 0.52, freq = 1.0;
                [unroll] for (int o = 0; o < 6; o++)
                {
                    if (o < octaves)
                    {
                        float aa = saturate(1.3 - fw * freq * 2.2);
                        sum += amp * aa * Noise(p * freq, 3u + (uint)o * 2u);
                    }
                    p = mul(rot, p);
                    freq *= 2.07;
                    amp *= o == 0 ? 0.56 : 0.5;
                }
                return sum;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float3 dir = normalize(i.dir);
                float3 sunDir = normalize(_SunDir.xyz);
                float e = dir.y;
                float3 horizon = _Horizon.rgb, zenith = _Zenith.rgb, sunTint = _SunTint.rgb;

                float3 c;
                if (e >= 0.0) c = lerp(horizon, zenith, pow(saturate(e), 0.42));
                else c = lerp(horizon, horizon * float3(0.9, 0.92, 0.95), saturate(-e * 8.0));

                float sd = max(0.0, dot(dir, sunDir));
                c += sunTint * (0.22 * pow(sd, 6.0) + 0.35 * pow(sd, 60.0) + 0.6 * pow(sd, 900.0));

                // Bulut düzlemine izdüşüm (türevler dallanmadan önce alınır).
                float k = 1.0 / (max(e, 0.0) + 0.06);
                float2 p = dir.xz * k * _CloudScale + _Wind.xy * _Time.y;
                float fw = max(length(ddx(p)), length(ddy(p)));

                float cloudA = 0.0;
                if (e > 0.004)
                {
                    float n = CloudFbm(p, fw, 6);
                    float coverage = 0.08 + 0.18 * Noise(p * 0.25, 9u) + _Coverage;
                    float cloud = smoothstep(0.2 - coverage, 0.47 - coverage, n);
                    float fade = smoothstep(0.015, 0.14, e);
                    cloud *= fade;

                    // Işık: güneşe doğru kaydırılmış yoğunlukla fark; güneşe bakan kenar parlak, iç kısım gölgeli.
                    // Kaba ölçekte (3 oktav, uzun kayma) öbeğin güneş tarafı, ince ölçekte (5 oktav, kısa kayma)
                    // kabarcıkların güneşe bakan yüzleri: karnabahar dokusu.
                    float2 sdir = normalize(sunDir.xz + 1e-4);
                    float nSunCoarse = CloudFbm(p + sdir * 0.14, fw, 3);
                    float nSunFine = CloudFbm(p + sdir * 0.045, fw, 5);
                    float lit = saturate(0.66 + (n - nSunCoarse) * 2.0 + (n - nSunFine) * 3.4);
                    float3 cc = lerp(float3(0.53, 0.58, 0.7), float3(1.0, 0.99, 0.97), lit);
                    // Kalın çekirdekler (alttan bakınca bulut tabanı) daha koyu.
                    cc *= lerp(1.0, 0.8, smoothstep(0.4 - coverage, 0.9 - coverage, n));
                    // Güneşe yakın ince kenarlarda gümüş ışık (ileri saçılma).
                    float thin = 1.0 - cloud;
                    cc += sunTint * thin * (0.25 * pow(sd, 12.0) + 0.6 * pow(sd, 60.0));
                    // Ufka yakın bulutlar pusa karışır.
                    cc = lerp(cc, horizon, (1.0 - saturate(e * 5.0)) * 0.45);
                    cloudA = cloud * 0.93;
                    c = lerp(c, cc, cloudA);

                    // Yüksek tül bulutlar: bir yönde uzamış ince, yarı saydam çizgiler.
                    float2 q = float2(p.x * 0.35 + p.y * 0.9, p.y * 3.2 - p.x * 0.4);
                    float aaC = saturate(1.3 - fw * 6.0);
                    float ci = Noise(q, 11u) * 0.6 + Noise(float2(p.x * 1.4, p.y * 6.0), 13u) * 0.4 * aaC;
                    float cirrus = saturate((ci - 0.25) * 2.2) * 0.28 * fade * (1.0 - cloud);
                    c = lerp(c, float3(0.95, 0.96, 0.99), cirrus);
                }

                float3 lin = SRGBToLinear(saturate(c)) * _Exposure;
                // HDR güneş diski: kenarı yumuşak, bulut arkasında söner.
                float disk = smoothstep(cos(radians(0.62)), cos(radians(0.5)), sd);
                lin += disk * _SunIntensity * (1.0 - cloudA) * SRGBToLinear(sunTint);

                // Stereografik izdüşüm: zenitte sık, ufka doğru seyrekleşen ızgara; her hücrede en çok bir yıldız.
                // (Türev dallanmadan önce.)
                float2 sp = dir.xz / (1.0 + max(e, 0.0)) * 420.0;
                float spw = max(length(ddx(sp)), length(ddy(sp)));
                if (_Stars > 0.0 && e > 0.0)
                {
                    int2 cell = (int2)floor(sp);
                    uint h = Hash(cell, 17u);
                    if ((h & 1023u) < 22u)
                    {
                        float2 jit = float2((h >> 10) & 255u, (h >> 18) & 255u) / 255.0 * 0.6 + 0.2;
                        float d = length(frac(sp) - jit);
                        float mag = pow(((h >> 26) & 63u) / 63.0, 3.0);
                        float star = saturate(1.0 - d / max(0.12, spw * 0.9)) * (0.15 + 2.5 * mag);
                        float3 tint = lerp(float3(0.75, 0.85, 1.0), float3(1.0, 0.9, 0.75), ((h >> 7) & 7u) / 7.0);
                        lin += star * tint * _Stars * (1.0 - cloudA) * smoothstep(0.03, 0.25, e);
                    }
                }
                return float4(lin, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
