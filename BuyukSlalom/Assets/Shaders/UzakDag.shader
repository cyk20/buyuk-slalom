// Uzak dağ halkası: Lit'in yaklaşık bir eşi (makro renk dokusu + normal haritası, ana ışık, küresel harmonik ortam
// ışığı, kaba yansıma) ve yükseklikle incelen hava perspektifi (pus).
// Unity'nin üstel sisi yükseklik tanımaz: 8 km'deki 3 km'lik zirveler vadi tabanıyla aynı yoğunlukta pusa gömülür ve
// soluk, tek düze görünür. Gerçekte pus (aerosol) ~1,2 km ölçek yüksekliğiyle incelir: zirveler keskin, etekler puslu.
// Burada ışın boyunca yoğunluk exp(-(h - _HazeRef) / _HazeScale) ile integrallenir. Ana arazinin sınırında Unity sisiyle
// aynı değerden başlar ve 2,5 km'de yükseklik pusuna geçer: dikiş olmaz. Sis yoğunluğu ve rengi Unity'den okunur
// (unity_FogParams, unity_FogColor), böylece kapalı ve karlı havada WeatherLook ayarları burada da geçerli.
Shader "BuyukSlalom/UzakDag"
{
    Properties
    {
        [MainTexture] _BaseMap("Renk", 2D) = "white" {}
        [MainColor] _BaseColor("Ton", Color) = (1, 1, 1, 1)
        _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Normal gücü", Float) = 0.5
        _HazeRef("Pus referans yüksekliği (m)", Float) = 0
        _HazeScale("Pus ölçek yüksekliği (m)", Float) = 1200
        _MainBounds("Ana arazi sınırı (x0, x1, z0, z1)", Vector) = (-1000, 1000, -1000, 1000)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _BumpScale;
            float _HazeRef;
            float _HazeScale;
            float4 _MainBounds;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float4 tangentWS : TEXCOORD3;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                VertexNormalInputs n = GetVertexNormalInputs(v.normalOS, v.tangentOS);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = n.normalWS;
                o.tangentWS = float4(n.tangentWS, v.tangentOS.w * GetOddNegativeScale());
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale);
                float3 bit = i.tangentWS.w * cross(i.normalWS, i.tangentWS.xyz);
                float3 N = normalize(TransformTangentToWorld(nTS, half3x3(i.tangentWS.xyz, bit, i.normalWS)));

                float3 toCam = _WorldSpaceCameraPos - i.positionWS;
                float dist = length(toCam);
                float3 V = toCam / max(dist, 1e-3);

                // Lit'e yakın: yalıtkan yüzey (yansıtma 0,04), pürüzlü (parlaklık 0,2). Gölgeler renk dokusunda pişmiş.
                Light sun = GetMainLight();
                half NdotL = saturate(dot(N, sun.direction));
                half3 diffuse = albedo * 0.96;
                half3 col = diffuse * (sun.color * NdotL + SampleSH(N));
                // Sıyırma açısında gökyüzü yansıması (uzak yamaçlar yatık bakılır).
                half fres = pow(1.0 - saturate(dot(N, V)), 4.0);
                col += lerp(0.04, 0.24, fres) * SampleSH(reflect(-V, N)) * 0.5;

                // Hava perspektifi.
                float density = unity_FogParams.y * 0.6931472; // URP üstel sis: y = yoğunluk / ln2
                float eyeDepth = -TransformWorldToView(i.positionWS).z;
                float fogUnity = 1.0 - exp(-density * max(eyeDepth, 0.0));
                float hc = _WorldSpaceCameraPos.y;
                float dh = i.positionWS.y - hc;
                float x = dh / _HazeScale;
                float slab = abs(x) < 1e-3 ? 1.0 : (1.0 - exp(-x)) / x;
                float baseD = exp(-(hc - _HazeRef) / _HazeScale);
                float fogHeight = 1.0 - exp(-density * dist * baseD * slab);
                float2 c = clamp(i.positionWS.xz, _MainBounds.xz, _MainBounds.yw);
                float dOut = length(i.positionWS.xz - c);
                float fogAmt = lerp(fogUnity, fogHeight, smoothstep(0.0, 2500.0, dOut));
                col = lerp(col, unity_FogColor.rgb, saturate(fogAmt));
                return half4(col, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings vert(Attributes v) { Varyings o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); return o; }
            half frag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
            #if defined(_GBUFFER_NORMALS_OCT)
                float2 oct = PackNormalOctQuadEncode(n);
                half3 packed = PackFloat2To888(saturate(oct * 0.5 + 0.5));
                return half4(packed, 0.0);
            #else
                return half4(n, 0.0);
            #endif
            }
            ENDHLSL
        }
    }
    Fallback Off
}
