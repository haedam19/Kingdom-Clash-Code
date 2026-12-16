// Reference: https://bloodstrawberry.tistory.com/781
Shader "Custom/Grayscale"
{
    Properties
    {
        _MainTex ("Base (RGB)", 2D) = "white" {}
        _Grayscale ("Grayscale", Range(0.0, 1.0)) = 0.0
    }

    SubShader
    {
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Grayscale;

            fixed4 frag(v2f_img i) : COLOR
            {
                fixed4 color = tex2D(_MainTex, i.uv);
                
                // Calculate luminance (grayscale) using YUV weights
                float gray = dot(color.rgb, float3(0.299, 0.587, 0.114));
                gray *= 0.8;

                // Lerp between original color and grayscale color
                color.rgb = lerp(color.rgb, float3(gray, gray, gray), _Grayscale);

                return color;
            }
            ENDCG
        }
    }
    FallBack Off
}