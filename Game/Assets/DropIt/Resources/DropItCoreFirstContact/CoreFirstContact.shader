Shader "DropIt/CoreFirstContact"
{
    Properties
    {
        [NoScaleOffset] _CorePrint("Blender print projection",2D)="black" {}
        _CoreCentre("Analytic centre WS",Vector)=(0,0,0,0)
        _CoreRight("Baked right / width",Vector)=(0.094968,0,0.015042,0)
        _CoreUp("Baked up / height",Vector)=(-0.002273,0.207826,0.014353,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Authored core on existing contact depth"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex CoreVertex
            #pragma fragment CoreFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _CoreCentre;
                float4 _CoreRight;
                float4 _CoreUp;
            CBUFFER_END
            TEXTURE2D(_CorePrint); SAMPLER(sampler_CorePrint);

            struct Attributes { float3 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 printUV : TEXCOORD0; };
            Varyings CoreVertex(Attributes input)
            {
                Varyings output;
                float3 world=TransformObjectToWorld(input.positionOS);
                float3 offset=world-_CoreCentre.xyz;
                output.positionCS=TransformWorldToHClip(world);
                output.printUV=.5+float2(dot(offset,_CoreRight.xyz),dot(offset,_CoreUp.xyz));
                return output;
            }
            half4 CoreFragment(Varyings input) : SV_Target
            {
                const half3 obsidian=half3(.066,.031,.053);
                half4 print=SAMPLE_TEXTURE2D(_CorePrint,sampler_CorePrint,saturate(input.printUV));
                // No Alpha blend or bias. The small anti-aliased atlas rim is
                // only paint; the original target still owns all visual depth.
                return half4(lerp(obsidian,print.rgb,print.a),1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
