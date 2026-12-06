Shader "RecycleKnight/OcclusionMesh"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _OcclusionAmount ("Fade activation", Range(0,1)) = 0
        _OcclusionBottom ("Base opacity", Range(0,1)) = .8
        _OcclusionTop ("Top opacity", Range(0,1)) = .2
        _OcclusionMinY ("World bottom", Float) = 0
        _OcclusionMaxY ("World top", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            CGPROGRAM
            #pragma vertex FadeVert
            #pragma fragment FadeFrag
            #pragma target 2.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;float4 _MainTex_ST;fixed4 _Color;
            float _OcclusionAmount,_OcclusionBottom,_OcclusionTop,_OcclusionMinY,_OcclusionMaxY;
            struct Vertex {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 colour:COLOR;};
            struct Fragment {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 colour:COLOR;float worldY:TEXCOORD1;};
            Fragment FadeVert(Vertex input)
            {
                Fragment output;output.vertex=UnityObjectToClipPos(input.vertex);
                output.uv=TRANSFORM_TEX(input.uv,_MainTex);output.colour=input.colour*_Color;
                output.worldY=mul(unity_ObjectToWorld,input.vertex).y;return output;
            }
            fixed4 FadeFrag(Fragment input):SV_Target
            {
                fixed4 colour=tex2D(_MainTex,input.uv)*input.colour;
                float height=saturate((input.worldY-_OcclusionMinY)/max(.01,_OcclusionMaxY-_OcclusionMinY));
                float opacity=lerp(_OcclusionBottom,_OcclusionTop,smoothstep(0,1,height));
                colour.a*=lerp(1,opacity,_OcclusionAmount);colour.rgb*=colour.a;return colour;
            }
            ENDCG
        }
    }
}
