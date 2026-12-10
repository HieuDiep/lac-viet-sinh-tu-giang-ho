// LAC VIET - cheap gradient skybox: zenith / horizon / ground colours, sun disc + halo,
// and a soft procedural cloud band. One pass, no textures; mobile and WebGL friendly.
// The sun follows the scene's main directional light (falls back to _SunDirection).
Shader "LacViet/GradientSky"
{
    Properties
    {
        _ZenithColor ("Zenith Color", Color) = (0.36, 0.62, 0.84, 1)
        _HorizonColor ("Horizon Color", Color) = (0.95, 0.86, 0.71, 1)
        _GroundColor ("Ground Color", Color) = (0.55, 0.62, 0.58, 1)
        _HorizonSharpness ("Horizon Falloff", Range(0.1, 4)) = 0.55
        _SunColor ("Sun Color", Color) = (1, 0.9, 0.7, 1)
        _SunSize ("Sun Size", Range(10, 2000)) = 380
        _SunHalo ("Sun Halo Strength", Range(0, 2)) = 0.35
        [Toggle] _UseMainLight ("Sun Follows Main Light", Float) = 1
        _SunDirection ("Sun Direction (fallback)", Vector) = (-0.5, 0.35, -0.8, 0)
        _CloudColor ("Cloud Color", Color) = (1, 0.98, 0.94, 1)
        _CloudCover ("Cloud Cover", Range(0, 1)) = 0.45
        _CloudScale ("Cloud Scale", Float) = 3
        _CloudSpeed ("Cloud Speed", Float) = 0.01
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _HorizonColor;
                half4 _GroundColor;
                half _HorizonSharpness;
                half4 _SunColor;
                half _SunSize;
                half _SunHalo;
                half _UseMainLight;
                float4 _SunDirection;
                half4 _CloudColor;
                half _CloudCover;
                float _CloudScale;
                float _CloudSpeed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            float Hash21(float2 p)
            {
                p = frac(p * float2(233.34, 851.73));
                p += dot(p, p + 23.45);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash21(i), Hash21(i + float2(1, 0)), u.x),
                            lerp(Hash21(i + float2(0, 1)), Hash21(i + float2(1, 1)), u.x), u.y);
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                half up = saturate(d.y);
                half down = saturate(-d.y);
                half3 sky = lerp(_HorizonColor.rgb, _ZenithColor.rgb, pow(up, _HorizonSharpness));
                sky = lerp(sky, _GroundColor.rgb, saturate(down * 6.0h));

                float3 sunDir = _UseMainLight > 0.5 ? _MainLightPosition.xyz : normalize(_SunDirection.xyz);
                half s = saturate(dot(d, sunDir));
                sky += _SunColor.rgb * (pow(s, _SunSize) * 3.0h + pow(s, 8.0h) * _SunHalo);

                // clouds projected on a virtual dome, fading towards the horizon
                if (d.y > 0.0)
                {
                    float2 cuv = d.xz / (d.y + 0.25) * _CloudScale + _Time.y * _CloudSpeed;
                    float c = Noise(cuv) * 0.6 + Noise(cuv * 2.7) * 0.3 + Noise(cuv * 6.1) * 0.1;
                    half cloud = smoothstep(1.0h - _CloudCover, 1.15h - _CloudCover * 0.6h, c) * saturate(d.y * 4.0h);
                    sky = lerp(sky, _CloudColor.rgb * (0.85h + 0.25h * s), cloud * 0.85h);
                }
                return half4(sky, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
