using UnityEngine;

public sealed partial class WorkshopHUD
{
    float timeBesideOxygen;
    float captionAmount;

    void Update()
    {
        UpdatePanel();
        if (chapter.State != Chapter.Page.Welcome)
        {
            timeBesideOxygen = captionAmount = 0f;
            return;
        }
        if (chapter.AtlasVisible) return;
        float delta = chapter.PresentationDelta;
        timeBesideOxygen += delta;
        Vector2 mouse = Input.mousePosition;
        bool near = WishControlContains(new Vector2(mouse.x, Screen.height - mouse.y) / Scale);
        float target = near || timeBesideOxygen > 2.8f ? 1f : 0f;
        captionAmount = Mathf.MoveTowards(captionAmount, target, delta * 5.5f);
    }

    bool WishBounds(out Rect bounds, out Vector2 center)
    {
        bounds = default;
        center = default;
        if (!stage || chapter.State != Chapter.Page.Welcome || chapter.AtlasVisible ||
            !stage.TryWishAnchor(out Vector3 anchor)) return false;
        Vector3 projected = stage.deskCamera.WorldToScreenPoint(anchor);
        if (projected.z <= 0f) return false;
        float pop = Mathf.Clamp01(timeBesideOxygen / .30f);
        center = new Vector2(projected.x, Screen.height - projected.y) / Scale;
        center.y += 7f * (1f - pop) - 2f * Mathf.Sin(timeBesideOxygen * 2.6f);
        center.x = Mathf.Clamp(center.x, 55, W - 132);
        center.y = Mathf.Clamp(center.y, 109, H - 67);
        float diameter = Mathf.Lerp(55, 65, Mathf.SmoothStep(0, 1, pop)) + 3f * Mathf.Sin(Mathf.PI * pop);
        float extension = 65f * Mathf.SmoothStep(0, 1, captionAmount);
        bounds = new Rect(center.x - diameter*.5f, center.y - diameter*.5f, diameter + extension, diameter);
        return true;
    }

    bool WishControlContains(Vector2 guiPoint) => WishBounds(out Rect bounds, out _) && bounds.Contains(guiPoint);

    public bool GetWishHotspot(out Vector2 normalized, out bool hovered)
    {
        normalized = default;
        hovered = false;
        if (!WishBounds(out Rect r, out Vector2 center)) return false;
        normalized = new Vector2(center.x / W, center.y / H);
        Vector2 mouse = Input.mousePosition;
        hovered = r.Contains(new Vector2(mouse.x, Screen.height - mouse.y) / Scale);
        return true;
    }

    void DrawWishPrompt()
    {
        if (!WishBounds(out Rect r, out Vector2 center)) return;
        bool over = Hover(r);
        Vector2 corner = new Vector2(r.x + 8, r.yMax - 4);
        GlassFace(new Rect(corner.x - 17, corner.y + 10, 7, 7), 3.5f, Blush, .26f, false, WorkshopGlass.Lens.Button);
        GlassFace(new Rect(corner.x - 10, corner.y + 1, 12, 12), 6f, Blush, .30f, false, WorkshopGlass.Lens.Button);
        GlassFace(r, r.height*.5f, RGB(255, 208, 226), over ? .45f : .32f, true,
            WorkshopGlass.Lens.Button, over && Input.GetMouseButton(0));
        Text(new Rect(r.x, r.y - 2, r.height, r.height), "?", 39, Berry, true, TextAnchor.MiddleCenter);
        if (captionAmount > .65f)
        {
            Color ink = Berry;
            ink.a = Mathf.InverseLerp(.65f, 1f, captionAmount);
            Text(new Rect(center.x + 22, r.y, 67, r.height), "看愿望", 17, ink, true, TextAnchor.MiddleCenter);
        }
        if (Hit(r)) chapter.ReadWish();
    }
}
