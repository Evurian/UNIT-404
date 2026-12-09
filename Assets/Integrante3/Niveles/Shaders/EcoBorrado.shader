// Nivel 8, el Archivo: "Ecos de las siete culturas" (GDD). El fondo son tiras de paisaje de los niveles 1-7 a medio
// borrar: su propio albedo, apagado y teñido de violeta, comido por manchas de tinta (ruido) que crecen hacia los
// extremos de cada fragmento y hacia arriba. Donde se corta queda un borde de tinta con un leve brillo violeta.
// URP 17 (Unity 6). Sin sombras: es fondo lejano dentro de la bruma.
Shader "UNIT404/Archivo/EcoBorrado"
{
    Properties
    {
        _BaseMap ("Albedo del paisaje original", 2D) = "white" {}
        _Tinte ("Tinte del recuerdo", Color) = (0.82, 0.76, 1.0, 1)
        _Desaturar ("Desaturar", Range(0, 1)) = 0.65
        _Luz ("Brillo propio", Range(0, 1)) = 0.6
        _Niebla ("Cuánta bruma les afecta", Range(0, 1)) = 0.45
        _Vetas ("Vetas y estratos de roca (bases)", Range(0, 1)) = 0
        _Borrado ("Cuánto queda (más = más entero)", Range(0, 1)) = 0.55
        _Mancha ("Tamaño de mancha (m)", Float) = 7
        _Tramo ("Tramo X del fragmento (x0, x1) y altura (y0, alto)", Vector) = (0, 60, 0, 30)
        _ColorBorde ("Tinta del borde", Color) = (0.03, 0.02, 0.05, 1)
        [HDR] _BrilloBorde ("Brillo del borde", Color) = (0.55, 0.25, 1.1, 1)
        _AnchoBorde ("Ancho del borde", Range(0.005, 0.2)) = 0.05
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "AlphaTest" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _Tinte;
            half _Desaturar;
            half _Luz;
            half _Niebla;
            half _Vetas;
            half _Borrado;
            float _Mancha;
            float4 _Tramo;
            half4 _ColorBorde;
            half4 _BrilloBorde;
            half _AnchoBorde;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS   : NORMAL;
            float2 uv         : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv         : TEXCOORD0;
            float3 positionWS : TEXCOORD1;
            float3 normalWS   : TEXCOORD2;
            half   fog        : TEXCOORD3;
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };

        float Hash(float3 p)
        {
            p = frac(p * 0.3183099 + 0.1);
            p *= 17.0;
            return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
        }

        float Ruido(float3 x)
        {
            float3 i = floor(x), f = frac(x);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                        lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
        }

        float Manchas(float3 p)
        {
            float s = 0.0, a = 0.5;
            for (int k = 0; k < 4; k++) { s += a * Ruido(p); p = p * 2.03 + 11.7; a *= 0.5; }
            return s / 0.9375;
        }

        Varyings Vert(Attributes a)
        {
            Varyings o = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(a);
            UNITY_TRANSFER_INSTANCE_ID(a, o);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.positionWS = TransformObjectToWorld(a.positionOS.xyz);
            o.normalWS = TransformObjectToWorldNormal(a.normalOS);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.uv = TRANSFORM_TEX(a.uv, _BaseMap);
            return o;
        }

        // > 0 se queda; cerca de 0 es el borde de tinta; < 0 se descarta.
        half Queda(float3 p)
        {
            float t = saturate((p.x - _Tramo.x) / max(_Tramo.y - _Tramo.x, 0.01));
            float extremos = abs(t - 0.5) * 2.0;                       // 0 en el centro del fragmento, 1 en sus puntas
            float arriba = saturate((p.y - _Tramo.z) / max(_Tramo.w, 0.01));
            float tinta = 0.5 * Manchas(p / _Mancha) + 0.38 * extremos * extremos + 0.22 * arriba;
            return _Borrado - tinta;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            Varyings vert(Attributes a)
            {
                Varyings o = Vert(a);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half q = Queda(i.positionWS);
                clip(q);
                half3 alb = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half gris = dot(alb, half3(0.299, 0.587, 0.114));
                half3 recuerdo = lerp(alb, gris.xxx, _Desaturar) * _Tinte.rgb;
                float3 p = i.positionWS;
                half veta = 0.55 + 0.6 * Manchas(p / 1.7) + 0.18 * sin(p.y * 2.3 + Manchas(p / 6.0) * 6.0);   // grano y estratos
                recuerdo *= lerp(1.0, veta, _Vetas);
                Light luz = GetMainLight();
                half difusa = saturate(dot(normalize(i.normalWS), luz.direction)) * 0.6 + 0.4;
                half3 c = recuerdo * (difusa * luz.color * (1.0 - _Luz) + _Luz);
                half borde = 1.0 - smoothstep(0.0, _AnchoBorde, q);
                c = lerp(c, _ColorBorde.rgb, borde) + _BrilloBorde.rgb * borde * borde * 0.6;
                c = lerp(c, MixFog(c, i.fog), _Niebla);      // se ven a través de la bruma, como un recuerdo
                return half4(c, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            Cull Off
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            half frag(Varyings i) : SV_Target
            {
                clip(Queda(i.positionWS));
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            half4 frag(Varyings i) : SV_Target
            {
                clip(Queda(i.positionWS));
                return half4(normalize(i.normalWS), 0);
            }
            ENDHLSL
        }
    }
}
