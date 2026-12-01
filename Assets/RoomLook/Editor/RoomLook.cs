using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Bind the Blender Cycles surface bake to the editable workshop hierarchy.</summary>
public static class RoomLook
{
    private const string Folder = "Assets/RoomLook/";
    private const string MeshStore = Folder + "BakedSurfaceMeshes.asset";
    [Serializable] private class Entry { public string name; public string atlas; }
    [Serializable] private class Table { public Entry[] entries; }

    public static void Apply(Transform room)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "SurfaceUV.fbx");
        if (!source) throw new InvalidDataException("Workshop UV model has not been imported");
        var table = JsonUtility.FromJson<Table>(File.ReadAllText(Folder + "SurfaceGroups.json"));
        var pieces = room.GetComponentsInChildren<MeshFilter>(true).ToDictionary(x => x.name);
        var materials = table.entries.Select(e => e.atlas).Distinct().ToDictionary(key => key, LoadMaterial);
        var reference = (GameObject)PrefabUtility.InstantiatePrefab(source, room.parent);
        try
        {
            var surfaces = reference.GetComponentsInChildren<MeshFilter>(true).ToDictionary(x => x.name);
            int count=0;
            var store = AssetDatabase.LoadAssetAtPath<Mesh>(MeshStore);
            if (!store)
            {
                store = new Mesh { name = "Blender Cycles surface mesh library" };
                AssetDatabase.CreateAsset(store, MeshStore);
            }
            var saved = AssetDatabase.LoadAllAssetsAtPath(MeshStore).OfType<Mesh>().ToDictionary(m=>m.name);
            foreach (var entry in table.entries)
            {
                if (!pieces.TryGetValue(entry.name,out MeshFilter target) || !surfaces.TryGetValue(entry.name,out MeshFilter from))
                    throw new InvalidDataException("Missing Blender mesh " + entry.name);
                Matrix4x4 toLocal=target.transform.worldToLocalMatrix*from.transform.localToWorldMatrix;
                Mesh tmp = Object.Instantiate(from.sharedMesh);
                tmp.name=entry.name;
                Vector3[] verts=tmp.vertices;
                for(int i=0;i<verts.Length;i++) verts[i]=toLocal.MultiplyPoint3x4(verts[i]);
                tmp.vertices=verts;
                Matrix4x4 normalMatrix=toLocal.inverse.transpose;
                Vector3[] normals=tmp.normals;
                for(int i=0;i<normals.Length;i++) normals[i]=normalMatrix.MultiplyVector(normals[i]).normalized;
                tmp.normals=normals;
                Vector4[] tangents=tmp.tangents;
                for(int i=0;i<tangents.Length;i++)
                {
                    Vector3 direction=toLocal.MultiplyVector(tangents[i]).normalized;
                    tangents[i]=new Vector4(direction.x,direction.y,direction.z,tangents[i].w*Mathf.Sign(toLocal.determinant));
                }
                tmp.tangents=tangents;
                if(toLocal.determinant<0)
                {
                    int[] indices=tmp.triangles;
                    for(int i=0;i<indices.Length;i+=3)
                    {
                        int first=indices[i]; indices[i]=indices[i+2]; indices[i+2]=first;
                    }
                    tmp.triangles=indices;
                }
                tmp.RecalculateBounds();
                if(saved.TryGetValue(entry.name,out Mesh existing))
                {
                    EditorUtility.CopySerialized(tmp,existing);
                    Object.DestroyImmediate(tmp);
                    tmp=existing;
                }
                else AssetDatabase.AddObjectToAsset(tmp,store);
                target.sharedMesh=tmp;
                var renderer = target.GetComponent<MeshRenderer>();
                renderer.sharedMaterials = Enumerable.Repeat(materials[entry.atlas],tmp.subMeshCount).ToArray();
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                count++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("WORKSHOP_CYCLES_SURFACES meshes=" + count + " atlases=" + materials.Count);
        }
        finally { Object.DestroyImmediate(reference); }
    }

    static Material LoadMaterial(string name)
    {
        string path=Folder+name+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader=Shader.Find("Unlit/Texture");
        if(!shader) throw new InvalidDataException("Missing opaque surface shader");
        if(!material) { material=new Material(shader); AssetDatabase.CreateAsset(material,path); }
        material.shader=shader;
        material.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+name+".png");
        if(!material.mainTexture) throw new InvalidDataException("Missing Blender light bake " + name);
        EditorUtility.SetDirty(material);
        return material;
    }
}

internal sealed class BakedRoomImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if(assetPath != "Assets/RoomLook/SurfaceUV.fbx") return;
        var importer=(ModelImporter)assetImporter;
        importer.importLights=false;
        importer.importCameras=false;
        importer.importAnimation=false;
        importer.preserveHierarchy=true;
        importer.isReadable=true;
        importer.materialImportMode=ModelImporterMaterialImportMode.None;
    }
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/RoomLook/") || !assetPath.EndsWith(".png")) return;
        var importer=(TextureImporter)assetImporter;
        importer.sRGBTexture=true;
        importer.maxTextureSize=2048;
        importer.mipmapEnabled=true;
        importer.filterMode=FilterMode.Trilinear;
        importer.wrapMode=TextureWrapMode.Clamp;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
    }
}
