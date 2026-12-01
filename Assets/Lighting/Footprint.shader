Shader "Workshop/Blender Cast Shadow"
{
    Properties { _MainTex ("Source transmittance", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent-40" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            ZWrite Off
            ZTest LEqual
            Cull Off
            Blend DstColor Zero
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _ReceiverOrigin, _ReceiverAxis;
            float _Opacity, _InCubby;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 floor:TEXCOORD1; };
            v2f vert(appdata_base v) {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                o.floor=mul(unity_ObjectToWorld,v.vertex).xz;
                return o;
            }
            fixed4 frag(v2f i):SV_Target {
                float weight=_Opacity;
                if (_InCubby>.5) {
                    float2 d=i.floor-_ReceiverOrigin.xy;
                    float2 xy=abs(float2(dot(d,_ReceiverAxis.xy),dot(d,_ReceiverAxis.zw)));
                    float2 inside=1-smoothstep(float2(.076,.045),float2(.091,.060),xy);
                    weight*=inside.x*inside.y;
                }
                return float4(lerp(1,tex2D(_MainTex,i.uv).rgb,weight),1);
            }
            ENDCG
        }
    }
}
