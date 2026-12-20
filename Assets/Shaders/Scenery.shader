// Painted scenery: vertex colours x tint, no lighting, fading into the sky with distance (world z).
// The haze is driven by global properties set by the scenery renderer, so it never depends on Unity fog variants.
Shader "SkyAges/Scenery"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Haze ("Haze amount", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "Unlit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor; half _Haze;
            CBUFFER_END
            half4 _SkyHazeColor; float4 _SkyHazeParams;      // x = start z, y = end z, z = max amount
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float depth : TEXCOORD0; };
            Varyings vert(Attributes i)
            {
                Varyings o; float3 w = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(w); o.color = i.color * _BaseColor; o.depth = w.z; return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half t = saturate((i.depth - _SkyHazeParams.x) / max(_SkyHazeParams.y - _SkyHazeParams.x, 0.001)) * _SkyHazeParams.z * _Haze;
                return half4(lerp(i.color.rgb, _SkyHazeColor.rgb, t), 1);
            }
            ENDHLSL
        }
    }
}