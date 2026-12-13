// LAC VIET - stylized ground for URP 17 / Unity 6 (T-090).
// Same soft-toon lighting as LacViet/StylizedLit, plus world-space texturing so flat ground stops looking flat:
//  * Default mode (arena ground): grass, dirt patches (macro noise), worn earth paths (path mask over a world rect)
//    and rock on slopes, with large-scale brightness variation that hides tiling.
//  * _PALETTE_MODE (Hạ Long terrain): keeps the per-face palette colour from _BaseMap and only adds detail
//    (grass blades / rock cracks / sand grain picked by the palette colour and slope) and macro variation.
// Mobile budget: 4-6 texture samples per pixel, no triplanar on flat ground. SRP Batcher compatible.
Shader "LacViet/StylizedGround"
{
    Properties
    {
        [MainTexture] _BaseMap ("Palette (palette mode)", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        [Toggle(_PALETTE_MODE)] _PaletteMode ("Palette Mode (terrain mesh with palette UVs)", Float) = 0
        _GrassTex ("Grass", 2D) = "white" {}
        _DirtTex ("Dirt", 2D) = "white" {}
        _RockTex ("Rock", 2D) = "white" {}
        _PathTex ("Path", 2D) = "white" {}
        _DetailTex ("Detail (R grass, G rock, B sand, A macro)", 2D) = "gray" {}
        _PathMask ("Path Mask", 2D) = "black" {}
        _PathRect ("Path Rect (xMin, zMin, 1/sizeX, 1/sizeZ)", Vector) = (-40, -40, 0.0125, 0.0125)
        _TileSize ("Tile Size (m)", Float) = 5
        _MacroSize ("Macro Variation Size (m)", Float) = 55
        _MacroStrength ("Macro Variation Strength", Range(0, 0.5)) = 0.14
        _DirtAmount ("Dirt Patch Amount", Range(0, 1)) = 0.3
        _RockSlope ("Rock Slope (start, end) as 1 - normal.y", Vector) = (0.18, 0.32, 0, 0)
        _DetailStrength ("Detail Strength (palette mode)", Range(0, 1)) = 0.45
        _ShadowTint ("Shadow Tint", Color) = (0.62, 0.66, 0.86, 1)
        _RampThreshold ("Ramp Threshold", Range(-1, 1)) = 0.05
        _RampSmooth ("Ramp Smoothness", Range(0.001, 1)) = 0.2
        _LightWrap ("Light Wrap", Range(0, 1)) = 0.35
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
            float4 _GrassTex_ST;
            float4 _DirtTex_ST;
            float4 _RockTex_ST;
            float4 _PathTex_ST;
            float4 _DetailTex_ST;
            float4 _PathMask_ST;
            float4 _PathRect;
            float _TileSize;
            float _MacroSize;
            half _MacroStrength;
            half _DirtAmount;
            float4 _RockSlope;
            half _DetailStrength;
            half4 _ShadowTint;
            half _RampThreshold;
            half _RampSmooth;
            half _LightWrap;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local _PALETTE_MODE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);    SAMPLER(sampler_BaseMap);
            TEXTURE2D(_GrassTex);   SAMPLER(sampler_GrassTex);
            TEXTURE2D(_DirtTex);
            TEXTURE2D(_RockTex);
            TEXTURE2D(_PathTex);
            TEXTURE2D(_DetailTex);
            TEXTURE2D(_PathMask);   SAMPLER(sampler_PathMask);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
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
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionWS = positionWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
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

            // Two rotated/scaled samples of the same tile blended by macro noise: breaks visible repetition.
            half3 SampleAntiTile(TEXTURE2D_PARAM(tex, samp), float2 uv, half mixT)
            {
                half3 a = SAMPLE_TEXTURE2D(tex, samp, uv).rgb;
                float2 uv2 = float2(uv.y, -uv.x) * 0.61 + 0.37;
                half3 b = SAMPLE_TEXTURE2D(tex, samp, uv2).rgb;
                return lerp(a, b, mixT);
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                half3 n = normalize(i.normalWS);
                float2 wxz = i.positionWS.xz;
                float2 uv = wxz / max(_TileSize, 0.01);
                half4 macro = SAMPLE_TEXTURE2D(_DetailTex, sampler_GrassTex, wxz / max(_MacroSize, 0.01));
                half macroA = macro.a;
                half macroB = SAMPLE_TEXTURE2D(_DetailTex, sampler_GrassTex, wxz / max(_MacroSize * 0.43, 0.01) + 0.31).a;
                half slope = 1.0h - saturate(n.y);
                half rockW = smoothstep(_RockSlope.x, _RockSlope.y, slope);
                // steep faces: project the rock texture on the dominant vertical plane instead of stretching XZ
                float2 rockUV = (abs(n.x) > abs(n.z) ? i.positionWS.zy : i.positionWS.xy) / max(_TileSize, 0.01);
                rockUV = lerp(uv, rockUV, step(0.5h, slope));

                half3 albedo;
                #if defined(_PALETTE_MODE)
                    half3 pal = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                    half4 det = SAMPLE_TEXTURE2D(_DetailTex, sampler_GrassTex, uv);
                    half rockDet = SAMPLE_TEXTURE2D(_DetailTex, sampler_GrassTex, rockUV).g;
                    half green = saturate((pal.g - max(pal.r, pal.b)) * 8.0h);
                    half grey = 1.0h - saturate((max(pal.r, max(pal.g, pal.b)) - min(pal.r, min(pal.g, pal.b))) * 6.0h);
                    half rockish = saturate(max(rockW, grey * (1.0h - green)));
                    half d = lerp(det.b, det.r, green);       // sand grain vs grass blades
                    d = lerp(d, rockDet, rockish);             // limestone cracks
                    albedo = pal * (1.0h + (d - 0.5h) * 2.0h * _DetailStrength);
                #else
                    half3 grass = SampleAntiTile(TEXTURE2D_ARGS(_GrassTex, sampler_GrassTex), uv, macroB);
                    half3 dirt = SAMPLE_TEXTURE2D(_DirtTex, sampler_GrassTex, uv * 0.8).rgb;
                    half3 path = SAMPLE_TEXTURE2D(_PathTex, sampler_GrassTex, uv * 1.1).rgb;
                    half3 rock = SAMPLE_TEXTURE2D(_RockTex, sampler_GrassTex, rockUV).rgb;

                    half dirtW = smoothstep(1.0h - _DirtAmount - 0.06h, 1.0h - _DirtAmount + 0.06h, macroA * 0.7h + macroB * 0.3h);
                    float2 maskUV = (wxz - _PathRect.xy) * _PathRect.zw;
                    half inside = step(0.0, maskUV.x) * step(maskUV.x, 1.0) * step(0.0, maskUV.y) * step(maskUV.y, 1.0);
                    half mask = SAMPLE_TEXTURE2D(_PathMask, sampler_PathMask, maskUV).r * inside;
                    // ragged path edge from the sand detail
                    half pathW = smoothstep(0.35h, 0.6h, mask + (SAMPLE_TEXTURE2D(_DetailTex, sampler_GrassTex, uv * 2.0).b - 0.5h) * 0.35h);

                    albedo = lerp(grass, dirt, dirtW * 0.85h);
                    albedo = lerp(albedo, lerp(dirt, path, 0.7h), saturate(pathW));
                    albedo = lerp(albedo, rock, rockW);
                    albedo *= _BaseColor.rgb;
                #endif
                // large soft light/dark patches so wide areas never read as one flat colour
                albedo *= 1.0h + (macroA - 0.5h) * 2.0h * _MacroStrength;

                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half shadow = smoothstep(0.2h, 0.8h, mainLight.shadowAttenuation);
                half lit = ToonRamp(dot(n, mainLight.direction)) * shadow * mainLight.distanceAttenuation;
                half3 ambient = SampleSH(n);
                half3 color = albedo * (ambient * _ShadowTint.rgb + mainLight.color * lit);

                #if defined(_ADDITIONAL_LIGHTS)
                    uint lightCount = GetAdditionalLightsCount();
                    for (uint li = 0u; li < lightCount; li++)
                    {
                        Light light = GetAdditionalLight(li, i.positionWS);
                        color += albedo * light.color * ToonRamp(dot(n, light.direction)) * light.distanceAttenuation * light.shadowAttenuation;
                    }
                #elif defined(_ADDITIONAL_LIGHTS_VERTEX)
                    color += albedo * i.vertexLight;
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

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; };

            V vertShadow(A v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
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
                return o;
            }

            half4 fragShadow(V i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vertDepth
            #pragma fragment fragDepth
            #pragma multi_compile_instancing

            struct A { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };

            V vertDepth(A v)
            {
                V o = (V)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                return o;
            }

            half fragDepth(V i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Simple Lit"
}
