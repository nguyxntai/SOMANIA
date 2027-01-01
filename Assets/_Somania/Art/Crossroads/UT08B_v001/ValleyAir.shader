Shader "SOMANIA/Daylight/Valley air" {
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" }
 Pass {
 Name "Daylight"
 Blend One OneMinusSrcAlpha
 ColorMask RGB
 ZWrite Off Cull Off ZTest Always
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex Vert
 #pragma fragment Frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #include "DreamField.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
 TEXTURE2D(_DAProjection);SAMPLER(sampler_DAProjection);
 float4 Vert(uint id:SV_VertexID):SV_POSITION{return GetFullScreenTriangleVertexPosition(id);}
 // Integral approximation of a finite interval through a soft basin with anisotropic radii.
 float Basin(float3 o,float3 ray,float reach,float4 shape,float height,out float distance){
     float3 stretch=float3(1/shape.w,1/height,1/shape.w);
     float3 v=stretch*ray;
     float3 s=(o-shape.xyz)*stretch;
     float inv=rcp(max(1e-6,dot(v,v)));
     float center=-dot(v,s)*inv;
     float3 ortho=s+center*v;
     float weight=saturate(1.-dot(ortho,ortho));
     float radius=sqrt(weight*inv);
     float start=max(0,center-radius),end=min(reach,center+radius);
     distance=max(0,(start+end)*.5);
     return weight*weight*saturate((end-start)*.082)*smoothstep(2.,16.,distance);
 }
 float Fog(float3 o,float3 ray,float reach,float4 zone,float h){
     float t;float thickness=Basin(o,ray,reach,zone,h,t);
     float2 uv=(o.xz+ray.xz*t-_DADriftB.zw)*.0203;
     float w=Vapour(uv,1.95).a;
     if(_DAForm.w>.5)w=lerp(w,Vapour(uv*.52+_DASky.zw*.03,2.4).g,.45);
     return thickness*(.5+w*.96);
 }
 half4 Frag(float4 screen:SV_POSITION):SV_Target{
     float2 uv=screen.xy/_ScaledScreenParams.xy;
     float depth=SampleSceneDepth(uv);
     float3 eye=GetCameraPositionWS();
     float3 world=ComputeWorldSpacePosition(uv,depth,UNITY_MATRIX_I_VP);
     float3 delta=world-eye;
     float reach=max(.001,length(delta));
     float3 ray=delta/reach;
     float3 n=cross(ddy(world),ddx(world));
     n*=rsqrt(max(1e-15,dot(n,n)));
     n*=dot(n,ray)>0?-1:1;
     bool geometry=depth>1e-7;
     float occlusion=0;
     if(_DAControls.x>0 && geometry && reach<183){
         float2 plane=world.xz-SunSlope()*world.y;
         float2 field=(plane-_DADomain.xy)/_DADomain.w+.5;
         float2 bound=abs(field-.5);
         float envelope=1-smoothstep(.4,.495,max(bound.x,bound.y));
         float shape=SAMPLE_TEXTURE2D_LOD(_DAProjection,sampler_DAProjection,field,0).r;
         float sunlit=1;
         #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
            float4 sc=TransformWorldToShadowCoord(world+n*.024);
            float visibility=MainLightRealtimeShadow(sc);
            sunlit=lerp(visibility,1,GetMainLightShadowFade(world));
         #endif
         float facing=smoothstep(0,.68,dot(n,_DASun.xyz));
         occlusion=shape*_DAControls.x*sunlit*facing*envelope*(1-smoothstep(94,181,reach));
     }
     float haze=0;
     if(geometry && _DAControls.y>0){
         float back=smoothstep(32,165,reach);
         float ground=saturate(1-(world.y+eye.y)*.014);
         haze=_DAControls.y*back*(.42+.58*ground)*(1-smoothstep(260,375,reach));
     }
     float banks=0,sea=0;
     if(_DAControls.z>0 && ray.y<.34){
         banks=.25*Fog(eye,ray,reach,_DAMountain,3.3)+.28*Fog(eye,ray,reach,_DAValley,4.2);
         banks+=.74*Fog(eye,ray,reach,_DABridge,6.7)+.87*Fog(eye,ray,reach,_DAGate,8.)+.65*Fog(eye,ray,reach,_DACliffs,6.8);
         banks*=1-smoothstep(.14,.34,ray.y);
         if(ray.y<-.001){
             float t=clamp((eye.y-_DADomain.z)/max(.001,-ray.y),0,540);
             float2 p=(eye.xz+t*ray.xz-_DADriftB.zw)*.0074;
             float4 b=Vapour(p,1.1+smoothstep(42,142,t)*3);
             float pattern=.09+.78*smoothstep(.21,.77,b.g)+.24*b.a;
             if(_DAForm.w>0)pattern+=.28*Vapour(Turn(p)*.59+_DASky.zw*.023,2).r;
             sea=pattern*smoothstep(t-5,t+8,reach)*(1-smoothstep(90,220,t));
         }
     }
     float vapour=saturate((banks+sea)*_DAControls.z);
     float3 glow=lerp(_DAAir.rgb,_DAHorizon.rgb,.32+pow(saturate(dot(ray,_DASun.xyz)),4)*.45);
     float3 color=lerp(glow*haze,(glow+float3(.31,.28,.27)*saturate(sea))*1.07,vapour);
     return half4(color,1-(1-occlusion)*(1-haze)*(1-vapour));
 }
 ENDHLSL
 }
 }
}