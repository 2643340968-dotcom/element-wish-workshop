using UnityEngine;

/// <summary>Captures the camera before the HUD, then shades the curved glass in screen space.</summary>
[DisallowMultipleComponent, RequireComponent(typeof(Camera))]
public sealed class WorkshopGlass : MonoBehaviour
{
    public enum Lens { None, Panel, Button }
    static WorkshopGlass active;
    RenderTexture sceneBlur, sceneDetail;
    Material blur, glass, lensGlass, bookGlass;
    static readonly int GlassRect = Shader.PropertyToID("_GlassRect");
    static readonly int GlassSize = Shader.PropertyToID("_GlassSize");
    static readonly int GlassTint = Shader.PropertyToID("_GlassTint");
    static readonly int GlassScale = Shader.PropertyToID("_GlassScale");
    static readonly int GlassPointer = Shader.PropertyToID("_GlassPointer");
    static readonly int BlurAxis = Shader.PropertyToID("_BlurAxis");
    static readonly int FineScene = Shader.PropertyToID("_FineScene");
    static readonly int LensOptions = Shader.PropertyToID("_LensOptions");

    public static void Attach(Camera camera)
    {
        if (camera && !camera.GetComponent<WorkshopGlass>()) camera.gameObject.AddComponent<WorkshopGlass>();
    }

    void OnEnable()
    {
        active = this;
        blur = CreateMaterial("WorkshopGlassBlur");
        glass = CreateMaterial("WorkshopGlassSurface");
        lensGlass = CreateMaterial("WorkshopDialogueLens");
        bookGlass = CreateMaterial("WorkshopAtlasGlass");
    }

    static Material CreateMaterial(string name)
    {
        Shader shader = Resources.Load<Shader>(name);
        return shader && shader.isSupported ? new Material(shader) { hideFlags = HideFlags.HideAndDontSave } : null;
    }

