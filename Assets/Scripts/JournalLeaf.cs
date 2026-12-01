using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>A curved folio with a warm cut edge, measured against the original page block.</summary>
sealed class JournalLeaf
{
    const int Columns = 16;
    const int Stride = 8;
    readonly Mesh mesh;
    readonly MeshRenderer renderer;
    readonly Vector3[] points = new Vector3[(Columns+1)*Stride];
    readonly float width, front, back;

    public JournalLeaf(string name, Transform parent, Material paper, float width, float front, float back)
    {
        this.width=width; this.front=front; this.back=back;
        var o=new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        o.transform.SetParent(parent, false);
        renderer=o.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=paper;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        mesh = new Mesh { name=name };
        mesh.MarkDynamic();
        var triangles = new List<int>(Columns*24+12);
        var colors = new Color32[points.Length];
        for (int i=0; i<=Columns; i++)
        {
            int k=i*Stride;
            float u=(float)i/Columns;
            Color cream=Color.Lerp(new Color32(217,177,146,255),new Color32(255,240,208,255),Mathf.SmoothStep(0,1,Mathf.Min(1,u*4)));
            colors[k]=colors[k+1]=colors[k+2]=colors[k+3]=cream;
            colors[k+4]=colors[k+5]=new Color32(216,176,140,255);
            colors[k+6]=colors[k+7]=new Color32(233,196,157,255);
            if (i==Columns) break;
            for (int side=0; side<Stride; side+=2) Quad(triangles,k+side,k+side+1,k+side+Stride+1,k+side+Stride);
        }
        Quad(triangles,0,1,3,2);
        int last=Columns*Stride;
        Quad(triangles,last,last+1,last+3,last+2);
        mesh.vertices=points;
        mesh.colors32=colors;
        mesh.SetTriangles(triangles,0);
        mesh.bounds=new Bounds(Vector3.zero,Vector3.one * (2.5f*Mathf.Max(width,back-front)));
        o.GetComponent<MeshFilter>().sharedMesh=mesh;
        renderer.enabled=false;
    }

    static void Quad(List<int> triangles,int a,int b,int c,int d)
    {
        triangles.Add(a); triangles.Add(b); triangles.Add(c);
        triangles.Add(a); triangles.Add(c); triangles.Add(d);
    }

    public void Set(bool show,float angle,float level,float thickness,float curl)
    {
        renderer.enabled=show;
        if (!show) return;
        float rad=angle*Mathf.Deg2Rad;
        float cosine=Mathf.Cos(rad), sine=Mathf.Sin(rad);
        for(int i=0;i<=Columns;i++)
        {
            float u=(float)i/Columns;
            float x=width*u;
            float arc=curl*Mathf.Sin(Mathf.PI*u);
            float corner=.003f*Mathf.Pow(u,12f);
            float z0=front+corner, z1=back-corner;
            var high=new Vector3(x*cosine-(arc+thickness*.5f)*sine, level+x*sine+(arc+thickness*.5f)*cosine, 0);
            var low=new Vector3(x*cosine-(arc-thickness*.5f)*sine, level+x*sine+(arc-thickness*.5f)*cosine, 0);
            int k=i*Stride;
            points[k]=points[k+4]=high+Vector3.forward*z0;
            points[k+1]=points[k+6]=high+Vector3.forward*z1;
            points[k+2]=points[k+5]=low+Vector3.forward*z0;
            points[k+3]=points[k+7]=low+Vector3.forward*z1;
        }
        mesh.vertices=points;
    }

    public void Dispose() { Object.Destroy(mesh); }
}
