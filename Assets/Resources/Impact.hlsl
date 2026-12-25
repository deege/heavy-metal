// Position in the fixed playfield, radius, and remaining amplitude.
float4 _WingImpact;
float2 ImpactUV(float2 uv, float2 world)
{
    if (_WingImpact.w <= 0) return uv;
    float2 delta = world - _WingImpact.xy;
    float r = max(1.0, length(delta));
    float band = saturate(1.0 - abs(r - _WingImpact.z) / 34.0);
    float2 shift = 7.0 * _WingImpact.w * band * band * delta / r;
    return saturate(uv + ddx(uv) * shift.x - ddy(uv) * shift.y);
}
