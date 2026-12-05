// First-person view model (T4.2): the old game drew the gun and the arms in a scene of their own, lit by three fixed
// lights in camera space — a hemisphere (sky #8899aa / ground #2a241c, 1.2), a key light from (.6, 1, .25) (#fff4e2,
// 2.1) and a fill from (−.8, .35, .5) (#b8c4d4, .45) — so the gun looks the same at noon and at night. This shader does
// that lighting in view space (Unity's view space is the same as three.js camera space: x right, y up, looking down −Z),
// with the old three.js maths (Lambert = albedo / π), a soft reflection of a sky/ground gradient for metal (the old
// view-model materials had an environment map) and a highlight from the key light. Vertex colour R = 0 marks gloved
// hands (the arms-only mesh writes it): the albedo becomes the glove colour, keeping the texture's shading.
// URP, unlit pass + depth, no shadows (the view-model camera renders none).
Shader "BQ/Viewmodel"
{
    Properties
    {
        _BaseMap ("Albedo", 2D) = "white" {}
        _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        [Normal] _BumpMap ("Normal map", 2D) = "bump" {}
        _BumpScale ("Normal strength", Float) = 1
        _MRMap ("Metal / roughness map", 2D) = "white" {}
        _MRMode ("MR map: 0 none, 1 glTF (G rough, B metal), 2 URP (R metal, A smooth)", Float) = 0
        _Metallic ("Metallic", Range(0, 1)) = 0
        _Smoothness ("Smoothness", Range(0, 1)) = 0.4
        _GloveColor ("Glove colour", Color) = (0.28, 0.27, 0.23, 1)
        _Exposure ("Exposure", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        TEXTURE2D(_MRMap); SAMPLER(sampler_MRMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor; half _BumpScale; half _MRMode; half _Metallic; half _Smoothness;
            half4 _GloveColor; half _Exposure;
        CBUFFER_END
        // the lights, from the map (BQ.World.MapLighting): hemisphere sky colour × intensity, key colour × intensity,
        // x = fill intensity, y = environment intensity (linear); unset (0) → the old view-model scene's own values
        float4 _VmHemiSky, _VmKey, _VmFillEnv;
        ENDHLSL

        Pass
        {
            Name "Viewmodel"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 posVS : TEXCOORD1;
                float3 nVS : TEXCOORD2; float4 tVS : TEXCOORD3; half4 color : COLOR;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.posVS = TransformWorldToView(ws);
                o.nVS = mul((float3x3)GetWorldToViewMatrix(), TransformObjectToWorldNormal(i.normalOS));
                o.tVS = float4(mul((float3x3)GetWorldToViewMatrix(), TransformObjectToWorldDir(i.tangentOS.xyz)), i.tangentOS.w * GetOddNegativeScale());
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.color = i.color;
                return o;
            }

            // three.js colours as linear RGB
            static const half3 HemiSky = half3(0.246, 0.319, 0.402);    // #8899aa
            static const half3 HemiGround = half3(0.023, 0.018, 0.012); // #2a241c
            static const half3 KeyCol = half3(1.0, 0.904, 0.760);       // #fff4e2
            static const half3 FillCol = half3(0.479, 0.552, 0.658);    // #b8c4d4

            half4 frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                half lum = dot(tex.rgb, half3(0.3, 0.59, 0.11));
                half3 albedo = lerp(_GloveColor.rgb * (0.55 + 0.9 * saturate(lum * 2.2)), tex.rgb, saturate(i.color.r));
                half metal = _Metallic, smooth = _Smoothness;
                if (_MRMode > 0.5)
                {
                    half4 mr = SAMPLE_TEXTURE2D(_MRMap, sampler_MRMap, i.uv);
                    if (_MRMode < 1.5) { metal *= mr.b; smooth = 1 - (1 - smooth) * mr.g; }
                    else { metal *= mr.r; smooth *= mr.a; }
                }
                half3 tn = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale);
                float3 nv = normalize(i.nVS), tv = normalize(i.tVS.xyz - nv * dot(nv, i.tVS.xyz));
                float3 bv = cross(nv, tv) * i.tVS.w;
                float3 n = normalize(tn.x * tv + tn.y * bv + tn.z * nv);
                float3 v = normalize(-i.posVS);
                const float3 L1 = float3(0.5031, 0.8384, 0.2096), L2 = float3(-0.795, 0.3478, 0.4969);
                half nl1 = saturate(dot(n, L1)), nl2 = saturate(dot(n, L2));
                half3 diffC = albedo * (1 - metal), specC = lerp(half3(0.04, 0.04, 0.04), albedo, metal);
                bool unset = dot(_VmKey.rgb, half3(1, 1, 1)) <= 0;
                half3 hemiSky = unset ? HemiSky * 1.2 : _VmHemiSky.rgb, key = unset ? KeyCol * 2.1 : _VmKey.rgb;
                half fillI = unset ? 0.45 : _VmFillEnv.x, envI = unset ? 1.4 : _VmFillEnv.y;
                half3 irr = lerp(HemiGround * 1.2, hemiSky, n.y * 0.5 + 0.5) + key * nl1 + FillCol * (fillI * nl2);
                half3 col = diffC * irr * INV_PI;
                // key-light highlight (normalised Blinn-Phong)
                half sp = exp2(10 * smooth + 1);
                half nh = saturate(dot(n, normalize(L1 + v)));
                col += specC * key * nl1 * pow(nh, sp) * (sp + 8) / (8 * PI);
                // the environment: a sky / ground gradient seen in the reflection (Fresnel-lifted), stronger when smooth
                float3 r = reflect(-v, n);
                half3 env = lerp(half3(0.04, 0.035, 0.03), half3(0.42, 0.47, 0.55), saturate(r.y * 0.5 + 0.5)) * envI;
                half fres = pow(1 - saturate(dot(n, v)), 5);
                col += (specC + (1 - specC) * fres * smooth) * env * (0.25 + 0.75 * smooth);
                return half4(col * _Exposure, 1);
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
            Varyings vert(Attributes i) { Varyings o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); return o; }
            half frag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
