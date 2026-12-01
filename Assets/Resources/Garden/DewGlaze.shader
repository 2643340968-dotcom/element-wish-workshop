Shader "Workshop/Garden Dew"
{
    Properties
    {
        _Color ("Water tint", Color) = (.35,.80,.87,1)
        _DewContact ("Drop center and radius", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        GrabPass { "_WorkshopBehindDew" }
        Pass
        {
            ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _WorkshopBehindDew;
            float4 _WorkshopBehindDew_TexelSize;
            fixed4 _Color;
            float4 _DewContact;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 grab : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float3 world : TEXCOORD2;
                float4 drop : TEXCOORD3;
            };

            // Screen position and apparent radius of a point on the animated plant.
            float4 projectSphere(float4 sphere)
            {
                float4 clip=UnityWorldToClipPos(sphere.xyz);
                float4 grab=ComputeGrabScreenPos(clip);
                float2 radius=.5*abs(float2(UNITY_MATRIX_P._m00,UNITY_MATRIX_P._m11))*sphere.w;
                return float4(grab.xy, radius)/max(.0001,grab.w);
            }
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.grab=ComputeGrabScreenPos(o.pos);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.drop=projectSphere(_DewContact);
                return o;
            }
            half3 sceneAt(float2 uv)
            {
                return tex2D(_WorkshopBehindDew,saturate(uv)).rgb;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                half3 n=normalize(i.normal);
                half3 view=normalize(_WorldSpaceCameraPos.xyz-i.world);
                half facing=saturate(dot(n,view));
                float2 uv=i.grab.xy/i.grab.w;
                float2 pixel=abs(_WorkshopBehindDew_TexelSize.xy);
                float2 offset=(uv-i.drop.xy)/max(i.drop.zw,pixel);
                float2 upright=offset;
                #if UNITY_UV_STARTS_AT_TOP
                    upright.y=-upright.y;
                #endif
                // Bend only the light immediately behind this part of the droplet.
                float2 localUV=uv-clamp(offset,-1,1)*i.drop.zw*.14;
                half3 through=sceneAt(localUV)*.5+
                    (sceneAt(localUV+pixel*1.5)+sceneAt(localUV-pixel*1.5))*.25;
                half rim=pow(1-facing,1.5);
                half3 tint=lerp(_Color.rgb,half3(.86,.98,1),.58);
                half3 color=lerp(through*half3(.90,.98,1),tint,.27+.26*rim);
                // Short broken glints lie on the round shoulder. Restricting them by the
                // projected shape keeps a narrow teardrop tip from stretching a reflection.
                float2 shoulder=upright-float2(-.36,.56);
                shoulder.x-=shoulder.y*.29;
                float2 pane=shoulder/float2(.176,.215);
                half window=1-smoothstep(.70,1.1,length(pane));
                half sash=.45+.55*smoothstep(.045,.14,min(abs(pane.x+.08),abs(pane.y-.05)));
                float2 lamp=(upright-float2(.32,.64))/float2(.078,.105);
                half glint=1-smoothstep(.46,1.07,length(lamp));
                color=lerp(color,half3(1,.985,.90),window*sash*.86+glint*.78);
                half fineRim=pow(1-facing,3.6);
                color=lerp(color,half3(.88,.99,1),fineRim*.80);
                return fixed4(color,1);
            }
            ENDCG
        }
    }
    Fallback "Transparent/VertexLit"
}
