Shader "RecycleKnight/OcclusionSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [MaterialToggle] PixelSnap ("Pixel snap", Float) = 0
        [HideInInspector] _RendererColor ("Renderer color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable external alpha", Float) = 0
        _OcclusionAmount ("Fade activation", Range(0,1)) = 0
        _OcclusionBottom ("Base opacity", Range(0,1)) = .8
        _OcclusionTop ("Top opacity", Range(0,1)) = .2
        _OcclusionMinY ("World bottom", Float) = 0
        _OcclusionMaxY ("World top", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="True" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            CGPROGRAM
            #pragma vertex FadeVert
            #pragma fragment FadeFrag
            #pragma target 2.0
            #pragma multi_compile_instancing
            #pragma multi_compile _ PIXELSNAP_ON
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"
            float _OcclusionAmount,_OcclusionBottom,_OcclusionTop,_OcclusionMinY,_OcclusionMaxY;
            struct FadeOutput { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 colour:COLOR; float worldY:TEXCOORD1; };
            FadeOutput FadeVert(appdata_t input)
            {
                v2f basic=SpriteVert(input);FadeOutput output;
                output.vertex=basic.vertex;output.uv=basic.texcoord;output.colour=basic.color;
                output.worldY=mul(unity_ObjectToWorld,UnityFlipSprite(input.vertex,_Flip)).y;
                return output;
            }
            fixed4 FadeFrag(FadeOutput input):SV_Target
            {
                fixed4 colour=SampleSpriteTexture(input.uv)*input.colour;
                float height=saturate((input.worldY-_OcclusionMinY)/max(.01,_OcclusionMaxY-_OcclusionMinY));
                float opacity=lerp(_OcclusionBottom,_OcclusionTop,smoothstep(0,1,height));
                colour.a*=lerp(1,opacity,_OcclusionAmount);colour.rgb*=colour.a;return colour;
            }
            ENDCG
        }
    }
}
