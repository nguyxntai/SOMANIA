#ifndef SOMANIA_DAYLIGHT_FIELD
#define SOMANIA_DAYLIGHT_FIELD
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
TEXTURE2D(_DAVapour); SAMPLER(sampler_DAVapour);
float4 _DAZenith,_DAHorizon,_DASolar,_DAShade,_DAAir,_DASun;
float4 _DAAltitude,_DAScale,_DADomain,_DAForm,_DADriftA,_DADriftB,_DASky,_DAControls;
float4 _DAMountain,_DAValley,_DABridge,_DAGate,_DACliffs;
float2 SunSlope(){return _DASun.xz/max(.18,_DASun.y);}
float2 Turn(float2 p){return float2(.8*p.x-.6*p.y,.6*p.x+.8*p.y);}
float4 Vapour(float2 uv,float lod){return SAMPLE_TEXTURE2D_LOD(_DAVapour,sampler_DAVapour,uv,lod);}
float2 Foot(float2 world,int layer){
    float2 drift=layer==0?_DADriftA.xy:(layer==1?_DADriftA.zw:_DADriftB.xy);
    float2 uv=(world-drift)/max(1.,_DAScale[layer]);
    uv=layer==0?uv+float2(.32,.24):(layer==1?Turn(uv)+float2(.76,.61):Turn(Turn(uv))+float2(.4,.7));
    float2 twist=Vapour(uv*1.56+_DASky.zw*.038,2.2).ab-.5;
    return uv+twist*float2(.036,.028)+_DASky.zw*.002;
}
float Body(float2 uv,int layer,float lod){
    float4 body=Vapour(uv,lod);
    float d=layer==0?body.r:(layer==1?body.g:body.b);
    if(_DAForm.w>.5 && layer!=2)d+=.085*(Vapour(Turn(uv)*3.3+_DASky.wz*.056,lod+1.35).a-.5);
    return d+_DAForm.z;
}
float3 SkyAir(float3 ray){
    float mu=saturate(dot(ray,_DASun.xyz));
    float3 c=lerp(_DAHorizon.rgb,_DAZenith.rgb,1-exp2(-4.65*max(0.,ray.y)));
    c+=_DASolar.rgb*(.066+.21*pow(mu,7))*exp2(-16*abs(ray.y-.03));
    return c;
}
#endif