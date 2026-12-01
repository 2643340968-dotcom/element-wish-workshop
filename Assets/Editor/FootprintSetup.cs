using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

internal static class FootprintSetup
{
    const string Folder="Assets/Lighting/Footprints/";
    public static void Place(Transform root, Transform caster,string key,float height,Vector3 floor,Vector2 axis,bool cushion)
    {
        string texturePath=Folder+key+".png";
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        if (!texture) throw new FileNotFoundException("Missing Blender shadow bake",texturePath);
        var importer=(TextureImporter)AssetImporter.GetAtPath(texturePath);
        if (importer.wrapMode!=TextureWrapMode.Clamp || importer.textureCompression!=TextureImporterCompression.Uncompressed || importer.sRGBTexture)
        {
            importer.wrapMode=TextureWrapMode.Clamp;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.sRGBTexture=false;
            importer.SaveAndReimport();
            texture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        }
        string file=Folder+key+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(file);
        if (!material) {
            material=new Material(Shader.Find("Workshop/Blender Cast Shadow"));
            AssetDatabase.CreateAsset(material,file);
        }
        material.mainTexture=texture;
        EditorUtility.SetDirty(material);
        var plane=GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(plane.GetComponent<Collider>());
        plane.name=key+(cushion?" · 柜垫落影":" · 桌面落影");
        plane.transform.SetParent(root,false);
        plane.transform.rotation=Quaternion.Euler(90,0,0);
        var renderer=plane.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=material;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        var footprint=plane.AddComponent<MovingFootprint>();
        footprint.caster=caster; footprint.homeScale=caster.localScale.y; footprint.homeHeight=height;
        footprint.receiver=floor; footprint.onCushion=cushion; footprint.shelfAxis=axis;
        footprint.Refresh();
    }
}
