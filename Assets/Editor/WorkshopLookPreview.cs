using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;

// Render the saved scene at the Blender camera to check imported color, UVs and shadows.
public static class WorkshopLookPreview
{
    public static void Capture()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/WishWorkshop.unity");
        var camera=Camera.main;
        var folder=Path.GetFullPath("../.unity-work/look");
        Directory.CreateDirectory(folder);
        var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var prior=RenderTexture.active;
        var hero=GameObject.Find("元素伙伴");
        var shadows=GameObject.Find("角色在工坊中的落影");
        var pixels=new Texture2D(1280,720,TextureFormat.RGB24,false);
        camera.targetTexture=target;
        void CaptureFrame(string name) {
            camera.Render();
            RenderTexture.active=target;
            pixels.ReadPixels(new Rect(0,0,1280,720),0,0);
            pixels.Apply();
            File.WriteAllBytes(Path.Combine(folder,name+".png"),pixels.EncodeToPNG());
        }
        try {
            CaptureFrame("unity-stage");
            hero.SetActive(false); shadows.SetActive(false);
            CaptureFrame("unity-empty-room");
        } finally {
            hero.SetActive(true); shadows.SetActive(true);
            camera.targetTexture=null;
            RenderTexture.active=prior;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(pixels);
        }
    }
    public static void AssemblePreviewAndBuild()
    {
        WorkshopProject.Assemble();
        Capture();
        WorkshopProject.BuildWeb();
    }
}
