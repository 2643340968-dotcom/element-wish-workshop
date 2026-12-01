using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class WorkshopProject
{
    const string ScenePath = "Assets/Scenes/WishWorkshop.unity";
    static readonly string[] Keys = { "H", "C", "He" };
    static readonly string[] Bays = { "01_H2", "02_C", "03_He" };

    static GameObject Model(string key, Transform parent = null)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/" + key + ".fbx");
        if (!prefab) throw new InvalidOperationException("Missing model " + key);
        return (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
    }

    static Transform Find(Transform root, string name)
    {
        var found = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
        if (!found) throw new InvalidOperationException("Missing Blender anchor " + name);
        return found;
    }

    static Bounds BoundsOf(Transform root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
        Bounds b = renderers[0].bounds;
        foreach (var renderer in renderers) b.Encapsulate(renderer.bounds);
        return b;
    }

    static Transform PlaceRole(string key, float height, Vector3 foot, Quaternion modelFrame, bool mirror, Transform parent)
    {
        Transform pivot = new GameObject(key + " • " + (key == "O" ? "委托人" : "材料伙伴")).transform;
        pivot.SetParent(parent, false);
        Transform orientation = new GameObject("模型朝向").transform;
        orientation.SetParent(pivot, false);
        orientation.rotation = modelFrame;
        if (mirror) orientation.localScale = new Vector3(-1,1,1);
        Transform art = Model(key, orientation).transform;
        string[] featureNames = key == "He" ? new[]{"Freckle 1","Body"} :
            key == "C" ? new[]{"pupil","Face"} : key == "O" ? new[]{"BrightEye","CloudBody"} : new[]{"Eye","WaterDrop"};
        var shapes = art.GetComponentsInChildren<Renderer>();
        Renderer feature = shapes.First(r=>r.name.IndexOf(featureNames[0],StringComparison.OrdinalIgnoreCase)>=0);
        Renderer head = shapes.First(r=>r.name.IndexOf(featureNames[1],StringComparison.OrdinalIgnoreCase)>=0);
        if (feature.bounds.center.z > head.bounds.center.z) orientation.Rotate(Vector3.up,180,Space.World);
        orientation.Rotate(Vector3.up,key=="O"?0f:12f,Space.World);
        Debug.Log("Face orientation " + key + " front offset " + (feature.bounds.center.z-head.bounds.center.z).ToString("F3"));
        Bounds box = BoundsOf(art);
        float scale = height / box.size.y;
        pivot.localScale = Vector3.one * scale;
        box = BoundsOf(art);
        pivot.position += foot - new Vector3(box.center.x, box.min.y, box.center.z);
        RoleLook.Apply(key, art);
        return pivot;
    }

    static BoxCollider Target(Transform parent, string name, Vector3 point, Vector3 size)
    {
        var o = new GameObject(name);
        o.transform.SetParent(parent, false);
        o.transform.position = point;
        var collider = o.AddComponent<BoxCollider>();
        collider.size = size;
        return collider;
    }

    static void LightRig(Transform parent)
    {
        var light = new GameObject("窗光").AddComponent<Light>();
        light.transform.SetParent(parent, false);
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(42, 28, 0);
        light.color = new Color(1, .936f, .87f);
        light.intensity = .55f;
        light.shadows = LightShadows.Soft;
        light.shadowStrength = .31f;
        light.shadowBias = .035f;
        light.shadowNormalBias = .1f;
        RenderSettings.sun = light;
        var fill = new GameObject("桌面柔光").AddComponent<Light>();
        fill.transform.SetParent(parent, false);
        fill.type = LightType.Directional;
        fill.transform.rotation = Quaternion.Euler(27, -42, 0);
        fill.color = new Color(.94f, .96f, 1f);
        fill.intensity = .10f;
        fill.shadows = LightShadows.None;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.71f,.73f,.77f);
        RenderSettings.ambientEquatorColor = new Color(.65f,.60f,.58f);
        RenderSettings.ambientGroundColor = new Color(.55f,.47f,.45f);
        RenderSettings.skybox = null;
        RenderSettings.reflectionIntensity = .18f;
    }

    [MenuItem("元素许愿工坊/从模型生成首章场景")]
    public static void Assemble()
    {
        AssetDatabase.Refresh();
        WorkshopModelImporter.EnsureImported();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var frame = new GameObject("工坊空间").transform;
        Transform room = Model("Workshop", frame).transform;
        var cameraAnchor = Find(room, "CameraRig_TableEye");
        var wall = Find(room, "Room_MainWall_WithOpenings");
        Vector3 forward = Vector3.ProjectOnPlane(wall.position - cameraAnchor.position, Vector3.up).normalized;
        frame.rotation = Quaternion.Euler(0, -Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg, 0);
        bool mirrored = Find(room, "MaterialCabinet").position.x < Find(room, "INTERACT_FieldJournal").position.x;
        if (mirrored) frame.localScale = new Vector3(-1, 1, 1);
        var actors = new GameObject("元素伙伴").transform;
        var actions = new GameObject("桌面鼠标热区").transform;
        var game = new GameObject("氧的水滴愿望");
        game.AddComponent<Chapter>();
        game.AddComponent<WorkshopHUD>();
        game.AddComponent<WebChapterStatus>();
        var stage = game.AddComponent<WorkshopStage>();
        var camera = new GameObject("桌前第一视角").AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.transform.position = cameraAnchor.position;
        camera.transform.rotation = Quaternion.Euler(16f, 0f, 0f);
        camera.nearClipPlane = .035f;
        camera.farClipPlane = 24f;
        camera.fieldOfView = 31.42f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.99f,.855f,.77f);
        camera.allowHDR = false;
        stage.deskCamera = camera;
        Vector3 desk = Find(room, "Anchor_ObservationModel").position;
        stage.oxygen = PlaceRole("O", .392f, desk + new Vector3(-.035f, .002f, .10f), frame.rotation, mirrored, actors);
        stage.visitors = new Transform[3];
        stage.visitorHits = new BoxCollider[3];
        Vector3 across = (Find(room, "Anchor_Material_" + Bays[2]).position -
            Find(room, "Anchor_Material_" + Bays[0]).position).normalized;
        for (int i = 0; i < 3; i++)
        {
            Vector3 mount = Find(room, "Anchor_Material_" + Bays[i]).position;
            bool carbon = Keys[i] == "C";
            if (carbon) mount -= across * .051f;
            stage.visitors[i] = PlaceRole(Keys[i], carbon ? .111f : .122f, mount, frame.rotation, mirrored, actors);
            stage.visitorHits[i] = Target(actions, "取出 " + Keys[i], mount + Vector3.up * .054f, new Vector3(carbon ? .096f : .19f,.14f,.108f));
            stage.visitorHits[i].transform.rotation = Quaternion.Euler(0, 32, 0);
            if (carbon)
            {
                Vector3 other = mount + across * .102f;
                stage.crystalCarbon = CrystalCarbonModel.Place(stage.visitors[i], actors);
                stage.crystalCarbon.position = other;
                stage.crystalHit = Target(actions, "取出 晶体碳", other + Vector3.up * .054f, stage.visitorHits[i].size);
                stage.crystalHit.transform.rotation = stage.visitorHits[i].transform.rotation;
            }
            Debug.Log("BAY " + Keys[i] + " viewport " + camera.WorldToViewportPoint(mount + Vector3.up * .062f).ToString("F4"));
        }
        Transform journalRoot = Find(room, "INTERACT_FieldJournal");
        var journal = BoundsOf(journalRoot);
        stage.journalHit = Target(actions, "翻阅图鉴", journal.center, journal.size);
        stage.benchHit = Target(actions, "观察台", desk + new Vector3(0,-.025f,-.07f), new Vector3(.85f,.055f,.72f));
        LightRig(frame);
        RoomLook.Apply(room);
        var receivers = new GameObject("角色在工坊中的落影").transform;
        Vector3 table = desk - Vector3.up * .001f;
        JournalSetup.Install(journalRoot, stage, table, BoundsOf(Find(room, "INTERACT_ObservationSurface")));
        Vector2 axis = new Vector2(across.x,across.z).normalized;
        FootprintSetup.Place(receivers,stage.oxygen,"O",.392f,table,axis,false);
        for (int i=0; i<Keys.Length; i++) {
            float height = Keys[i] == "C" ? .111f : .122f;
            FootprintSetup.Place(receivers,stage.visitors[i],Keys[i],height,table,axis,false);
            FootprintSetup.Place(receivers,stage.visitors[i],Keys[i],height,Find(room,"Anchor_Material_"+Bays[i]).position,axis,true);
        }
        FootprintSetup.Place(receivers,stage.crystalCarbon,"C_Crystal",.111f,table,axis,false);
        FootprintSetup.Place(receivers,stage.crystalCarbon,"C_Crystal",.111f,Find(room,"Anchor_Material_"+Bays[1]).position,axis,true);
        RenderSettings.fog = false;
        foreach (var renderer in room.GetComponentsInChildren<MeshRenderer>())
            if (renderer.transform.IsChildOf(journalRoot)) GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, 0);
            else if (!renderer.gameObject.isStatic) GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.BatchingStatic);
        QualitySettings.shadowDistance = 12;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.antiAliasing = 2;
        QualitySettings.vSyncCount = 0;
        PlayerSettings.companyName = "元素许愿工坊";
        PlayerSettings.productName = "元素许愿工坊";
        PlayerSettings.colorSpace = ColorSpace.Gamma;
        PlayerSettings.bundleVersion = "0.9.0";
        PlayerSettings.runInBackground = true;
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.template = "PROJECT:Workshop";
        PlayerSettings.WebGL.initialMemorySize = 96;
        PlayerSettings.WebGL.maximumMemorySize = 512;
        PlayerSettings.WebGL.dataCaching = false;
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("WORKSHOP_ASSEMBLED camera=" + camera.transform.position.ToString("F3") + " hero=" + stage.oxygen.position.ToString("F3") + " mirror=" + mirrored + " frame=" + frame.eulerAngles);
    }

    [MenuItem("元素许愿工坊/构建首章网页版")]
    public static void BuildWeb()
    {
        if (!File.Exists(ScenePath)) Assemble();
        FlowerDewImporter.ValidateClip();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] {ScenePath}, locationPathName = "Builds/Web", target = BuildTarget.WebGL,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("WebGL build " + report.summary.result + ", errors " + report.summary.totalErrors);
        File.Copy("ThirdPartyNotices/LXGWWenKai.txt", "Builds/Web/Font-license.txt", true);
        File.WriteAllText("Builds/Web/.nojekyll", "");
        Debug.Log("WORKSHOP_WEB_BUILT " + report.summary.totalSize + " bytes");
    }

    public static void AssembleAndBuild() { Assemble(); BuildWeb(); }
}
