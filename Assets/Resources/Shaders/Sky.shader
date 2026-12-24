Shader "SkyHoops/Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _FogTint, _ZenithTint;

            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.dir = vertex.xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Exactly the fog colour at and below the horizon, so the sea blends into it.
                float up = saturate(normalize(i.dir).y);
                return fixed4(lerp(_FogTint.rgb, _ZenithTint.rgb, sqrt(up) * saturate(up * 6.0)), 1);
            }
            ENDCG
        }
    }
}
