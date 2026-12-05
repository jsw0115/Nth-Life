// 3D 캐릭터용 부드러운 툰 셰이더 (Built-in 렌더러). 결정 302·304.
// 동물의 숲 같은 말랑한 느낌: 그림자는 어두운 색이 아니라 같은 색의 연한 분홍빛, 경계는 넓게 번지고,
// 외곽선은 아주 얇고 자기 색보다 조금 진한 색이에요. 빛 방향은 고정이에요(왼쪽 위 앞).
Shader "NthLife/Toon"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Shade ("Shade", Color) = (0.84, 0.76, 0.84, 1)
        _OutlineColor ("Outline Color", Color) = (0.36, 0.26, 0.24, 1)
        _Outline ("Outline Width", Float) = 0.0065
        _Rim ("Rim Light", Float) = 0.14
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        // 외곽선: 뒷면만 그리면서 법선 방향으로 부풀려요. 색은 칠한 색을 진하게.
        Pass
        {
            Name "OUTLINE"
            Cull Front
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            fixed4 _OutlineColor;
            float _Outline;

            struct v2f { float4 pos : SV_POSITION; };

            v2f vert(appdata_base v)
            {
                v2f o;
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 normal = normalize(UnityObjectToWorldNormal(v.normal));
                o.pos = UnityWorldToClipPos(world + normal * _Outline);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return fixed4(lerp(_Color.rgb * 0.62, _OutlineColor.rgb, 0.22), 1);
            }
            ENDCG
        }

        Pass
        {
            Name "TOON"
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            fixed4 _Shade;
            float _Rim;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 view : TEXCOORD1;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.view = normalize(_WorldSpaceCameraPos - world);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float3 light = normalize(float3(-0.5, 0.7, -0.7));
                float lit = dot(n, light);
                float band = smoothstep(-0.35, 0.45, lit);
                float sky = n.y * 0.5 + 0.5;
                fixed3 shade = _Color.rgb * _Shade.rgb * (0.94 + 0.06 * sky);
                fixed3 color = lerp(shade, _Color.rgb, band);
                float rim = pow(1.0 - saturate(dot(n, normalize(i.view))), 3.0);
                color += rim * _Rim * saturate(lit + 0.7);
                return fixed4(color, 1);
            }
            ENDCG
        }
    }
}
