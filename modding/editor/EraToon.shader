// Scenery, costumes, traps and weapons of the Donut Time Warp: plain vertex colours with a fixed cartoon light.
// Vertex alpha: 1 = lit normally, 0 = glows (lava, neon, flames).
Shader "FBMod/Era Toon"
{
    Properties { _Color ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; };
            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 n = normalize(mul((float3x3)unity_ObjectToWorld, v.normal));
                float l = dot(n, normalize(float3(-0.35, 0.8, -0.5)));
                float shade = 0.62 + 0.28 * saturate(l) + 0.14 * step(0.45, l) - 0.12 * step(l, -0.1);
                o.color.rgb = v.color.rgb * _Color.rgb * lerp(0.98, shade, v.color.a);
                float grey = dot(o.color.rgb, float3(0.30, 0.59, 0.11));
                o.color.rgb = lerp(grey.xxx, o.color.rgb, 0.78) * 0.94 + 0.02;   // calm, not neon
                o.color.a = 1;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target { return i.color; }
            ENDCG
        }
    }
}
