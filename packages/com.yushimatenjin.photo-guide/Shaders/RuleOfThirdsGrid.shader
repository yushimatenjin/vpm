Shader "Yushimatenjin/PhotoGuide/RuleOfThirdsGrid"
{
    Properties
    {
        [HDR] _GridColor ("Grid Color (HDR)", Color) = (0.94, 0.98, 1.0, 0.78)
        [HDR] _HighlightColor ("Focus Reticle Color (HDR)", Color) = (0.28, 1.15, 1.45, 0.96)
        _BackdropColor ("Contrast Dark Halo Color", Color) = (0.02, 0.04, 0.08, 0.58)
        _GlassTint ("Subtle Viewfinder Glass Tint", Color) = (0.04, 0.08, 0.14, 0.035)
        _Aspect ("Aspect Ratio (Width / Height)", Float) = 0.5625
        _FocusPoint ("Focus Point (0:Center 1:TL 2:TR 3:BL 4:BR 5:UpperCenter)", Float) = 5
        _FocusRadius ("Focus Reticle Radius", Range(0.03, 0.14)) = 0.072
        _GlowStrength ("Optical Glow Strength", Range(0.0, 2.0)) = 0.75
        _ScanlineStrength ("Micro Scanline Strength", Range(0.0, 0.3)) = 0.05
    }

    SubShader
    {
        Tags { "Queue"="Transparent+50" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 200

        Cull Off
        ZWrite Off
        // Premultiplied Alpha: 光学グロウ加算と暗縁ハローを1パスでハロー破綻なく合成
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

            float4 _GridColor;
            float4 _HighlightColor;
            float4 _BackdropColor;
            float4 _GlassTint;
            float _Aspect;
            float _FocusPoint;
            float _FocusRadius;
            float _GlowStrength;
            float _ScanlineStrength;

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

            float2 GetFocusUV(float id)
            {
                if (id < 0.5) return float2(0.5, 0.5);           // Center
                if (id < 1.5) return float2(0.333333, 0.666667);// TopLeft
                if (id < 2.5) return float2(0.666667, 0.666667);// TopRight
                if (id < 3.5) return float2(0.333333, 0.333333);// BottomLeft
                if (id < 4.5) return float2(0.666667, 0.333333);// BottomRight
                return float2(0.5, 0.666667);                   // UpperCenter
            }

            float AALine(float d, float halfWidth)
            {
                float fw = max(fwidth(d), 0.0007);
                return 1.0 - smoothstep(halfWidth, halfWidth + fw * 1.35, d);
            }

            float SoftGlow(float d, float radius)
            {
                return exp(-d / max(radius, 0.0001));
            }

            half4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float2 uv = i.uv;
                float aspect = max(_Aspect, 0.25);
                // 短辺を 1.0 に正規化することで、9:16 縦・16:9 横・1:1 で線幅とレティクル実寸を均一化
                float scale = 1.0 / min(aspect, 1.0);
                float2 halfSize = float2(0.5 * aspect, 0.5) * scale;
                float2 p = float2((uv.x - 0.5) * aspect, uv.y - 0.5) * scale;
                float2 edgeDist = halfSize - abs(p);

                // 1. 精密外枠 + 四隅L字カメラファインダーブラケット
                float minEdge = min(edgeDist.x, edgeDist.y);
                float outerFrame = AALine(minEdge, 0.0028);
                float outerGlow = SoftGlow(minEdge, 0.014) * 0.24 * _GlowStrength;

                float bracketLen = min(0.11, min(halfSize.x, halfSize.y) * 0.28);
                float fwEx = max(fwidth(edgeDist.x), 0.001);
                float fwEy = max(fwidth(edgeDist.y), 0.001);
                float inCornerX = 1.0 - smoothstep(bracketLen - fwEx, bracketLen + fwEx, edgeDist.x);
                float inCornerY = 1.0 - smoothstep(bracketLen - fwEy, bracketLen + fwEy, edgeDist.y);
                float cornerBracket = saturate(
                    AALine(edgeDist.y, 0.0068) * inCornerX +
                    AALine(edgeDist.x, 0.0068) * inCornerY
                );

                // 2. 三分割グリッド線（1/3, 2/3）+ AA破線リズム
                float dV1 = abs(uv.x - 0.333333) * aspect * scale;
                float dV2 = abs(uv.x - 0.666667) * aspect * scale;
                float dH1 = abs(uv.y - 0.333333) * scale;
                float dH2 = abs(uv.y - 0.666667) * scale;

                float dashV = 0.68 + 0.32 * smoothstep(0.18, 0.30, frac(uv.y * 28.0));
                float dashH = 0.68 + 0.32 * smoothstep(0.18, 0.30, frac(uv.x * 28.0 * aspect));

                float dGrid = min(min(dV1, dV2), min(dH1, dH2));
                float gridLines = saturate(
                    max(AALine(dV1, 0.0020), AALine(dV2, 0.0020)) * dashV +
                    max(AALine(dH1, 0.0020), AALine(dH2, 0.0020)) * dashH
                );

                // 3. 三分割4交点の精密十字マーク
                float2 nearestThird = float2(
                    (uv.x < 0.5) ? 0.333333 : 0.666667,
                    (uv.y < 0.5) ? 0.333333 : 0.666667
                );
                float2 crossP = float2((uv.x - nearestThird.x) * aspect, uv.y - nearestThird.y) * scale;
                float crossArm = 0.028;
                float crossMark = saturate(
                    AALine(abs(crossP.x), 0.0026) * (1.0 - smoothstep(crossArm - 0.003, crossArm + 0.003, abs(crossP.y))) +
                    AALine(abs(crossP.y), 0.0026) * (1.0 - smoothstep(crossArm - 0.003, crossArm + 0.003, abs(crossP.x)))
                );

                // 4. フォーカス交点の光学ロックオン・レティクル（真円＋AA回転アーク＋パルス）
                float2 focusUV = GetFocusUV(_FocusPoint);
                float2 fp = float2((uv.x - focusUV.x) * aspect, uv.y - focusUV.y) * scale;
                float fDist = length(fp);
                float fAngle = atan2(fp.y, fp.x);

                float pulse = 1.0 + 0.055 * sin(_Time.y * 3.4);
                float rOuter = _FocusRadius * pulse;
                float rInner = _FocusRadius * 0.56;

                float rotWave = sin((fAngle + _Time.y * 0.85) * 4.0) * 0.5 + 0.5;
                float arcMask = smoothstep(0.22, 0.34, rotWave);

                float outerRing = AALine(abs(fDist - rOuter), 0.0038) * arcMask;
                float innerRing = AALine(abs(fDist - rInner), 0.0022);
                float centerDot = AALine(fDist, 0.0065);

                float tickBand = smoothstep(rOuter + 0.005, rOuter + 0.009, fDist)
                               * (1.0 - smoothstep(rOuter + 0.025, rOuter + 0.030, fDist));
                float focusTicks = saturate(
                    AALine(abs(fp.x), 0.0026) + AALine(abs(fp.y), 0.0026)
                ) * tickBand;

                float focusCore = saturate(outerRing + innerRing * 0.85 + centerDot + focusTicks);
                float focusGlow = SoftGlow(abs(fDist - rOuter), 0.026) * 0.45 * _GlowStrength
                                + SoftGlow(fDist, 0.028) * 0.22 * _GlowStrength;

                // 5. 明所（夕景・逆光・昼）でもくっきり浮き上がるコントラスト暗縁ハロー
                float minLineDist = min(min(minEdge, dGrid), abs(fDist - rOuter));
                float darkHalo = SoftGlow(minLineDist, 0.0095) * _BackdropColor.a;

                // 6. 極薄ガラスティント & スキャンライン
                float scan = 0.5 + 0.5 * sin(uv.y * 200.0 - _Time.y * 1.8);
                float glassA = _GlassTint.a * (1.0 + scan * _ScanlineStrength * 3.0);

                // Premultiplied Alpha 合成（除算ゼロでHDR破綻なし）
                float gridA = saturate(outerFrame * 0.92 + gridLines * 0.72 + crossMark * 0.95) * _GridColor.a;
                float hiA = saturate(cornerBracket + focusCore) * _HighlightColor.a;

                // 背面: ガラスティント + 暗縁ハロー
                float bgA = saturate(glassA + darkHalo * (1.0 - glassA));
                float3 premulRgb = _GlassTint.rgb * glassA + _BackdropColor.rgb * darkHalo * (1.0 - glassA);

                // 前面: 光学ライン (Over) + 光学グロウ (純加算・Alpha控えめ)
                float lineA = saturate(gridA + hiA * (1.0 - gridA));
                float3 lineRgb = _GridColor.rgb * gridA * (1.0 - hiA) + _HighlightColor.rgb * hiA;

                premulRgb = lineRgb + premulRgb * (1.0 - lineA);
                float finalA = lineA + bgA * (1.0 - lineA);

                // グロウは加算的に輝かせ、過度なアルファ遮蔽を避ける
                premulRgb += _GridColor.rgb * (outerGlow * _GridColor.a)
                           + _HighlightColor.rgb * (focusGlow * _HighlightColor.a);
                finalA = saturate(finalA + (outerGlow + focusGlow) * 0.25);

                if (finalA < 0.006 && dot(premulRgb, 1.0) < 0.006) discard;
                return half4(premulRgb, finalA);
            }
            ENDCG
        }
    }
}
