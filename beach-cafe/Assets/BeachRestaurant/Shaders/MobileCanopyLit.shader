Shader "BeachRestaurant/MobileCanopyLit"
{
    Properties
    {
        [MainTexture] _BaseMap("Surface", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _CanopyMin("Canopy minimum and underside height", Vector) = (-2.75,2.57,-2.45,0)
        _CanopyMax("Canopy maximum", Vector) = (2.75,2.57,2.45,0)
        _ShadeStrength("Shade strength", Range(0,1)) = 0.86
        _ShadeSoftness("Edge softness in metres", Float) = 0.065
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "MobileCanopyLit"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Back ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float4 _CanopyMin, _CanopyMax;
                float _ShadeStrength, _ShadeSoftness;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 lightmapUV : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 direct : TEXCOORD1;
                half3 ambient : TEXCOORD2;
                float3 shadePosition : TEXCOORD3;
                DECLARE_LIGHTMAP_OR_SH(lightmapUV, vertexSH, 4);
                half3 normalWS : TEXCOORD5;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                half3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                Light sun = GetMainLight();
                output.positionCS = TransformWorldToHClip(positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                OUTPUT_LIGHTMAP_UV(input.lightmapUV, unity_LightmapST, output.lightmapUV);
                OUTPUT_SH(normalWS, output.vertexSH);
                output.normalWS = normalWS;
                output.direct = LightingLambert(sun.color, sun.direction, normalWS);
                output.ambient = SampleSH(normalWS);
                // Intersect the ray toward the sun with the static canopy underside.
                float height = _CanopyMin.y - positionWS.y;
                output.shadePosition = float3(positionWS.xz + sun.direction.xz * (height / max(sun.direction.y, 0.1)), height);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 toMin = input.shadePosition.xy - _CanopyMin.xz;
                float2 toMax = _CanopyMax.xz - input.shadePosition.xy;
                float edge = min(min(toMin.x, toMin.y), min(toMax.x, toMax.y));
                half covered = smoothstep(-_ShadeSoftness, _ShadeSoftness, edge) * step(0.02, input.shadePosition.z);
                half attenuation = 1.0h - covered * _ShadeStrength;
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                half3 indirect = SAMPLE_GI(input.lightmapUV, input.vertexSH, input.normalWS);
                return half4(albedo * (indirect + input.direct * attenuation), 1);
            }
            ENDHLSL
        }
    }
}
