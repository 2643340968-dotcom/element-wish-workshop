Shader "WishWorkshop/Blender Studio Surface"
{
    Properties
    {
        _Studio("Cycles studio color", 2D)="white" {}
        _SurfaceDepth("Studio first-surface depth", 2D)="black" {}
        _FaceAtlas("Cycles expression patches", 2D)="black" {}
        [HideInInspector] _FaceCenter("Face center in the studio", Vector)=(0,0,0,0)
        [HideInInspector] _FaceWindow("Face patch size", Vector)=(1,1,0,0)
        [HideInInspector] _FaceAct("Expression and weight", Vector)=(0,0,0,0)
        _Glass("Transmissive surface", Float)=0
        [HideInInspector] _Src("Source blend", Float)=1
        [HideInInspector] _Dst("Destination blend", Float)=0
        [HideInInspector] _WriteDepth("Write depth", Float)=1
        [HideInInspector] _StudioX("Mesh to studio X", Vector)=(1,0,0,0)
        [HideInInspector] _StudioY("Mesh to studio Y", Vector)=(0,1,0,0)
        [HideInInspector] _StudioZ("Mesh to studio Z", Vector)=(0,0,1,0)
    }
    SubShader
    {
        Tags {"RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True"}
        Cull Back
        ZWrite [_WriteDepth]
        Blend [_Src] [_Dst]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _Studio,_SurfaceDepth,_FaceAtlas;
            float4 _StudioX,_StudioY,_StudioZ,_FaceCenter,_FaceWindow,_FaceAct;
            half _Glass;
            static const float3 directions[16]={
                float3(0.00000000,-1.00000000,0.00000000),
                float3(-0.38268343,-0.92387953,0.00000000),
                float3(-0.70022527,-0.70022527,0.13917310),
                float3(-0.99026807,-0.00000000,0.13917310),
                float3(-0.70022527,0.70022527,0.13917310),
                float3(0.00000000,0.99026807,0.13917310),
                float3(0.70022527,0.70022527,0.13917310),
                float3(0.99026807,-0.00000000,0.13917310),
                float3(0.70022527,-0.70022527,0.13917310),
                float3(0.38268343,-0.92387953,0.00000000),
                float3(0.00000000,-0.93969262,0.34202014),
                float3(-0.35481790,-0.85660619,0.37460659),
                float3(-0.63554337,-0.63554337,0.43837115),
                float3(0.63554337,-0.63554337,0.43837115),
                float3(0.35481790,-0.85660619,0.37460659),
                float3(0.00000000,0.70710678,0.70710678)
            };
            float3 studioPoint(float4 p)
            {
                return float3(dot(p,_StudioX),dot(p,_StudioY),dot(p,_StudioZ));
            }
            struct interpolators { float4 vertex:SV_POSITION; float3 a:TEXCOORD0; float3 b:TEXCOORD1; float mix:TEXCOORD2; float4 face:TEXCOORD3; };
            float3 projectStudio(float3 p, int index, out float2 face)
            {
                float3 eye=directions[index];
                float3 right=normalize(float3(-eye.y,eye.x,0));
                float3 up=cross(eye,right);
                float2 uv=float2(dot(p,right),dot(p,up))+.5;
                float3 relative = p - _FaceCenter.xyz;
                face = float2(dot(relative,right), dot(relative,up)) / _FaceWindow.xy + .5;
                float row=floor((float)index*.25);
                float2 tile=float2((float)index-row*4,3-row);
                return float3((tile+clamp(uv,.001,.999))*.25,.5+dot(p,eye));
            }
            interpolators vert(appdata_base v)
            {
                interpolators o;
                o.vertex=UnityObjectToClipPos(v.vertex);
                float3 p=studioPoint(v.vertex);
                float3 eye=normalize(studioPoint(mul(unity_WorldToObject,float4(_WorldSpaceCameraPos.xyz,1))));
                int ia=0,ib=1;float ca=-2,cb=-2;
                [unroll] for(int i=0;i<16;i++)
                {
                    float d=dot(eye,directions[i]);
                    if(d>ca) {ib=ia;cb=ca;ia=i;ca=d;}
                    else if(d>cb) {ib=i;cb=d;}
                }
                float qa=max(.0008,1-ca),qb=max(.0008,1-cb);
                o.mix=qa*qa/(qa*qa+qb*qb);
                float2 faceA,faceB;
                o.a=projectStudio(p,ia,faceA); o.b=projectStudio(p,ib,faceB);
                o.face=float4(faceA,faceB);
                return o;
            }
            half3 expressionColor(half3 neutral,float2 studio,float2 patch)
            {
                if (any(patch < 0) || any(patch > 1)) return neutral;
                float2 tile=floor(studio*4);
                float2 uv=(tile+clamp(patch,.005,.995))*.25;
                uv.y=(uv.y+_FaceAct.x)/3;
                half4 drawn=tex2D(_FaceAtlas,uv);
                return lerp(neutral,drawn.rgb,drawn.a*_FaceAct.y);
            }
            half4 frag(interpolators i):SV_Target
            {
                half4 a=tex2D(_Studio,i.a.xy), b=tex2D(_Studio,i.b.xy);
                if (_FaceAct.y > .001)
                {
                    a.rgb=expressionColor(a.rgb,i.a.xy,i.face.xy);
                    b.rgb=expressionColor(b.rgb,i.b.xy,i.face.zw);
                }
                float da=tex2D(_SurfaceDepth,i.a.xy).r;
                float db=tex2D(_SurfaceDepth,i.b.xy).r;
                // Reject samples hidden behind another part of the source mesh.
                float wa=(1-i.mix)*max(.012,(1-smoothstep(.009,.037,da-i.a.z))*saturate(a.a*8));
                float wb=i.mix*max(.012,(1-smoothstep(.009,.037,db-i.b.z))*saturate(b.a*8));
                half4 paint=lerp(a,b,wb/max(.0001,wa+wb));
                if(_Glass>.5) { clip(paint.a-.015); }
                else paint.a=1;
                return paint;
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
