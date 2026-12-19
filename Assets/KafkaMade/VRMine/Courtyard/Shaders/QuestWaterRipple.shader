Shader "VRMine/QuestWaterRipple"
{
    Properties
    {
        _DeepColor ("Deep Water Color", Color) = (0.06, 0.14, 0.18, 1)
        _ShallowColor ("Shallow Rim Color", Color) = (0.18, 0.34, 0.38, 1)
        _HighlightColor ("Ripple Highlight", Color) = (0.72, 0.90, 0.98, 1)
        _ResonanceColor ("Resonance Halo Color", Color) = (0.85, 0.94, 0.76, 1)
        _Ripple0 ("Ripple 0 (uv.x, uv.y, startTime, strength)", Vector) = (0.5, 0.5, -10, 0)
        _Ripple1 ("Ripple 1 (uv.x, uv.y, startTime, strength)", Vector) = (0.5, 0.5, -10, 0)
        _Ripple2 ("Ripple 2 (uv.x, uv.y, startTime, strength)", Vector) = (0.5, 0.5, -10, 0)
        _Ripple3 ("Ripple 3 (uv.x, uv.y, startTime, strength)", Vector) = (0.5, 0.5, -10, 0)
        _Resonance ("Resonance Blend", Range(0, 1)) = 0
        _DwellGlow ("Dwell Ambiance Glow", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 150

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                UNITY_FOG_COORDS(2)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            fixed4 _DeepColor;
            fixed4 _ShallowColor;
            fixed4 _HighlightColor;
            fixed4 _ResonanceColor;
            float4 _Ripple0;
            float4 _Ripple1;
            float4 _Ripple2;
            float4 _Ripple3;
            float _Resonance;
            float _DwellGlow;

            float EvalRipple(float2 uv, float4 r, float t)
            {
                float age = t - r.z;
                if (age <= 0.0 || age > 4.0 || r.w <= 0.001) return 0.0;
                float d = distance(uv, r.xy);
                float radius = age * 0.34;
                float band = exp(-abs(d - radius) * 26.0);
                float decay = exp(-age * 0.95);
                return sin((d - radius) * 52.0) * band * decay * r.w;
            }

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float t = _Time.y;
                float h = EvalRipple(i.uv, _Ripple0, t)
                        + EvalRipple(i.uv, _Ripple1, t)
                        + EvalRipple(i.uv, _Ripple2, t)
                        + EvalRipple(i.uv, _Ripple3, t);

                // Subtle idle rain micro-shimmer using analytic screen-independent ripples.
                float radial = distance(i.uv, float2(0.5, 0.5));
                float idleRing = sin(radial * 24.0 - t * 2.2) * 0.04 * saturate(1.0 - radial * 1.8);
                float wave = h + idleRing;

                float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
                float3 n = normalize(float3(ddx(wave) * 14.0, 1.0, ddy(wave) * 14.0));
                float fresnel = pow(1.0 - saturate(dot(n, viewDir)), 3.0);

                fixed3 baseCol = lerp(_DeepColor.rgb, _ShallowColor.rgb, saturate(radial * 1.6));
                fixed3 skyRefl = ShadeSH9(float4(reflect(-viewDir, n), 1.0));
                fixed3 col = lerp(baseCol, skyRefl * 0.75 + _HighlightColor.rgb * 0.25, fresnel * 0.65);

                float crest = saturate(abs(wave) * 2.4);
                fixed3 glowTint = lerp(_HighlightColor.rgb, _ResonanceColor.rgb, _Resonance);
                col += glowTint * (crest * 0.45 + _Resonance * 0.16 + _DwellGlow * 0.06);

                UNITY_APPLY_FOG(i.fogCoord, col);
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback "Mobile/Diffuse"
}
