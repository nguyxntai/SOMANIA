Shader "SOMANIA/Crossroads/Dreamborn Wind"
{
 Properties
 {
  [HideInInspector] _WindProfile ("Family / pivot mask / wave cohesion / mobility", Vector) = (0,0,.69,1)
  _Tint ("Linear albedo", Vector) = (1,1,1,1)
  _Emission ("Linear emission RGB / modulate by albedo", Vector) = (0,0,0,0)
  _Surface ("Metal / smooth / vertex tint / flora", Vector) = (0,0.3,0,0)
  _Form ("Profile / scale / mix / height", Vector) = (0,1,0,0)
  _Detail ("Grain scale / strata / variant / feather", Vector) = (1,0,0,0)
  _Dims ("Course size / joint / UV or grain axes", Vector) = (1,0.5,0.01,0)
  _Grout ("Mortar (linear)", Vector) = (0.4,0.35,0.3,1)
  _Knots ("Gradient stops", Vector) = (0,.33,.66,1)
  _Low ("Palette A", Vector) = (1,1,1,1)
  _Mid ("Palette B", Vector) = (1,1,1,1)
  _High ("Palette C", Vector) = (1,1,1,1)
  _Top ("Palette D", Vector) = (1,1,1,1)
  [HideInInspector] _ReviewExtent ("Review extent", Vector) = (0,0,1,0)
  [HideInInspector][NoScaleOffset] _ReviewDepth ("Sky samples", 2DArray) = "" {}
  [HideInInspector] _ReviewSky ("Test scene ambient", Vector) = (0,0,0,0)
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" "UniversalMaterialType"="Lit" }
  Cull Off
  ZWrite On
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  CBUFFER_START(UnityPerMaterial)
   float4 _Tint, _Emission, _Surface, _Form, _Detail, _Dims, _Grout, _Knots;
   float4 _Low, _Mid, _High, _Top, _ReviewSky, _ReviewExtent;
   float4 _WindProfile;
  CBUFFER_END
  struct InMesh {
   float4 vertex : POSITION;
   float3 normal : NORMAL;
   float4 color : COLOR;
   float2 uv : TEXCOORD0;
   float2 aux1 : TEXCOORD1;
   float2 aux2 : TEXCOORD2;
   UNITY_VERTEX_INPUT_INSTANCE_ID
  };
  #include "WindDeformation.hlsl"
  ENDHLSL
  Pass
  {
   Name "DreambornForward"
   Tags { "LightMode"="UniversalForwardOnly" }
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_instancing
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
   #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
   #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   struct Vary {
    float4 positionCS : SV_POSITION;
    float3 ws : TEXCOORD0;
    float3 os : TEXCOORD1;
    half3 normalWS : TEXCOORD2;
    half4 color : COLOR;
    float2 uv : TEXCOORD3;
    half feather : TEXCOORD4;
    half4 lighting : TEXCOORD5;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
   };
   Vary Vert(InMesh v) {
    Vary o=(Vary)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.ws=DreamPositionWS(v);
    o.positionCS=TransformWorldToHClip(o.ws);
    o.os=v.vertex.xyz;
    o.normalWS=TransformObjectToWorldNormal(v.normal);
    o.uv=v.uv;
    o.color=v.color;
    o.lighting=half4(VertexLighting(o.ws,o.normalWS), ComputeFogFactor(o.positionCS.z));
    return o;
   }
   half4 Frag(Vary f, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target {
    UNITY_SETUP_INSTANCE_ID(f);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(f);
    float3 normal=NormalizeNormalPerPixel(f.normalWS)*IS_FRONT_VFACE(face,1.0,-1.0);
    float3 base=_Tint.rgb*lerp(1.0.xxx,f.color.rgb,_Surface.z);
    SurfaceData surf=(SurfaceData)0;
    surf.albedo=base;
    surf.metallic=_Surface.x;
    surf.smoothness=_Surface.y;
    surf.occlusion=1;
    surf.alpha=1;
    surf.emission=_Emission.rgb*lerp(1.0.xxx,base,_Emission.a);
    InputData data=(InputData)0;
    data.positionWS=f.ws;
    data.positionCS=f.positionCS;
    data.normalWS=normal;
    data.viewDirectionWS=GetWorldSpaceNormalizeViewDir(f.ws);
    #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
     data.shadowCoord=ComputeScreenPos(TransformWorldToHClip(f.ws));
    #else
     data.shadowCoord=TransformWorldToShadowCoord(f.ws);
    #endif
    data.fogCoord=f.lighting.w;
    data.vertexLighting=f.lighting.xyz;
    data.shadowMask=1.0.xxxx;
    data.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(f.positionCS);
    data.bakedGI=SampleSH(normal);
    half4 lit=UniversalFragmentPBR(data,surf);
    lit.rgb=MixFog(lit.rgb,data.fogCoord);
    return lit;
   }
   ENDHLSL
  }
  Pass {
   Name "DepthOnly"
   Tags {"LightMode"="DepthOnly"}
   ColorMask R
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Depth
   #pragma fragment FragDepth
   #pragma multi_compile_instancing
   float4 Depth(InMesh v):SV_POSITION { UNITY_SETUP_INSTANCE_ID(v);return TransformWorldToHClip(DreamPositionWS(v)); }
   half4 FragDepth():SV_TARGET {return 0;}
   ENDHLSL
  }
  Pass {
   Name "ShadowCaster"
   Tags {"LightMode"="ShadowCaster"}
   ColorMask 0
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Shadow
   #pragma fragment FragShadow
   #pragma multi_compile_instancing
   #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
   float3 _LightDirection, _LightPosition;
   float4 Shadow(InMesh v):SV_POSITION {
    UNITY_SETUP_INSTANCE_ID(v);
    float3 ws=DreamPositionWS(v);
    float3 n=TransformObjectToWorldNormal(v.normal);
    #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
     float3 dir=normalize(_LightPosition-ws);
    #else
     float3 dir=_LightDirection;
    #endif
    n=dot(n,dir)<0?-n:n;
    float4 cs=TransformWorldToHClip(ApplyShadowBias(ws,n,dir));
    return ApplyShadowClamping(cs);
   }
   half4 FragShadow():SV_TARGET{return 0;}
   ENDHLSL
  }
  Pass {
   Name "DepthNormals"
   Tags {"LightMode"="DepthNormalsOnly"}
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Norm
   #pragma fragment FragNorm
   #pragma multi_compile_instancing
   #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
   struct DN {float4 pos:SV_POSITION; half3 n:TEXCOORD0;};
   DN Norm(InMesh v){UNITY_SETUP_INSTANCE_ID(v);DN o;o.pos=TransformWorldToHClip(DreamPositionWS(v));o.n=TransformObjectToWorldNormal(v.normal);return o;}
   half4 FragNorm(DN f,FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC):SV_TARGET {
    float3 n=NormalizeNormalPerPixel(f.n)*IS_FRONT_VFACE(face,1,-1);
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
