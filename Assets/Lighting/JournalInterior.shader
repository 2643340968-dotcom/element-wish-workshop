Shader "Workshop/Journal Interior"
{
    Properties {
        _MainTex ("Blender surface", 2D) = "white" {}
        _UseLining ("Has inside cover", Float) = 0
        _RepairColor ("Unoccluded edge", Color) = (0.88,0.71,0.57,1)
        _Outside ("Outside normal", Vector) = (0,1,0,0)
        _Across ("Width coordinate", Vector) = (1,0,0,0)
        _Along ("Length coordinate", Vector) = (0,0,1,0)
        _Extent ("Width and length", Vector) = (.25,.31,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Outside, _Across, _Along, _Extent, _RepairColor;
            float _UseLining, _Expose;
            struct data { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 binding:TEXCOORD1; };
            data vert(appdata_base v) {
                data o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                o.binding=float3(dot(_Across,v.vertex),dot(_Along,v.vertex),dot(normalize(v.normal),_Outside.xyz));
                return o;
            }
            fixed4 frag(data i):SV_Target {
                fixed3 baked=tex2D(_MainTex,i.uv).rgb;
                float luminance=dot(baked,float3(.299,.587,.114));
                float shadow=1-smoothstep(.13,.48,luminance);
                fixed3 edge=lerp(baked,_RepairColor.rgb,shadow*_Expose);
                if (_UseLining<.5) return fixed4(edge,1);
                // A paper end-sheet pasted inside the existing rounded coral board.
                float2 q=abs(i.binding.xy-.5)*_Extent.xy - (.5*_Extent.xy - .013);
                float distance=length(max(q,0)) + min(max(q.x,q.y),0) - .008;
                float paper=1-smoothstep(-.0007,.0007,distance);
                float rim=smoothstep(-.004,-.001,distance);
                float fold=exp(-i.binding.x*i.binding.x*90);
                fixed3 lining=lerp(float3(1,.871,.785),float3(1,.923,.815),i.binding.y*.43+i.binding.x*.18);
                lining-=float3(.035,.075,.065)*fold + float3(.019,.035,.036)*rim;
                float inward=1-smoothstep(-.71,-.13,i.binding.z);
                return fixed4(lerp(edge,lerp(float3(.93,.53,.50),lining,paper),inward*_Expose),1);
            }
            ENDCG
        }
    }
}
