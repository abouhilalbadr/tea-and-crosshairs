// Draws a rounded rectangle, pill or circle for the menus (see RoundedRect.cs). The edge is worked
// out per pixel from the shape's own size, so it stays perfectly sharp at any resolution or zoom,
// like TextMeshPro text. Supports the usual UI masking and clipping.
Shader "SniperGame/UI/Rounded"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv0 : TEXCOORD0; // position from the shape's centre, in canvas units
                float2 uv1 : TEXCOORD1; // half width, half height
                float2 uv2 : TEXCOORD2; // corner radius, edge softness
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 local : TEXCOORD0;
                float2 halfSize : TEXCOORD1;
                float2 shape : TEXCOORD2;
                float4 world : TEXCOORD3;
            };

            float4 _ClipRect;

            v2f vert(appdata v)
            {
                v2f o;
                o.world = v.vertex;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.local = v.uv0;
                o.halfSize = v.uv1;
                o.shape = v.uv2;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Signed distance to the rounded rectangle's edge: negative inside
                float radius = min(i.shape.x, min(i.halfSize.x, i.halfSize.y));
                float2 q = abs(i.local) - i.halfSize + radius;
                float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - radius;

                // One screen pixel of smoothing on the edge (plus any softness, for shadows)
                float pixel = max(fwidth(d), 1e-4);
                float alpha = 1.0 - smoothstep(-0.5 * pixel, 0.5 * pixel + i.shape.y, d);

                fixed4 c = i.color;
                c.a *= alpha;
                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.world.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(c.a - 0.001);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
