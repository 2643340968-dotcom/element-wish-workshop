using System;
using UnityEditor;
using UnityEngine;

public static class CrystalCarbonModel
{
    public static Transform Place(Transform darkCarbon, Transform parent)
    {
        const float height = .111f;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/C_Crystal.fbx");
        if (!prefab) throw new InvalidOperationException("缺少晶体碳模型 C_Crystal.fbx");
        Transform darkOrientation = darkCarbon.Find("模型朝向");
        if (!darkOrientation) throw new InvalidOperationException("深色碳缺少模型朝向");

        var foot = new GameObject("C_Crystal • 晶体碳").transform;
        foot.SetParent(parent, false);
        foot.position = darkCarbon.position;
        var orientation = new GameObject("模型朝向").transform;
        orientation.SetParent(foot, false);
        orientation.rotation = darkOrientation.rotation;
        orientation.localScale = darkOrientation.localScale;
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, orientation);
        var renderers = instance.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) throw new InvalidOperationException("晶体碳没有可渲染的网格");
        foot.localScale *= height / BoundsOf(renderers).size.y;
        Bounds sized = BoundsOf(renderers);
        var bottomCenter = new Vector3(sized.center.x, sized.min.y, sized.center.z);
        orientation.position += foot.position - bottomCenter;
        RoleLook.Apply("C_Crystal", instance.transform);
        return foot;
    }

    static Bounds BoundsOf(Renderer[] renderers)
    {
        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }
}
