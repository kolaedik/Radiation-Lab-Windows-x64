Shader "RadiationLab/Surface"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Pattern ("Pixel pattern", Range(0, 0.15)) = 0.08
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex : SV_POSITION; float3 normal : TEXCOORD0; float3 localPosition : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Color)
                UNITY_DEFINE_INSTANCED_PROP(float, _Pattern)
            UNITY_INSTANCING_BUFFER_END(Props)
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v,o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.localPosition = v.vertex.xyz;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                fixed4 color = UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
                float3 normal = normalize(i.normal);
                float3 lightDirection = normalize(float3(-0.3, 0.9, -0.5));
                float light = saturate(dot(normal, lightDirection));
                float shade = light > 0.72 ? 1.0 : light > 0.3 ? 0.78 : 0.56;
                float pattern = UNITY_ACCESS_INSTANCED_PROP(Props, _Pattern);
                float grain = 1;
                if (pattern > 0.001)
                {
                    float3 cell = floor(i.localPosition * 16);
                    float noise = frac(sin(dot(cell, float3(12.9898, 78.233, 39.425))) * 43758.5453);
                    grain -= (noise > 0.78 ? 1.0 : 0.0) * pattern;
                }
                return fixed4(saturate(color.rgb * shade * grain), 1);
            }
            ENDCG
        }
    }
}
