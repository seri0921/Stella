Shader "Stella/Portal Glow"
{
    Properties
    {
        _GlowColor ("Glow Color", Color) = (1, 0.32, 0.82, 1)
        _Intensity ("Intensity", Range(0, 3)) = 1.1
        _Width ("Width", Range(0.05, 0.28)) = 0.27
        _PulsePeriod ("Pulse Period", Float) = 1.8
        _MinimumBrightness ("Minimum Brightness", Range(0, 1)) = 0.65
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        Blend One One
        ColorMask RGB

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _GlowColor;
            float _Intensity;
            float _Width;
            float _PulsePeriod;
            float _MinimumBrightness;

            struct Interpolators
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Interpolators vert(appdata_base input)
            {
                Interpolators output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord.xy;
                return output;
            }

            float4 frag(Interpolators input) : SV_Target
            {
                float radius = length((input.uv - 0.5) * 2.0);
                float distanceFromRing = abs(radius - 0.71);
                float halo = 1.0 - smoothstep(0.0, _Width, distanceFromRing);
                float core = 1.0 - smoothstep(0.0, _Width * 0.24, distanceFromRing);
                float phase = _Time.y * (6.2831853 / max(_PulsePeriod, 0.1));
                float pulse = lerp(_MinimumBrightness, 1.0, 0.5 + 0.5 * cos(phase));
                float brightness = _Intensity * (0.62 * halo + 0.38 * core) * pulse;
                return float4(_GlowColor.rgb * brightness, 0.0);
            }
            ENDCG
        }
    }
}
