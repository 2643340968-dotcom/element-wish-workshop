using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// The Blossom and Dew transforms share the same 72-frame Blender take.
public sealed class FlowerDewImporter : AssetPostprocessor
{
    const string Model = "Assets/Resources/Garden/FlowerDew.fbx";
    const string DewShader = "Assets/Resources/Garden/DewGlaze.shader";
    const string ClayShader = "Assets/Resources/Garden/BlossomDaylight.shader";

    void OnPreprocessModel()
    {
        if (assetPath != Model) return;
        var model = (ModelImporter)assetImporter;
        model.animationType = ModelImporterAnimationType.Legacy;
        model.importAnimation = true;
        model.generateAnimations = ModelImporterGenerateAnimations.InRoot;
        model.animationCompression = ModelImporterAnimationCompression.Off;
        model.animationWrapMode = WrapMode.ClampForever;
        model.preserveHierarchy = true;
        model.importLights = false;
        model.importCameras = false;
        model.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        model.materialLocation = ModelImporterMaterialLocation.InPrefab;
    }

    void OnPreprocessAnimation()
    {
        if (assetPath != Model) return;
        var model = (ModelImporter)assetImporter;
        var takes = model.defaultClipAnimations;
        if (takes.Length != 1) return;
        takes[0].name = "FlowerDew";
        takes[0].loopTime = false;
        takes[0].wrapMode = WrapMode.ClampForever;
        model.clipAnimations = takes;
    }

    void OnPostprocessModel(GameObject root)
    {
        if (assetPath != Model) return;
        context.DependsOnArtifact(DewShader);
        context.DependsOnArtifact(ClayShader);
        var dew = AssetDatabase.LoadAssetAtPath<Shader>(DewShader);
        var daylight = AssetDatabase.LoadAssetAtPath<Shader>(ClayShader);
        var receivers = new List<Renderer>();
        var response = root.AddComponent<GardenLightResponse>();
        var painted = new HashSet<Material>();
        foreach (Renderer mesh in root.GetComponentsInChildren<Renderer>(true))
        {
            if (mesh.name == "DewReflections")
            {
                // The glass shader reflects the window from the current camera angle.
                mesh.enabled = false;
                continue;
            }
            bool isWater = mesh.name == "DewShell";
            if (isWater) response.water = mesh;
            else receivers.Add(mesh);
            foreach (Material surface in mesh.sharedMaterials)
            {
                if (surface == null || !painted.Add(surface)) continue;
                if (isWater)
                {
                    surface.shader = dew;
                    int suffix = surface.name.LastIndexOf('_');
                    if (suffix >= 0 && ColorUtility.TryParseHtmlString("#" + surface.name.Substring(suffix+1), out Color tint))
                        surface.color = tint;
                }
                else
                {
                    surface.shader = daylight;
                    surface.SetFloat("_Sheen",surface.name.StartsWith("Bowl") ? .68f :
                        surface.name.StartsWith("Moss") ? .04f : .30f);
                    string pigment = surface.name.Split('_')[0];
                    surface.SetFloat("_Petal", pigment == "Peony" || pigment == "Blush" ||
                        pigment == "Berry" || pigment == "ShellPink" || pigment == "PetalReverse" ? 1f : 0f);
                }
            }
        }
        response.clay = receivers.ToArray();
    }

    public static void ValidateClip()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
        var clip = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>()
            .FirstOrDefault(a => a.legacy && a.name == "FlowerDew");
        if (!prefab || !clip || Mathf.Abs(clip.length - 3f) > .08f)
            throw new System.InvalidOperationException("Garden FBX needs its FlowerDew legacy take at 24 fps over 3 seconds. Imported clips: " +
                string.Join(", ", AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>()
                    .Select(a => $"{a.name} ({a.length:F3}s, legacy={a.legacy})")));
        var instance = Object.Instantiate(prefab);
        try
        {
            Transform[] nodes = instance.GetComponentsInChildren<Transform>(true);
            Transform drop = System.Array.Find(nodes, t => t.name == "DewRig");
            Transform stem = System.Array.Find(nodes, t => t.name == "FlowerStemRig");
            if (!drop || !stem) throw new System.InvalidOperationException("Garden FBX lost the drop or blossom animation pivot.");
            bool waterShaded = instance.GetComponentsInChildren<Renderer>(true)
                .SelectMany(r => r.sharedMaterials).Any(m => m && m.shader && m.shader.name == "Workshop/Garden Dew");
            if (!waterShaded) throw new System.InvalidOperationException("DewShell did not receive its water glaze material.");
            var light = instance.GetComponent<GardenLightResponse>();
            if (!light || !light.water || light.clay == null || light.clay.Length == 0 ||
                light.clay.Any(r => !r || !r.GetComponent<MeshFilter>().sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)
                    || r.sharedMaterials.Any(m=>!m || !m.shader || m.shader.name != "Workshop/Blossom Daylight")))
                throw new System.InvalidOperationException("Garden flower needs the Blender daylight colors and the petal contact-shadow receiver.");
            clip.SampleAnimation(instance, 0);
            Vector3 opening = instance.transform.InverseTransformPoint(drop.position);
            float seedSize = drop.localScale.magnitude;
            clip.SampleAnimation(instance, .83f);
            Vector3 crest = instance.transform.InverseTransformPoint(drop.position);
            float fullSize = drop.localScale.magnitude;
            clip.SampleAnimation(instance, 1.75f);
            Quaternion pressed = stem.localRotation;
            clip.SampleAnimation(instance, clip.length);
            Vector3 rest = instance.transform.InverseTransformPoint(drop.position);
            float travel = Vector3.Distance(crest,rest);
            float spring = Quaternion.Angle(pressed,stem.localRotation);
            if (fullSize <= 0 || seedSize >= fullSize*.1f || travel < .001f || spring < 1f)
                throw new System.InvalidOperationException($"Garden take did not animate growth, descent, and rebound. Size {seedSize:F4} to {fullSize:F4}, travel {travel:F4}, rebound {spring:F2} degrees.");
            Debug.Log($"WORKSHOP_GARDEN_CLIP {clip.length:F2}s, seed {opening:F3}, hover {crest:F3}, rest {rest:F3}, size {seedSize:F3} to {fullSize:F3}, rebound {spring:F1} deg.");
        }
        finally { Object.DestroyImmediate(instance); }
    }
}
