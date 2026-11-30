Shader "Custom/PixelatedLight2D"
{
    Properties
    {
        _MainTex("Sprite Texture", 2D) = "white" {}
        _Color("Tint", Color) = (1,1,1,1)
        _LightPixelsPerUnit("Light Pixels Per Unit", Range(1, 64)) = 32
        [HideInInspector] _RendererColor("RendererColor", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_0 __
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_1 __
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_2 __
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_3 __

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4  color      : COLOR;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            float4 _MainTex_ST;
            half4 _Color;
            half4 _RendererColor;
            float _LightPixelsPerUnit;

            #if USE_SHAPE_LIGHT_TYPE_0
                TEXTURE2D(_ShapeLightTexture0);
                SAMPLER(sampler_ShapeLightTexture0);
                half4 _ShapeLightBlendFactors0;
            #endif

            #if USE_SHAPE_LIGHT_TYPE_1
                TEXTURE2D(_ShapeLightTexture1);
                SAMPLER(sampler_ShapeLightTexture1);
                half4 _ShapeLightBlendFactors1;
            #endif

            #if USE_SHAPE_LIGHT_TYPE_2
                TEXTURE2D(_ShapeLightTexture2);
                SAMPLER(sampler_ShapeLightTexture2);
                half4 _ShapeLightBlendFactors2;
            #endif

            #if USE_SHAPE_LIGHT_TYPE_3
                TEXTURE2D(_ShapeLightTexture3);
                SAMPLER(sampler_ShapeLightTexture3);
                half4 _ShapeLightBlendFactors3;
            #endif

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.positionWS = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color * _Color * _RendererColor;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 main = i.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);

                #if !USE_SHAPE_LIGHT_TYPE_0 && !USE_SHAPE_LIGHT_TYPE_1 && !USE_SHAPE_LIGHT_TYPE_2 && !USE_SHAPE_LIGHT_TYPE_3
                    return main;
                #else
                    // Привязываем выборку света к мировой пиксельной сетке (текстура спрайта остаётся чёткой)
                    float ppu = max(1.0, _LightPixelsPerUnit);
                    float2 snappedXY = (floor(i.positionWS.xy * ppu) + 0.5) / ppu;
                    float4 snappedCS = TransformWorldToHClip(float3(snappedXY, i.positionWS.z));
                    float2 snappedUV = saturate(ComputeScreenPos(snappedCS / snappedCS.w).xy);

                    half3 modulate = half3(0, 0, 0);
                    half3 additive = half3(0, 0, 0);
                    half hasMultiply = 0;

                    #if USE_SHAPE_LIGHT_TYPE_0
                        half3 light0 = SAMPLE_TEXTURE2D(_ShapeLightTexture0, sampler_ShapeLightTexture0, snappedUV).rgb;
                        modulate += light0 * _ShapeLightBlendFactors0.x;
                        additive += light0 * _ShapeLightBlendFactors0.y;
                        hasMultiply = max(hasMultiply, _ShapeLightBlendFactors0.x);
                    #endif

                    #if USE_SHAPE_LIGHT_TYPE_1
                        half3 light1 = SAMPLE_TEXTURE2D(_ShapeLightTexture1, sampler_ShapeLightTexture1, snappedUV).rgb;
                        modulate += light1 * _ShapeLightBlendFactors1.x;
                        additive += light1 * _ShapeLightBlendFactors1.y;
                        hasMultiply = max(hasMultiply, _ShapeLightBlendFactors1.x);
                    #endif

                    #if USE_SHAPE_LIGHT_TYPE_2
                        half3 light2 = SAMPLE_TEXTURE2D(_ShapeLightTexture2, sampler_ShapeLightTexture2, snappedUV).rgb;
                        modulate += light2 * _ShapeLightBlendFactors2.x;
                        additive += light2 * _ShapeLightBlendFactors2.y;
                        hasMultiply = max(hasMultiply, _ShapeLightBlendFactors2.x);
                    #endif

                    #if USE_SHAPE_LIGHT_TYPE_3
                        half3 light3 = SAMPLE_TEXTURE2D(_ShapeLightTexture3, sampler_ShapeLightTexture3, snappedUV).rgb;
                        modulate += light3 * _ShapeLightBlendFactors3.x;
                        additive += light3 * _ShapeLightBlendFactors3.y;
                        hasMultiply = max(hasMultiply, _ShapeLightBlendFactors3.x);
                    #endif

                    half3 finalModulate = lerp(half3(1, 1, 1), modulate, step(0.001, hasMultiply));
                    half3 finalRGB = main.rgb * finalModulate + additive;
                    return half4(finalRGB, main.a);
                #endif
            }
            ENDHLSL
        }

        // Резервный проход, чтобы спрайты не пропадали при отключении 2D-света в окне Scene
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex VertUnlit
            #pragma fragment FragUnlit

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4  color      : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_ST;
            half4 _Color;
            half4 _RendererColor;

            Varyings VertUnlit(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color * _Color * _RendererColor;
                return o;
            }

            half4 FragUnlit(Varyings i) : SV_Target
            {
                return i.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
            }
            ENDHLSL
        }
    }

    Fallback "Sprites/Default"
}