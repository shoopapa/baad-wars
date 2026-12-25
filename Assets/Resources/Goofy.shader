Shader "Baad/Goofy" {
 Properties { _Color("Color",Color)=(1,1,1,1) _Emit("Emit",Float)=0 }
 SubShader { Tags{"RenderType"="Opaque"}
  CGPROGRAM
  #pragma surface surf Toon fullforwardshadows addshadow
  #pragma target 3.0
  fixed4 _Color; float _Emit;
  struct Input { float3 worldPos; };
  half4 LightingToon(SurfaceOutput s, half3 l, half atten){ half d=dot(s.Normal,l)*0.5+0.5; d=floor(d*5)/5; half4 c; c.rgb=s.Albedo*_LightColor0.rgb*d*lerp(0.55,1,atten); c.a=1; return c; }
  void surf(Input i, inout SurfaceOutput o){
   o.Albedo=_Color.rgb; o.Emission=_Color.rgb*_Emit; }
  ENDCG }
 FallBack "Diffuse" }
