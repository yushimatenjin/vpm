Shader "Yushimatenjin/PhotoGuide/SleepDimmer"
{
    Properties
    {
        _Dimmer ("Dimmer Amount (0=Clear, 1=Dark)", Range(0.0, 1.0)) = 0.0
        _WarmTint ("Warm Night Filter Color", Color) = (0.14, 0.07, 0.03, 1.0)
        _DeepNightColor ("Deep Dark Color", Color) = (0.01, 0.01, 0.02, 1.0)
        _MaxOpacity ("Max Darkening Opacity", Range(0.5, 0.99)) = 0.96
    }
    SubShader
    {
        // ローカルプレイヤーの視界だけを覆う最前面オーバーレイ（他者には IsLocal ガードで非表示）
        Tags { "Queue"="Overlay+100" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 100

        Cull Front
        ZTest Always
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float _Dimmer;
            float4 _WarmTint;
            float4 _DeepNightColor;
            float _MaxOpacity;

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float d = saturate(_Dimmer);
                if (d < 0.005) discard;

                // 0.0..0.45 は暖色ナイトフィルター寄り、0.45..1.0 はディープナイト暗転へ滑らかに移行
                float darkCurve = smoothstep(0.0, 1.0, d);
                float nightBlend = smoothstep(0.25, 0.85, d);
                float3 rgb = lerp(_WarmTint.rgb, _DeepNightColor.rgb, nightBlend);
                float alpha = darkCurve * _MaxOpacity;

                return half4(rgb, alpha);
            }
            ENDCG
        }
    }
}
