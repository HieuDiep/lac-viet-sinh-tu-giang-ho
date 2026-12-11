// LAC VIET - stylized jade-bay water for URP 17 / Unity 6. Mobile-first, no textures needed.
// Depth tint (shallow -> deep), shoreline foam, analytic sine waves (vertex + normal),
// sun specular, fresnel to sky reflection, main-light shadows, fog.
// Requires "Depth Texture" enabled on the URP asset or on the camera (the showcase builder sets the camera).
Shader "LacViet/StylizedWater"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.20, 0.66, 0.62, 0.75)
        _DeepColor ("Deep Color", Color) = (0.04, 0.30, 0.36, 0.96)
        _DepthMaxDistance ("Depth for Deep Color (m)", Float) = 6
        _FoamColor ("Foam Color", Color) = (0.93, 0.97, 0.95, 1)
        _FoamDistance ("Shore Foam Distance (m)", Float) = 0.8
        _FoamNoiseScale ("Foam Noise Scale", Float) = 2.5
        _WaveAmplitude ("Wave Amplitude (m)", Range(0, 1)) = 0.12
        _WaveLength ("Wave Length (m)", Float) = 9
        _WaveSpeed ("Wave Speed", Float) = 1.1
        _NormalStrength ("Ripple Normal Strength", Range(0, 2)) = 0.6
        _Smoothness ("Smoothness", Range(0, 1)) = 0.9
        _SpecularStrength ("Sun Glint Strength", Range(0, 4)) = 1.4
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 4
        _ReflectionStrength ("Sky Reflection Strength", Range(0, 1)) = 0.45
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" }
        LOD 200

        Pass
        {
            Name "WaterForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                float _DepthMaxDistance;
                half4 _FoamColor;
                float _FoamDistance;
                float _FoamNoiseScale;
                float _WaveAmplitude;
                float _WaveLength;
                float _WaveSpeed;
                half _NormalStrength;
                half _Smoothness;
                half _SpecularStrength;
                half _FresnelPower;
                half _ReflectionStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                half fogFactor : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Three directional sines. Returns height; outputs d(height)/dx, d(height)/dz.
            float WaveHeight(float2 xz, float t, out float2 grad)
            {
                float k = 6.2831853 / max(_WaveLength, 0.1);
                float2 d0 = float2(0.8, 0.6);
                float2 d1 = float2(-0.5, 0.86);
                float2 d2 = float2(0.2, -0.98);
                float p0 = dot(d0, xz) * k + t;
                float p1 = dot(d1, xz) * k * 1.7 + t * 1.3;
                float p2 = dot(d2, xz) * k * 2.9 + t * 1.9;
                float h = sin(p0) + 0.5 * sin(p1) + 0.25 * sin(p2);
                grad = k * (d0 * cos(p0) + 0.5 * 1.7 * d1 * cos(p1) + 0.25 * 2.9 * d2 * cos(p2));
                return h;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float2 grad;
                positionWS.y += WaveHeight(positionWS.xz, _Time.y * _WaveSpeed, grad) * _WaveAmplitude;
                o.positionWS = positionWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.screenPos = ComputeScreenPos(o.positionCS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                // --- water depth below the surface
                float2 screenUV = i.screenPos.xy / i.screenPos.w;
                float sceneEye = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                float surfaceEye = i.screenPos.w;
                float depth = max(sceneEye - surfaceEye, 0.0);

                half depth01 = saturate(depth / max(_DepthMaxDistance, 0.01));
                half4 water = lerp(_ShallowColor, _DeepColor, depth01);

                // --- normal from analytic waves + fine ripples
                float t = _Time.y * _WaveSpeed;
                float2 grad;
                WaveHeight(i.positionWS.xz, t, grad);
                grad *= _WaveAmplitude;
                float2 rippleUV = i.positionWS.xz * 0.9;
                float r0 = ValueNoise(rippleUV + float2(t * 0.35, t * 0.2));
                float r1 = ValueNoise(rippleUV * 1.9 - float2(t * 0.25, t * 0.4));
                grad += (float2(r0, r1) - 0.5) * _NormalStrength;
                half3 n = normalize(half3(-grad.x, 1.0, -grad.y));

                half3 viewDir = SafeNormalize(GetWorldSpaceViewDir(i.positionWS));
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half shadow = lerp(0.55h, 1.0h, mainLight.shadowAttenuation);

                // --- lighting: soft diffuse, sun glint, fresnel sky reflection
                half ndl = saturate(dot(n, mainLight.direction) * 0.5h + 0.5h);
                half3 color = water.rgb * (SampleSH(n) * 0.6h + mainLight.color * ndl * 0.6h * shadow);

                half3 h = SafeNormalize(mainLight.direction + viewDir);
                half specPower = exp2(10.0h * _Smoothness + 1.0h);
                half spec = pow(saturate(dot(n, h)), specPower) * _SpecularStrength * shadow;
                color += mainLight.color * spec;

                half fresnel = pow(1.0h - saturate(dot(n, viewDir)), _FresnelPower);
                half3 reflection = GlossyEnvironmentReflection(reflect(-viewDir, n), 1.0h - _Smoothness, 1.0h);
                color = lerp(color, reflection, fresnel * _ReflectionStrength);

                // --- shoreline foam: broken band where the water is shallow
                float foamNoise = ValueNoise(i.positionWS.xz * _FoamNoiseScale + t * 0.3);
                half foamMask = 1.0h - saturate(depth / max(_FoamDistance, 0.01));
                half foam = step(0.45h, foamMask * (0.6h + 0.8h * foamNoise));
                color = lerp(color, _FoamColor.rgb * (0.7h + 0.3h * shadow), foam * _FoamColor.a);

                half alpha = saturate(max(water.a, foam) + fresnel * 0.2h + spec);
                color = MixFog(color, i.fogFactor);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
