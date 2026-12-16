Shader "AppleSquare/Pigment" {
 SubShader {
  Tags { "RenderType"="Opaque" }
  Pass {
   Cull Off ZTest LEqual ZWrite On
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct Input { float4 vertex : POSITION; float3 normal:NORMAL; float4 ink:COLOR; float4 paint:TEXCOORD0; float2 code:TEXCOORD1; };
   struct Raster { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float3 color:TEXCOORD1; nointerpolation float4 tag:TEXCOORD2; float depth:TEXCOORD3; nointerpolation float softness:TEXCOORD4; };
   struct Layers { float4 paint:SV_TARGET0; float4 guide:SV_TARGET1; };
   float _Found[101];
   float _Playing, _Wave;
   float3 _Source;
   Raster vert(Input i) {
    Raster o;
    o.pos=UnityObjectToClipPos(i.vertex);
    o.depth=-UnityObjectToViewPos(i.vertex).z;
    o.softness=round((1-i.ink.a)*10);
    o.normal=i.normal*float3(1,1,-1);
    float t=max(_Found[(int)(i.code.x+0.5)],smoothstep(-2,1,_Wave-distance(i.vertex.xyz,_Source)));
    o.color=_Playing>0?lerp(i.ink.rgb,i.paint.rgb,t):pow(max(0,i.paint.rgb),1.0/2.2);
    o.tag=float4(frac(i.code.y*float3(1,15.731,45.751)),_Playing>0?i.code.x/255:1);
    return o;
   }
   Layers frag(Raster i) {
    Layers o;
    o.paint=float4(i.color,i.tag.a);
    o.guide=float4(.31+.285*normalize(i.normal)+.34*i.tag.rgb,i.depth);
    o.guide.r+=i.softness*2;
    return o;
   }
   ENDCG
  }
 }
}
