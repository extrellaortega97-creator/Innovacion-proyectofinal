// Halo suave alrededor de los objetos que se pueden agarrar (casco invertido, aditivo, brillo en los bordes).
Shader "Parque/Halo"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.82, 0.35, 1)
        _Grosor ("Grosor (m)", Float) = 0.012
        _Alfa ("Alfa", Range(0, 1)) = 0.6
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Halo"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite Off
            Blend SrcAlpha One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Color; float _Grosor; float _Alfa;
            CBUFFER_END
            struct A { float4 pos : POSITION; float3 nrm : NORMAL; };
            struct V { float4 pos : SV_POSITION; float3 nw : TEXCOORD0; float3 vw : TEXCOORD1; };
            V vert(A i)
            {
                V o;
                float3 pw = TransformObjectToWorld(i.pos.xyz);
                float3 nw = normalize(TransformObjectToWorldNormal(i.nrm));
                float3 cw = TransformObjectToWorld(float3(0, 0, 0));
                float3 rad = pw - cw; float lr = length(rad);
                float3 dir = lr > 1e-4 ? rad / lr : nw;
                pw += normalize(nw * 0.6 + dir * 0.4) * _Grosor;
                o.pos = TransformWorldToHClip(pw);
                o.nw = nw; o.vw = GetWorldSpaceViewDir(pw);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float fr = 1 - saturate(abs(dot(normalize(i.nw), normalize(i.vw))));
                return half4(_Color.rgb, _Alfa * (0.35 + 0.65 * fr));
            }
            ENDHLSL
        }
    }
}
