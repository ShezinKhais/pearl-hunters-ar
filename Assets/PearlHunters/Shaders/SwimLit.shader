// Pearl Hunters: a light, Quest-friendly lit shader for sea life that bends the mesh as it swims.
//   Mode 1 (fish):   the body flexes side to side, more toward the tail (head at +Z, tail at -Z).
//   Mode 2 (wings):  a ray's disc ripples up and down from the centre out to the wing tips, front to back.
//   Mode 3 (fluke):  a dugong's tail beats up and down behind the hips.
//   Mode 4 (plant):  kelp and seagrass lean in the current, more toward the tips (+Y).
// Every copy gets its own phase from its world position, so a school or a meadow never moves in lockstep.
// Lighting: main light (wrapped diffuse + soft specular), ambient probes, fog; double sided for fins.
// Supports GPU instancing (RenderMeshInstanced), the SRP Batcher and single-pass stereo.
Shader "PearlHunters/SwimLit"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _Smoothness ("Smoothness", Range(0,1)) = 0.4
        _Sheen ("Silver Sheen", Range(0,1)) = 0
        [Enum(None,0,Fish,1,Wings,2,Fluke,3,Plant,4)] _SwayMode ("Sway Mode", Float) = 1
        _SwayAmp ("Sway Amplitude", Float) = 0.08
        _SwayFreq ("Sway Frequency", Float) = 2.5
        _SwayWave ("Sway Wave Number", Float) = 4
        _SwayPivot ("Sway Pivot (Z, or Y for plants)", Float) = 0.25
        _SwayLength ("Sway Length", Float) = 0.75
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Smoothness, _Sheen;
                float _SwayMode, _SwayAmp, _SwayFreq, _SwayWave, _SwayPivot, _SwayLength, _Cull;
            CBUFFER_END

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
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                half fog : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 Sway(float3 p, float phase)
            {
                float t = _Time.y * _SwayFreq + phase;
                if (_SwayMode < 0.5) return p;
                if (_SwayMode < 1.5)            // fish: side to side, stronger toward the tail
                {
                    float w = pow(saturate((_SwayPivot - p.z) / max(_SwayLength, 1e-3)), 1.6);
                    p.x += _SwayAmp * sin(t - p.z * _SwayWave) * (0.15 + w);
                }
                else if (_SwayMode < 2.5)       // ray wings: ripple from the centre to the tips, front to back
                {
                    float w = pow(saturate(abs(p.x) / max(_SwayLength, 1e-3)), 1.5);
                    p.y += _SwayAmp * sin(t + p.z * _SwayWave) * w;
                }
                else if (_SwayMode < 3.5)       // dugong fluke: up and down behind the hips
                {
                    float w = pow(saturate((_SwayPivot - p.z) / max(_SwayLength, 1e-3)), 2.0);
                    p.y += _SwayAmp * sin(t - p.z * _SwayWave) * w;
                }
                else                            // plants: lean with the current, more at the tips
                {
                    float w = pow(saturate((p.y - _SwayPivot) / max(_SwayLength, 1e-3)), 2.0);
                    p.x += _SwayAmp * sin(t) * w;
                    p.z += _SwayAmp * 0.6 * sin(t * 0.7 + 1.3) * w;
                }
                return p;
            }

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                // Each copy's own phase. Plants never move, so their position is a fine seed. Animals swim: seeding
                // from where they are made the phase change every frame, so tails and wings stuttered. They take a
                // seed that never changes instead: their slot in the instanced school, or their (fixed) size.
                float3 origin = TransformObjectToWorld(float3(0, 0, 0));
                float seed;
                if (_SwayMode > 3.5) seed = dot(origin, float3(12.9898, 78.233, 37.719));
                else
                {
                    float scale = length(float3(UNITY_MATRIX_M[0].x, UNITY_MATRIX_M[1].x, UNITY_MATRIX_M[2].x));
                    #if defined(UNITY_INSTANCING_ENABLED)
                        seed = unity_InstanceID * 7.31 + scale * 91.7;
                    #else
                        seed = scale * 91.7;
                    #endif
                }
                float phase = frac(sin(seed) * 43758.5453) * 6.2831;
                float3 p = Sway(v.positionOS.xyz, phase);
                o.positionWS = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                float3 n = normalize(i.normalWS) * (front ? 1 : -1);
                Light main = GetMainLight();
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                half ndl = dot(n, main.direction);
                half diffuse = saturate(ndl * 0.75 + 0.25);                       // wrapped: soft, no hard terminator
                float3 h = normalize(main.direction + v);
                half spec = pow(saturate(dot(n, h)), lerp(8, 96, _Smoothness)) * _Smoothness * 0.6;
                half rim = pow(1 - saturate(dot(n, v)), 3) * _Sheen;              // silvery fish catch the light at the edges
                half3 ambient = SampleSH(n);
                half3 c = albedo.rgb * (ambient + main.color * diffuse) + main.color * (spec + rim * 0.5);
                c = MixFog(c, i.fog);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Simple Lit"
}
