Shader "Hidden/AppleSquare/Etching" {
 Properties {
  _MainTex ("Pigment", 2D) = "white" {}
  _Guide ("Contour", 2D) = "black" {}
 }
 SubShader { Pass {
   Cull Off ZWrite Off ZTest Always
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #pragma target 3.5
   #include "UnityCG.cginc"
   sampler2D _MainTex, _Guide;
   float4 _Step;
   float _Span, _Light;
   float delta(float2 coord, float4 a) {
    float4 b=tex2D(_Guide,coord);
    b.r-=floor(b.r*.5)*2;
    float3 d=abs(a.rgb-b.rgb);
    return max(smoothstep(.041,.296,dot(d,float3(.39,.42,.19))),smoothstep(max(.071,_Span*4),max(.38,_Span*14),abs(a.a-b.a)));
   }
   float4 frag(v2f_img i):SV_Target {
    float2 u=i.uv;
    float2 x=float2(_Step.x,0), y=float2(0,_Step.y);
    float4 a=tex2D(_Guide,u);
    float softness=floor(a.r*.5);
    a.r-=softness*2;
    float edge=max(max(delta(u+x,a),delta(u-x,a)),max(delta(u+y,a),delta(u-y,a)));
    float dist=max(max(abs(a.a-tex2D(_Guide,u+2*x).a),abs(a.a-tex2D(_Guide,u-2*x).a)),max(abs(a.a-tex2D(_Guide,u+2*y).a),abs(a.a-tex2D(_Guide,u-2*y).a)));
    edge=max(edge,.85*smoothstep(1.7,3.8,dist));
    float3 color=pow(max(0,tex2D(_MainTex,u).rgb),1.0/2.2);
    color=lerp(color,color*float3(1.05,.935,.89)+float3(.025,.013,.046),_Light*saturate(9*(max(color.r,max(color.g,color.b))-min(color.r,min(color.g,color.b)))));
    float3 ink=float3(.093,.066,.059);
    return a.a<1?float4(ink,edge*.94):float4(lerp(color,ink,edge*(.965-.092*softness)),1);
   }
   ENDCG
 } }
}
