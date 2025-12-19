Shader "MYTMProShader/Magic Complete World"
{
    Properties
    {
        _MainTex ("Font Atlas (TMP)", 2D) = "white" {}
        _FaceColor ("Face Color", Color) = (1,1,1,1)

        _FaceDilate ("Face Dilate", Range(-1,1)) = 0
        _OutlineColor ("Outline Color", Color) = (0,0,0,1)
        _OutlineWidth ("Outline Width", Range(0,1)) = 0.15
        _OutlineSoftness ("Outline Softness", Range(0,1)) = 0.1

        _MagicIntensity ("Magic Intensity", Range(0,3)) = 1
        _Emission ("Emission", Range(0,8)) = 2
        _Fade ("Global Alpha Fade", Range(0,1)) = 1

        [Header(Gradient)]
        _GradTop ("Gradient Top", Color) = (0.55, 0.9, 1, 1)
        _GradMid ("Gradient Mid", Color) = (0.75, 0.4, 1, 1)
        _GradBot ("Gradient Bottom", Color) = (0.1, 0.9, 0.6, 1)
        _GradOffset ("Gradient Offset", Range(-1,1)) = 0
        _GradContrast ("Gradient Contrast", Range(0,4)) = 1
        _GradAnim ("Gradient Scroll Speed", Range(-5,5)) = 0.4

        [Header(Shimmer)]
        _ShimmerColor ("Shimmer Color", Color) = (1,1,1,1)
        _ShimmerStrength ("Shimmer Strength", Range(0,2)) = 0.7
        _ShimmerWidth ("Shimmer Width", Range(0.01,1)) = 0.18
        _ShimmerSpeed ("Shimmer Speed", Range(-10,10)) = 2.2
        _ShimmerAngle ("Shimmer Angle (deg)", Range(0,180)) = 25

        [Header(Noise Distortion)]
        _NoiseTex ("Noise (tileable)", 2D) = "gray" {}
        _NoiseScale ("Noise Scale", Range(0.1,30)) = 6
        _NoiseSpeed ("Noise Speed", Range(-10,10)) = 0.8
        _Distort ("UV Distort", Range(0,0.2)) = 0.03

        [Header(Arcane Scanlines)]
        _ScanStrength ("Scan Strength", Range(0,1)) = 0.15
        _ScanFreq ("Scan Frequency", Range(1,250)) = 80
        _ScanSpeed ("Scan Speed", Range(-20,20)) = 6

        [Header(Dissolve)]
        _Dissolve ("Dissolve Amount", Range(0,1)) = 0
        _DissolveSoft ("Dissolve Softness", Range(0.001,0.3)) = 0.06
        _DissolveEdgeColor ("Dissolve Edge Color", Color) = (0.3, 1, 0.9, 1)
        _DissolveEdgeGlow ("Dissolve Edge Glow", Range(0,8)) = 2.5

        _CullMode ("Cull Mode", Float) = 2

    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "RenderType"="Transparent"
            "IgnoreProjector"="True"
        }

        Cull [_CullMode]
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            Name "UnlitMagic3D"
            ZTest LEqual

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;

            sampler2D _NoiseTex;

            float4 _FaceColor;
            float _FaceDilate;

            float4 _OutlineColor;
            float _OutlineWidth;
            float _OutlineSoftness;

            float _MagicIntensity;
            float _Emission;
            float _Fade;

            float4 _GradTop, _GradMid, _GradBot;
            float _GradOffset, _GradContrast, _GradAnim;

            float4 _ShimmerColor;
            float _ShimmerStrength, _ShimmerWidth, _ShimmerSpeed, _ShimmerAngle;

            float _NoiseScale, _NoiseSpeed, _Distort;

            float _ScanStrength, _ScanFreq, _ScanSpeed;

            float _Dissolve, _DissolveSoft;
            float4 _DissolveEdgeColor;
            float _DissolveEdgeGlow;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;
                float4 color  : COLOR;     // TMP vertex color / alpha
            };

            struct v2f
            {
                float4 pos   : SV_POSITION;
                float2 uv    : TEXCOORD0;
                float4 color : COLOR;
            };

            float3 MagicGradient(float y01)
            {
                float t = saturate(y01);
                float3 a = lerp(_GradBot.rgb, _GradMid.rgb, saturate(t * 2.0));
                float3 b = lerp(_GradMid.rgb, _GradTop.rgb, saturate((t - 0.5) * 2.0));
                return lerp(a, b, step(0.5, t));
            }

            float2 Rotate2D(float2 p, float angRad)
            {
                float s = sin(angRad);
                float c = cos(angRad);
                return float2(c*p.x - s*p.y, s*p.x + c*p.y);
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y;

                // Noise sample (for distort + dissolve)
                float2 nuv = i.uv * _NoiseScale + float2(t * _NoiseSpeed, t * _NoiseSpeed * 0.73);
                float n = tex2D(_NoiseTex, nuv).r;

                // UV distortion (keep small)
                float2 duv = i.uv + (n - 0.5) * _Distort;

                // SDF from atlas alpha
                float sd = tex2D(_MainTex, duv).a;

                // --- SDF -> Face + Outline (simple, stable) ---
                // softness baseline to avoid hard jaggies
                float soft = max(0.002, 0.02 + _OutlineSoftness * 0.08);

                // Face threshold tweak via dilate
                float faceCenter = 0.5 + _FaceDilate * 0.05;
                float face = smoothstep(faceCenter - soft, faceCenter + soft, sd);

                // Outline band around face
                float outW = _OutlineWidth * 0.10;
                float outlineOuter = smoothstep((faceCenter - outW) - soft, (faceCenter - outW) + soft, sd);
                float outline = saturate(outlineOuter - face);

                // --- Gradient ---
                float gy = saturate(i.uv.y + _GradOffset + sin(t * _GradAnim) * 0.05);
                gy = pow(saturate(gy), max(0.05, 1.0 / max(_GradContrast, 0.001)));
                float3 grad = MagicGradient(gy);

                // --- Shimmer ---
                float ang = radians(_ShimmerAngle);
                float2 p = Rotate2D(i.uv - 0.5, ang);
                float band = frac(p.x + t * (_ShimmerSpeed * 0.15));
                float shimmer =
                    smoothstep(0.5 - _ShimmerWidth, 0.5, band) *
                    (1.0 - smoothstep(0.5, 0.5 + _ShimmerWidth, band));
                shimmer *= _ShimmerStrength;

                // --- Scanlines ---
                float scan = sin((i.uv.y * _ScanFreq) + t * _ScanSpeed) * 0.5 + 0.5;
                scan = (scan - 0.5) * 2.0;           // -1..1
                scan *= _ScanStrength;

                // --- Dissolve ---
                float cut = _Dissolve;
                float edge = smoothstep(cut - _DissolveSoft, cut + _DissolveSoft, n);
                float edgeGlow = (1.0 - smoothstep(cut, cut + _DissolveSoft * 2.0, n)) * _DissolveEdgeGlow;
                float dissolveAlpha = (1.0 - edge);

                // --- Colors ---
                float4 faceCol = _FaceColor * i.color;
                float3 faceRGB = faceCol.rgb * grad;
                faceRGB += _ShimmerColor.rgb * shimmer;
                faceRGB += faceRGB * scan;

                float3 outlineRGB = _OutlineColor.rgb;
                outlineRGB += _ShimmerColor.rgb * (shimmer * 0.6);

                float4 col;
                col.rgb = faceRGB * face + outlineRGB * outline;
                col.rgb += _DissolveEdgeColor.rgb * edgeGlow * (face + outline);

                col.a = saturate((face + outline) * faceCol.a) * dissolveAlpha * _Fade;

                // Emission feel
                col.rgb *= (1.0 + _Emission * _MagicIntensity * 0.25) * _MagicIntensity;

                // Premultiply for Blend One OneMinusSrcAlpha
                col.rgb *= col.a;

                return col;
            }
            ENDCG
        }
    }
}
