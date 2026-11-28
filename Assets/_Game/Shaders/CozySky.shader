// The game's sky: a soft gradient from a warm horizon to a blue top, a glow round the sun, and painted-looking
// clouds that drift slowly, lit warm on the side facing the sun and lilac-grey in their shade. The same shader
// does the night (dark colours, moonlit cloud edges, a few stars).
Shader "SniperGame/Cozy Sky"
{
    Properties
    {
        [Header(Sky)]
        _ZenithColor ("Top of the sky", Color) = (0.42, 0.60, 0.82, 1)
        _HorizonColor ("Horizon", Color) = (0.98, 0.86, 0.70, 1)
        _GroundColor ("Below the horizon", Color) = (0.62, 0.56, 0.50, 1)
        _SunGlowColor ("Glow round the sun", Color) = (1.0, 0.72, 0.42, 1)
        _SunGlow ("Glow strength", Range(0, 2)) = 0.8
        _SunRadius ("Sun disc radius (degrees; the real sun is 0.27)", Range(0.05, 2)) = 0.35
        _HorizonSharpness ("Horizon band width (smaller = wider)", Range(0.5, 8)) = 2.5

        [Header(Clouds)]
        _CloudLit ("Cloud, sunny side", Color) = (1.0, 0.93, 0.82, 1)
        _CloudShade ("Cloud, shady side", Color) = (0.74, 0.70, 0.78, 1)
        _CloudCover ("Cover (0 clear, 1 overcast)", Range(0, 1)) = 0.45
        _CloudSoftness ("Edge softness", Range(0.01, 0.4)) = 0.12
        _CloudScale ("Cloud size (bigger = smaller clouds)", Float) = 1.1
        _CloudSpeed ("Drift speed", Float) = 0.004
        _CloudOpacity ("Opacity", Range(0, 1)) = 0.95

        [Header(Night)]
        _Stars ("Stars", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor, _HorizonColor, _GroundColor, _SunGlowColor, _CloudLit, _CloudShade;
                float _SunGlow, _SunRadius, _HorizonSharpness, _CloudCover, _CloudSoftness, _CloudScale, _CloudSpeed, _CloudOpacity, _Stars;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y);
            }

            // Billowy clouds: a few octaves, the big shapes doing most of the work
            float Fbm(float2 p)
            {
                float v = 0.0, a = 0.55;
                for (int i = 0; i < 5; i++) { v += a * Noise(p); p = p * 2.03 + float2(17.1, 9.3); a *= 0.5; }
                return v;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float3 sunDir = normalize(_MainLightPosition.xyz);
                half3 sunColor = saturate(_MainLightColor.rgb / max(max(_MainLightColor.r, _MainLightColor.g), 0.001));

                // The sky: horizon colour low down, blue overhead, the ground colour below
                float up = saturate(d.y);
                half3 sky = lerp(_HorizonColor.rgb, _ZenithColor.rgb, pow(up, 1.0 / _HorizonSharpness) * smoothstep(0.0, 0.35, up) + up * 0.25);
                float toSun = saturate(dot(d, sunDir));
                sky += _SunGlowColor.rgb * _SunGlow * pow(toSun, 6.0) * (1.0 - up * 0.6);
                sky += _SunGlowColor.rgb * 0.25 * _SunGlow * pow(toSun, 2.0) * (1.0 - up);
                // A sun-sized disc (it used to be several times too big, filling the scope), with a soft edge
                float disc = smoothstep(cos(radians(_SunRadius * 1.6)), cos(radians(_SunRadius)), toSun);
                sky = lerp(sky, half3(1.0, 0.97, 0.90) * sunColor * 1.6, disc);

                // Stars at night, only high up
                if (_Stars > 0.0)
                {
                    float2 sp = d.xz / max(d.y, 0.05) * 60.0;
                    float star = step(0.995, Hash(floor(sp))) * smoothstep(0.08, 0.4, d.y);
                    sky += star * _Stars * 0.8;
                }

                // Clouds on a dome: the view ray meets a high flat layer; near the horizon they flatten and thin out
                if (d.y > 0.0)
                {
                    float2 uv = d.xz / (d.y + 0.12) * _CloudScale;
                    float2 drift = float2(1.0, 0.35) * _Time.y * _CloudSpeed;
                    // Big round shapes from the low octaves, with puffy bumps on them (cumulus, not wisps)
                    float base = Fbm(uv * 0.55 + drift);
                    float n = base * 0.7 + Fbm(uv * 1.6 + drift * 1.3) * 0.3;
                    float threshold = 1.0 - _CloudCover;
                    float cloud = smoothstep(threshold, threshold + _CloudSoftness, n);
                    // Light: thick middles sit in shade, thin edges catch the light, the sun's side most of all
                    float2 towardsSun = normalize(sunDir.xz + 1e-4) * 0.08;
                    float sunSide = saturate((n - (Fbm((uv + towardsSun) * 0.55 + drift) * 0.7 + Fbm((uv + towardsSun) * 1.6 + drift * 1.3) * 0.3)) * 8.0 + 0.5);
                    float thin = 1.0 - saturate((n - threshold) / 0.22);
                    float lit = saturate(sunSide * 0.65 + thin * 0.55);
                    half3 cloudColor = lerp(_CloudShade.rgb, _CloudLit.rgb * lerp(half3(1, 1, 1), sunColor, 0.5), lit);
                    // Warm rims where the sun shines through the edges
                    cloudColor += _SunGlowColor.rgb * pow(toSun, 4.0) * (1.0 - cloud) * 0.6;
                    float fade = smoothstep(0.0, 0.18, d.y);
                    sky = lerp(sky, cloudColor, cloud * fade * _CloudOpacity);
                }

                // Below the horizon: a soft blend into the ground colour (mostly hidden by the land and haze)
                sky = lerp(sky, _GroundColor.rgb, smoothstep(0.0, -0.08, d.y));
                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