    void OnDisable()
    {
        if (active == this) active = null;
        if (sceneBlur) { sceneBlur.Release(); Destroy(sceneBlur); }
        if (sceneDetail) { sceneDetail.Release(); Destroy(sceneDetail); }
        if (blur) Destroy(blur);
        if (glass) Destroy(glass);
        if (lensGlass) Destroy(lensGlass);
        if (bookGlass) Destroy(bookGlass);
    }

    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (blur && glass)
        {
            int w = Mathf.Max(2, source.width / 4), h = Mathf.Max(2, source.height / 4);
            if (!sceneBlur || sceneBlur.width != w || sceneBlur.height != h)
            {
                if (sceneBlur) { sceneBlur.Release(); Destroy(sceneBlur); }
                sceneBlur = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32) {
                    name = "Workshop glass scenery", filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
                };
                sceneBlur.Create();
            }
            if (lensGlass)
            {
                int fineW = Mathf.Max(2, source.width / 2), fineH = Mathf.Max(2, source.height / 2);
                if (!sceneDetail || sceneDetail.width != fineW || sceneDetail.height != fineH)
                {
                    if (sceneDetail) { sceneDetail.Release(); Destroy(sceneDetail); }
                    sceneDetail = new RenderTexture(fineW, fineH, 0, RenderTextureFormat.ARGB32) {
                        name = "Workshop glass tabletop detail", filterMode = FilterMode.Bilinear,
                        wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
                    };
                    sceneDetail.Create();
                }
                Graphics.Blit(source, sceneDetail);
            }
            var temp = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            temp.filterMode = FilterMode.Bilinear;
            temp.wrapMode = TextureWrapMode.Clamp;
            // The taps are measured in game-view pixels, keeping the frost consistent on resize.
            float step = Mathf.Max(1.4f, source.height / 260f);
            blur.SetVector(BlurAxis, new Vector4(step / source.width, 0, 0, 0));
            Graphics.Blit(source, temp, blur);
            blur.SetVector(BlurAxis, new Vector4(0, step / source.height, 0, 0));
            Graphics.Blit(temp, sceneBlur, blur);
            RenderTexture.ReleaseTemporary(temp);
        }
        Graphics.Blit(source, destination);
    }

    public static bool Draw(Rect rect, float radius, Color tint, float density = .52f, bool shadow = true,
        Lens lens = Lens.None, bool pressed = false, float opacity = 1f)
    {
        if (Event.current.type != EventType.Repaint) return true;
        if (!active || !active.glass || !active.sceneBlur) return false;
        Matrix4x4 matrix = GUI.matrix;
        Vector3 top = matrix.MultiplyPoint3x4(new Vector3(rect.xMin, rect.yMin));
        Vector3 end = matrix.MultiplyPoint3x4(new Vector3(rect.xMax, rect.yMax));
        Rect pixels = Rect.MinMaxRect(top.x, top.y, end.x, end.y);
        if (pixels.width <= 0 || pixels.height <= 0) return true;
        float scale = pixels.height / rect.height;
        Material mat = active.glass;
        if (lens != Lens.None && active.lensGlass && active.sceneDetail)
        {
            mat = active.lensGlass;
            mat.SetTexture(FineScene, active.sceneDetail);
            mat.SetVector(LensOptions, new Vector4(lens == Lens.Button ? 1 : 0, pressed ? 1 : 0, opacity, 0));
        }
        mat.SetVector(GlassRect, new Vector4(pixels.center.x, Screen.height - pixels.center.y, pixels.width / 2, pixels.height / 2));
        mat.SetVector(GlassSize, new Vector4(Screen.width, Screen.height, 1f / Screen.width, 1f / Screen.height));
        mat.SetVector(GlassScale, new Vector4(radius * scale, scale, density, shadow ? 1 : 0));
        mat.SetColor(GlassTint, tint);
        mat.SetVector(GlassPointer, Input.mousePosition);
        float pad = shadow ? (lens == Lens.None ? 14 : 21) * scale : scale;
        Rect expanded = Rect.MinMaxRect(pixels.xMin-pad,pixels.yMin-pad,pixels.xMax+pad,pixels.yMax+pad);
        GUI.matrix = Matrix4x4.identity;
        Graphics.DrawTexture(expanded, active.sceneBlur, mat);
        GUI.matrix = matrix;
        return true;
    }

    // The book's UV frame follows its rotation and non-uniform scale from the desk into reading view.
    public static bool DrawBook(Rect rect, Texture2D folio, float opacity)
    {
        if (Event.current.type != EventType.Repaint) return true;
        if (!active || !active.bookGlass || !active.sceneBlur || !active.sceneDetail) return false;
        Matrix4x4 matrix = GUI.matrix;
        Vector2 tl = matrix.MultiplyPoint3x4(new Vector3(rect.xMin, rect.yMin));
        Vector2 tr = matrix.MultiplyPoint3x4(new Vector3(rect.xMax, rect.yMin));
        Vector2 bl = matrix.MultiplyPoint3x4(new Vector3(rect.xMin, rect.yMax));
        Vector2 br = tr + bl - tl;
        Vector2 low = Vector2.Min(Vector2.Min(tl, tr), Vector2.Min(bl, br));
        Vector2 high = Vector2.Max(Vector2.Max(tl, tr), Vector2.Max(bl, br));
        Vector2 u = tr - tl, v = bl - tl;
        u.y = -u.y;
        v.y = -v.y;
        u /= Mathf.Max(.001f, u.sqrMagnitude);
        v /= Mathf.Max(.001f, v.sqrMagnitude);
        Material mat = active.bookGlass;
        mat.SetVector("_BookOrigin", new Vector4(tl.x, Screen.height - tl.y, opacity, (tr - tl).magnitude / rect.width));
        mat.SetVector("_BookFrame", new Vector4(u.x, u.y, v.x, v.y));
        mat.SetVector(GlassSize, new Vector4(Screen.width, Screen.height, 1f/Screen.width, 1f/Screen.height));
        mat.SetTexture(FineScene, active.sceneDetail);
        mat.SetTexture("_Folio", folio);
        GUI.matrix = Matrix4x4.identity;
        Graphics.DrawTexture(Rect.MinMaxRect(low.x, low.y, high.x, high.y), active.sceneBlur, mat);
        GUI.matrix = matrix;
        return true;
    }
}
