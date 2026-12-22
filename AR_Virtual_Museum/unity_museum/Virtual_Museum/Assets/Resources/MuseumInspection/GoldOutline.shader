Shader "PharaohsTouch/GoldOutline"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.58, 0.16, 1)
        _Width ("Width in pixels", Float) = 3
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Width;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float4 clip = TransformWorldToHClip(positionWS);
                float4 normalClip = TransformWorldToHClip(positionWS + normalWS * 0.05);
                float2 direction = normalClip.xy / max(normalClip.w, 0.0001) - clip.xy / max(clip.w, 0.0001);
                direction = direction / max(length(direction), 0.00001);
                clip.xy += direction * (2.0 * _Width / _ScreenParams.xy) * clip.w;
                output.positionCS = clip;
                return output;
            }
            half4 frag(Varyings input) : SV_Target { return _Color; }
            ENDHLSL
        }
    }
}
