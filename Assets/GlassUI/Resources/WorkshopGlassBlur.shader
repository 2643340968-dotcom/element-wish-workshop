Shader "WishWorkshop/Glass/SceneFrost"
{
    Properties { _MainTex ("Source", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _BlurAxis;
            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 s = _BlurAxis.xy, uv = i.uv;
                fixed3 c = tex2D(_MainTex, uv).rgb * .227027;
                c += (tex2D(_MainTex,uv + s*1.384615).rgb + tex2D(_MainTex,uv - s*1.384615).rgb) * .316216;
                c += (tex2D(_MainTex,uv + s*3.230769).rgb + tex2D(_MainTex,uv - s*3.230769).rgb) * .070270;
                return fixed4(c,1);
            }
            ENDCG
        }
    }
    Fallback Off
}
