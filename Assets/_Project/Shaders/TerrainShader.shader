Shader "Custom/URP_TerrainShader"
{
    Properties
    {
        _MainTex ("Terrain Texture", 2D) = "white" {}
        _FillColor ("Fill Color", Color) = (0.1, 0.05, 0.2, 1)
        _EdgeColor ("Edge Color", Color) = (0, 1, 1, 1)
        _GlowIntensity ("Glow Intensity", Float) = 1.5
        _PulseSpeed ("Pulse Speed", Float) = 3.0
        _PulseAmount ("Pulse Amount", Float) = 0.5
        _NoiseScale ("Noise Scale", Float) = 5.0
        _NoiseSpeed ("Noise Speed", Float) = 0.5
    }
    SubShader
    {
        Tags 
        { 
            "RenderType"="Transparent" 
            "RenderPipeline"="UniversalPipeline" 
            "Queue"="Transparent" 
        }
        LOD 100

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

        Pass
        {
            Name "Unlit"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float4 color        : COLOR;
                float2 uv           : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS   : SV_POSITION;
                float4 color        : COLOR;
                float2 uv           : TEXCOORD0;
                float3 positionWS   : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _FillColor;
                float4 _EdgeColor;
                float _GlowIntensity;
                float _PulseSpeed;
                float _PulseAmount;
                float _NoiseScale;
                float _NoiseSpeed;
            CBUFFER_END

            TEXTURE2D(_MainTex);
            // sampler_LinearRepeat is globally defined in URP Core.hlsl, do not re-declare.

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = vertexInput.positionCS;
                output.positionWS = vertexInput.positionWS;
                output.color = input.color;
                output.uv = input.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                return output;
            }

            // Pseudo-noise function
            float hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453123);
            }

            float noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                
                float a = hash(i);
                float b = hash(i + float2(1.0, 0.0));
                float c = hash(i + float2(0.0, 1.0));
                float d = hash(i + float2(1.0, 1.0));
                
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float borderFactor = input.color.a;

                // Soft alpha falloff based on original borderFactor
                float alpha = smoothstep(0.1, 0.9, borderFactor);

                // Constant-width smoothstep to eliminate pixelated aliasing of the edge border without fwidth artifacts
                borderFactor = smoothstep(0.48, 0.52, borderFactor);

                // Sample terrain texture using Repeat sampler
                float4 texCol = SAMPLE_TEXTURE2D(_MainTex, sampler_LinearRepeat, input.uv);

                // Slow sine wave for edge pulse
                float slowPulse = sin(_Time.y * _PulseSpeed) * 0.5 + 0.5;
                float glowMultiplier = _GlowIntensity * (1.0 + slowPulse * _PulseAmount);

                // Smooth edge gradient: quadratic falloff for soft edges
                float edgeGlow = pow(borderFactor, 2.2) * glowMultiplier;

                // Internal glow diffusion: soft bleed of neon color into the interior
                float innerGlow = borderFactor * 0.35 * (1.0 + slowPulse * 0.15);

                // Noise-based color variation (energy flow and noise distortion)
                float2 noiseUV = input.uv * _NoiseScale + float2(_Time.y * _NoiseSpeed, _Time.y * _NoiseSpeed * 0.4);
                float noiseVal = noise(noiseUV);
                float colorVar = noiseVal * 0.12;

                // Base fill color multiplied by the texture, with subtle noise variation inside
                float4 finalColor = _FillColor * texCol;
                finalColor.rgb += colorVar * _EdgeColor.rgb * (1.0 - borderFactor);

                // Blend to the edge color
                finalColor = lerp(finalColor, _EdgeColor, borderFactor);

                // Add the edge glow and the soft inner diffusion glow
                finalColor.rgb += _EdgeColor.rgb * (edgeGlow + innerGlow);

                return half4(finalColor.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
