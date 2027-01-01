Shader "Hidden/SOMANIA/UT02/SkyHeight"
{
 Properties { _Chart("Center XZ, Width, Height origin",Vector)=(0,0,48,0) _Slope("Sky slope",Vector)=(0,0,0,0) }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" }
  Pass {
   Cull Off ZTest Always ZWrite Off
   Blend One One
   BlendOp Max
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
    float4 _Chart,_Slope;
   CBUFFER_END
   struct V {float4 p:SV_POSITION; float h:TEXCOORD0;};
   V vert(float4 p:POSITION) {
    float3 w=TransformObjectToWorld(p.xyz);
    float2 uv=(w.xz-_Chart.xy-_Slope.xy*w.y)/_Chart.z;
    #if UNITY_UV_STARTS_AT_TOP
     uv.y=-uv.y;
    #endif
    V o;o.p=float4(2*uv,.5,1);o.h=w.y+100;return o;
   }
   float4 frag(V v):SV_Target{return v.h.xxxx;}
   ENDHLSL
  }
 }
}