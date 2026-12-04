// Far mountains around a map (T3.3). Unlit and fog-free like the old game's mountain rings (they were drawn without fog,
// as silhouettes in the time-of-day colours): a height gradient (low = near the fog colour, high = toward the sky),
// an aerial detail texture in world XZ, and a soft lift on the sun side. URP, one pass, no shadows.
Shader "BQ/Backdrop"
{
    Properties
    {
        _BaseMap ("Detail (aerial)", 2D) = "white" {}
        _Low ("Low colour", Color) = (0.19, 0.25, 0.34, 1)
        _High ("High colour", Color) = (0.12, 0.15, 0.20, 1)
        _H ("Height range (min, max)", Vector) = (0, 400, 0, 0)
        _Detail ("Detail strength", Range(0, 1)) = 0.35
        _Tile ("Detail tile (m)", Float) = 160
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Backdrop"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _Low; half4 _High; float4 _H; half _Detail; float _Tile;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = saturate((i.positionWS.y - _H.x) / max(1.0, _H.y - _H.x));
                half3 c = lerp(_Low.rgb, _High.rgb, t * t * (3.0 - 2.0 * t));
                half d = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.positionWS.xz / _Tile).g;
                half sun = saturate(dot(normalize(i.normalWS), normalize(_MainLightPosition.xyz)));
                c *= lerp(1.0h, d * 1.7h, _Detail) * (0.82h + 0.3h * sun);
                return half4(c, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
