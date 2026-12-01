using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class RoleLook
{
    const string Dir="Assets/RoleLook";
    const string Captures=Dir+"/Captures/";

    [Serializable] sealed class WindowList { public FaceWindow[] windows; }
    [Serializable] sealed class FaceWindow
    {
        public string key;
        public Vector3 center;
        public Vector2 size;
    }

    static Material Surface(string key,bool glass)
    {
        string path=Dir+"/"+key+(glass?"-Glass":"-Surface")+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader=Shader.Find("WishWorkshop/Blender Studio Surface");
        if(!shader) throw new InvalidOperationException("Missing Blender studio shader");
        if(!mat)
        {
            mat=new Material(shader);
            AssetDatabase.CreateAsset(mat,path);
        }
        mat.shader=shader;
        var color=AssetDatabase.LoadAssetAtPath<Texture2D>(Captures+key+"-Studio.png");
        var depth=AssetDatabase.LoadAssetAtPath<Texture2D>(Captures+key+"-Depth.png");
        if(!color || !depth) throw new InvalidOperationException("Missing Blender capture atlas for "+key);
        mat.SetTexture("_Studio",color);
        mat.SetTexture("_SurfaceDepth",depth);
        var expressions=AssetDatabase.LoadAssetAtPath<Texture2D>(Captures+key+"-Expressions.png");
        var windows=AssetDatabase.LoadAssetAtPath<TextAsset>(Captures+"ExpressionWindows.json");
        if(!expressions || !windows) throw new InvalidOperationException("Missing facial capture for "+key);
        var face=JsonUtility.FromJson<WindowList>(windows.text).windows.First(item => item.key == key);
        mat.SetTexture("_FaceAtlas",expressions);
        mat.SetVector("_FaceCenter",new Vector4(face.center.x,face.center.y,face.center.z,0));
        mat.SetVector("_FaceWindow",new Vector4(face.size.x,face.size.y,0,0));
        mat.SetFloat("_Glass",glass?1:0);
        mat.SetInt("_Src",(int)(glass?BlendMode.SrcAlpha:BlendMode.One));
        mat.SetInt("_Dst",(int)(glass?BlendMode.OneMinusSrcAlpha:BlendMode.Zero));
        mat.SetInt("_WriteDepth",glass?0:1);
        mat.SetOverrideTag("RenderType",glass?"Transparent":"Opaque");
        mat.renderQueue=(int)(glass?RenderQueue.Transparent:RenderQueue.Geometry);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    public static void Apply(string key,Transform art)
    {
        // Blender gallery coordinates (right, away, up) from the model's native Unity axes.
        float span=key=="O"?4.3152586f:key=="He"?5.2632646f:3.7f;
        float y=key=="H"?.0564083f:key=="C"?.023597f:key=="C_Crystal"?.00860062f:key=="He"?-.0289627f:0;
        var axis=Matrix4x4.identity;
        axis.SetRow(0,new Vector4(-1,0,0,0)/span);
        axis.SetRow(1,new Vector4(0,0,-1,-y)/span);
        axis.SetRow(2,new Vector4(0,1,0,-1.5f)/span);
        Transform frame=art.parent;
        var binder=frame.GetComponent<RoleSurfaceFrame>();
        if(!binder) binder=frame.gameObject.AddComponent<RoleSurfaceFrame>();
        var parts=new List<RoleSurfaceFrame.Part>();
        var surface=Surface(key,false);
        Material glass=key=="H"?Surface(key,true):null;
        foreach(var renderer in art.GetComponentsInChildren<Renderer>(true))
        {
            var perMesh=axis*frame.worldToLocalMatrix*renderer.localToWorldMatrix;
            parts.Add(new RoleSurfaceFrame.Part{ renderer=renderer,x=perMesh.GetRow(0),y=perMesh.GetRow(1),z=perMesh.GetRow(2) });
            bool isShell=key=="H" && renderer.name.Contains("LemonBottleShell");
            renderer.sharedMaterials=Enumerable.Repeat(isShell?glass:surface,renderer.sharedMaterials.Length).ToArray();
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
        binder.parts=parts.ToArray();binder.ApplyRows();
        EditorUtility.SetDirty(binder);
        Debug.Log("BLENDER_STUDIO_SURFACE "+key+" "+parts.Count+" source mesh parts");
    }
}

internal sealed class StudioTextureImport:AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/RoleLook/Captures/",StringComparison.Ordinal)) return;
        var t=(TextureImporter)assetImporter;
        bool depth=assetPath.EndsWith("-Depth.png",StringComparison.Ordinal);
        t.textureType=TextureImporterType.Default;
        t.sRGBTexture=!depth;
        t.alphaSource=depth?TextureImporterAlphaSource.None:TextureImporterAlphaSource.FromInput;
        t.alphaIsTransparency=false;
        t.npotScale=TextureImporterNPOTScale.None;
        t.mipmapEnabled=!depth;
        t.filterMode=depth?FilterMode.Bilinear:FilterMode.Trilinear;
        t.wrapMode=TextureWrapMode.Clamp;
        t.maxTextureSize=2048;
        t.textureCompression=TextureImporterCompression.Uncompressed;
    }
    public override uint GetVersion(){return 1;}
}
