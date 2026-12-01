Shader "Workshop/Journal Paper"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct app { float4 vertex:POSITION; fixed4 color:COLOR; };
            struct data { float4 position:SV_POSITION; fixed4 color:COLOR; };
            data vert(app v) { data o; o.position=UnityObjectToClipPos(v.vertex); o.color=v.color; return o; }
            fixed4 frag(data i):SV_Target { return i.color; }
            ENDCG
        }
    }
}
