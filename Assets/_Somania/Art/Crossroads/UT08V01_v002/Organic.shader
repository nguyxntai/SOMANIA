Shader "SOMANIA/SPVS/Organic Lab"
{
 Properties {
  _WindProfile("Wind family and anchoring",Vector)=(0,0,.69,1)
  _Kind("Bark 0, leaves 1, ground 2",Float)=1
  _Tint("Pigment",Color)=(1,1,1,1)
  _Sprays("Foliage",2D)="white"{}
  [Toggle(_SPRAY)] _Masked("Use sprays",Float)=0
  _Cutoff("Coverage",Range(0,1))=.39
 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Cull Off ZWrite On
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  CBUFFER_START(UnityPerMaterial)
  float4 _WindProfile, _Tint;
  float _Kind,_Masked,_Cutoff;
  CBUFFER_END
  TEXTURE2D(_Sprays);SAMPLER(sampler_Sprays);
  struct InMesh{float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR;float2 uv:TEXCOORD0;float2 aux1:TEXCOORD1;UNITY_VERTEX_INPUT_INSTANCE_ID};
  #include "../UT08A_v001/WindDeformation.hlsl"
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
  // Lab control, not a material variant. 0 = soft response, 1 = direct diffuse for comparison.
  float _SPVSFlatTest;
  struct VOut{float4 pos:SV_POSITION;float3 ws:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;half4 rgbFog:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO};
  VOut V(InMesh v){
   VOut o=(VOut)0;UNITY_SETUP_INSTANCE_ID(v);UNITY_TRANSFER_INSTANCE_ID(v,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
   o.ws=_Kind>1.5?TransformObjectToWorld(v.vertex.xyz):DreamPositionWS(v);
   o.pos=TransformWorldToHClip(o.ws);o.n=TransformObjectToWorldNormal(v.normal);
   o.uv=v.uv;o.rgbFog=half4(v.color.rgb*_Tint.rgb,ComputeFogFactor(o.pos.z));return o;
  }
  half3 pigment(float2 uv){
   #if defined(_SPRAY)
    // At 8x8 or smaller the four botanical cells collapse together (measured in Unity).
    // Limit only the far gradient footprint. Preserve anisotropy and trilinear filtering up to 32x32.
    float2 dx=ddx(uv),dy=ddy(uv);
    float limit=min(1.0,0.03125*rsqrt(max(1e-9,max(dot(dx,dx),dot(dy,dy)))));
    half4 a=SAMPLE_TEXTURE2D_GRAD(_Sprays,sampler_Sprays,uv,dx*limit,dy*limit);clip(a.a-_Cutoff);
    // The new atlases carry petal pigment and shaded leaf halves in linear space.
    half3 leaf=half3(.426,.493,.639)+a.rgb*half3(.865,.742,.858);
    half3 bloom=half3(.305,.315,.446)+a.rgb*half3(.909,1.042,.975);
    return lerp(leaf,bloom,_WindProfile.x);
   #else
    return 1;
   #endif
  }
  half4 zonly(VOut o):SV_TARGET{UNITY_SETUP_INSTANCE_ID(o);LODFadeCrossFade(o.pos);pigment(o.uv);return 0;}
  ENDHLSL
  Pass{
   Name "Foliage"
   Tags{"LightMode"="UniversalForwardOnly"}
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex V
   #pragma fragment Shade
   #pragma multi_compile_instancing
   #pragma multi_compile _ LOD_FADE_CROSSFADE
   #pragma shader_feature_local_fragment _SPRAY
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   half4 Shade(VOut o):SV_Target{
    UNITY_SETUP_INSTANCE_ID(o);LODFadeCrossFade(o.pos);
    half3 albedo=o.rgbFog.xyz*pigment(o.uv);
    Light sun=GetMainLight(TransformWorldToShadowCoord(o.ws));
    float3 n=normalize(o.n);
    float ndl=dot(n,sun.direction);
    float3 view=SafeNormalize(GetCameraPositionWS()-o.ws);
    float caster=sun.shadowAttenuation*sun.distanceAttenuation;
    float3 sky=SampleSH(n);
    float3 base=albedo;
    if(_Kind<.5){
     // The trunk's painted gradients carry most of the value. Use integer angular harmonics at the seam.
     float angle=o.uv.x*6.2831853;
     float grain=sin(angle*3+sin(1.23*o.uv.y+angle*2))+sin(angle*7-1.84*o.uv.y)*.51;
     float knot=sin(angle*5-2.57*o.uv.y+1.68*sin(angle*2+o.uv.y*1.95))+.54*sin(o.uv.y*7+angle*4);
     float fleck=smoothstep(.69,.88,knot);
     float ridge=sin(angle*12+sin(angle*3+o.uv.y*3.8)+2.1*grain);
     float crack=smoothstep(.86,.97,ridge)*smoothstep(.38,1.28,-knot);
     base*=1.05+.077*grain+.234*fleck-.11*smoothstep(.83,1.14,-knot)-.18*crack;
     float lichen=.52*saturate(1.24-o.ws.y*1.57)*saturate(.69+.38*grain+.18*n.y);
     base=lerp(base,half3(.086,.168,.074),lichen);
    }
    half3 color;
    if(abs(_Kind-1)<.1){
     half wrap=saturate((ndl+.52)*.658);
     half direct=lerp(.80*wrap,.87*saturate(ndl),(half)_SPVSFlatTest);
     half through=saturate(dot(-view,sun.direction));through*=through;through*=through;
     half scatter=(.086+.375*through)*saturate(.68-.76*ndl)*(1-_SPVSFlatTest);
     half3 diffuse=.58*sky+half3(.066,.078,.087)*(.79+.46*n.y);
     color=base*(diffuse+sun.color*((.14+.86*caster)*direct+half3(1,.867,.624)*scatter*(.28+.72*caster)));
     color+=base*half3(.125,.124,.088)*through*(1-_SPVSFlatTest);
    }else{
     color=base*(.73*sky+half3(.126,.122,.139)+sun.color*(.094+.779*caster)*saturate(.19+.81*ndl));
    }
    return half4(MixFog(color,o.rgbFog.w),1);
   }
   ENDHLSL
  }
  Pass{
   Name "Cast" Tags{"LightMode"="ShadowCaster"}
   ColorMask 0
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Cast
   #pragma fragment zonly
   #pragma multi_compile_instancing
   #pragma multi_compile _ LOD_FADE_CROSSFADE
   #pragma shader_feature_local_fragment _SPRAY
   #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
   float3 _LightPosition,_LightDirection;
   VOut Cast(InMesh v){
    VOut o=V(v);
    #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
     float3 dir=normalize(_LightPosition-o.ws);
    #else
     float3 dir=_LightDirection;
    #endif
    float3 n=dot(o.n,dir)<0?-o.n:o.n;
    o.pos=ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.ws,n,dir)));return o;
   }
   ENDHLSL
  }
  Pass{
   Name "Depth" Tags{"LightMode"="DepthOnly"}
   ColorMask R
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex V
   #pragma fragment zonly
   #pragma shader_feature_local_fragment _SPRAY
   #pragma multi_compile_instancing
   #pragma multi_compile _ LOD_FADE_CROSSFADE
   ENDHLSL
  }
  Pass{
   Name "Normal" Tags{"LightMode"="DepthNormalsOnly"}
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex V
   #pragma fragment Norm
   #pragma shader_feature_local_fragment _SPRAY
   #pragma multi_compile_instancing
   #pragma multi_compile _ LOD_FADE_CROSSFADE
   #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
   half4 Norm(VOut o):SV_TARGET{
    UNITY_SETUP_INSTANCE_ID(o);LODFadeCrossFade(o.pos);
    pigment(o.uv);float3 n=NormalizeNormalPerPixel(o.n);
    #if defined(_GBUFFER_NORMALS_OCT)
     return half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(n)*.5+.5)),0);
    #else
     return half4(n,0);
    #endif
   }
   ENDHLSL
  }
 }
 FallBack Off
}