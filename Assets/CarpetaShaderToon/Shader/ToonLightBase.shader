Shader "Lpk/LightModel/ToonLightBase"
{
    Properties
    {
        _BaseMap            ("Texture", 2D)                       = "white" {}
        _BaseColor          ("Color", Color)                      = (0.5,0.5,0.5,1)

        [Space]
        _ShadowStep         ("ShadowStep", Range(0, 1))           = 0.5
        _ShadowStepSmooth   ("ShadowStepSmooth", Range(0, 1))     = 0.04

        [Space]
        _SpecularStep       ("SpecularStep", Range(0, 1))         = 0.6
        _SpecularStepSmooth ("SpecularStepSmooth", Range(0, 1))   = 0.05
        [HDR]_SpecularColor ("SpecularColor", Color)              = (1,1,1,1)

        [Space]
        _RimStep            ("RimStep", Range(0, 1))              = 0.65
        _RimStepSmooth      ("RimStepSmooth",Range(0,1))          = 0.4
        _RimColor           ("RimColor", Color)                   = (1,1,1,1)

        [Space]
        _OutlineWidth      ("OutlineWidth", Range(0.0, 1.0))      = 0.15
        [HDR]_OutlineColor      ("OutlineColor", Color)                = (0.0, 0.0, 0.0, 1)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma prefer_hlslcc gles
            #pragma exclude_renderers d3d11_9x

            #pragma vertex vert
            #pragma fragment frag

            // Main light shadows
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT

            // Additional lights (Forward)
            #pragma multi_compile _ _ADDITIONAL_LIGHTS

            // Forward+ (Cluster light loop)
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP

            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RealtimeLights.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _BaseMap_ST;
                float  _ShadowStep;
                float  _ShadowStepSmooth;
                float  _SpecularStep;
                float  _SpecularStepSmooth;
                float4 _SpecularColor;
                float  _RimStepSmooth;
                float  _RimStep;
                float4 _RimColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float2 uv         : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float  fogCoord   : TEXCOORD3;
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs vpos = GetVertexPositionInputs(input.positionOS.xyz);

                output.positionCS = vpos.positionCS;
                output.positionWS = vpos.positionWS;
                output.normalWS   = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogCoord   = ComputeFogFactor(output.positionCS.z);

                return output;
            }

            float ToonStep(float x, float stepValue, float smoothValue)
            {
                return smoothstep(stepValue - smoothValue, stepValue + smoothValue, x);
            }

            float4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float2 uv = input.uv;

                float3 N = normalize(input.normalWS);
                float3 V = GetWorldSpaceNormalizeViewDir(input.positionWS);

                float4 baseMap = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);

                // ===== Main light (directional) =====
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                float3 L = normalize(mainLight.direction);
                float3 H = normalize(V + L);

                float NV = dot(N, V);
                float NH = saturate(dot(N, H));
                float NL = saturate(dot(N, L));

                float shadowNL = ToonStep(NL, _ShadowStep, _ShadowStepSmooth);

                // Spec toon (tu lógica original, conservada)
                float specularNH = smoothstep(
                    (1 - _SpecularStep * 0.05) - _SpecularStepSmooth * 0.05,
                    (1 - _SpecularStep * 0.05) + _SpecularStepSmooth * 0.05,
                    NH
                );

                float rim = smoothstep(
                    (1 - _RimStep) - _RimStepSmooth * 0.5,
                    (1 - _RimStep) + _RimStepSmooth * 0.5,
                    0.5 - NV
                );

                float mainAtt = mainLight.shadowAttenuation; // ya incluye sombras main light
                float3 diffuse  = mainLight.color * baseMap.rgb * _BaseColor.rgb * shadowNL * mainAtt;
                float3 specular = _SpecularColor.rgb * shadowNL * specularNH * mainAtt;

                float3 ambient  = rim * _RimColor.rgb + SampleSH(N) * _BaseColor.rgb * baseMap.rgb;

                // ===== Additional lights (Forward + Forward+) =====
                #if defined(_ADDITIONAL_LIGHTS)

                    // Forward+ requiere InputData en el scope del LIGHT_LOOP_BEGIN
                    InputData inputData = (InputData)0;
                    inputData.positionWS = input.positionWS;
                    inputData.normalWS = N;
                    inputData.viewDirectionWS = V;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);

                    // En Forward+ las direccionales adicionales se recorren aquí
                    #if USE_CLUSTER_LIGHT_LOOP
                    UNITY_LOOP for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                    {
                        Light light = GetAdditionalLight(lightIndex, inputData.positionWS, half4(1,1,1,1));

                        float3 Ladd = normalize(light.direction);
                        float3 Hadd = normalize(V + Ladd);

                        float NLadd = saturate(dot(N, Ladd));
                        float NHadd = saturate(dot(N, Hadd));

                        float shadowStepAdd = ToonStep(NLadd, _ShadowStep, _ShadowStepSmooth);

                        float specAdd = smoothstep(
                            (1 - _SpecularStep * 0.05) - _SpecularStepSmooth * 0.05,
                            (1 - _SpecularStep * 0.05) + _SpecularStepSmooth * 0.05,
                            NHadd
                        );

                        float att = light.distanceAttenuation * light.shadowAttenuation;

                        diffuse  += light.color * baseMap.rgb * _BaseColor.rgb * shadowStepAdd * att;
                        specular += light.color * _SpecularColor.rgb * specAdd * 0.5 * att;
                    }
                    #endif

                    // Loop general (Forward y Forward+)
                    uint pixelLightCount = GetAdditionalLightsCount(); // en Forward+ puede ser 0, pero LIGHT_LOOP_BEGIN igual funciona
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light light = GetAdditionalLight(lightIndex, inputData.positionWS, half4(1,1,1,1));

                        float3 Ladd = normalize(light.direction);
                        float3 Hadd = normalize(V + Ladd);

                        float NLadd = saturate(dot(N, Ladd));
                        float NHadd = saturate(dot(N, Hadd));

                        float shadowStepAdd = ToonStep(NLadd, _ShadowStep, _ShadowStepSmooth);

                        float specAdd = smoothstep(
                            (1 - _SpecularStep * 0.05) - _SpecularStepSmooth * 0.05,
                            (1 - _SpecularStep * 0.05) + _SpecularStepSmooth * 0.05,
                            NHadd
                        );

                        float att = light.distanceAttenuation * light.shadowAttenuation;

                        diffuse  += light.color * baseMap.rgb * _BaseColor.rgb * shadowStepAdd * att;
                        specular += light.color * _SpecularColor.rgb * specAdd * 0.5 * att;
                    LIGHT_LOOP_END

                #endif

                float3 finalColor = diffuse + ambient + specular;
                finalColor = MixFog(finalColor, input.fogCoord);
                return float4(finalColor, 1.0);
            }
            ENDHLSL
        }

        // ===== Outline =====
        Pass
        {
            Name "Outline"
            Cull Front
            Tags { "LightMode"="SRPDefaultUnlit" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos     : SV_POSITION;
                float  fogCoord: TEXCOORD0;
            };

            float _OutlineWidth;
            float4 _OutlineColor;

            v2f vert(appdata v)
            {
                v2f o;
                float3 posOS = v.vertex.xyz + v.normal * (_OutlineWidth * 0.1);
                float4 posCS = TransformObjectToHClip(posOS);
                o.pos = posCS;
                o.fogCoord = ComputeFogFactor(posCS.z);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 finalColor = MixFog(_OutlineColor.rgb, i.fogCoord);
                return float4(finalColor, 1.0);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}

