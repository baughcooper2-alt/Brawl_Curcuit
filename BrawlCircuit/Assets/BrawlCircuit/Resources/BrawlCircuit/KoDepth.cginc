// Where the knockout effects sit in depth (KoSolid, KoGlow, Barrier): at their true depth, so the stage and the fighters
// hide what goes behind them and what comes toward the camera covers them. Well past the stage's back edge the depth is
// eased to a stop, so a burst still draws in front of a backdrop that stands close behind the stage.
#ifndef KO_DEPTH
#define KO_DEPTH
float4 KoPos(float3 local)
{
    float4 w = mul(unity_ObjectToWorld, float4(local, 1));
    float4 v = mul(UNITY_MATRIX_V, w);
    float4 p = mul(UNITY_MATRIX_P, v);
    float plane0 = -mul(UNITY_MATRIX_V, float4(w.xy, 0, 1)).z, past = -v.z - plane0; // (z 0: the plane the fighters stand in)
    if (past > 45)
    {
        float d = plane0 + 45 + 45 * (1 - exp((45 - past) / 45));
        p.z = (UNITY_MATRIX_P[2][2] * -d + UNITY_MATRIX_P[2][3]) * p.w / d;
    }
    return p;
}
#endif
