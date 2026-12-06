Shader "RecycleKnight/EquipmentOverlay"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite",2D)="white"{}
        _Color ("Tint",Color)=(1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor",Color)=(1,1,1,1)
        [HideInInspector] _Flip ("Flip",Vector)=(1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha",2D)="white"{}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha",Float)=0
        _BodyTex ("Body",2D)="white"{}
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="True"}
        Cull Off Lighting Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            Tags {"LightMode"="Universal2D"}
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"
            sampler2D _BodyTex;
            float4x4 _BodyWorldToLocal;
            float4 _BodyRect,_BodyPivot,_BodySize,_BodyFlip;
            float _BodyPPU,_ClipSilhouette;
            struct output {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;float3 world:TEXCOORD1;};
            output vert(appdata_t v)
            {
                v2f basic=SpriteVert(v);output o;o.vertex=basic.vertex;o.uv=basic.texcoord;o.color=basic.color;
                o.world=mul(unity_ObjectToWorld,UnityFlipSprite(v.vertex,_Flip)).xyz;return o;
            }
            fixed4 frag(output i):SV_Target
            {
                fixed4 sprite=SampleSpriteTexture(i.uv);clip(sprite.a-.75);
                float2 local=mul(_BodyWorldToLocal,float4(i.world,1)).xy*_BodyFlip.xy;
                float2 pixel=local*_BodyPPU+_BodyPivot.xy;
                float2 uv=(pixel+_BodyRect.xy)/_BodySize.xy;
                fixed4 body=0;
                if(pixel.x>=0&&pixel.y>=0&&pixel.x<_BodyRect.z&&pixel.y<_BodyRect.w)body=tex2D(_BodyTex,uv);
                bool skin=body.a>.5&&body.r>.49&&body.g>.215&&body.g<.843&&body.b<.57&&body.r>body.g*1.14;
                if(skin)discard;
                if(_ClipSilhouette>.5&&body.a<.5)discard;
                fixed4 c=sprite*i.color;c.rgb*=c.a;return c;
            }
            ENDCG
        }
    }
}
