Shader "SOMANIA/Daylight/Cloud transmittance" {
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" }
 Pass {
 Cull Off ZWrite Off ZTest Always
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex Vert
 #pragma fragment Frag
 #include "DreamField.hlsl"
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 V Vert(float4 pos:POSITION,float2 uv:TEXCOORD0){V o;o.pos=TransformObjectToHClip(pos.xyz);o.uv=uv;return o;}
 float Project(float2 p,int i) {
    float2 uv=Foot(p+SunSlope()*_DAAltitude[i],i);
    float d=Body(uv,i,3.26+i*.24);
    if(_DAForm.w>1.5){
        float2 v=float2(.011,.007);
        float side=(Vapour(uv+v,3.6)[i]+Vapour(uv-v,3.6)[i])*.5+_DAForm.z;
        d=lerp(d,side,.48);
    }
    return smoothstep(.216,.667,d);
 }
 half4 Frag(V i):SV_Target{
    float2 p=_DADomain.xy+(i.uv-.5)*_DADomain.w;
    float lo=Project(p,0),mid=Project(p,1);
    return (1-(1-lo*.97)*(1-mid*.57)).xxxx;
 }
 ENDHLSL
 }
 }
}