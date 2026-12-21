Shader "Yushimatenjin/PhotoGuide/DistanceRing"
{
    Properties
    {
        [HDR] _BaseColor ("Base Ring Color", Color) = (0.88, 0.94, 1.0, 0.36)
        [HDR] _HighlightColor ("Active Ring Color (HDR)", Color) = (0.28, 1.15, 1.45, 0.95)
        _BackdropColor ("Contrast Dark Halo Color", Color) = (0.02, 0.04, 0.08, 0.55)
        _MaxRadius ("Quad Half Size (meters)", Float) = 3.2
        _ActiveTier ("Active Tier (0:0.8m 1:1.5m 2:3.0m)", Float) = 1
        _RingWidth ("Ring Width (meters)", Range(0.008, 0.06)) = 0.018
        _GlowWidth ("Optical Glow Spread (meters)", Range(0.02, 0.25)) = 0.085
    }

    SubShader
    {
        Tags { "Queue"="Transparent+40" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 200

        Cull Off
        ZWrite Off
        Offset -1, -1
        Blend One OneMinusSrcAlpha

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

            float4 _BaseColor;
            float4 _HighlightColor;
            float4 _BackdropColor;
            float _MaxRadius;
            float _ActiveTier;
            float _RingWidth;
            float _GlowWidth;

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

            float AARing(float r, float targetR, float halfWidth, float pxWidth)
            {
                float d = abs(r - targetR);
                return 1.0 - smoothstep(halfWidth, halfWidth + pxWidth * 1.4, d);
            }

            half4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float2 p = (i.uv - 0.5) * 2.0 * _MaxRadius;
                float r = length(p);
                float edgeFade = 1.0 - smoothstep(_MaxRadius - 0.16, _MaxRadius, r);
                if (edgeFade < 0.005) discard;

                float pxW = max(max(fwidth(p.x), fwidth(p.y)), 0.003);
                float angle = atan2(p.x, p.y); // 正面(+Y)が 0 rad

                // 3重距離リング (0.8m / 1.5m / 3.0m)
                float rNear = AARing(r, 0.8, _RingWidth, pxW);
                float rMid  = AARing(r, 1.5, _RingWidth, pxW);
                float rFar  = AARing(r, 3.0, _RingWidth, pxW);

                float isNear = step(_ActiveTier, 0.5);
                float isMid  = step(0.5, _ActiveTier) * step(_ActiveTier, 1.5);
                float isFar  = step(1.5, _ActiveTier);

                float targetR = isNear * 0.8 + isMid * 1.5 + isFar * 3.0;
                float activeCore = rNear * isNear + rMid * isMid + rFar * isFar;
                float inactiveCore = saturate(rNear + rMid + rFar - activeCore);

                // 光学ソフトグロウ＋滑らかな呼吸パルス
                float pulse = 0.84 + 0.16 * sin(_Time.y * 3.0);
                float activeDist = abs(r - targetR);
                float activeGlow = exp(-activeDist / max(_GlowWidth, 0.01)) * 0.42 * pulse;

                // 内側リップル
                float ripplePhase = frac(_Time.y * 0.45);
                float rippleR = targetR - ripplePhase * 0.26;
                float ripple = AARing(r, rippleR, 0.007, pxW) * (1.0 - ripplePhase) * 0.42;

                // 弧長ベースの均一幅コンパス目盛り（全距離で同一の物理幅・fwidth AA対応）
                float degStep = UNITY_PI * 0.125; // 22.5度刻み
                float angleFrac = abs(frac(angle / degStep + 0.5) - 0.5);
                float arcDist = angleFrac * degStep * max(r, 0.1);
                float tickLine = 1.0 - smoothstep(0.008, 0.008 + pxW * 1.5, arcDist);
                float tickBand = smoothstep(targetR + 0.02, targetR + 0.03, r)
                               * (1.0 - smoothstep(targetR + 0.09, targetR + 0.11, r));
                float compassTicks = tickLine * tickBand * 0.85;

                // 正面方向ガイド軸 & AAアニメーションシェブロン (>>>)
                float axisLine = (1.0 - smoothstep(0.007, 0.007 + pxW * 1.4, abs(p.x)))
                               * smoothstep(0.16, 0.22, p.y)
                               * (1.0 - smoothstep(targetR - 0.03, targetR, p.y));

                float chevY = p.y - abs(p.x) * 1.15;
                float chevWave = frac(chevY * 3.2 - _Time.y * 1.05);
                float chevWidthMask = 1.0 - smoothstep(0.12, 0.12 + pxW * 2.0, abs(p.x));
                float chevMask = (1.0 - smoothstep(0.04, 0.16, abs(chevWave - 0.5)))
                               * chevWidthMask
                               * smoothstep(0.20, 0.28, p.y)
                               * (1.0 - smoothstep(targetR - 0.12, targetR - 0.04, p.y));

                // 推奨カメラ位置のターゲットポイント
                float camSpotDist = length(p - float2(0.0, targetR));
                float camSpot = (1.0 - smoothstep(0.042, 0.042 + pxW * 1.5, camSpotDist))
                              + exp(-camSpotDist / 0.12) * 0.45;

                // 明所でも見やすい暗縁ハロー
                float minRingD = min(min(abs(r - 0.8), abs(r - 1.5)), abs(r - 3.0));
                float darkHalo = exp(-minRingD / 0.036) * _BackdropColor.a;

                // Premultiplied Alpha 合成
                float baseA = saturate(inactiveCore + axisLine * 0.65) * _BaseColor.a;
                float hiCoreA = saturate(activeCore + ripple + compassTicks + chevMask * 0.72 + camSpot) * _HighlightColor.a;

                float lineA = saturate(baseA + hiCoreA * (1.0 - baseA));
                float3 lineRgb = _BaseColor.rgb * baseA * (1.0 - hiCoreA) + _HighlightColor.rgb * hiCoreA;

                float3 premulRgb = lineRgb + (_BackdropColor.rgb * darkHalo) * (1.0 - lineA);
                float finalA = lineA + darkHalo * (1.0 - lineA);

                // 光学グロウ加算
                premulRgb += _HighlightColor.rgb * (activeGlow * _HighlightColor.a);
                finalA = saturate(finalA + activeGlow * 0.22);

                premulRgb *= edgeFade;
                finalA *= edgeFade;

                if (finalA < 0.006 && dot(premulRgb, 1.0) < 0.006) discard;
                return half4(premulRgb, finalA);
            }
            ENDCG
        }
    }
}
