// Stylised pond water for URP: see-through, gently rippling, with sun glints and a lighter, foamy rim.
// The mesh's vertex colour red says how far a point is from the bank (0 at the edge, 1 in the middle).
Shader "SniperGame/Stylized Water"
{
    Properties
    {
        _ShallowColor ("Shallow colour (near the bank)", Color) = (0.36, 0.63, 0.68, 0.6)
        _DeepColor ("Deep colour (the middle)", Color) = (0.14, 0.36, 0.52, 0.88)
        _FoamColor ("Foam colour", Color) = (0.96, 0.97, 0.94, 1)
        _FoamWidth ("Foam width (0-1 of the edge fade)", Range(0, 0.5)) = 0.12
        _RippleScale ("Ripple size (bigger = smaller ripples)", Float) = 0.35
        _RippleSpeed ("Ripple speed", Float) = 0.6
        _RippleStrength ("Ripple strength", Range(0, 1)) = 0.35
        _WaveHeight ("Wave height (m)", Float) = 0.03
        _Glint ("Sun glint", Range(0, 2)) = 0.9
        _Fresnel ("Sky reflection (turn down at night)", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Water"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor, _DeepColor, _FoamColor;
                float _FoamWidth, _RippleScale, _RippleSpeed, _RippleStrength, _WaveHeight, _Glint, _Fresnel;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float edge : TEXCOORD1;
                float fog : TEXCOORD2;
            };

            // A few crossing sine waves: cheap, soft ripples that drift slowly
            float Ripples(float2 p, float t)
            {
                float r = sin(p.x * 1.7 + t * 1.3) + sin(p.y * 2.1 - t * 1.1);
                r += 0.5 * sin((p.x + p.y) * 3.3 + t * 2.0) + 0.5 * sin((p.x - p.y) * 2.7 - t * 1.7);
                return r / 3.0;
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                float t = _Time.y * _RippleSpeed;
                ws.y += Ripples(ws.xz * _RippleScale * 0.5, t) * _WaveHeight * v.color.r; // still at the bank
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.edge = v.color.r;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _RippleSpeed;
                float2 p = i.positionWS.xz * _RippleScale;
                // A bumped normal from the ripples' slope
                float e = 0.05;
                float h = Ripples(p, t);
                float hx = Ripples(p + float2(e, 0), t) - h;
                float hz = Ripples(p + float2(0, e), t) - h;
                float3 n = normalize(float3(-hx / e * _RippleStrength * 0.2, 1, -hz / e * _RippleStrength * 0.2));

                float3 view = normalize(GetWorldSpaceViewDir(i.positionWS));
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float fresnel = pow(1.0 - saturate(dot(n, view)), 3.0);
                float3 halfDir = normalize(sun.direction + view);
                float glint = pow(saturate(dot(n, halfDir)), 180.0) * _Glint * sun.shadowAttenuation;

                half4 water = lerp(_ShallowColor, _DeepColor, smoothstep(0.0, 1.0, i.edge));
                // The water keeps its own blue whatever the sun's colour; the sun only adds glints
                float3 col = water.rgb * (0.75 + 0.25 * saturate(dot(n, sun.direction)));
                col += fresnel * 0.3 * _Fresnel * float3(0.70, 0.85, 1.0) + glint * sun.color;
                // Foam: a soft, broken band along the bank
                float foam = (1.0 - smoothstep(0.0, _FoamWidth, i.edge)) * smoothstep(-0.2, 0.6, h + 0.3);
                col = lerp(col, _FoamColor.rgb, foam * 0.8);
                float alpha = saturate(water.a + fresnel * 0.3 * _Fresnel + foam * 0.5);
                col = MixFog(col, i.fog);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
