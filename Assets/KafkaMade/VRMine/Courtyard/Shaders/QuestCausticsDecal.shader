Shader "VRMine/QuestCausticsDecal"
{
    Properties
    {
        _CoolColor ("Rain Cool Color (4800K)", Color) = (0.52, 0.76, 0.96, 1)
        _WarmColor ("After-Rain Warm Color (3200K)", Color) = (1.0, 0.82, 0.56, 1)
        _Intensity ("Intensity", Range(0, 1.5)) = 0.55
        _Warmth ("Warmth Blend", Range(0, 1)) = 0.2
        _TiltPhase ("Tilt Phase", Float) = 0
        _HaloBlend ("Dual Overlap Halo", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            fixed4 _CoolColor;
            fixed4 _WarmColor;
            float _Intensity;
            float _Warmth;
            float _TiltPhase;
            float _HaloBlend;

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 centered = i.uv - 0.5;
                float dist = length(centered);
                float radialMask = saturate(1.0 - dist * 2.1);
                radialMask *= radialMask;

                float t = _Time.y * 0.8 + _TiltPhase;
                float2 p = i.uv * 6.0;
                float c1 = sin(p.x + sin(p.y + t));
                float c2 = cos(p.y * 1.15 - cos(p.x - t * 0.85));
                float caustic = pow(saturate(0.5 + 0.5 * (c1 * c2)), 3.0);

                float haloRing = exp(-abs(dist - 0.28) * 24.0) * _HaloBlend;
                fixed3 tint = lerp(_CoolColor.rgb, _WarmColor.rgb, saturate(_Warmth + _HaloBlend * 0.45));
                fixed3 col = tint * ((caustic * radialMask) + haloRing * 0.75) * _Intensity;
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}
