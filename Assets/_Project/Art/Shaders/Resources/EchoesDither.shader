// Style E dither sprite shader (spec Section 7.3). Draws pure white through a screen-space pattern that is
// anchored to reference pixels (1280x720 = 1 px; integer multiples above that). The sprite texture's alpha is
// only a shape mask; its color is ignored. Vertex color (SpriteRenderer.color) multiplies, so alpha = opacity.
// The C# mirror of the pattern math is Echoes.Style.DitherPattern; keep both in sync.
//
// _Mode: 0 Solid, 1 Checker2, 2 Checker4, 3 Dots6, 4 Dots9, 5 Stripes (see DitherMode.cs).
// No keywords on purpose: one variant, nothing for the WebGL build to strip.
Shader "Echoes/Dither"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite (alpha = shape)", 2D) = "white" {}
        _Mode ("Mode (0 solid, 1 chk2, 2 chk4, 3 dots6, 4 dots9, 5 stripes)", Float) = 0
        _PatternOffset ("Pattern offset (reference px, xy)", Vector) = (0, 0, 0, 0)
        _TopEdge ("Solid top edge (reference px)", Float) = 0

        // Kept so SpriteRenderer/legacy fallbacks find the properties they expect.
        [HideInInspector] _Color ("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1, 1, 1, 1)
        [HideInInspector] _AlphaTex ("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    TEXTURE2D(_MainTex);
    SAMPLER(sampler_MainTex);

    CBUFFER_START(UnityPerMaterial)
        float _Mode;
        float4 _PatternOffset;
        float _TopEdge;
    CBUFFER_END

    struct Attributes
    {
        float3 positionOS : POSITION;
        float4 color : COLOR;
        float2 uv : TEXCOORD0;
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float4 color : COLOR;
        float2 uv : TEXCOORD0;
        float4 positionNDC : TEXCOORD1;
    };

    Varyings DitherVert(Attributes v)
    {
        Varyings o;
        VertexPositionInputs pos = GetVertexPositionInputs(v.positionOS);
        o.positionCS = pos.positionCS;
        o.positionNDC = pos.positionNDC; // handles the render-target y flip (_ProjectionParams.x)
        o.color = v.color;
        o.uv = v.uv;
        return o;
    }

    // Floor-mod that is safe against approximate GPU division: p and m are whole numbers.
    float WrapMod(float p, float m)
    {
        return p - m * floor((p + 0.5) / m);
    }

    float Checker(float2 p, float cell)
    {
        float2 c = floor((p + 0.5) / cell);
        return WrapMod(c.x + c.y, 2.0) < 0.5 ? 1.0 : 0.0;
    }

    // One size x size dot per period x period tile, centered like CSS radial-gradient dots.
    float Dots(float2 p, float period, float size)
    {
        float start = floor((period - size) * 0.5);
        float2 q = float2(WrapMod(p.x, period), WrapMod(p.y, period));
        return all(q >= start) && all(q < start + size) ? 1.0 : 0.0;
    }

    half4 DitherFrag(Varyings i) : SV_Target
    {
        float shape = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a;

        // Reference pixel coordinates (bottom-up). Scale = largest integer that fits 1280x720.
        float scale = max(1.0, floor(min(_ScaledScreenParams.x / 1280.0, _ScaledScreenParams.y / 720.0)));
        float2 screenPx = (i.positionNDC.xy / i.positionNDC.w) * _ScaledScreenParams.xy;
        float2 p = floor(screenPx / scale) + round(_PatternOffset.xy);

        float lit;
        if (_Mode < 0.5)      lit = 1.0;
        else if (_Mode < 1.5) lit = Checker(p, 1.0);
        else if (_Mode < 2.5) lit = Checker(p, 2.0);
        else if (_Mode < 3.5) lit = Dots(p, 6.0, 2.0);
        else if (_Mode < 4.5) lit = Dots(p, 9.0, 2.0);
        else                  lit = WrapMod(p.x + p.y, 12.0) < 4.0 ? 1.0 : 0.0;

        // Solid band along the top of the sprite rect (needs uv.y = 1 at the top: Simple draw mode,
        // full-rect sprite such as StyleSprites.Square). Distance measured in reference pixels.
        if (_TopEdge > 0.0)
        {
            float perPx = max(fwidth(i.uv.y), 1e-6);
            float fromTop = (1.0 - i.uv.y) / perPx / scale;
            if (fromTop < _TopEdge) lit = 1.0;
        }

        half4 c = i.color;
        c.a *= shape * lit;
        return c;
    }
    ENDHLSL

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        // Same pass layout as URP's Sprite-Unlit-Default: the 2D renderer uses Universal2D,
        // a forward renderer (if ever used) picks UniversalForward.
        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DitherVert
            #pragma fragment DitherFrag
            ENDHLSL
        }

        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DitherVert
            #pragma fragment DitherFrag
            ENDHLSL
        }
    }
}
