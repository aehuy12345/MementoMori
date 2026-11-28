Shader "Game/Watercolor Galaxy Skybox" {
Properties {
_MainTex ("Galaxy Texture", 2D) = "black" {}
_Exposure ("Exposure", Range(0,8)) = 1
_Rotation ("Rotation", Range(0,360)) = 0
_Tint ("Tint", Color) = (1,1,1,1)
}
SubShader {
Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
Cull Off ZWrite Off
Pass {
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment Frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
CBUFFER_START(UnityPerMaterial)
float4 _MainTex_TexelSize;
half4 _Tint;
float _Exposure;
float _Rotation;
CBUFFER_END
struct Attributes { float3 positionOS : POSITION; };
struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; };
Varyings Vert(Attributes input) {
Varyings output;
output.positionCS = TransformObjectToHClip(input.positionOS);
output.direction = input.positionOS;
return output;
}
half4 Frag(Varyings input) : SV_Target {
float3 direction = normalize(input.direction);
float longitude = atan2(direction.z, direction.x) / TWO_PI + 0.5 + _Rotation / 360.0;
// Mirror the ordinary image so both hemisphere joins match.
float2 uv = float2(1.0 - abs(frac(longitude)*2.0-1.0), asin(clamp(direction.y,-1.0,1.0))/PI+0.5);
uv = clamp(uv, _MainTex_TexelSize.xy*0.5, 1.0-_MainTex_TexelSize.xy*0.5);
half3 color = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).rgb;
// Converge to one color at each pole to avoid pinching the stars.
half3 pole = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,float2(0.5,uv.y)).rgb;
color = lerp(color,pole,smoothstep(0.96,1.0,abs(direction.y)));
return half4(color*_Tint.rgb*_Exposure,1);
}
ENDHLSL
}
}
}
