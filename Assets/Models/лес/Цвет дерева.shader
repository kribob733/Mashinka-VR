Shader "Окружение/Цвет дерева"
{
    Properties { _MainTex ("Текстура", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;

            struct Input
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Pixel
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed3 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Pixel vert(Input input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Pixel pixel;
                UNITY_INITIALIZE_OUTPUT(Pixel, pixel);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(pixel);
                pixel.vertex = UnityObjectToClipPos(input.vertex);
                pixel.uv = TRANSFORM_TEX(input.uv, _MainTex);
                float3 normal = UnityObjectToWorldNormal(input.normal);
                float light = saturate(dot(normal, normalize(float3(-0.45, 0.80, 0.32))));
                pixel.color = input.color.rgb * lerp(0.67, 1.1, light);
                return pixel;
            }

            fixed4 frag(Pixel pixel) : SV_Target
            {
                return fixed4(tex2D(_MainTex, pixel.uv).rgb * pixel.color, 1);
            }
            ENDCG
        }
    }
}