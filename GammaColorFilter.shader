Shader "Hidden/Mekanik3D/GammaColorFilter"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Gamma ("Gamma", Float) = 1.0
        _Brightness ("Brightness", Float) = 1.0
        _Contrast ("Contrast", Float) = 1.0
        _ColorblindMode ("Colorblind Mode", Float) = 0.0
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            sampler2D _MainTex;
            float _Gamma;
            float _Brightness;
            float _Contrast;
            float _ColorblindMode;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv);
                float3 rgb = col.rgb;

                // Brightness
                rgb *= _Brightness;

                // Contrast around midpoint
                rgb = (rgb - 0.5) * _Contrast + 0.5;
                rgb = max(rgb, 0.0);

                // Gamma correction: values > 1.0 lift midtones/shadows
                float invGamma = 1.0 / max(_Gamma, 0.1);
                rgb = pow(rgb, float3(invGamma, invGamma, invGamma));

                // Colorblind filter matrix
                if (_ColorblindMode > 0.5 && _ColorblindMode < 1.5)
                {
                    // Protanopia
                    rgb = float3(
                        0.567 * rgb.r + 0.433 * rgb.g,
                        0.558 * rgb.r + 0.442 * rgb.g,
                        0.242 * rgb.g + 0.758 * rgb.b
                    );
                }
                else if (_ColorblindMode >= 1.5 && _ColorblindMode < 2.5)
                {
                    // Deuteranopia
                    rgb = float3(
                        0.625 * rgb.r + 0.375 * rgb.g,
                        0.700 * rgb.r + 0.300 * rgb.g,
                        0.300 * rgb.g + 0.700 * rgb.b
                    );
                }
                else if (_ColorblindMode >= 2.5)
                {
                    // Tritanopia
                    rgb = float3(
                        0.950 * rgb.r + 0.050 * rgb.g,
                        0.433 * rgb.g + 0.567 * rgb.b,
                        0.475 * rgb.g + 0.525 * rgb.b
                    );
                }

                return fixed4(saturate(rgb), col.a);
            }
            ENDCG
        }
    }
}
