// Silhueta da raquete atras de outros objetos.
//
// Desenha so as partes da raquete que estao escondidas por algo ja desenhado
// (ZTest Greater), em cor translucida. Quando a raquete passa por baixo da
// mesa, o jogador continua vendo onde ela esta, e percebe que ficou presa.
Shader "CozyPong/Racket XRay"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 0.35)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "XRay"
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZTest Greater
            ZWrite Off
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewDirWS : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewDirWS = GetWorldSpaceViewDir(positionWS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                // Mais opaco nas bordas, para ler como contorno.
                half facing = saturate(dot(normalize(input.normalWS), normalize(input.viewDirWS)));
                half rim = 1.0h - facing;
                half4 color = _Color;
                color.a = saturate(_Color.a * (0.6h + 1.2h * rim));
                return color;
            }
            ENDHLSL
        }
    }
}
