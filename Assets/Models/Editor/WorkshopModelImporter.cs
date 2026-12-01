using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Reapply the original Blender/glTF paint and glass parameters to Unity's built-in shader.
public sealed class WorkshopModelImporter : AssetPostprocessor
{
    private const string Folder = "Assets/Models/";
    private const string Manifest = Folder + "WorkshopMaterials.json";
    private static readonly string[] ModelNames = { "Workshop", "O", "H", "C", "C_Crystal", "He" };

    [Serializable]
    private class MaterialTable { public Entry[] materials; }

    [Serializable]
    private class Entry
    {
        public string model, name, texture;
        public float[] color, emission;
        public float roughness, metallic, emissionStrength, transmission;
    }

    private bool IsWorkshopFile()
    {
        switch (assetPath)
        {
            case Folder + "Workshop.fbx":
            case Folder + "O.fbx":
            case Folder + "H.fbx":
            case Folder + "C.fbx":
            case Folder + "C_Crystal.fbx":
            case Folder + "He.fbx":
                return true;
            default:
                return false;
        }
    }

    private void OnPreprocessModel()
    {
        if (!IsWorkshopFile()) return;
        var importer = (ModelImporter)assetImporter;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importAnimation = false;
        importer.preserveHierarchy = true;
    }

    private static Color AuthoredColor(float[] c)
    {
        return new Color(c[0], c[1], c[2], c[3]).gamma;
    }

    private void OnPostprocessModel(GameObject root)
    {
        if (!IsWorkshopFile()) return;
        string model = Path.GetFileNameWithoutExtension(assetPath);
        string materialPath = model == "C_Crystal" ? Folder + "CrystalCarbonMaterials.json" : Manifest;
        context.DependsOnSourceAsset(materialPath);
        var table = JsonUtility.FromJson<MaterialTable>(File.ReadAllText(materialPath));
        var referenced = new System.Collections.Generic.HashSet<Material>();
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            foreach (Material material in renderer.sharedMaterials)
                if (material != null) referenced.Add(material);
        }

        foreach (Material material in referenced)
        {
            // FBX import can sanitize pipes and punctuation on some Unity versions.
            string normalized = NormalizeName(material.name);
            Entry item = Array.Find(table.materials,
                entry => entry.model == model && NormalizeName(entry.name) == normalized);
            if (item == null)
            {
                Debug.LogWarning($"Unrecognized material '{material.name}' in {assetPath}");
                continue;
            }
            material.shader = Shader.Find("Standard");
            material.color = AuthoredColor(item.color);
            material.SetFloat("_Glossiness", 1f - item.roughness);
            material.SetFloat("_Metallic", item.metallic);
            if (!string.IsNullOrEmpty(item.texture))
            {
                string texturePath = Folder + "Textures/" + item.texture;
                context.DependsOnArtifact(texturePath);
                material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            }
            if (item.emissionStrength > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", AuthoredColor(item.emission) * item.emissionStrength);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (item.transmission > 0.5f)
            {
                material.SetFloat("_Mode", 3);
                material.SetOverrideTag("RenderType", "Transparent");
                material.SetInt("_SrcBlend", (int)BlendMode.One);
                material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                material.SetInt("_ZWrite", 0);
                material.DisableKeyword("_ALPHATEST_ON");
                material.DisableKeyword("_ALPHABLEND_ON");
                material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                material.renderQueue = (int)RenderQueue.Transparent;
            }
        }
    }

    private static string NormalizeName(string name)
    {
        return System.Text.RegularExpressions.Regex.Replace(name, @"[^\p{L}\p{Nd}]", "").ToLowerInvariant();
    }

    [MenuItem("元素许愿工坊/重新导入场景与角色模型")]
    public static void EnsureImported()
    {
        const ImportAssetOptions synchronous = ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport;
        foreach (string path in Directory.GetFiles(Folder + "Textures", "*.png"))
            AssetDatabase.ImportAsset(path.Replace('\\', '/'), synchronous);
        foreach (string name in ModelNames)
        {
            string path = Folder + name + ".fbx";
            AssetDatabase.ImportAsset(path, synchronous);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) throw new InvalidDataException("无法导入模型 " + path);
            var materials = new System.Collections.Generic.HashSet<Material>();
            var renderers = prefab.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) throw new InvalidDataException(path + " 缺少网格");
            foreach (Renderer item in renderers)
                foreach (Material material in item.sharedMaterials)
                    if (material) materials.Add(material);
            int textured = 0;
            var textures = new System.Collections.Generic.HashSet<Texture>();
            bool glass = false;
            foreach (Material material in materials)
            {
                if (material.mainTexture && AssetDatabase.GetAssetPath(material.mainTexture).StartsWith(Folder + "Textures/"))
                {
                    ++textured;
                    textures.Add(material.mainTexture);
                }
                glass |= material.name.IndexOf("lemon", StringComparison.OrdinalIgnoreCase) >= 0 &&
                         material.renderQueue == (int)RenderQueue.Transparent && material.color.a < 0.3f;
            }
            int expectedTextures = name == "O" ? 1 : name == "H" || name == "He" ? 2 : 0;
            if (textures.Count != expectedTextures || (name == "H" && !glass))
                throw new InvalidDataException($"{path} 原画纹理 {textures.Count}/{expectedTextures} 或玻璃材质未匹配。");
            Debug.Log($"Workshop model {name}: {renderers.Length} meshes, {materials.Count} materials, {textured} painted materials.");
            if (name == "Workshop")
                foreach (Transform node in prefab.GetComponentsInChildren<Transform>(true))
                    if (node.name.StartsWith("Anchor_") || node.name == "CameraRig_TableEye")
                        Debug.Log($"Workshop imported anchor {node.name} at {node.position.ToString("F5")}");
            if (name == "H")
                foreach (Transform node in prefab.GetComponentsInChildren<Transform>(true))
                    if (node.name.StartsWith("H_Eye.L") && node.TryGetComponent(out Renderer eye))
                        Debug.Log($"Workshop imported eye {node.name} at {eye.bounds.center.ToString("F5")}");
        }
    }

    public override uint GetVersion() { return 1; }
}
