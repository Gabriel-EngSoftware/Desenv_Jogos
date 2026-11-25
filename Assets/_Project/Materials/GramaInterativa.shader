Shader "Custom/GramaInterativa"
{
    Properties
    {
        _CorBase ("Cor Base (Chao)", Color) = (0.76, 0.94, 0.59, 1)
        _CorPonta ("Cor Ponta", Color) = (0.46, 0.82, 0.29, 1)
        _VentoForca ("Forca do Vento", Range(0, 0.2)) = 0.048
        _RaioEmpurrao ("Raio do Jogador", Range(0.2, 2.0)) = 0.90
        _ForcaEmpurrao ("Forca de Curvatura", Range(0, 0.6)) = 0.26
        _NormalForca ("Influencia da Normal", Range(0, 1)) = 0.65
        _ContrasteLuz ("Contraste da Luz", Range(0, 1)) = 0.40
        _BrilhoPonta ("Translucidez Solar", Range(0, 0.5)) = 0.14
        _VariacaoTom ("Variacao de Tom por Tufo", Range(0, 0.3)) = 0.12
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half grad : TEXCOORD0;
                half3 lightCol : TEXCOORD1;
                half tom : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _CorBase;
                half4 _CorPonta;
                float _VentoForca;
                float _RaioEmpurrao;
                float _ForcaEmpurrao;
                float _NormalForca;
                float _ContrasteLuz;
                float _BrilhoPonta;
                float _VariacaoTom;
            CBUFFER_END

            float4 _GramaJogadores[4];
            int _GramaQtd;
            float4 _GramaObstaculos[24];
            int _GramaObsQtd;

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);

                if (_GramaObsQtd > 0)
                {
                    for (int j = 0; j < 24; j++)
                    {
                        if (j >= _GramaObsQtd) break;
                        float2 dObs = posWS.xz - _GramaObstaculos[j].xz;
                        if (dot(dObs, dObs) < _GramaObstaculos[j].w)
                        {
                            output.positionCS = float4(0, 0, -2, 1);
                            output.grad = 0;
                            output.lightCol = 0;
                            output.tom = 0;
                            return output;
                        }
                    }
                }

                float h = saturate(input.uv.y);
                float peso = h * h;

                float onda = sin(_Time.y * 2.2 + posWS.x * 0.85 + posWS.z * 0.65);
                float2 bendXZ = float2(0.85, 0.52) * (onda * _VentoForca * peso);

                if (_GramaQtd > 0)
                {
                    float raioSq = _RaioEmpurrao * _RaioEmpurrao;
                    for (int i = 0; i < 4; i++)
                    {
                        if (i >= _GramaQtd) break;
                        float2 diff = posWS.xz - _GramaJogadores[i].xz;
                        float distSq = dot(diff, diff);
                        if (distSq < raioSq)
                        {
                            float dist = sqrt(max(distSq, 0.00001));
                            float mask = 1.0 - smoothstep(0.05, _RaioEmpurrao, dist);
                            float dy = abs(posWS.y - _GramaJogadores[i].y);
                            mask *= 1.0 - smoothstep(0.5, 1.4, dy);
                            bendXZ += (diff / dist) * (mask * _ForcaEmpurrao * peso);
                            posWS.y -= mask * _ForcaEmpurrao * 0.38 * peso;
                        }
                    }
                }

                posWS.xz += bendXZ;

                float3 nBase = normalize(lerp(float3(0, 1, 0), input.normalOS, _NormalForca * h));
                float3 normalWS = normalize(nBase + float3(bendXZ.x, 0.0, bendXZ.y) * (2.2 * _NormalForca));

                Light mainLight = GetMainLight();
                half sky = (half)saturate(normalWS.y * 0.5 + 0.5);
                half3 ambient = half3(unity_SHAr.w, unity_SHAg.w, unity_SHAb.w) * lerp(0.80h, 1.04h, sky);
                half rawNdl = dot(normalWS, mainLight.direction);
                half ndlStylized = lerp(rawNdl * 0.5h + 0.5h, saturate(rawNdl), (half)_ContrasteLuz);
                half ndlUp = saturate(dot(half3(0, 1, 0), mainLight.direction));
                half ndl = lerp(ndlUp, ndlStylized, (half)(_NormalForca * h));

                half rim = saturate(dot(-normalWS, mainLight.direction)) * (half)(h * _BrilhoPonta);
                output.lightCol = min(ambient * 0.78h + mainLight.color * (ndl * 0.68h + rim), half3(1.10h, 1.10h, 1.10h));
                output.grad = (half)h;
                output.tom = input.color.r;

                output.positionCS = TransformWorldToHClip(posWS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half3 col = lerp(_CorBase.rgb, _CorPonta.rgb, input.grad);
                half t = (input.tom - 0.5h) * (half)_VariacaoTom * 2.0h;
                col *= 1.0h + t;
                col.b *= 1.0h - t * 0.8h;
                return half4(col * input.lightCol, 1.0h);
            }
            ENDHLSL
        }
    }
}
