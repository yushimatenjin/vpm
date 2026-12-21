Shader "Yushimatenjin/PhotoGuide/InstructionPlate"
{
    Properties
    {
        _BgColor ("Frosted Glass Background", Color) = (0.04, 0.06, 0.11, 0.84)
        [HDR] _AccentColor ("Accent Glow Color (HDR)", Color) = (0.28, 1.15, 1.45, 0.95)
        _CornerRadius ("Corner Radius", Range(0.01, 0.25)) = 0.08
        _Aspect ("Panel Aspect (W/H)", Float) = 3.12
        _BorderWidth ("Border Width", Range(0.002, 0.03)) = 0.010
    }
    SubShader
    {
        // TextMesh (Transparent = 3000) より確実に背面に描画するため Transparent-10 (2990) を指定
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 150

        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float4 _BgColor;
            float4 _AccentColor;
            float _CornerRadius;
            float _Aspect;
            float _BorderWidth;

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float RoundedBoxSDF(float2 p, float2 halfSize, float radius)
            {
                float2 q = abs(p) - halfSize + radius;
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - radius;
            }

            half4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float aspect = max(_Aspect, 1.0);
                float2 p = float2((i.uv.x - 0.5) * aspect, i.uv.y - 0.5);
                float2 halfSize = float2(0.5 * aspect - 0.02, 0.48);

                float sdf = RoundedBoxSDF(p, halfSize, _CornerRadius);
                float fw = max(fwidth(sdf), 0.002);

                float bodyMask = 1.0 - smoothstep(-fw, fw, sdf);
                if (bodyMask < 0.008) discard;

                float borderMask = (1.0 - smoothstep(_BorderWidth, _BorderWidth + fw * 1.5, abs(sdf))) * bodyMask;
                float topBar = smoothstep(0.89, 0.94, i.uv.y) * bodyMask;

                // 遠距離・斜め視角でのモアレを防ぐ fwidth 連動マイクログリッド減衰
                float gridFreq = 22.0;
                float moireFade = saturate(1.0 - fwidth(i.uv.y * gridFreq) * 1.6);
                float2 microGrid = abs(frac(float2(i.uv.x * gridFreq * aspect, i.uv.y * gridFreq)) - 0.5);
                float dots = smoothstep(0.40, 0.46, microGrid.x) * smoothstep(0.40, 0.46, microGrid.y) * 0.055 * moireFade;

                float grad = lerp(0.86, 1.15, i.uv.y);
                float3 bgRgb = _BgColor.rgb * grad + _AccentColor.rgb * dots;
                float3 rgb = lerp(bgRgb, _AccentColor.rgb, saturate(borderMask * 0.62 + topBar * 0.85));
                float alpha = saturate(_BgColor.a * bodyMask + (borderMask + topBar) * 0.22);

                return half4(rgb, alpha);
            }
            ENDCG
        }
    }
}
