Shader "VRMine/QuestFabricWind"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.82, 0.84, 0.86, 1)
        _WetColor ("Wet Tint", Color) = (0.58, 0.64, 0.70, 1)
        _RimColor ("Touch Rim Color", Color) = (0.68, 0.88, 1.0, 1)
        _MainTex ("Fabric Albedo", 2D) = "white" {}
        _AnchorPos ("Anchor World Pos", Vector) = (0, 2.0, 0, 0)
        _PullPos ("Pull World Pos", Vector) = (0, 0.9, 0, 0)
        _PullWeight ("Pull Weight", Range(0, 1)) = 0
        _Wetness ("Wetness", Range(0, 1)) = 0.45
        _ResonanceGlow ("Resonance Glow", Range(0, 1)) = 0
        _WindAmp ("Ambient Wind Amplitude", Float) = 0.025
        _WindFreq ("Ambient Wind Frequency", Float) = 1.8
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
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
                float3 worldNormal : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
                float hangFactor : TEXCOORD3;
                UNITY_FOG_COORDS(4)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _BaseColor;
            fixed4 _WetColor;
            fixed4 _RimColor;
            float4 _AnchorPos;
            float4 _PullPos;
            float _PullWeight;
            float _Wetness;
            float _ResonanceGlow;
            float _WindAmp;
            float _WindFreq;

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                // uv.y == 1 at top rod (pinned), uv.y == 0 at bottom weighted hem (free)
                float hang = saturate(1.0 - v.uv.y);
                float hangCurve = hang * hang;

                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                float wave = sin(_Time.y * _WindFreq + worldPos.x * 2.7 + hang * 3.1) * _WindAmp * hangCurve;
                float3 pullDelta = (_PullPos.xyz - _AnchorPos.xyz);
                float3 restDrop = float3(0, -1.1, 0);
                float3 pullOffset = (pullDelta - restDrop) * (_PullWeight * hangCurve);

                worldPos.z += wave;
                worldPos += pullOffset;

                o.worldPos = worldPos;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.pos = mul(UNITY_MATRIX_VP, float4(worldPos, 1.0));
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.hangFactor = hang;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                fixed4 tex = tex2D(_MainTex, i.uv);
                fixed3 n = normalize(i.worldNormal);
                fixed3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
                float fresnel = pow(1.0 - saturate(abs(dot(n, viewDir))), 2.5);

                // Lower hem appears slightly damper and catches cool eaves rim light
                float localWet = saturate(_Wetness * (0.45 + 0.55 * i.hangFactor));
                fixed3 albedo = tex.rgb * lerp(_BaseColor.rgb, _WetColor.rgb, localWet);

                // Cheap Quest-friendly hemisphere + ambient probe approximation
                fixed3 sh = ShadeSH9(float4(n, 1.0));
                fixed3 color = albedo * (sh + 0.25);

                float touchHighlight = saturate(_PullWeight * 0.65 + _ResonanceGlow * 0.85);
                color += _RimColor.rgb * fresnel * (0.14 + touchHighlight * 0.45);

                UNITY_APPLY_FOG(i.fogCoord, color);
                return fixed4(color, 1.0);
            }
            ENDCG
        }
    }
    Fallback "Mobile/Diffuse"
}
