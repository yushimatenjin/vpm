Shader "Yushimatenjin/PhotoGuide/HeightMarker"
{
    Properties
    {
        [HDR] _Color ("Optical Beam Color (HDR)", Color) = (0.28, 1.15, 1.45, 0.92)
        _FresnelPower ("Fresnel Rim Power", Range(0.5, 5.0)) = 1.8
        _EdgeFade ("Axial End Fade", Range(0.01, 0.45)) = 0.14
        _PulseSpeed ("Flow Pulse Speed", Range(0.0, 5.0)) = 1.4
    }
    SubShader
    {
        Tags { "Queue"="Transparent+52" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 150

        Cull Back
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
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
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 worldViewDir : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float4 _Color;
            float _FresnelPower;
            float _EdgeFade;
            float _PulseSpeed;

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldViewDir = UnityWorldSpaceViewDir(worldPos);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float3 N = normalize(i.worldNormal);
                float3 V = normalize(i.worldViewDir);
                float fresnel = pow(1.0 - saturate(abs(dot(N, V))), _FresnelPower);

                float vFade = smoothstep(0.0, _EdgeFade, i.uv.y) * smoothstep(1.0, 1.0 - _EdgeFade, i.uv.y);
                float pulse = 0.78 + 0.22 * sin(i.uv.y * 10.0 - _Time.y * _PulseSpeed * 3.0);

                float alpha = saturate((0.42 + fresnel * 0.58) * vFade * pulse * _Color.a);
                if (alpha < 0.008) discard;

                float3 premulRgb = _Color.rgb * (0.85 + fresnel * 0.5) * alpha;
                return half4(premulRgb, alpha);
            }
            ENDCG
        }
    }
}
