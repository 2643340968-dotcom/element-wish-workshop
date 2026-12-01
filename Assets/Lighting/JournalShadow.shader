Shader "Workshop/Journal Shadow"
{
    SubShader
    {
        Tags { "Queue"="Transparent-40" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Cull Off ZWrite Off Blend DstColor Zero
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Weight;
            float4 _TableEdges;
            struct data { float4 position:SV_POSITION; float2 uv:TEXCOORD0; float2 desk:TEXCOORD1; };
            data vert(appdata_base v) {
                data o; o.position=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord.xy;
                o.desk=mul(unity_ObjectToWorld,v.vertex).xz; return o;
            }
            fixed4 frag(data i):SV_Target {
                float2 q = i.uv*2-1;
                float radius = length(q * float2(1.02,1.04));
                float weight = (1-smoothstep(.1,1.,radius)) * _Weight;
                float2 nearEdge = min(i.desk-_TableEdges.xy,_TableEdges.zw-i.desk);
                weight *= smoothstep(.004,.038,min(nearEdge.x,nearEdge.y));
                return float4(1.-weight*float3(.28,.42,.43),1);
            }
            ENDCG
        }
    }
}
