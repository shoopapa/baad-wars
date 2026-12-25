// Draws the interface exactly like Unity does, but in one go: plain boxes, and a kept picture of everything that isn't moving.
// Colours are already multiplied by their alpha. Reaches players inside the update, see GoofyPaint.shader.
Shader "Baad/UILayer" {
 Properties { _MainTex("Tex",2D)="white"{} }
 SubShader { Tags{"Queue"="Overlay"} Cull Off ZWrite Off ZTest Always Blend One OneMinusSrcAlpha
  Pass { CGPROGRAM
  #pragma vertex v
  #pragma fragment f
  #include "UnityCG.cginc"
  sampler2D _MainTex; struct a{float4 p:POSITION; float4 c:COLOR; float2 u:TEXCOORD0;}; struct o{float4 p:SV_POSITION; float4 c:COLOR; float2 u:TEXCOORD0;};
  o v(a i){o r; r.p=UnityObjectToClipPos(i.p); r.c=i.c; r.u=i.u; return r;}
  float4 f(o i):SV_Target{ return tex2D(_MainTex,i.u)*i.c;} ENDCG } } }
