Shader "Custom/CavernWall" {
    Properties {
        _Color ("Cor Base", Color) = (0.4, 0.3, 0.2, 1)
        _NoiseScale ("Escala do Ruído", Range(0.1, 50)) = 5.0
        _NoiseIntensity ("Intensidade do Ruído", Range(0, 0.3)) = 0.15
    }
    
    SubShader {
        Tags { 
            "RenderType"="Opaque" 
            "Queue"="Geometry"
        }
        
        CGPROGRAM
        #pragma surface surf Standard
        #pragma target 3.0

        fixed4 _Color;
        float _NoiseScale;
        float _NoiseIntensity;

        struct Input {
            float2 uv_MainTex;
            float3 worldPos;
        };

        // Função de ruído simples e eficiente
        float simpleNoise(float3 p) {
            return frac(sin(dot(p, float3(127.1, 311.7, 74.2))) * 43758.5453);
        }

        float smoothNoise(float3 p) {
            float3 i = floor(p);
            float3 f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            
            float n00 = lerp(simpleNoise(i), simpleNoise(i + float3(1,0,0)), f.x);
            float n01 = lerp(simpleNoise(i + float3(0,1,0)), simpleNoise(i + float3(1,1,0)), f.x);
            float n10 = lerp(simpleNoise(i + float3(0,0,1)), simpleNoise(i + float3(1,0,1)), f.x);
            float n11 = lerp(simpleNoise(i + float3(0,1,1)), simpleNoise(i + float3(1,1,1)), f.x);
            
            return lerp(lerp(n00, n01, f.y), lerp(n10, n11, f.y), f.z);
        }

        void surf (Input IN, inout SurfaceOutputStandard o) {
            // Gerar ruído baseado na posição mundial
            float noiseValue = smoothNoise(IN.worldPos * _NoiseScale);
            
            // Aplicar variação sutil na cor
            float brightnessVariation = 1.0 + (noiseValue - 0.5) * _NoiseIntensity * 2.0;
            fixed3 finalColor = _Color.rgb * brightnessVariation;
            
            o.Albedo = finalColor;
            o.Metallic = 0.0;
            o.Smoothness = 0.1; // Um pouco de suavidade para refletir mínimamente a luz
            o.Alpha = _Color.a;
        }
        ENDCG
    }
    FallBack "Standard"
}