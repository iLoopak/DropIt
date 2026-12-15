Shader "DropIt/TowerSky"
{
    Properties
    {
        [NoScaleOffset] _DaySky("Day sky",2D)="gray" {}
        [NoScaleOffset] _FarHighrise("Distant skyline",2D)="black" {}
        [NoScaleOffset] _NearHighrise("Neighboring tower roofs",2D)="black" {}
        _PlateFrame("Viewport scale and inverse atlas size",Vector)=(0,0,0,0)
        _CityPan("Layer offsets in atlas units",Vector)=(0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+25" }
        Pass
        {
            Name "Skyline plate"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex PlateVertex
            #pragma fragment PlateFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _PlateFrame;
                float4 _CityPan;
            CBUFFER_END
            TEXTURE2D(_DaySky); SAMPLER(sampler_DaySky);
            TEXTURE2D(_FarHighrise); SAMPLER(sampler_FarHighrise);
            TEXTURE2D(_NearHighrise); SAMPLER(sampler_NearHighrise);

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings PlateVertex(Attributes input)
            {
                Varyings output;
                output.positionCS=TransformObjectToHClip(input.positionOS);
                output.uv=input.uv;
                return output;
            }
            half4 PlateFragment(Varyings input) : SV_Target
            {
                float2 uv=(2*input.uv-1)*_PlateFrame.xy+.5;
                half3 sky=SAMPLE_TEXTURE2D(_DaySky,sampler_DaySky,uv).rgb;
                half4 farCity=SAMPLE_TEXTURE2D(_FarHighrise,sampler_FarHighrise,uv-_CityPan.xy*_PlateFrame.zw);
                half4 nearCity=SAMPLE_TEXTURE2D(_NearHighrise,sampler_NearHighrise,uv-_CityPan.zw*_PlateFrame.zw);
                return half4(lerp(lerp(sky,farCity.rgb,farCity.a),nearCity.rgb,nearCity.a),1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
