Shader "WishWorkshop/Glass/LiquidSurface"
{
    Properties { _MainTex ("Blurred camera", 2D) = "white" {} }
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
            sampler2D _MainTex;
            float4 _GlassRect, _GlassSize, _GlassScale, _GlassTint, _GlassPointer;
            struct v2f { float4 position : SV_POSITION; };
            v2f vert(appdata_base v) { v2f o; o.position = UnityObjectToClipPos(v.vertex); return o; }
            float boxDistance(float2 p, float2 halfSize, float r)
            {
                float2 q = abs(p) - halfSize + r;
                return length(max(q, 0.0)) + min(max(q.x,q.y), 0.0) - r;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float2 pixel = i.position.xy;
                #if UNITY_UV_STARTS_AT_TOP
                    pixel.y = _GlassSize.y - pixel.y;
                #endif
                float2 p = pixel - _GlassRect.xy, h = _GlassRect.zw;
                float s = _GlassScale.y, r = min(_GlassScale.x, min(h.x,h.y));
                float d = boxDistance(p,h,r);
                float cover = 1.0 - smoothstep(-.85,.65,d);
                float sd = boxDistance(p + float2(0,3.8*s),h,r);
                float shadow = .26 * _GlassScale.w * exp(-max(sd,0.0)/max(3.4*s,1.0));
                if (cover < .001) return fixed4(.42,.18,.28,shadow);
                float2 n = float2(boxDistance(p+float2(.6,0),h,r)-boxDistance(p-float2(.6,0),h,r),
                                  boxDistance(p+float2(0,.6),h,r)-boxDistance(p-float2(0,.6),h,r));
                n /= max(.01,length(n));
                float depth = max(0.0,-d) / max(.01,s);
                float bevelWidth = clamp(min(h.x,h.y)/s * .37, 5.0, 15.0);
                float slope = 1.0-smoothstep(0.0,bevelWidth,depth);
                // The nearly flat centre slightly magnifies; the curved shoulder bends a wider neighborhood.
                float2 uv = saturate((pixel - p*.011 - n*slope*s*(6.5+bevelWidth*1.20)) * _GlassSize.zw);
                fixed3 scene = tex2D(_MainTex,uv).rgb;
                float top = saturate(.5 + p.y / (2.0*h.y));
                float along = saturate(.5 + p.x / (2.0*h.x));
                float gleam = saturate(dot(n,normalize(float2(-.55,.84))));
                float back = saturate(dot(n,normalize(float2(.74,-.67))));
                float keyTop = saturate(n.y*.87 - n.x*.32);
                float keyBottom = saturate(-n.y*.88 + n.x*.27);
                float locality = .52 + .48 * pow(saturate(1.0 - along), 1.6);
                float sheen = (.11*pow(top,3.2) + .035*top) * (.63 + .37*(1.0-along));
                float density = _GlassScale.z;
                fixed3 color = lerp(scene, _GlassTint.rgb, density);
                color = lerp(color, fixed3(1.0,.96,.98), sheen);
                // Interior lower rim casts a narrow dark reflection, followed by a soft transmitted streak.
                float innerShade = exp(-pow(abs(depth-3.3)/2.0,2.0)) * (.13+.69*keyBottom);
                float fold = exp(-pow(abs(depth-6.2)/2.7,2.0)) * (.23+.77*keyTop) * locality;
                color = lerp(color, fixed3(.62,.30,.42), .23*innerShade + .055*slope*(1.0-gleam));
                float outer = 1.0 - smoothstep(.35,1.72,depth);
                float lip = exp(-pow(abs(depth-2.9)/2.55,2.0)) * keyTop * locality;
                float caustic = exp(-pow(abs(depth-5.85)/1.5,2.0)) * keyBottom * (.32+.68*along);
                float pointer = exp(-distance(pixel,_GlassPointer.xy)/max(42.0*s,1.0));
                float shine = outer*(.35+.51*gleam+.25*back) + .34*lip + .12*fold +
                              .31*caustic + .10*slope*gleam + .09*slope*pointer;
                color = lerp(color, fixed3(1.0,.975,.985), saturate(shine));
                return fixed4(color,cover + (1.0-cover)*shadow);
            }
            ENDCG
        }
    }
    Fallback Off
}
