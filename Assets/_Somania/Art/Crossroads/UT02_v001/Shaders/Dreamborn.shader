Shader "SOMANIA/Crossroads/Dreamborn Surface"
{
 Properties
 {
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
    VertexPositionInputs p=GetVertexPositionInputs(v.vertex.xyz);
    o.positionCS=p.positionCS;
    o.ws=p.positionWS;
    o.os=v.vertex.xyz;
    o.normalWS=TransformObjectToWorldNormal(v.normal);
    o.uv=v.uv;
    o.color=v.color;
    // Only MT04B uses these channels as Feather. Never animate or rewrite WindMask.
    o.feather=dot(float3(v.aux1.xy,v.aux2.x),float3(.2126,.7152,.0722));
    o.lighting=half4(VertexLighting(o.ws,o.normalWS), ComputeFogFactor(o.positionCS.z));
    return o;
   }
   float Hash3(float3 p) {
    p=frac(p*float3(.1031,.1030,.0973));
    p+=dot(p,p.yxz+33.33);
    return frac((p.x+p.y)*p.z);
   }
   float Grain(float3 p) {
    float3 a=floor(p), f=frac(p);f=f*f*(3-2*f);
    float4 h=float4(Hash3(a),Hash3(a+float3(1,0,0)),Hash3(a+float3(0,1,0)),Hash3(a+float3(1,1,0)));
    a.z+=1;
    float4 t=float4(Hash3(a),Hash3(a+float3(1,0,0)),Hash3(a+float3(0,1,0)),Hash3(a+float3(1,1,0)));
    float4 k=lerp(h,t,f.z);
    return lerp(lerp(k.x,k.y,f.x),lerp(k.z,k.w,f.x),f.y);
   }
   float SoftGrain(float3 p) {
    float aa=saturate(1.2-max(length(ddx(p)),length(ddy(p)))*.65);
    return lerp(.5,.65*Grain(p)+.25*Grain(p.yzx*2.06+5.4)+.1*Grain(p.zxy*4.13-2.7),aa);
   }
   float3 Ramp(float h) {
    float3 t=saturate((h-_Knots.xyz)/max(float3(.0001,.0001,.0001),_Knots.yzw-_Knots.xyz));
    return lerp(lerp(lerp(_Low.rgb,_Mid.rgb,t.x),_High.rgb,t.y),_Top.rgb,t.z);
   }
   float3 Course(float2 p,out float seam) {
    float2 dims=max(_Dims.xy,.001);
    float2 unit=p*_Form.y/dims;
    unit.x+=frac(.5*floor(unit.y));
    float2 lineDist=(.5-abs(frac(unit)-.5))*dims;
    float2 aa=max(fwidth(p*_Form.y)*.52,.00025);
    float2 coverage=smoothstep(_Dims.zz-aa,_Dims.zz+aa,lineDist);
    seam=1-min(coverage.x,coverage.y);
    float r=Hash3(float3(floor(unit),.25));
    return lerp(lerp(_Low.rgb,_Mid.rgb,r),_Grout.rgb,seam);
   }
   float3 Relief(float3 n,float3 p,float h) {
    float3 u=ddx(p),v=ddy(p);
    float3 a=cross(v,n),b=cross(n,u);
    float det=dot(u,a);
    float3 grad=(a*ddx(h)+b*ddy(h))*sign(det)/max(abs(det),1e-10);
    return SafeNormalize(n-grad*min(1.0,.36/max(length(grad),.0001)));
   }
   // Optional, per-camera sky visibility supplied only by the UT02 editor harness.
   // Regular materials use probe irradiance and have no review inputs assigned.
   TEXTURE2D_ARRAY(_ReviewDepth); SAMPLER(sampler_ReviewDepth);
   float Visibility(float3 w,float3 normal) {
    float total=0,vis=0;
    [unroll] for(int j=0;j<16;j++) {
     float t=(j+.5)/16.0;
     float radius=sqrt(t/(1.04-t));
     float2 slope=float2(cos(j*2.39996323),sin(j*2.39996323))*radius;
     float weight=.07+saturate(dot(normal,normalize(float3(slope.x,1,slope.y))));
     float3 pointWS=w+normal*.045;
     float2 xy=.5+(pointWS.xz-_ReviewExtent.xy-slope*pointWS.y)/_ReviewExtent.z;
     float y=SAMPLE_TEXTURE2D_ARRAY_LOD(_ReviewDepth,sampler_ReviewDepth,xy,j,0).r-100.;
     float coverage=1-smoothstep(.05,.17,y-pointWS.y);
     float blend=saturate((.50-max(abs(xy.x-.5),abs(xy.y-.5)))*28);
     vis+=weight*lerp(1,coverage,blend);total+=weight;
    }
    return saturate(vis/max(total,.01));
   }
   half4 Frag(Vary f, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target {
    UNITY_SETUP_INSTANCE_ID(f);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(f);
    float3 normal=NormalizeNormalPerPixel(f.normalWS)*IS_FRONT_VFACE(face,1.0,-1.0);
    float3 base=_Tint.rgb*lerp(1.0.xxx,f.color.rgb,_Surface.z);
    float3 local=f.os.xzy;
    float3 p=f.ws.xzy;
    float layer=_Form.x;
    float h=0;
    [branch] if(layer>.5) {
     if(layer<1.5) {
      float g=SoftGrain(local*_Form.y);
      float strata=.5+.5*sin(local.x*20*_Detail.y+6.5*(g-.5));
      base=Ramp(lerp(g,strata,_Form.z));
      h=_Form.w*SoftGrain(local*_Detail.x);
     } else if(layer<2.5) {
      float seam;
      base=Course(lerp(p.xy,f.uv,_Dims.w),seam);
      if(_Detail.z>.5) {
       // Source Geometry.Position is evaluated in the global frame.
       float radius=length(p.xy-float2(0,4.5));
       base=lerp(lerp(_High.rgb,_Top.rgb,saturate(radius/3.55)),base,smoothstep(3.52,3.57,radius));
      }
      base*=lerp(1,SoftGrain(p*_Detail.x),_Form.z);
      h=-seam*_Form.w;
     } else if(layer<3.5) {
      float mask=lerp(1,saturate(f.feather),_Detail.w);
      float g=SoftGrain(p*_Form.y);
      base*=lerp(1.0.xxx,Ramp(g),mask*_Form.z);
      if(_Detail.z>.5) {
       float veins=.5+.5*sin(p.x*20*_Detail.y+6*(g-.5));
       base=lerp(base,float3(.4,.45,.44),.16*smoothstep(.947,.997,veins));
      }
      h=mask*_Form.w*SoftGrain(p*_Detail.x);
     } else if(layer<4.5) {
      float g=SoftGrain((_Dims.w>.5?local*_Dims.xyz:p)*_Form.y);
      base*=lerp(1,g,_Form.z);
      h=g*_Form.w;
     } else if(layer<5.5) {
      base=Ramp(saturate((f.os.y-_Dims.x)/max(.01,_Dims.y-_Dims.x)));
     } else {
      base=Ramp(SoftGrain(float3(f.uv*_Form.y,0)));
     }
     if(_Form.w>0)normal=Relief(normal,f.ws,h);
    }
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
    float3 labReflection=0;
    data.bakedGI=SampleSH(normal);
    [branch] if (_ReviewSky.w>0) {
     float visibility=1;
     [branch] if (_ReviewExtent.w>0) visibility=Visibility(f.ws,normal);
     float up=saturate(normal.y*.5+.5);
     float3 ground=float3(.615,.48,.39);
     float3 fill=lerp(ground,_ReviewSky.rgb,up);
     float3 bounce=lerp(float3(.25,.174,.115),float3(.11,.124,.119),_Surface.w);
     float3 indirect=lerp(bounce,fill,visibility);
     // Approximate the sky's specular radiance only in the isolated lab (no reflection probes).
     // Fresnel at normal incidence for non-metallic surfaces is close to four percent.
     data.bakedGI=indirect;
     labReflection=lerp(float3(.04,.04,.04),base,_Surface.x)*lerp(ground,_ReviewSky.rgb,.48)*lerp(.32,.78,visibility)*(1-.32*_Surface.y);
     surf.occlusion=lerp(.87,1.,visibility);
    }
    half4 lit=UniversalFragmentPBR(data,surf);
    lit.rgb=MixFog(lit.rgb+labReflection,data.fogCoord);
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
   float4 Depth(InMesh v):SV_POSITION { UNITY_SETUP_INSTANCE_ID(v);return TransformObjectToHClip(v.vertex.xyz); }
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
    float3 ws=TransformObjectToWorld(v.vertex.xyz);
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
   DN Norm(InMesh v){UNITY_SETUP_INSTANCE_ID(v);DN o;o.pos=TransformObjectToHClip(v.vertex.xyz);o.n=TransformObjectToWorldNormal(v.normal);return o;}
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
