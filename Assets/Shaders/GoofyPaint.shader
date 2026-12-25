// Goofy.shader, but the colour (and glow, in alpha) is painted on the model, so everything can share one material.
// Reaches players inside the update: after a change here run Baad Wars > Pack shaders, which rewrites Scripts/ShaderPack.cs.
Shader "Baad/GoofyPaint" {
 SubShader { Tags{"RenderType"="Opaque"}
  CGPROGRAM
  #pragma surface surf Toon fullforwardshadows addshadow nofog nolightmap nodynlightmap nodirlightmap nometa exclude_path:deferred exclude_path:prepass
  #pragma target 3.0
  struct Input { float4 color : COLOR; };
  half4 LightingToon(SurfaceOutput s, half3 l, half atten){ half d=dot(s.Normal,l)*0.5+0.5; d=floor(d*5)/5; half4 c; c.rgb=s.Albedo*_LightColor0.rgb*d*lerp(0.55,1,atten); c.a=1; return c; }
  void surf(Input i, inout SurfaceOutput o){ o.Albedo=i.color.rgb; o.Emission=i.color.rgb*i.color.a; }
  ENDCG }
}
