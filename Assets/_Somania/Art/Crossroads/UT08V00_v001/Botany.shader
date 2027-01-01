Shader "SOMANIA/Pilot/Canopy"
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
  struct VOut{float4 pos:SV_POSITION;float3 ws:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;half4 rgbFog:COLOR;UNITY_VERTEX_OUTPUT_STEREO};
  VOut V(InMesh v){
   VOut o=(VOut)0;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
   o.ws=_Kind>1.5?TransformObjectToWorld(v.vertex.xyz):DreamPositionWS(v);
   o.pos=TransformWorldToHClip(o.ws);o.n=TransformObjectToWorldNormal(v.normal);
   o.uv=v.uv;o.rgbFog=half4(v.color.rgb*_Tint.rgb,ComputeFogFactor(o.pos.z));return o;
  }
  half3 pigment(float2 uv){
   #if defined(_SPRAY)
    half4 a=SAMPLE_TEXTURE2D(_Sprays,sampler_Sprays,uv);clip(a.a-_Cutoff);
    return lerp(half3(.51,.52,.55),half3(1.12,1.1,1.04),a.rgb);
   #else
    return 1;
   #endif
  }
  half4 zonly(VOut o):SV_TARGET{pigment(o.uv);return 0;}
  ENDHLSL
  Pass{
   Name "Foliage"
   Tags{"LightMode"="UniversalForwardOnly"}
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex V
   #pragma fragment Shade
   #pragma multi_compile_instancing
   #pragma shader_feature_local_fragment _SPRAY
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   half4 Shade(VOut o):SV_Target{
    half3 albedo=o.rgbFog.xyz*pigment(o.uv);
    Light sun=GetMainLight(TransformWorldToShadowCoord(o.ws));
    float3 n=normalize(o.n);
    float ndl=dot(n,sun.direction);
    float3 view=SafeNormalize(GetCameraPositionWS()-o.ws);
    float caster=sun.shadowAttenuation*sun.distanceAttenuation;
    float3 sky=SampleSH(n);
    float3 base=albedo;
    if(_Kind<.5){
     float u=o.uv.x*74+sin(o.uv.y*4+o.uv.x*12)*1.27;
     float fiber=(sin(u)+.45*sin(1.9*u-o.uv.y*8)+.38*cos(u*3.9));
     base*=1.12+.131*fiber-.11*smoothstep(.92,1.,cos(u*.52+sin(o.uv.y*2.9)));
     base=lerp(base,half3(.11,.195,.046),.83*saturate(1.11-o.ws.y*1.24)*saturate(fiber*.81+.78+.36*cos(u*.6)));
    }
    half3 color;
    if(abs(_Kind-1)<.1){
     float rim=pow(saturate(dot(-view,sun.direction)),4.0);
     float bounce=.42+.20*saturate(n.y+.15);
     float sunlit=saturate(.39+.61*ndl);
     float transmission=(.21+.46*rim)*saturate(-ndl+.4);
     color=base*(.51*sky+half3(.345,.44,.62)*bounce+sun.color*caster*(.73*sunlit+half3(1,.84,.46)*transmission));
     color+=base*half3(.31,.265,.13)*rim*(.24+caster);
    }else{
     color=base*(.66*sky+half3(.17,.19,.235)+sun.color*caster*(.067+.69*saturate(ndl)));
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
   #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
   half4 Norm(VOut o):SV_TARGET{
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