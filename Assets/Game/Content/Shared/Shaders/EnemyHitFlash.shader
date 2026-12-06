Shader "RecycleKnight/EnemyHitFlash"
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
        _Flash ("Flash strength", Range(0,1)) = 1
        _EdgeColor ("Hit edge", Color) = (0.65,0.07,0.09,1)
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
            #pragma vertex SpriteVert
            #pragma fragment HitFrag
            #pragma target 2.0
            #pragma multi_compile_instancing
            #pragma multi_compile _ PIXELSNAP_ON
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"
            float4 _MainTex_TexelSize;
            fixed4 _EdgeColor;
            float _Flash;
            fixed4 HitFrag(v2f input) : SV_Target
            {
                fixed4 tex = SampleSpriteTexture(input.texcoord);
                float2 stepUV = _MainTex_TexelSize.xy * 2;
                float nearAlpha = max(SampleSpriteTexture(input.texcoord + float2(stepUV.x,0)).a,
                                      SampleSpriteTexture(input.texcoord - float2(stepUV.x,0)).a);
                nearAlpha = max(nearAlpha, SampleSpriteTexture(input.texcoord + float2(0,stepUV.y)).a);
                nearAlpha = max(nearAlpha, SampleSpriteTexture(input.texcoord - float2(0,stepUV.y)).a);
                float edge = saturate(nearAlpha - tex.a) * _EdgeColor.a;
                float strength = saturate(_Flash) * input.color.a;
                float3 inside = lerp(tex.rgb, float3(1,1,1), .9);
                float alpha = saturate(tex.a + edge) * strength;
                return fixed4((inside * tex.a + _EdgeColor.rgb * edge) * strength, alpha);
            }
            ENDCG
        }
    }
}
