Shader "WishWorkshop/Glass/Dialogue Lens"
{
    Properties {
        _MainTex ("Frosted scenery", 2D) = "white" {}
        _FineScene ("Fine scenery", 2D) = "white" {}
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
            sampler2D _MainTex, _FineScene;
            float4 _GlassRect, _GlassSize, _GlassScale, _GlassTint, _GlassPointer, _LensOptions;
            struct Varyings { float4 position : SV_POSITION; };
            Varyings vert(appdata_base v) { Varyings o; o.position = UnityObjectToClipPos(v.vertex); return o; }

            float roundedDistance(float2 p, float2 halfSize, float radius)
            {
                float2 q = abs(p) - halfSize + radius;
                return length(max(q, 0.0)) + min(max(q.x,q.y),0.0) - radius;
            }
            float band(float depth, float center, float width)
            {
                float x = (depth-center)/width;
                return exp(-x*x);
            }
            float grain(float2 cell)
            {
                float3 p = frac(float3(cell.xyx)*float3(.1031,.1030,.0973));
                p += dot(p,p.yzx+33.33);
                return frac((p.x+p.y)*p.z)-.5;
            }
            float4 frag(Varyings i):SV_Target
            {
                float2 pixel = i.position.xy;
                #if UNITY_UV_STARTS_AT_TOP
                    pixel.y = _GlassSize.y - pixel.y;
                #endif
                float scale = max(.05,_GlassScale.y);
                float2 p = (pixel - _GlassRect.xy) / scale;
                float2 halfSize = _GlassRect.zw / scale;
                float radius = min(_GlassScale.x/scale,min(halfSize.x,halfSize.y));
                float button = _LensOptions.x, pressed = _LensOptions.y;
                float distanceToEdge = roundedDistance(p,halfSize,radius);
                float aa = max(fwidth(distanceToEdge),.4);
                float coverage = 1-smoothstep(-.5*aa,.5*aa,distanceToEdge);

                float lift = lerp(7.0,4.4,button)*(1-.46*pressed);
                float cast = max(0,roundedDistance(p+float2(0,lift),halfSize,radius));
                float contact = max(0,roundedDistance(p+float2(0,lift*.47),halfSize,radius));
                float shadow = _GlassScale.w*(.15*exp(-cast*cast/85.0)+.14*exp(-contact*contact/11.0));
                float3 shadowColor=float3(.36,.29,.32);
                if (coverage<.001) return float4(shadowColor,shadow * _LensOptions.z);

                // A circular shoulder joins the flat face. Its normal sets both refraction and reflection.
                float depth = max(0,-distanceToEdge);
                float shoulder = lerp(13.5,10.0,button)*(1-.16*pressed);
                float2 q = abs(p)-halfSize+radius;
                float2 dir = max(q,0.0);
                dir = dot(dir,dir)>.0001 ? normalize(dir) : (q.x>q.y ? float2(1,0):float2(0,1));
                dir *= sign(p);
                float edgeNormal = saturate(1-depth/shoulder);
                float3 normal = float3(dir*edgeNormal,sqrt(saturate(1-edgeNormal*edgeNormal)));
                float3 transmitted = refract(float3(0,0,-1),normal,1.0/1.46);
                float2 ray = transmitted.xy/max(.28,-transmitted.z);
                float2 uv = saturate((pixel + (ray*shoulder*1.28-p*.0035)*scale) * _GlassSize.zw);

                float2 cell=floor(p*scale);
                float roughness=grain(cell);
                float2 jitter=float2(roughness,grain(cell+float2(31,17))) * _GlassSize.zw * .85;
                float3 fine = tex2D(_FineScene,uv+jitter).rgb;
                float3 frost = tex2D(_MainTex,uv).rgb;
                float3 color = lerp(fine,frost,lerp(.29,.42,button)+.15*edgeNormal);
                color = lerp(color,_GlassTint.rgb,_GlassScale.z);
                color += roughness*(.011+.003*button);

                // A soft window above the bench leaves a dark upper shoulder and a bright lower lip.
                float across = saturate(.5+p.x/(2*halfSize.x));
                float vertical = saturate(.5+p.y/(2*halfSize.y));
                float top = saturate(dir.y*.97-dir.x*.22);
                float bottom = saturate(-dir.y*.94+dir.x*.15);
                float sides = abs(dir.x);
                float bevelFade = 1-smoothstep(0,shoulder*1.7,depth);
                float upper = band(depth,.36*shoulder,.49*shoulder)*top;
                float sideReturn = band(depth,.34*shoulder,.27*shoulder)*sides;
                float innerLower = band(depth,.9*shoulder,.38*shoulder)*bottom;
                float shade = .112*upper + .076*sideReturn + .028*innerLower;
                shade += button*(.062*(vertical*.75+.25)+.027*upper);
                color *= 1-shade;

                float leftWindow = .50+.50*(1-smoothstep(.06,.78,across));
                float bottomLight = .62+.38*smoothstep(.12,.82,across);
                float fresnel = .04+.96*pow(1-normal.z,5.0);
                float lowerBody = (1-vertical)*(1-vertical);
                float highlight = .055*lowerBody + button*.070*lowerBody;
                highlight += .50*band(depth,.54,1.05)*top*leftWindow;
                highlight += .73*band(depth,1.75,1.60)*bottom*bottomLight;
                highlight += .23*band(depth,3.5,3.3)*bottom;
                highlight += .19*band(depth,2.7,1.05)*sides*(.32+.68*max(top,bottom));
                highlight += .15*band(depth,.14*shoulder,.32*shoulder)*top*(1-across);
                float2 pointer = (_GlassPointer.xy-_GlassRect.xy)/scale;
                float localGleam = exp(-dot(p-pointer,p-pointer)/4400.0);
                highlight += fresnel*(.13+.16*localGleam)*bevelFade;
                color = lerp(color,float3(1.0,.992,.986),saturate(highlight));
                float alpha = coverage + shadow*(1-coverage);
                return float4(lerp(shadowColor,color,coverage/max(alpha,.001)),alpha * _LensOptions.z);
            }
            ENDCG
        }
    }
    Fallback Off
}
