Shader "Workshop/Blossom Daylight"
{
    Properties
    {
        _Sheen ("Glaze", Range(0,1)) = .35
        _Petal ("Warm petal response", Range(0,1)) = 0
        _DewContact ("Water center and radius", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half _Sheen, _Petal;
            float4 _DewContact;
            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                fixed4 color : COLOR;
            };
            struct v2f
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                fixed3 daylight : COLOR;
            };
            v2f vert(appdata v)
            {
                v2f o;
                o.position=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.daylight=v.color.rgb;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                half3 n=normalize(i.normal);
                half3 viewDirection=normalize(_WorldSpaceCameraPos.xyz-i.world);
                half3 windowDirection=normalize(half3(-.48,.75,-.58));
                half3 halfway=normalize(viewDirection+windowDirection);
                half windowDot=dot(n,windowDirection);
                half glaze=pow(saturate(dot(n,halfway)),21)*_Sheen*.13;
                half luminance=dot(i.daylight,half3(.299,.587,.114));
                half3 color=lerp(luminance.xxx,i.daylight,1.07+.37*_Petal);
                // Keep the studio bake visible beneath the petal's soft window-side blush.
                color*=1+(windowDot-.27)*(.055+.12*_Petal);
                color+=_Petal*smoothstep(.12,.9,windowDot)*half3(.036,.011,-.008);
                color=lerp(color,half3(1,.955,.86),glaze);
                // The base daylight is baked with the drop absent. Add its soft local shadow
                // only where the water actually crosses the window rays above a petal.
                float r=max(_DewContact.w,.0001);
                float3 offset=(i.world-_DewContact.xyz)/r;
                float below=-dot(offset,windowDirection);
                float3 radial=offset+below*windowDirection;
                float spread=1+.19*max(0,below);
                half contact=exp2(-1.35*dot(radial,radial)/(spread*spread)-max(0,below-1)*1.55)
                    *smoothstep(-.1,.7,below)*step(.0002,_DewContact.w);
                color*=1-contact*half3(.25,.22,.17);
                return fixed4(color,1);
            }
            ENDCG
        }
    }
}
