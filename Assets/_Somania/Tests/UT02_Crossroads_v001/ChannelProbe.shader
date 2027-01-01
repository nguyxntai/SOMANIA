Shader "Hidden/SOMANIA/UT02/ChannelProbe"
{
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline"}
  Pass
  {
   ZWrite Off ZTest Always Cull Off
   HLSLPROGRAM
   #pragma target 5.0
   #pragma vertex Vertex
   #pragma geometry Emit
   #pragma fragment Pixel
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   // D3D diagnostic only. Emit one point at a known texel per referenced vertex.
   struct A {
    float4 p : POSITION;
    float2 uv0:TEXCOORD0;
    float2 uv1:TEXCOORD1;
    float2 uv2:TEXCOORD2;
    float2 uv3:TEXCOORD3;
    float2 uv4:TEXCOORD4;
    float2 uv5:TEXCOORD5;
    float4 col:COLOR;
    uint id:SV_VertexID;
   };
   struct V {
    float4 pos:SV_POSITION;
    float4 a:TEXCOORD0;float4 b:TEXCOORD1;float4 c:TEXCOORD2;float4 tint:TEXCOORD3;
   };
   V Vertex(A v) {
    V o;
    float2 px=float2(v.id%128u,v.id/128u)+.5;
    o.pos=float4(px/64-1,.5,1);
    #if UNITY_UV_STARTS_AT_TOP
     o.pos.y=-o.pos.y;
    #endif
    o.a=float4(v.uv0,v.uv1);o.b=float4(v.uv2,v.uv3);o.c=float4(v.uv4,v.uv5);o.tint=v.col;
    return o;
   }
   [maxvertexcount(3)]
   void Emit(triangle V inputVertices[3],inout PointStream<V> outputPoints) {
    for(int i=0;i<3;i++)outputPoints.Append(inputVertices[i]);
   }
   struct Outputs {float4 a:SV_Target0;float4 b:SV_Target1;float4 c:SV_Target2;float4 tint:SV_Target3;};
   Outputs Pixel(V i) {
    Outputs o;o.a=i.a;o.b=i.b;o.c=i.c;o.tint=i.tint;return o;
   }
   ENDHLSL
  }
 }
}