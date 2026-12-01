// Cielo panorámico que mezcla una textura de día y otra de noche (equirectangular 2:1).
// _Mezcla: 0 = día, 1 = noche. _Tinte colorea el cielo (atardecer). Lo controla CicloDiaNoche.cs
Shader "Parque/CieloDiaNoche"
{
    Properties
    {
        _TexDia ("Cielo de día", 2D) = "white" {}
        _TexNoche ("Cielo de noche", 2D) = "black" {}
        _Mezcla ("Mezcla día/noche", Range(0, 1)) = 0
        _Tinte ("Tinte", Color) = (1, 1, 1, 1)
        _Exposicion ("Exposición", Range(0, 3)) = 1
        _Rotacion ("Rotación", Range(0, 360)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _TexDia, _TexNoche;
            float _Mezcla, _Exposicion, _Rotacion;
            fixed4 _Tinte;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float a = radians(_Rotacion), s = sin(a), c = cos(a);
                float3 d = v.vertex.xyz;
                o.dir = float3(c * d.x - s * d.z, d.y, s * d.x + c * d.z);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float2 uv = float2(atan2(d.x, d.z) / (2.0 * UNITY_PI) + 0.5, asin(clamp(d.y, -1.0, 1.0)) / UNITY_PI + 0.5);
                fixed3 dia = tex2Dlod(_TexDia, float4(uv, 0, 0)).rgb;
                fixed3 noche = tex2Dlod(_TexNoche, float4(uv, 0, 0)).rgb;
                fixed3 col = lerp(dia * _Tinte.rgb, noche, _Mezcla) * _Exposicion;
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
