// Clay-like shading for the 3D pieces. The light has a fixed direction, so the game needs no lights in the scene.
// Colours are worked out as they look on screen, so gamma and linear projects give the same picture.
Shader "BoomeGranate/Solid"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "white" {}
        _Tint ("Tint", Vector) = (1, 1, 1, 1)
        _Look ("X shine, Y own light", Vector) = (0.5, 0, 0, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Tint, _Look;
            // The spark: xyz is its place, w is how far its light reaches. The colour is black when nothing burns.
            float4 _Fire, _FireColor;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float2 uv : TEXCOORD2; float4 color : TEXCOORD3; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 picture = tex2D(_MainTex, i.uv).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                picture = LinearToGammaSpace(picture);
                #endif
                float3 base = picture * i.color.rgb * _Tint.rgb;

                float3 n = normalize(i.normal);
                float3 eye = normalize(_WorldSpaceCameraPos - i.world);
                float3 sun = float3(-0.418, 0.697, -0.581);

                // A surface that faces the viewer keeps its own colour. Shade turns a little purple.
                float lit = dot(n, sun);
                float k = saturate((lit + 0.55) / 1.131);
                float3 c = base * lerp(float3(0.40, 0.30, 0.42), float3(1, 1, 1), k) * (1 + 0.05 * saturate((lit - 0.581) / 0.419));

                float shine = pow(saturate(dot(n, normalize(sun + eye))), 48);
                float edge = pow(1 - saturate(dot(n, eye)), 3);
                c += _Look.x * (0.75 * shine + 0.22 * edge * saturate(n.y + 0.6));

                float3 away = _Fire.xyz - i.world;
                float reach = dot(away, away) / (_Fire.w * _Fire.w + 0.001);
                c += _FireColor.rgb * (0.25 + base) * saturate(dot(n, normalize(away)) + 0.25) / (1 + 6 * reach);

                c = saturate(lerp(c, base, _Look.y));
                #ifndef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace(c);
                #endif
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
