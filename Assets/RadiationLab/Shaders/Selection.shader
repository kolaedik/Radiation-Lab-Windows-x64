Shader "RadiationLab/Selection"
{
    Properties { _Color ("Color", Color) = (1,0.75,0.2,1) }
    SubShader
    {
        Tags { "Queue"="Geometry+1" }
        Pass
        {
            Cull Front
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            float4 vert(appdata v) : SV_POSITION
            {
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                world += UnityObjectToWorldNormal(v.normal) * 0.045;
                return mul(UNITY_MATRIX_VP, float4(world,1));
            }
            fixed4 frag() : SV_Target { return _Color; }
            ENDCG
        }
    }
}
