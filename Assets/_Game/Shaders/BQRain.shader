// Rain as the old game drew it: 1-pixel line segments (2600 on desktop, 1100 on phones) in a 60 × 30 × 60 m box that
// follows the camera; each line falls at its own speed (22–30 m/s), 0.7 m long, a slight slant, drifting 1.5 m/s on x;
// colour #9fb0c4 at opacity .35 × the rain amount, in the fog. A line shows when its random k ≤ the amount (min .15).
// Mesh: MeshTopology.Lines; uv0 = (speed, k), uv1 = (0 bottom / 1 top end, line index fraction).
Shader "BQ/Rain"
{
    Properties
    {
        _Color ("Colour", Color) = (0.624, 0.69, 0.769, 1)
        _Opacity ("Opacity", Float) = 0.35
        _RainT ("Time (s)", Float) = 0
        _RainAmt ("Amount (k threshold)", Float) = 1
        _Density ("Share of the lines drawn", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Rain"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color; half _Opacity; float _RainT; half _RainAmt; half _Density;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv0 : TEXCOORD0; float2 uv1 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; half fog : TEXCOORD0; };

            float Wrap(float x, float y) { return x - y * floor(x / y); }   // GLSL mod

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 p = i.positionOS.xyz;
                float top = i.uv1.x;
                p.y = Wrap(p.y - _RainT * i.uv0.x + 12.0, 30.0) - 12.0 + top * 0.7;
                p.x = Wrap(p.x + _RainT * 1.5 + 30.0, 60.0) - 30.0 + top * 0.06;
                p.z -= top * 0.03;
                o.positionCS = (i.uv0.y > _RainAmt || i.uv1.y > _Density) ? float4(2, 2, 2, 1) : TransformObjectToHClip(p);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 c = MixFog(_Color.rgb, i.fog);
                return half4(c, _Opacity);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
