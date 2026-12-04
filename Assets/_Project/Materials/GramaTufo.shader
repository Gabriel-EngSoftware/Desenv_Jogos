Shader "Cozy/GramaTufo"
{
    Properties
    {
        _MainTex ("Textura Tufo", 2D) = "white" {}
        _Cutoff ("Corte Alfa", Range(0.05, 0.95)) = 0.42
        _CorBase ("Cor Base", Color) = (0.45, 0.67, 0.24, 1)
        _CorPonta ("Cor Ponta", Color) = (0.70, 0.88, 0.36, 1)
        _VentoForca ("Forca Vento", Range(0, 0.3)) = 0.06
        _VentoVel ("Velocidade Vento", Range(0, 6)) = 2.1
    }

    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float fogFactor : TEXCOORD1;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half _Cutoff;
                half4 _CorBase;
                half4 _CorPonta;
                float _VentoForca;
                float _VentoVel;
            CBUFFER_END

            float4 _GramaJogadores[4];
            int _GramaQtd;
            float4 _GramaObstaculos[24];
            int _GramaObsQtd;

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                float peso = v.uv.y * v.uv.y;

                // Vento suave
                float onda = sin(_Time.y * _VentoVel + posWS.x * 1.15 + posWS.z * 0.90) * _VentoForca;
                posWS.xz += float2(1.0, 0.45) * onda * peso;

                // Jogadores abrem caminho na grama
                int qJog = min(_GramaQtd, 4);
                for (int i = 0; i < qJog; i++)
                {
                    float2 d = posWS.xz - _GramaJogadores[i].xz;
                    float dist2 = dot(d, d);
                    float raio = 0.85;
                    if (dist2 < raio * raio && dist2 > 0.0001)
                    {
                        float dist = sqrt(dist2);
                        float f = 1.0 - dist / raio;
                        posWS.xz += (d / dist) * (f * 0.36 * peso);
                        posWS.y -= f * 0.10 * peso;
                    }
                }

                // Vasos e decoracoes colocados amassam a grama embaixo
                int qObs = min(_GramaObsQtd, 24);
                for (int j = 0; j < qObs; j++)
                {
                    float2 d = posWS.xz - _GramaObstaculos[j].xz;
                    float dist2 = dot(d, d);
                    float r2 = _GramaObstaculos[j].w;
                    if (dist2 < r2)
                    {
                        float f = 1.0 - saturate(dist2 / max(r2, 0.01));
                        posWS.y -= f * 0.24 * v.uv.y;
                        if (dist2 > 0.0001)
                            posWS.xz += normalize(d) * (f * 0.16 * peso);
                    }
                }

                o.positionHCS = TransformWorldToHClip(posWS);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.fogFactor = ComputeFogFactor(o.positionHCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                clip(tex.a - _Cutoff);

                half3 cor = lerp(_CorBase.rgb, _CorPonta.rgb, saturate(i.uv.y)) * tex.rgb;
                Light luz = GetMainLight();
                half3 amb = SampleSH(half3(0, 1, 0));
                half ndl = saturate(luz.direction.y * 0.5h + 0.5h);
                half3 lit = cor * (luz.color * (ndl * 0.65h + 0.35h) + amb * 0.55h);
                lit = MixFog(lit, i.fogFactor);
                return half4(lit, 1);
            }
            ENDHLSL
        }
    }
}
