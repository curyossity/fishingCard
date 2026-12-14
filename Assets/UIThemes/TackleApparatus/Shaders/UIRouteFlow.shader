// The lit bubble trail of the link to the chosen Navigate node, with light drifting along it toward that node: bright bands
// travel from the current position (_From) to the chosen node (_To), both in the sprite's own units, over a dimmer base, so the
// bubbles seem to stream down the route the player is about to take. The clock (_Clock, seconds) is set by script from the
// unscaled clock. Otherwise it behaves like UI/Default (masking, clipping, vertex colour).
Shader "Deepwater/UI Route Flow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _From ("Start (sprite units)", Vector) = (0,0,0,0)
        _To ("End (sprite units)", Vector) = (0,1,0,0)
        _Size ("Sprite size (units)", Vector) = (1,1,0,0)
        _Clock ("Clock (seconds)", Float) = 0
        _Speed ("Bands per second", Float) = 1.2
        _Bands ("Bands along the route", Float) = 3
        _Base ("Brightness between bands", Range(0, 1)) = .55
        _Peak ("Brightness on a band", Range(1, 3)) = 1.6
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanBeAtlased"="True" }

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
            #pragma target 2.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT

            struct appdata_t { float4 vertex : POSITION; float4 color : COLOR; float2 texcoord : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 texcoord : TEXCOORD0; float4 worldPosition : TEXCOORD1; };

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _ClipRect, _From, _To, _Size;
            float _Clock, _Speed, _Bands, _Base, _Peak;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.texcoord) * i.color;
                // How far along the route (0 at the start, 1 at the chosen node) this point lies, in the sprite's own units.
                float2 p = i.texcoord * _Size.xy;
                float2 d = _To.xy - _From.xy;
                float along = dot(p - _From.xy, d) / max(dot(d, d), 1e-4);
                // Narrow bright bands moving toward the chosen node.
                float wave = frac(along * _Bands - _Clock * _Speed);
                float band = pow(saturate(1 - abs(wave - .5) * 2), 6);
                float light = lerp(_Base, _Peak, band);
                c.rgb *= light;
                c.a *= saturate(light);
                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
