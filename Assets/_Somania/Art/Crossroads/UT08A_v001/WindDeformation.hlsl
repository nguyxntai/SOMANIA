#ifndef SOMANIA_WIND_INCLUDED
#define SOMANIA_WIND_INCLUDED

// World direction XZ, gust-modulated strength, elapsed game time.
float4 _SomaniaWind;
// Wave number (radians/m), speed (m/s), turbulence, smooth gust envelope.
float4 _SomaniaWindWave;
float4 _SomaniaWindResponse[7];

// Called after UNITY_SETUP_INSTANCE_ID. The same mask, pivot and profile are used
// across material slots, across LODs and in all four passes.
float3 DreamPositionWS(InMesh v)
{
    float3 p = TransformObjectToWorld(v.vertex.xyz);
    if (_SomaniaWind.z <= 0.0) return p;
    float4 response = _SomaniaWindResponse[(uint)_WindProfile.x];
    // WindMask.x was authored from height, measured down from the hook on vines.
    // Five cropped crowns use an offset to pin their cut stems.
    float pin = max(response.w, _WindProfile.y);
    float h = saturate((v.aux1.x - pin) / max(.001, 1.0 - pin));
    float bend = h*h*(1.55 - .55*h);

    float4x4 model = GetObjectToWorldMatrix();
    float scale = clamp(length(model._m01_m11_m21), .38, 1.45);
    float2 pivot = model._m03_m23;
    float seed = frac(dot(pivot, float2(.61433, .37119)) + dot(model._m00_m20, float2(.291, .417)));
    float2 dir = _SomaniaWind.xy;
    float2 across = float2(-dir.y, dir.x);
    float time = _SomaniaWind.w;
    float omega = time * response.z * (.87 + seed * .26);
    float2 sampleXZ = lerp(p.xz, pivot, _WindProfile.z);
    float moving = (dot(sampleXZ, dir) - time * _SomaniaWindWave.y) * _SomaniaWindWave.x;
    float wave = sin(moving + dot(sampleXZ, across)*.16);
    float phase = seed * 6.2831853;
    float sway = sin(omega * 2.06 + phase + moving*.24);
    float drift = sin(omega * 1.53 + phase + dot(p.xz, float2(.36, -.26)));
    float ripple = sin(dot(p, float3(2.1, .84, 1.58)) + phase - omega * 4.7 + wave);
    float noise = _SomaniaWindWave.z;
    float along = response.x * (.38 + .48*wave + .34*sway);
    float side = response.x * (.28*drift + .11*wave);
    float fine = response.y * noise * h * ripple;
    float2 motion = dir * (along + fine) + across * (side + .64*fine) * noise;
    float2 delta = motion * (_SomaniaWind.z * scale * bend * _WindProfile.w);
    float drop = dot(delta,delta) * (_WindProfile.x == 6.0 ? .28 : -.62);
    float3 offset = float3(delta.x, drop, delta.y);
    // Common envelope for animated bounds, including authoring extremes.
    return p + offset * min(1.0, .30 * rsqrt(max(dot(offset,offset), 1e-8)));
}
#endif