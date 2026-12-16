Shader "Custom/ShieldEffectShader"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Shield Color", Color) = (0.2, 0.8, 1, 1)
        _Start ("Start", Range(0,1)) = 0.8       // end < start < 1
        _End ("End", Range(0,1)) = 0.6
        _MaxAlpha ("Max Alpha", Range(0,1)) = 0.8
        _Sharpness ("Exp Sharpness", Range(0.0,10.0)) = 3.0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _Start, _End;
            float _MaxAlpha;
            float _Sharpness;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv     : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // UV 중심화 후 지름=1 기준 거리
                float2 centeredUV = i.uv - 0.5;
                float dist = length(centeredUV) * 2.0; // 0 ~ 1

                float alpha = 0.0;

                if (dist >= _Start)
                {
                    // [start, 1] : 고정 알파 (_MaxAlpha)
                    alpha = _MaxAlpha;
                }
                else if (dist > _End)
                {
                    // [end, start] : 지수 보간
                    float u = saturate( (dist - _End) / max((_Start - _End), 1e-6) ); // 0~1

                    // 지수 형태 (밑 e). Sharpness가 매우 작으면 선형 대체.
                    float s = _Sharpness;
                    float g;
                    if (s < 1e-5)
                    {
                        g = u; // 거의 선형
                    }
                    else
                    {
                        // g(u) = (exp(s*(u-1)) - exp(-s)) / (1 - exp(-s))  ; g(0)=0, g(1)=1
                        float ems = exp(-s);
                        g = (exp(s*(u - 1.0)) - ems) / (1.0 - ems);
                    }

                    alpha = _MaxAlpha * saturate(g);
                }
                else
                {
                    // [0, end] : 0
                    alpha = 0.0;
                }

                fixed4 col = tex2D(_MainTex, i.uv) * _Color;
                col.a *= alpha;
                return col;
            }
            ENDCG
        }
    }
}
