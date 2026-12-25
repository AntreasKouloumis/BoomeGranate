// A round soft spot on a flat square: a shadow when Y of _Look is 0, a glow when it is 1.
Shader "Boomegranate/Soft"
{
    Properties
    {
        _Tint ("Tint", Vector) = (0, 0, 0, 0.4)
        _Look ("Y adds light", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Tint, _Look;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float a = saturate(1 - length(i.uv * 2 - 1));
                a = a * a * (3 - 2 * a) * _Tint.a;
                float3 c = _Tint.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace(c);
                #endif
                return float4(c * a, a * (1 - _Look.y));
            }
            ENDCG
        }
    }
}
