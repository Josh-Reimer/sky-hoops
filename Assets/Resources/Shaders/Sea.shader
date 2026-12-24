Shader "SkyHoops/Sea"
{
    SubShader
    {
        // After other opaque objects, so hidden water is never shaded.
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _FogTint;
            float _FogEnd;

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, vertex).xyz;
                o.pos = UnityWorldToClipPos(o.world);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float dist = distance(i.world, _WorldSpaceCameraPos);
                float t = _Time.y;
                float2 p = i.world.xz;
                float wave = sin(p.x * .11 + t + 2.0 * sin(p.y * .043 + t * .3))
                           * sin(p.y * .13 - t * .8 + 2.0 * sin(p.x * .037));
                float ripple = saturate(1.0 - dist / 600.0); // ripples would shimmer further away
                float crest = smoothstep(.72, .95, wave) * ripple;
                float3 c = lerp(float3(.05, .33, .55), float3(.16, .52, .70), saturate(dist / 700.0));
                c += wave * .025 * ripple + crest * .06;
                float fog = saturate(dist / _FogEnd);
                return fixed4(lerp(c, _FogTint.rgb, fog * fog), 1);
            }
            ENDCG
        }
    }
}
