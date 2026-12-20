// Soft see-through scenery (glows, mist, smoke, light shafts, dust). Blend mode comes from the material.
Shader "SkyAges/SceneryFX"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Haze ("Haze amount", Float) = 0
        [HideInInspector] _SrcBlend ("Src", Float) = 5
        [HideInInspector] _DstBlend ("Dst", Float) = 10
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Name "Unlit"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor; half _Haze; half _SrcBlend; half _DstBlend;
            CBUFFER_END
            half4 _SkyHazeColor; float4 _SkyHazeParams;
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
                half3 c = lerp(i.color.rgb, _SkyHazeColor.rgb, t);
                return half4(c * (_DstBlend == 1 ? i.color.a : 1), i.color.a);
            }
            ENDHLSL
        }
    }
}