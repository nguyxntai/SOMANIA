Shader "SOMANIA/Crossroads/UT09 Scenic Stream"
{
    Properties
    {
        _ShallowColor ("Shallow Teal", Color) = (0.095, 0.305, 0.365, 1)
        _MidColor ("Mid River Teal", Color) = (0.068, 0.235, 0.315, 1)
        _DeepColor ("Deep Slate Blue", Color) = (0.042, 0.135, 0.215, 1)
        _FoamColor ("Foam Color", Color) = (0.86, 0.94, 0.97, 1)
        _SkyReflectColor ("Sky Reflection Tint", Color) = (0.58, 0.72, 0.90, 1)
        _DepthRange ("Optical Depth Max (m)", Float) = 2.2
        _FoamDepth ("Shoreline Foam Depth (m)", Float) = 0.18
        _FlowSpeed ("Flow Speed", Float) = 0.65
        _WaveScale ("Wave Scale", Float) = 0.28
        _SpecPower ("Specular Power", Float) = 128.0
        _SpecStrength ("Specular Strength", Float) = 0.62
        _AlphaMax ("Max Deep Opacity", Range(0.5, 1.0)) = 0.93
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "ScenicStreamForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _MidColor;
                half4 _DeepColor;
                half4 _FoamColor;
                half4 _SkyReflectColor;
                float _DepthRange;
                float _FoamDepth;
                float _FlowSpeed;
                float _WaveScale;
                float _SpecPower;
                float _SpecStrength;
                float _AlphaMax;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                float fogFactor : TEXCOORD3;
            };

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
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.uv = v.uv;
                o.screenPos = ComputeScreenPos(p.positionCS);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 Frag(Varyings f) : SV_Target
            {
                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(f.positionWS);
                float2 screenUV = f.screenPos.xy / max(f.screenPos.w, 1e-5);
                float rawSceneDepth = SampleSceneDepth(screenUV);

                float depthDiff;
                if (unity_OrthoParams.w > 0.5)
                {
                    #if UNITY_REVERSED_Z
                        float sceneZ = lerp(_ProjectionParams.z, _ProjectionParams.y, rawSceneDepth);
                        float surfZ  = lerp(_ProjectionParams.z, _ProjectionParams.y, f.positionCS.z);
                    #else
                        float sceneZ = lerp(_ProjectionParams.y, _ProjectionParams.z, rawSceneDepth);
                        float surfZ  = lerp(_ProjectionParams.y, _ProjectionParams.z, f.positionCS.z);
                    #endif
                    depthDiff = max(0.0, sceneZ - surfZ);
                }
                else
                {
                    float sceneEye = LinearEyeDepth(rawSceneDepth, _ZBufferParams);
                    float surfEye  = LinearEyeDepth(f.positionCS.z, _ZBufferParams);
                    depthDiff = max(0.0, sceneEye - surfEye);
                }

                float viewCos = max(0.25, abs(viewDirWS.y));
                float waterDepth = depthDiff * viewCos;

                // Dual scrolling procedural value-noise layers along river flow UV
                float t = _Time.y * _FlowSpeed;
                float2 flowUV1 = float2(f.uv.x * 18.0 * _WaveScale + f.positionWS.x * 0.04, f.uv.y * _WaveScale - t);
                float2 flowUV2 = float2(f.uv.x * 29.0 * _WaveScale - f.positionWS.z * 0.05, f.uv.y * _WaveScale * 1.65 - t * 0.7);
                float n1 = ValueNoise(flowUV1);
                float n2 = ValueNoise(flowUV2);

                // Perturbed stylized normal via finite differences
                float eps = 0.08;
                float nx = (ValueNoise(flowUV1 + float2(eps, 0.0)) - n1) + (ValueNoise(flowUV2 + float2(eps, 0.0)) - n2) * 0.6;
                float nz = (ValueNoise(flowUV1 + float2(0.0, eps)) - n1) + (ValueNoise(flowUV2 + float2(0.0, eps)) - n2) * 0.6;
                float3 normalWS = normalize(float3(nx * 2.2, 1.0, nz * 2.2));

                // Calm 3-stop optical depth ramp + subtle shoreline contact darkening (eliminates neon rock halo!)
                float shallowT = saturate(waterDepth / 0.85);
                float deepT = saturate((waterDepth - 0.85) / max(0.2, _DepthRange - 0.85));
                half3 waterCol = lerp(_ShallowColor.rgb, _MidColor.rgb, shallowT);
                waterCol = lerp(waterCol, _DeepColor.rgb, deepT);
                float contactAO = lerp(0.76, 1.0, smoothstep(0.0, 0.55, waterDepth));
                waterCol *= contactAO;

                // Very subtle caustic shimmer in shallows
                float caustic = saturate(smoothstep(0.62, 0.88, n1 * n2 * 2.15)) * (1.0 - smoothstep(0.6, 2.2, waterDepth)) * 0.08;
                waterCol = lerp(waterCol, _ShallowColor.rgb * 1.12, caustic);

                // Subtle mid-stream current shimmer streaks
                float streakNoise = ValueNoise(float2(f.uv.x * 16.0, f.uv.y * 0.14 - t * 1.15));
                float centerMask = sin(saturate(f.uv.x) * 3.14159265);
                float streakMask = smoothstep(0.73, 0.91, streakNoise) * centerMask * 0.16;

                // Razor-crisp delicate lacy shoreline & rock-collar foam
                float foamBreak = ValueNoise(float2(f.positionWS.x * 1.1, f.positionWS.z * 1.1 - t * 0.70));
                float foamEdge = smoothstep(_FoamDepth, 0.0, waterDepth + (n1 - 0.5) * 0.12) * smoothstep(0.24, 0.72, foamBreak);
                float foamInner = smoothstep(_FoamDepth * 0.36, 0.0, waterDepth + (n2 - 0.5) * 0.05);
                float foamMask = saturate(max(foamEdge * 0.58, foamInner * 0.72) + streakMask);

                // Main directional light soft diffuse + crisp sun glints + Fresnel sky reflection
                Light mainLight = GetMainLight();
                float ndl = saturate(dot(normalWS, mainLight.direction) * 0.5 + 0.5);
                float3 litWater = waterCol * lerp(half3(0.68, 0.78, 0.88), mainLight.color * 0.90 + half3(0.20, 0.22, 0.25), ndl);

                float3 H = normalize(mainLight.direction + viewDirWS);
                float spec = pow(max(0.0, dot(normalWS, H)), _SpecPower) * _SpecStrength;
                litWater += mainLight.color * spec;

                float fresnel = pow(1.0 - saturate(dot(normalWS, viewDirWS)), 2.8) * 0.46;
                litWater = lerp(litWater, _SkyReflectColor.rgb, fresnel);

                half3 finalRGB = lerp(litWater, _FoamColor.rgb, foamMask);

                float edgeAlpha = smoothstep(0.0, 0.08, waterDepth);
                float finalAlpha = saturate(max(edgeAlpha * _AlphaMax, foamMask * 0.82));

                finalRGB = MixFog(finalRGB, f.fogFactor);
                return half4(finalRGB, finalAlpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
