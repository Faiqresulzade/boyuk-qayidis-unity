// Impact particles (T4.4 FX, the old Fd emitters): vertex colour × a soft texture, alpha-blended or additive
// (_Src/_Dst blend factors), optionally lit by the scene (dust and chips: ambient + a share of the main light; sparks
// and flashes: unlit), in the fog. URP, one pass, no keywords to manage.
Shader "BQ/Particle"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _Lit ("Lit by the scene (0 unlit, 1 lit)", Range(0, 1)) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Src blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Dst blend", Float) = 10
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Particle"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_Src] [_Dst]
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half _Lit; half _Src; half _Dst;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; half fog : TEXCOORD1; half3 light : TEXCOORD2; };
            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.color = i.color; o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.fog = ComputeFogFactor(o.positionCS.z);
                Light l = GetMainLight();
                half3 lit = SampleSH(half3(0, 1, 0)) + l.color * 0.5;
                o.light = lerp(half3(1, 1, 1), lit, _Lit);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * i.color;
                t.rgb *= i.light;
                t.rgb = MixFog(t.rgb, i.fog);
                return t;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
