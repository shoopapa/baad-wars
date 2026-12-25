// GoofyFade for falling snow: the graphics chip places the flakes instead of the processor. See GoofyPaint.shader for how it reaches players.
Shader "Baad/SnowFade" {
 Properties { _Color("Color",Color)=(1,1,1,0.95) }
 SubShader { Tags{"Queue"="Transparent" "RenderType"="Transparent"} ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass { CGPROGRAM
  #pragma vertex v
  #pragma fragment f
  #pragma multi_compile_instancing
  #pragma instancing_options procedural:vertInstancingSetup
  #include "UnityCG.cginc"
  #include "UnityStandardParticleInstancing.cginc"
  fixed4 _Color; struct a{float4 vertex:POSITION; float3 normal:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID}; struct o{float4 p:SV_POSITION; float3 n:TEXCOORD0;};
  o v(a i){o r; UNITY_SETUP_INSTANCE_ID(i); r.p=UnityObjectToClipPos(i.vertex); r.n=UnityObjectToWorldNormal(i.normal); return r;}
  fixed4 f(o i):SV_Target{ float d=0.8+0.2*i.n.y; return fixed4(_Color.rgb*d,_Color.a);} ENDCG } } }
