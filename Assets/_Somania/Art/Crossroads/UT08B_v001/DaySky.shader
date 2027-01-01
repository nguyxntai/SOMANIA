Shader "SOMANIA/Daylight/Dreamborne sky" {
 SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "RenderPipeline"="UniversalPipeline" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex Vert
 #pragma fragment Frag
 #include "DreamField.hlsl"
 struct V {float4 positionCS:SV_POSITION;float3 ray:TEXCOORD0;};
 V Vert(float4 v:POSITION){V o;o.positionCS=TransformObjectToHClip(v.xyz);o.ray=v.xyz;return o;}
 TEXTURE2D(_DALegacy);SAMPLER(sampler_DALegacy);
 float4 Bank(float3 ray, int layer,float mu){
    float3 eye=GetCameraPositionWS();
    // Curvature bounds the horizon. The terrain projection shares the flat region facing the sun.
    float h=max(0,_DAAltitude[layer]-eye.y);
    float e=max(ray.y,.001);
    float e2=sqrt(e*e+.030*(1-smoothstep(.03,.53,e)));
    float2 world=eye.xz+ray.xz*(h/e2);
    float2 uv=Foot(world,layer);
    float lod=(2.-_DAForm.w)*.68+max(0.,-log2(max(.01,e))*.94-1.4);
    float d=Body(uv,layer,lod);
    if(layer==2){
        float feather=Vapour(uv*float2(1.3,2.5)+_DASky.zw*.032,lod).b;
        return float4(lerp(float3(.70,.79,1.),float3(1.08,1.02,.93),mu),.38*smoothstep(.34,.89,d+.25*(feather-.48)));
    }
    float edge=layer==0?.061:.102;
    float filling=smoothstep(.44-edge,.47+edge,d);
    if(filling<.002)return 0;
    float2 lightStep=_DASun.xz*(layer==0?.046:.031);
    if(layer==1)lightStep=Turn(lightStep);
    float sunward=Vapour(uv+lightStep,lod+1.4)[layer]+_DAForm.z;
    float lit=saturate(.54+(d-sunward)*1.32);
    float crest=smoothstep(.45,.96,d);
    if(_DAForm.w>1.5){
        float wrap=Vapour(uv+lightStep*.32,lod+.52)[layer]+_DAForm.z;
        lit=saturate(lit+.80*(d-wrap));
    }
    float thickness=smoothstep(.29,.71,d);
    float bounce=.035+.185*lit+.068*crest;
    float3 undertone=lerp(_DAShade.rgb,float3(.725,.805,1.0),bounce);
    float3 pearl=lerp(float3(1.13,1.124,1.14),float3(1.40,1.221,1.061),mu*mu);
    float3 c=lerp(undertone,pearl,smoothstep(.43,1.,lit)*.70+.15*crest);
    c+=_DASolar.rgb*(1-thickness)*(.048+pow(mu,9)*.9);
    return float4(c,filling*(layer==0?.972:.847));
 }
 half4 Frag(V f):SV_Target{
    float3 ray=normalize(f.ray);
    float mu=saturate(dot(ray,_DASun.xyz));
    float3 air=SkyAir(ray);
    float3 c=air;
    if(_DASky.x>.5){
        float angle=length(ray-_DASun.xyz);
        float solar=1-smoothstep(.89*_DAForm.x,_DAForm.x,angle);
        c+=_DASolar.rgb*(3.1*solar+_DAForm.y*(2.18*exp2(-angle*20.5)+.84*exp2(-angle*4.8)));
    }
    else{
        float2 latlong=float2(.5-atan2(ray.z,ray.x)*.159154943,.5+asin(clamp(ray.y,-1.,1.))*.318309886);
        c=SAMPLE_TEXTURE2D_LOD(_DALegacy,sampler_DALegacy,latlong,0).rgb;
    }
    if(_DASky.y>.5 && ray.y>.018){
        float4 veils=Bank(ray,2,mu);
        float4 mid=Bank(ray,1,mu);
        float4 low=Bank(ray,0,mu);
        float farness=smoothstep(.018,.194,ray.y);
        float3 layers=lerp(c,veils.rgb,veils.a);
        layers=lerp(layers,mid.rgb,mid.a);
        layers=lerp(layers,low.rgb,low.a);
        c=lerp(c,layers,farness);
    }
    float grain=frac(52.982*frac(dot(f.positionCS.xy,float2(.06711056,.00583715))))-.5;
    return half4(c+grain*.0035,1);
 }
 ENDHLSL
 }
 }
}