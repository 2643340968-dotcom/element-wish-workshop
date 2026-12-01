using System;
using UnityEngine;

/// <summary>Object-space camera projections remain attached to each physical character part.</summary>
[ExecuteAlways]
public sealed class RoleSurfaceFrame : MonoBehaviour
{
    [Serializable]
    public struct Part
    {
        public Renderer renderer;
        public Vector4 x, y, z;
    }
    public Part[] parts;

    const int Blink = 0, Glad = 1, Curious = 2;
    static readonly int Acting = Shader.PropertyToID("_FaceAct");
    static Chapter chapter;
    MaterialPropertyBlock block;
    string role;
    float age, individual;
    int page = -1, pose = Blink;
    int strength;
    public int FaceRevision { get; private set; }

    void OnEnable()
    {
        page = -1;
        age = 0;
        strength = 0;
        individual = Mathf.Abs(GetInstanceID() % 113) / 113f;
        ApplyRows();
        FaceRevision++;
    }

    public void ApplyRows()
    {
        if(parts==null) return;
        if(block==null) block=new MaterialPropertyBlock();
        foreach(var part in parts)
        {
            if(!part.renderer) continue;
            if (role == null && part.renderer.sharedMaterial)
            {
                string materialName = part.renderer.sharedMaterial.name;
                int end = materialName.IndexOf('-');
                if (end > 0) role = materialName.Substring(0, end);
            }
            part.renderer.GetPropertyBlock(block);
            block.SetVector("_StudioX",part.x);
            block.SetVector("_StudioY",part.y);
            block.SetVector("_StudioZ",part.z);
            block.SetVector(Acting, new Vector4(pose, strength / 10f, 0, 0));
            part.renderer.SetPropertyBlock(block);
        }
    }

    void LateUpdate()
    {
        if (!Application.isPlaying || parts == null || role == null) return;
        if (!chapter) chapter = FindObjectOfType<Chapter>();
        if (!chapter || chapter.AtlasVisible) return;
        Chapter.Page state = chapter.State;
        if (page != (int)state)
        {
            page = (int)state;
            age = 0;
        }
        float dt = chapter.PresentationDelta;
        age += dt;
        bool oxygen = role == "O";
        bool chosen = role == chapter.SelectedKey;
        int target = Blink;
        float amount = 0;
        if (state == Chapter.Page.Ending && (oxygen || role == "H"))
        {
            target = Glad;
            amount = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.86f, WaterWishPerformance.HandsTogether + .14f, chapter.EndingElapsed));
        }
        else
        {
            if ((oxygen && state == Chapter.Page.Letter) ||
                ((oxygen || chosen) && (state == Chapter.Page.LensNote || state == Chapter.Page.Reaction)))
            {
                target = Curious;
                amount = Mathf.SmoothStep(0, 1, age / .30f);
            }
            else if ((chosen && (state == Chapter.Page.Place || state == Chapter.Page.Result)) ||
                     ((oxygen || chosen) && (state == Chapter.Page.WaterNote || state == Chapter.Page.Trace)))
            {
                target = Glad;
                amount = Mathf.SmoothStep(0, 1, age / .38f);
                if (state == Chapter.Page.Place) amount *= 1 - Mathf.SmoothStep(0, 1, (age - 1.3f) / .65f);
            }
            float first = oxygen && state == Chapter.Page.Welcome ? 1.06f : 2f + individual * 1.75f;
            float since = age - first;
            if (since >= 0)
            {
                float beat = Mathf.Repeat(since, 4.35f + individual * 1.15f);
                if (beat < .43f)
                {
                    // Briefly return to the original open face before and after a blink.
                    if (beat < .065f) amount *= 1 - Mathf.SmoothStep(0, 1, beat / .065f);
                    else if (beat > .35f) amount *= Mathf.SmoothStep(0, 1, (beat - .35f) / .08f);
                    else
                    {
                        target = Blink;
                        amount = Mathf.SmoothStep(0, 1, (beat - .065f) / .065f)
                               * (1 - Mathf.SmoothStep(0, 1, (beat - .24f) / .11f));
                    }
                }
            }
        }
        int step = Mathf.RoundToInt(amount * 10);
        if (strength == step && (step == 0 || pose == target)) return;
        pose = target;
        strength = step;
        Vector4 cue = new Vector4(pose, step / 10f, 0, 0);
        foreach (Part part in parts)
        {
            if (!part.renderer) continue;
            part.renderer.GetPropertyBlock(block);
            block.SetVector(Acting, cue);
            part.renderer.SetPropertyBlock(block);
        }
        FaceRevision++;
    }
}
