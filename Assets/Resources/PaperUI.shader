Shader "Hidden/AppleSquare/PaperUI" {
 Properties { _MainTex("Artwork",2D)="white"{} }
 SubShader { Pass {
    Cull Off ZTest Always ZWrite Off
    Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
    CGPROGRAM
    #include "UnityCG.cginc"
    #pragma vertex vert
    #pragma fragment frag
    struct Vertex{float4 pos:POSITION;float2 uv:TEXCOORD0;float4 tint:COLOR;};
    struct Point{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 tint:COLOR;};
    Point vert(Vertex v){Point p;p.pos=UnityObjectToClipPos(v.pos);p.uv=v.uv;p.tint=v.tint;return p;}
    sampler2D _MainTex;
    float4 _Panel;
    float _Mode;
    float4 frag(Point p):SV_Target{
        if(_Mode>2.5){
            float4 icon=tex2D(_MainTex,p.uv);
            // Knock out the neutral atlas paper so the etched symbols sit on the parchment.
            float a=smoothstep(.011,.082,distance(icon.rgb,_Mode>3.5?float3(1,1,1):float3(.9804,.9608,.9216)));
            return float4(icon.rgb,icon.a*a);
        }
        if(_Mode>1.5){
            float2 q=abs((p.uv-.5)*_Panel.xy)-_Panel.xy*.5+_Panel.z;
            float d=length(max(q,0))+min(0,max(q.x,q.y))-_Panel.z;
            float a=saturate(.5-d);
            if(_Panel.w>0)a*=saturate(.5+d+_Panel.w);
            return float4(p.tint.rgb,p.tint.a*a);
        }
        float4 t=tex2D(_MainTex,p.uv);
        return p.tint*(_Mode>.5?float4(1,1,1,t.a):t);
    }
    ENDCG
 } }
}
