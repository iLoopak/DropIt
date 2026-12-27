Shader "DropIt/CampaignSky"
{
    Properties
    {
        [NoScaleOffset] _DaySky("Current opaque plate",2D)="gray" {}
        [NoScaleOffset] _FarHighrise("Current distant layer",2D)="black" {}
        [NoScaleOffset] _NearHighrise("Current near layer",2D)="black" {}
        [NoScaleOffset] _NextBase("Adjacent opaque plate",2D)="gray" {}
        [NoScaleOffset] _NextFar("Adjacent distant layer",2D)="black" {}
        [NoScaleOffset] _NextNear("Adjacent near layer",2D)="black" {}
        [NoScaleOffset] _FluidA("Current contained fluid data",2D)="black" {}
        [NoScaleOffset] _FluidB("Adjacent contained fluid data",2D)="black" {}
        _FlowMotion("Clock, mask allocation A/B",Vector)=(0,0,0,0)
        _PlateFrame("Viewport scale and inverse atlas size",Vector)=(0,0,0,0)
        _CityPan("Current offsets in atlas units",Vector)=(0,0,0,0)
        _NextPan("Adjacent offsets in atlas units",Vector)=(0,0,0,0)
        _InkStages("Opt-in ink applies only to actual Tower phase",Vector)=(0,0,0,0)
        _JourneyBlend("Band blend",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+25" }
        Pass
        {
            Name "Journey plates"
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
                float4 _NextPan;
                float4 _InkStages;
                float4 _FlowMotion;
                float _JourneyBlend;
            CBUFFER_END

            TEXTURE2D(_DaySky); SAMPLER(sampler_DaySky);
            TEXTURE2D(_FarHighrise); SAMPLER(sampler_FarHighrise);
            TEXTURE2D(_NearHighrise); SAMPLER(sampler_NearHighrise);
            TEXTURE2D(_NextBase); SAMPLER(sampler_NextBase);
            TEXTURE2D(_NextFar); SAMPLER(sampler_NextFar);
            TEXTURE2D(_NextNear); SAMPLER(sampler_NextNear);
            TEXTURE2D(_FluidA); SAMPLER(sampler_FluidA);
            TEXTURE2D(_FluidB); SAMPLER(sampler_FluidB);

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings PlateVertex(Attributes input)
            {
                Varyings output;
                output.positionCS=TransformObjectToHClip(input.positionOS);
                output.uv=input.uv;
                return output;
            }

            half3 Molten(half3 under,half4 basin)
            {
                // Both velocity bands are advection along the baked channels.
                // Opacity is authored, never moved or broadened by the clock.
                if(basin.a<=0)return under;
                float side=abs(basin.g*2-1);
                const float tau=6.28318530718;
                float slope=.28*side*side+.052*sin(tau*(basin.r*1.72+basin.g*.63));
                float crest=smoothstep(.20,.84,.5+.5*sin(tau*(4*basin.r-_FlowMotion.x+slope)));
                float film=smoothstep(.43,.88,.5+.5*sin(tau*(9*basin.r-2*_FlowMotion.x+.61*basin.g)));
                float filament=1-smoothstep(.036,.131,abs(basin.g*2-1-.095*sin(tau*(3*basin.r-.36+basin.g*.45))));
                float splinters=smoothstep(.41,.85,.5+.5*sin(tau*(13*basin.r-3*_FlowMotion.x+.69*basin.g)));
                float heat=saturate(.148+.387*crest+.155*film+.11*basin.b+.26*filament*splinters);
                half3 lava=lerp(half3(.102,.017,.007),half3(.484,.144,.035),heat);
                return lerp(under,lava,basin.a*(.82-.35*smoothstep(.25,1,side)));
            }

            half3 MixStack(Varyings input,half3 sky,half4 farLayer,half4 nearLayer,float ink,half4 basin)
            {
                if(ink>.5)
                {
                    const half3 luma=half3(.2126,.7152,.0722);
                    half light=saturate((dot(sky,luma)-.20)*2.12);
                    sky=lerp(half3(.28,.088,.024),half3(.88,.52,.30),light);
                    float2 sunUV=(input.uv-float2(.77,.65))*float2(_PlateFrame.x*_PlateFrame.w/(_PlateFrame.y*_PlateFrame.z),1);
                    half sun=1-smoothstep(.096,.104,length(sunUV));
                    sky=lerp(sky,half3(.93,.65,.36),sun*.52);
                    farLayer.rgb=lerp(half3(.24,.10,.14),half3(.63,.35,.32),saturate(dot(farLayer.rgb,luma)*1.75));
                    nearLayer.rgb=lerp(half3(.13,.055,.10),half3(.49,.23,.26),saturate(dot(nearLayer.rgb,luma)*1.64));
                    float2 grain=frac(input.positionCS.xy/6)-.5;
                    half spot=1-smoothstep(.085,.24,length(grain));
                    sky*=1-spot*.065;
                }
                return lerp(Molten(lerp(sky,farLayer.rgb,farLayer.a),basin),nearLayer.rgb,nearLayer.a);
            }

            half4 PlateFragment(Varyings input) : SV_Target
            {
                float2 uv=(2*input.uv-1)*_PlateFrame.xy+.5;
                float2 farUV=uv-_CityPan.xy*_PlateFrame.zw;
                half4 basin=0;
                if(_FlowMotion.y>.5)basin=SAMPLE_TEXTURE2D(_FluidA,sampler_FluidA,farUV);
                half3 current=MixStack(input,SAMPLE_TEXTURE2D(_DaySky,sampler_DaySky,uv).rgb,
                    SAMPLE_TEXTURE2D(_FarHighrise,sampler_FarHighrise,farUV),
                    SAMPLE_TEXTURE2D(_NearHighrise,sampler_NearHighrise,uv-_CityPan.zw*_PlateFrame.zw),_InkStages.x,basin);
                if(_JourneyBlend<=0)return half4(current,1);
                farUV=uv-_NextPan.xy*_PlateFrame.zw;
                basin=0;
                if(_FlowMotion.z>.5)basin=SAMPLE_TEXTURE2D(_FluidB,sampler_FluidB,farUV);
                half3 neighbor=MixStack(input,SAMPLE_TEXTURE2D(_NextBase,sampler_NextBase,uv).rgb,
                    SAMPLE_TEXTURE2D(_NextFar,sampler_NextFar,farUV),
                    SAMPLE_TEXTURE2D(_NextNear,sampler_NextNear,uv-_NextPan.zw*_PlateFrame.zw),_InkStages.y,basin);
                // Both opaque triplets are resolved before the fade. No holes,
                // light from the quad, or duplicated geometry between phases.
                return half4(lerp(current,neighbor,saturate(_JourneyBlend)),1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
