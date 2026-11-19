Shader "Окружение/Фон"
{
    Properties
    {
        _MainTex ("Картинка", 2D) = "white" {}
        _Color ("Цвет неба", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Back
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 _Color;
            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Pixel { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; fixed weight : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            Pixel vert(Input input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Pixel pixel;
                UNITY_INITIALIZE_OUTPUT(Pixel, pixel);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(pixel);
                pixel.vertex = UnityObjectToClipPos(input.vertex);
                pixel.uv = clamp(input.uv, 0.002, 0.998);
                pixel.weight = input.color.a;
                return pixel;
            }
            fixed4 frag(Pixel pixel) : SV_Target
            {
                fixed3 scene = tex2D(_MainTex, pixel.uv).rgb;
                return fixed4(lerp(_Color.rgb, scene, pixel.weight), 1);
            }
            ENDCG
        }
    }
}