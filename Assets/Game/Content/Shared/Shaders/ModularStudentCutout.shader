Shader "RecycleKnight/ModularStudentCutout"
{
 Properties { [PerRendererData] _MainTex("Sprite",2D)="white"{} _Color("Tint",Color)=(1,1,1,1) _Cutoff("Remove generated edge haze",Range(0,1))=.86 _FingerOverlay("Finger layer",Float)=0 _GripMask("Grip UV ellipse",Vector)=(0,0,1,1) }
 SubShader
 {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="True" }
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
   struct Attributes {float4 positionOS:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   struct Varyings {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
   CBUFFER_START(UnityPerMaterial)
   float4 _Color;float _Cutoff;float _FingerOverlay;float4 _GripMask;
   CBUFFER_END
   Varyings vert(Attributes v){Varyings o;SetUpSpriteInstanceProperties();v.positionOS.xyz=UnityFlipSprite(v.positionOS.xyz,unity_SpriteProps.xy);o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.uv=v.uv;o.color=v.color*_Color;return o;}
   half4 frag(Varyings i):SV_Target
   {
    half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);clip(c.a-_Cutoff);
    if(_FingerOverlay>.5)
    {
     float2 p=(i.uv-_GripMask.xy)/max(_GripMask.zw,float2(.00001,.00001));
     clip(1-dot(p,p));clip(c.r-c.g*1.1);clip(c.g-c.b*1.1);
    }
    c.a=1;return c*i.color;
   }
   ENDHLSL
  }
 }
}
