Shader "MYTMProShader/Magic Complete UI"
{
    Properties
    {
        _MainTex("Font Atlas", 2D) = "white" {}
        _FaceColor("Face Color", Color) = (1,1,1,1)
        _FaceDilate("Face Dilate", Range(-1,1)) = 0
        _OutlineColor("Outline Color", Color) = (0,0,0,1)
        _OutlineWidth("Outline Width", Range(0,1)) = 0.1
        _OutlineSoftness("Outline Softness", Range(0,1)) = 0

        _MagicIntensity("Magic Intensity", Range(0,3)) = 1
        _Emission("Emission", Range(0,8)) = 2
        _Fade("Global Alpha Fade", Range(0,1)) = 1

        [Header(Gradient)]
        _GradTop("Gradient Top", Color) = (0.55, 0.9, 1, 1)
        _GradMid("Gradient Mid", Color) = (0.75, 0.4, 1, 1)
        _GradBot("Gradient Bottom", Color) = (0.1, 0.9, 0.6, 1)
        _GradAnim("Gradient Scroll Speed", Range(-5,5)) = 0.4

        [Header(Shimmer)]
        _ShimmerColor("Shimmer Color", Color) = (1,1,1,1)
        _ShimmerStrength("Shimmer Strength", Range(0,2)) = 0.7
        _ShimmerWidth("Shimmer Width", Range(0.01,1)) = 0.18
        _ShimmerSpeed("Shimmer Speed", Range(-10,10)) = 2.2
        _ShimmerAngle("Shimmer Angle (deg)", Range(0,180)) = 25

        [Header(Noise and Distortion)]
        _NoiseTex("Noise (tileable)", 2D) = "gray" {}
        _NoiseScale("Noise Scale", Range(0.1,30)) = 6
        _NoiseSpeed("Noise Speed", Range(-10,10)) = 0.8
        _Distort("UV Distort", Range(0,0.2)) = 0.03

        [Header(Arcane Scanlines)]
        _ScanStrength("Scan Strength", Range(0,1)) = 0.15
        _ScanFreq("Scan Frequency", Range(1,250)) = 80
        _ScanSpeed("Scan Speed", Range(-20,20)) = 6

        [Header(Dissolve)]
        _Dissolve("Dissolve Amount", Range(0,1)) = 0
        _DissolveSoft("Dissolve Softness", Range(0.001,0.3)) = 0.06
        _DissolveEdgeColor("Dissolve Edge Color", Color) = (0.3, 1, 0.9, 1)
        _DissolveEdgeGlow("Dissolve Edge Glow", Range(0,8)) = 2.5

        _CullMode ("Cull Mode", Float) = 2
        // UI masking support
        [HideInInspector] _StencilComp("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask("Color Mask", Float) = 15
        [HideInInspector] _ClipRect("Clip Rect", Vector) = (-32767,-32767,32767,32767)
    }

    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Overlay" }

        Pass
        {
            Name "Forward"
            ZTest LEqual
            Cull [_CullMode]
            ZWrite Off
            Blend One OneMinusSrcAlpha
            ColorMask RGB

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            //#include "Assets/Library/PackageCache/com.unity.textmeshpro@53f43edfd2e0"

            // Properties
            sampler2D _MainTex;
            sampler2D _NoiseTex;

            float4 _FaceColor;
            float _FaceDilate;
            float4 _OutlineColor;
            float _OutlineWidth;
            float _OutlineSoftness;

            float _MagicIntensity, _Emission, _Fade;

            float4 _GradTop, _GradMid, _GradBot;
            float _GradAnim;

            float4 _ShimmerColor;
            float _ShimmerStrength, _ShimmerWidth, _ShimmerSpeed, _ShimmerAngle;

            float _NoiseScale, _NoiseSpeed, _Distort;
            float _ScanStrength, _ScanFreq, _ScanSpeed;

            float _Dissolve, _DissolveSoft;
            float4 _DissolveEdgeColor;
            float _DissolveEdgeGlow;

            struct appdata_t
            {
                float4 vertex : POSITION;
                float2 texcoord0 : TEXCOORD0;
                float2 texcoord1 : TEXCOORD1; // TMP data
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                float2 worldXY : TEXCOORD2; // for UI clipping
            };

            // Gradient function
            float3 MagicGradient(float y01)
            {
                float t = saturate(y01);
                float3 a = lerp(_GradBot.rgb, _GradMid.rgb, saturate(t * 2));
                float3 b = lerp(_GradMid.rgb, _GradTop.rgb, saturate((t - 0.5) * 2));
                return lerp(a, b, step(0.5, t));
            }

            float2 Rotate2D(float2 p, float angRad)
            {
                float s = sin(angRad);
                float c = cos(angRad);
                return float2(c*p.x - s*p.y, s*p.x + c*p.y);
            }

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord0;
                o.color = v.color;
                o.worldXY = v.vertex.xy;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y;

                // Noise (distort + dissolve)
                float2 nuv = i.uv * _NoiseScale + float2(t * _NoiseSpeed, t * _NoiseSpeed * 0.73);
                float n = tex2D(_NoiseTex, nuv).r;
                float2 duv = i.uv + (n - 0.5) * _Distort;

                // TMP SDF sampling (alpha channel)
                float4 s = tex2D(_MainTex, duv);
                float sd = s.a;

                // Apply SDF thresholds
                float soft = max(1e-4, _OutlineSoftness * 0.25 + 0.02);
                float face = smoothstep(0.5 - soft + _FaceDilate * 0.05, 0.5 + soft + _FaceDilate * 0.05, sd);

                float outW = _OutlineWidth * 0.08;
                float outline = smoothstep(0.5 - soft - outW, 0.5 + soft - outW, sd) - face;
                outline = saturate(outline);

                // Gradient + shimmer + scan
                float gy = frac(i.uv.y + t * (_GradAnim * 0.08));
                float3 grad = MagicGradient(gy);

                float ang = radians(_ShimmerAngle);
                float2 p = Rotate2D(i.uv - 0.5, ang);
                float band = frac(p.x + t * (_ShimmerSpeed * 0.15));
                float shimmer = smoothstep(0.5 - _ShimmerWidth, 0.5, band) * (1 - smoothstep(0.5, 0.5 + _ShimmerWidth, band));
                shimmer *= _ShimmerStrength;

                float scan = (sin((i.uv.y * _ScanFreq) + t * _ScanSpeed) * 0.5 + 0.5);
                scan = (scan - 0.5) * 2.0 * _ScanStrength;

                // Dissolve
                float cut = _Dissolve;
                float edge = smoothstep(cut - _DissolveSoft, cut + _DissolveSoft, n);
                float edgeGlow = (1.0 - smoothstep(cut, cut + _DissolveSoft * 2.0, n)) * _DissolveEdgeGlow;
                float dissolveAlpha = (1.0 - edge);

                // Final output
                float4 faceCol = _FaceColor * i.color;
                float3 faceRGB = faceCol.rgb * grad + _ShimmerColor.rgb * shimmer;
                faceRGB += faceRGB * scan;

                float3 outRGB = _OutlineColor.rgb + _ShimmerColor.rgb * (shimmer * 0.6);

                float4 col;
                col.rgb = faceRGB * face + outRGB * outline;
                col.rgb += _DissolveEdgeColor.rgb * edgeGlow * (face + outline);

                col.a = saturate((face + outline) * faceCol.a) * dissolveAlpha * _Fade;

                col.rgb *= (1.0 + _Emission * _MagicIntensity * 0.25) * _MagicIntensity;

                return col;
            }
            ENDCG
        }
    }
}
