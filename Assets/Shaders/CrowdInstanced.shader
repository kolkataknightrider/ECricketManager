Shader "ECricket/CrowdInstanced" {
    Properties { _BaseColor ("Base", Color) = (1,1,1,1) }
    SubShader {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass {
            Name "Crowd"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings {
                float4 positionCS : SV_POSITION;
                float3 color : COLOR0;
            };
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _ColorArr)
            UNITY_INSTANCING_BUFFER_END(Props)

            Varyings vert(Attributes IN) {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                float3 pos = IN.positionOS.xyz;
                float bob = sin(_Time.y * 6.0 + (float)unity_InstanceID * 1.7) * 0.5 + 0.5;
                pos.y += bob * 0.12;
                float4 world = mul(GetObjectToWorldMatrix(), float4(pos, 1));
                OUT.positionCS = TransformWorldToHClip(world.xyz);
                float4 c = UNITY_ACCESS_INSTANCED_PROP(Props, _ColorArr);
                float shade = 0.65 + 0.35 * (bob);
                OUT.color = c.rgb * shade;
                return OUT;
            }
            half4 frag(Varyings IN) : SV_Target {
                return half4(IN.color, 1);
            }
            ENDHLSL
        }
    }
    SubShader {
        // Built-in fallback
        Tags { "RenderType"="Opaque" }
        Pass { Name "CrowdBuiltin" CGPROGRAM
            #pragma vertex vert2 #pragma fragment frag2
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct A { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 col : COLOR0; };
            UNITY_INSTANCING_BUFFER_START(P2) UNITY_DEFINE_INSTANCED_PROP(float4, _ColorArr) UNITY_INSTANCING_BUFFER_END(P2)
            V vert2(A IN) {
                V o; UNITY_SETUP_INSTANCE_ID(IN);
                o.pos = UnityObjectToClipPos(IN.vertex);
                float4 c = UNITY_ACCESS_INSTANCED_PROP(P2, _ColorArr);
                o.col = c.rgb; return o;
            }
            half4 frag2(V IN) : SV_Target { return half4(IN.col, 1); }
        ENDCG }
    }
}
