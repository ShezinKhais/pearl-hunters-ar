// Pearl Hunters: the open Gulf, light enough for Quest 3.
//   Shape:   four Gerstner swells move the vertices (true rolling waves with sharpened crests), fading out with
//            distance so the far sea stays calm and alias-free.
//   Detail:  two ripple normal maps drifting across each other at different scales, in world space (no tiling
//            grid visible), plus a slow large-scale variation that breaks up repetition.
//   Colour:  deep blue-green looking down, the sky's colour at grazing angles (Fresnel), a lighter, greener
//            body where the wave is thin at the crest, sun glitter from the main light, and whitecaps on crests.
// Opaque, single pass, fog, single-pass stereo instancing. Waves are in world space so the sea mesh can be any
// subdivided grid (ProcMesh.SeaGrid). Mesh bounds are padded for the displacement.
Shader "PearlHunters/GulfWater"
{
    Properties
    {
        _DeepColor ("Deep Colour", Color) = (0.05, 0.27, 0.33, 1)
        _ShallowColor ("Crest / Body Colour", Color) = (0.17, 0.52, 0.52, 1)
        _SkyColor ("Sky Reflection (horizon)", Color) = (0.93, 0.80, 0.62, 1)
        _SkyZenith ("Sky Reflection (overhead)", Color) = (0.48, 0.66, 0.80, 1)
        _FoamColor ("Foam", Color) = (0.95, 0.95, 0.92, 1)
        [NoScaleOffset] _RippleMap ("Ripple Normal Map", 2D) = "bump" {}
        _RippleScale ("Ripple Strength", Range(0, 2)) = 0.7
        _RippleTiling ("Ripple Size (metres per tile)", Float) = 7
        _Smoothness ("Glitter Sharpness", Range(16, 2048)) = 600
        _SunStrength ("Sun Glitter", Range(0, 8)) = 3
        _WaveA ("Wave A (dir xy, steepness, wavelength)", Vector) = (0.3, -1, 0.05, 18)
        _WaveB ("Wave B", Vector) = (-0.6, -0.8, 0.045, 11)
        _WaveC ("Wave C", Vector) = (0.8, -0.5, 0.035, 7)
        _WaveD ("Wave D", Vector) = (-0.2, -0.9, 0.025, 4.5)
        _WaveScale ("Wave Height Scale", Range(0, 2)) = 1
        _WaveFade ("Calm Beyond (metres)", Float) = 90
        _FoamAmount ("Whitecaps", Range(0, 1)) = 0.12
        _ShoreZ ("Waterline (object-space z)", Float) = -1000
        _ShoreCalm ("Flat water out from the waterline (m)", Float) = 4
        _ShoreFade ("Waves build over (m)", Float) = 10
        _ShoreFoam ("Shore foam width (m)", Float) = 1.4
        _SunDir ("Direction to the Sun", Vector) = (0.3, 0.22, 0.9, 0)
        _SunColor ("Sun Colour", Color) = (1, 0.85, 0.62, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_RippleMap); SAMPLER(sampler_RippleMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor, _ShallowColor, _SkyColor, _SkyZenith, _FoamColor;
                float _RippleScale, _RippleTiling, _Smoothness, _SunStrength;
                float4 _WaveA, _WaveB, _WaveC, _WaveD;
                float _WaveScale, _WaveFade, _FoamAmount;
                float4 _SunDir; half4 _SunColor;
                float _ShoreZ, _ShoreCalm, _ShoreFade, _ShoreFoam;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float crest : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                float shoreDist : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // One Gerstner wave: moves the point in a circle (sharp crests, broad troughs); adds its tangent and
            // binormal contributions so the normal comes out exact.
            float3 Gerstner(float4 wave, float2 p, float t, float fade, inout float3 tangent, inout float3 binormal)
            {
                float steep = wave.z * fade * _WaveScale;
                float k = 2.0 * PI / wave.w;
                float c = sqrt(9.8 / k);
                float2 d = normalize(wave.xy);
                float f = k * (dot(d, p) - c * t);
                float a = steep / k;
                float s, co; sincos(f, s, co);
                tangent += float3(-d.x * d.x * steep * s, d.x * steep * co, -d.x * d.y * steep * s);
                binormal += float3(-d.x * d.y * steep * s, d.y * steep * co, -d.y * d.y * steep * s);
                return float3(d.x * a * co, a * s, d.y * a * co);
            }

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 wp = TransformObjectToWorld(v.positionOS.xyz);
                float dist = distance(wp.xz, GetCameraPositionWS().xz);
                float fade = saturate(1.0 - dist / max(_WaveFade, 1.0));
                fade = fade * fade * (3.0 - 2.0 * fade);
                // near the beach the swell dies away to flat, lapping water, so it never washes through the sand
                float shoreDist = v.positionOS.z - _ShoreZ;
                float shore = saturate((shoreDist - _ShoreCalm) / max(_ShoreFade, 0.1));
                fade *= shore * shore * (3.0 - 2.0 * shore);
                o.shoreDist = shoreDist;
                float t = _Time.y;
                float3 tangent = float3(1, 0, 0), binormal = float3(0, 0, 1);
                float3 disp = 0;
                disp += Gerstner(_WaveA, wp.xz, t, fade, tangent, binormal);
                disp += Gerstner(_WaveB, wp.xz, t, fade, tangent, binormal);
                disp += Gerstner(_WaveC, wp.xz, t, fade, tangent, binormal);
                disp += Gerstner(_WaveD, wp.xz, t, fade, tangent, binormal);
                wp += disp;
                o.positionWS = wp;
                o.normalWS = normalize(cross(binormal, tangent));
                // crest: how high and how pinched this point is (pinched = the tangent frame squeezed together)
                float amp = (_WaveA.z / (2 * PI / _WaveA.w) + _WaveB.z / (2 * PI / _WaveB.w)) * _WaveScale + 1e-3;
                o.crest = saturate(disp.y / amp) * fade;
                o.positionCS = TransformWorldToHClip(wp);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half3 Ripple(float2 uv)
            {
                return UnpackNormalScale(SAMPLE_TEXTURE2D(_RippleMap, sampler_RippleMap, uv), _RippleScale);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float2 p = i.positionWS.xz / max(_RippleTiling, 0.1);
                // two ripple layers at different sizes, crossing; a third very large, slow one breaks up repeats
                half3 r1 = Ripple(p + float2(0.021, 0.013) * t);
                half3 r2 = Ripple(p * 0.57 + float2(-0.013, 0.019) * t + 0.37);
                half3 r3 = Ripple(p * 0.11 + float2(0.004, -0.003) * t);
                half3 rn = normalize(half3(r1.xy + r2.xy * 0.8 + r3.xy * 0.6, 1));
                float3 n = normalize(i.normalWS);
                // perturb the wave normal by the ripples (in the wave's tangent plane, z of the map = up)
                float3 nWS = normalize(n + float3(rn.x, 0, rn.y));

                float3 viewDir = normalize(GetCameraPositionWS() - i.positionWS);
                float ndv = saturate(dot(nWS, viewDir));
                float fresnel = 0.02 + 0.98 * pow(1.0 - ndv, 5.0);

                // the sky it reflects: warm haze at the horizon, bluer overhead
                float3 refl = reflect(-viewDir, nWS);
                half3 sky = lerp(_SkyColor.rgb, _SkyZenith.rgb, saturate(refl.y * 1.6));

                // body colour: deeper looking straight down, lighter and greener through thin crests
                half3 body = lerp(_DeepColor.rgb, _ShallowColor.rgb, saturate(i.crest * 0.9 + (1 - ndv) * 0.25));

                // the outside world has its own low sun (not the room's light), so it comes from the material
                float3 sunDir = normalize(_SunDir.xyz);
                body *= 0.6 + 0.4 * saturate(dot(n, sunDir) * 2.0);
                body += _ShallowColor.rgb * 0.12 * saturate(SampleSH(nWS));
                half3 col = lerp(body, sky, fresnel);

                // sun glitter: a sharp highlight off every ripple facing the sun
                float3 h = normalize(sunDir + viewDir);
                float spec = pow(saturate(dot(nWS, h)), _Smoothness) * _SunStrength;
                spec += pow(saturate(dot(nWS, h)), _Smoothness * 0.08) * 0.08 * _SunStrength;
                col += _SunColor.rgb * spec;

                // whitecaps on the highest crests, broken up by the ripple pattern
                float foamMask = saturate((i.crest - (1.0 - _FoamAmount)) / max(_FoamAmount, 1e-3));
                float breakup = saturate(r1.x * 2.5 + r2.y * 2.0 + 0.35);
                col = lerp(col, _FoamColor.rgb * (0.7 + 0.3 * saturate(dot(n, sunDir) * 2.0)), foamMask * breakup * 0.85);

                // a lapping line of foam where the water meets the sand, washing in and out
                float wash = _ShoreFoam * (0.65 + 0.35 * sin(t * 0.9 + i.positionWS.x * 0.35));
                float band = saturate(1.0 - (i.shoreDist + 0.2) / max(wash, 0.05)) * step(-0.5, i.shoreDist);
                float lace = saturate(r1.x * 3.0 + r2.y * 2.5 + 0.55);
                col = lerp(col, _FoamColor.rgb * 0.9, band * lace * 0.7);
                // the shallows are lighter and greener over the sand
                col = lerp(col, col * 0.6 + _ShallowColor.rgb * 0.55, saturate(1.0 - i.shoreDist / 10.0) * 0.6 * (1.0 - fresnel));

                col = MixFog(col, i.fogFactor);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
