// Vertex-coloured, vertex-lit, one pass, no textures: about as cheap as a lit mobile shader gets.
Shader "SkyHoops/Lit"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Gloss ("Gloss", Range(0,1)) = 0
        _Glow ("Glow", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            half _Gloss, _Glow;
            float4 _SunDir;
            fixed4 _FogTint;
            float _FogEnd;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; half4 color : COLOR0; };

            v2f vert (appdata v)
            {
                v2f o;
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = UnityWorldToClipPos(world);
                float3 n = UnityObjectToWorldNormal(v.normal);
                float3 toEye = _WorldSpaceCameraPos - world;
                float dist = length(toEye);

                float sun = saturate(dot(n, _SunDir.xyz));
                float3 ambient = lerp(float3(.34, .38, .44), float3(.52, .60, .70), n.y * .5 + .5);
                float3 light = ambient + sun * float3(.62, .57, .48);
                float3 c = v.color.rgb * _Color.rgb;
                float3 lit = c * lerp(light, float3(1.1, 1.1, 1.1), _Glow);

                float3 h = normalize(_SunDir.xyz + toEye / max(dist, .001));
                lit += _Gloss * pow(saturate(dot(n, h)), 24);

                float fog = saturate(dist / _FogEnd);
                o.color = half4(lerp(lit, _FogTint.rgb, fog * fog), 1);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target { return i.color; }
            ENDCG
        }
    }
}
