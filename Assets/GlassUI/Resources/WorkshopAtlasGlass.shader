Shader "WishWorkshop/Glass/Atlas Spread"
{
    Properties {
        _MainTex ("Frosted scenery", 2D) = "white" {}
        _FineScene ("Fine scenery", 2D) = "white" {}
        _Folio ("Binding, leaves and ribbon", 2D) = "white" {}
    }
    SubShader
    {
        Cull Off ZTest Always ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _FineScene, _Folio;
            float4 _BookOrigin, _BookFrame, _GlassSize;
            struct Varyings { float4 pos : SV_POSITION; };
            Varyings vert(appdata_base v) { Varyings o; o.pos = UnityObjectToClipPos(v.vertex); return o; }

            fixed4 frag(Varyings i) : SV_Target
            {
                float2 pixel = i.pos.xy;
                #if UNITY_UV_STARTS_AT_TOP
                pixel.y = _GlassSize.y - pixel.y;
                #endif
                float2 delta = pixel - _BookOrigin.xy;
                float2 uv = float2(dot(delta, _BookFrame.xy), dot(delta, _BookFrame.zw));
                clip(min(min(uv.x, 1-uv.x), min(uv.y, 1-uv.y)));
                fixed4 sheet = tex2D(_Folio, float2(uv.x, 1-uv.y));
                clip(sheet.a - .002);
                // The two optical faces are marked in the folio's alpha; its physical binding stays opaque.
                float face = 1 - smoothstep(.015, .14, abs(sheet.a - .69));
                if (face < .001) return fixed4(sheet.rgb, sheet.a * _BookOrigin.z);
                float2 pos = uv * float2(1104, 560);
                float fromSpine = pos.x - 552;
                float across = saturate(abs(fromSpine)/519);
                float crown = 15 * sin(UNITY_PI*across) + 10*across;
                float2 depths = float2(pos.y - (40 - crown), (519 - crown*.60) - pos.y);
                float edgeDepth = min(522-abs(fromSpine), min(depths.x, depths.y));
                float shoulder = saturate(1-edgeDepth/11);
                float gutter = exp(-abs(fromSpine)/23);
                float2 normal = float2(sign(fromSpine) * (.20 * sin(UNITY_PI*across) - .65*gutter), 0);
                if (edgeDepth == depths.x) normal.y += shoulder;
                else if (edgeDepth == depths.y) normal.y -= shoulder;
                else normal.x += sign(fromSpine)*shoulder;
                float2 sampleUV = saturate((pixel + normal * 11 * _BookOrigin.w) * _GlassSize.zw);
                float2 offset = _GlassSize.zw * (5.5 * _BookOrigin.w);
                float3 frost = (tex2D(_MainTex, sampleUV + offset).rgb + tex2D(_MainTex, sampleUV - offset).rgb +
                                tex2D(_MainTex, sampleUV + float2(offset.x,-offset.y)).rgb +
                                tex2D(_MainTex, sampleUV + float2(-offset.x,offset.y)).rgb)*.25;
                float3 scenery = lerp(frost, tex2D(_FineScene, sampleUV).rgb, .12 + shoulder*.26);
                float3 color = lerp(scenery, sheet.rgb, .68 + gutter*.14);
                color *= 1 - .055*exp(-abs(edgeDepth-5)/3.4);
                float lip = exp(-abs(edgeDepth-1.8)/1.4);
                float upperWindow = pow(saturate(1-uv.y),3) * (.55+.45*(1-across));
                color = lerp(color, float3(1,.985,.99), .48*lip + .065*upperWindow);
                return fixed4(lerp(sheet.rgb, color, face), lerp(sheet.a, 1, face)*_BookOrigin.z);
            }
            ENDCG
        }
    }
    Fallback Off
}
