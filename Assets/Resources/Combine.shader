Shader "Hidden/Islands/Combine" {
    Properties { _MainTex("Page",2D)="black"{} }
    SubShader { Pass {
        Cull Off ZTest Always ZWrite Off
        CGPROGRAM
        #pragma vertex vert_img
        #pragma fragment frag
        #include "UnityCG.cginc"
        sampler2D _MainTex, _Island, _Paper, _Grain;
        float4 _Safe;
        float2 _Repeat;
        float _HasView;
        half4 frag(v2f_img i):SV_Target {
            float2 uv=(i.uv-_Safe.xy)*_Safe.zw;
            if(any(uv<0) || any(uv>1))return half4(.15,.23,.22,1);
            half4 page=tex2D(_MainTex,uv);
            if(_HasView<.5)return page;
            half3 paper=tex2D(_Paper,uv).rgb;
            half4 grain=tex2D(_Grain,uv*_Repeat);
            paper=lerp(paper,grain.rgb,grain.a);
            half4 world=tex2D(_Island,uv);
            half3 back=lerp(paper,world.rgb,world.a);
            return half4(page.rgb+back*(1-page.a),1);
        }
        ENDCG
    }}
}
