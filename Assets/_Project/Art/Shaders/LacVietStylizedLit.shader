// LAC VIET - stylized (soft toon) lit shader for URP 17 / Unity 6.
// Mobile-first: one main light with a soft 2-band ramp, ambient from SH or lightmap,
// optional additional lights, rim light, vertex wind for bamboo / foliage, fog, GPU instancing,
// SRP Batcher compatible (all material properties in UnityPerMaterial).
Shader "LacViet/StylizedLit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map (palette atlas or albedo)", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.62, 0.66, 0.86, 1)
        _RampThreshold ("Ramp Threshold", Range(-1, 1)) = 0.05
        _RampSmooth ("Ramp Smoothness", Range(0.001, 1)) = 0.12
        _LightWrap ("Light Wrap (softer terminator)", Range(0, 1)) = 0.25
        _RimColor ("Rim Color", Color) = (1, 0.93, 0.8, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 3.5
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.2
        [Header(Wind)]
        _WindStrength ("Wind Strength (0 = static)", Range(0, 1)) = 0
        _WindSpeed ("Wind Speed", Range(0, 5)) = 1.2
        _WindHeight ("Wind Reference Height (m)", Float) = 8
        [Header(Alpha)]
        [Toggle(_ALPHATEST_ON)] _AlphaClip ("Alpha Clip", Float) = 0
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        LOD 200

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _ShadowTint;
            half _RampThreshold;
            half _RampSmooth;
            half _LightWrap;
            half4 _RimColor;
            half _RimPower;
            half _RimStrength;
            half _WindStrength;
            half _WindSpeed;
            float _WindHeight;
            half _Cutoff;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        // Sway grows with the square of object-space height, so roots stay planted.
        float3 LacVietApplyWind(float3 positionOS)
        {
            float3 positionWS = TransformObjectToWorld(positionOS);
            float h = saturate(positionOS.y / max(_WindHeight, 0.01));
            float w = h * h * _WindStrength;
            float t = _Time.y * _WindSpeed;
            float phase = dot(positionWS.xz, float2(0.15, 0.11));
            positionWS.x += (sin(t + phase) + 0.35 * sin(t * 2.3 + phase * 3.1)) * w * 0.35;
            positionWS.z += sin(t * 0.8 + phase * 1.3) * w * 0.25;
            return positionWS;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 lightmapUV : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                half3 vertexLight : TEXCOORD4;
                float2 lightmapUV : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 positionWS = LacVietApplyWind(v.positionOS.xyz);
                o.positionWS = positionWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.lightmapUV = v.lightmapUV * unity_LightmapST.xy + unity_LightmapST.zw;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                    o.vertexLight = VertexLighting(positionWS, o.normalWS);
                #endif
                return o;
            }

            half ToonRamp(half ndl)
            {
                half wrapped = (ndl + _LightWrap) / (1.0h + _LightWrap);
                return smoothstep(_RampThreshold - _RampSmooth, _RampThreshold + _RampSmooth, wrapped);
            }

            half4 frag(Varyings i, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                #if defined(_ALPHATEST_ON)
                    clip(albedo.a - _Cutoff);
                #endif

                half3 n = normalize(i.normalWS);
                n = isFrontFace ? n : -n;
                half3 viewDir = SafeNormalize(GetWorldSpaceViewDir(i.positionWS));

                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half shadow = smoothstep(0.25h, 0.75h, mainLight.shadowAttenuation);
                half lit = ToonRamp(dot(n, mainLight.direction)) * shadow * mainLight.distanceAttenuation;

                #if defined(LIGHTMAP_ON)
                    half3 ambient = SampleLightmap(i.lightmapUV, n);
                #else
                    half3 ambient = SampleSH(n);
                #endif

                half3 color = albedo.rgb * (ambient * _ShadowTint.rgb + mainLight.color * lit);

                // rim light, strongest on the lit side
                half rim = pow(1.0h - saturate(dot(n, viewDir)), _RimPower) * _RimStrength;
                color += _RimColor.rgb * rim * (0.35h + 0.65h * lit) * mainLight.color;

                #if defined(_ADDITIONAL_LIGHTS)
                    uint lightCount = GetAdditionalLightsCount();
                    for (uint li = 0u; li < lightCount; li++)
                    {
                        Light light = GetAdditionalLight(li, i.positionWS);
                        half ramp = ToonRamp(dot(n, light.direction));
                        color += albedo.rgb * light.color * ramp * light.distanceAttenuation * light.shadowAttenuation;
                    }
                #elif defined(_ADDITIONAL_LIGHTS_VERTEX)
                    color += albedo.rgb * i.vertexLight;
                #endif

                color = MixFog(color, i.fogFactor);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma shader_feature_local _ALPHATEST_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct AttributesShadow
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VaryingsShadow
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            VaryingsShadow vertShadow(AttributesShadow v)
            {
                VaryingsShadow o = (VaryingsShadow)0;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 positionWS = LacVietApplyWind(v.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = positionCS;
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 fragShadow(VaryingsShadow i) : SV_Target
            {
                #if defined(_ALPHATEST_ON)
                    clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a - _Cutoff);
                #endif
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vertDepth
            #pragma fragment fragDepth
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON

            struct AttributesDepth
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VaryingsDepth
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            VaryingsDepth vertDepth(AttributesDepth v)
            {
                VaryingsDepth o = (VaryingsDepth)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformWorldToHClip(LacVietApplyWind(v.positionOS.xyz));
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half fragDepth(VaryingsDepth i) : SV_Target
            {
                #if defined(_ALPHATEST_ON)
                    clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a - _Cutoff);
                #endif
                return i.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Meta"
            Tags { "LightMode" = "Meta" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex vertMeta
            #pragma fragment fragMeta
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"

            struct AttributesMeta
            {
                float4 positionOS : POSITION;
                float2 uv0 : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
                float2 uv2 : TEXCOORD2;
            };

            struct VaryingsMeta
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            VaryingsMeta vertMeta(AttributesMeta v)
            {
                VaryingsMeta o;
                o.positionCS = UnityMetaVertexPosition(v.positionOS.xyz, v.uv1, v.uv2);
                o.uv = TRANSFORM_TEX(v.uv0, _BaseMap);
                return o;
            }

            half4 fragMeta(VaryingsMeta i) : SV_Target
            {
                MetaInput metaInput = (MetaInput)0;
                metaInput.Albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                metaInput.Emission = 0;
                return UnityMetaFragment(metaInput);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Simple Lit"
}
