Shader "Siegebound/Diorama" {
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
 Pass {
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct Input {
 float3 positionOS:POSITION;
 float3 normalOS:NORMAL;
 half4 color:COLOR;
 UNITY_VERTEX_INPUT_INSTANCE_ID
 };
 struct Output { float4 positionCS:SV_POSITION; half3 tint:COLOR; };
 Output vert(Input v) {
 UNITY_SETUP_INSTANCE_ID(v);
 Output o;
 float3 p=TransformObjectToWorld(v.positionOS);
 float3 n=TransformObjectToWorldNormal(v.normalOS);
 half light=saturate(dot(n,normalize(float3(-.5,.85,-.35))));
 o.tint=v.color.rgb*(half3(.44,.52,.64)+light*half3(.78,.68,.48));
 o.positionCS=TransformWorldToHClip(p);
 return o;
 }
 half4 frag(Output i):SV_Target { return half4(i.tint,1); }
 ENDHLSL
 }
 }
}
