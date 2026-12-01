using System;
using UnityEngine;

public sealed partial class WorkshopHUD
{
    const float EnterSeconds = .24f;
    const float LeaveSeconds = .12f;
    Chapter.Page shownPage, previousPage;
    bool showedEnding;
    float enteredAt, leavingAt;
    Action leaving;
    float drawingOpacity = 1f;

    void SyncPanel()
    {
        if (shownPage == chapter.State && showedEnding == chapter.EndingReady) return;
        previousPage = shownPage;
        shownPage = chapter.State;
        showedEnding = chapter.EndingReady;
        enteredAt = chapter.PresentationTime;
        leaving = null;
    }

    float Entrance => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((chapter.PresentationTime - enteredAt) / EnterSeconds));
    float Visibility => leaving == null ? Entrance :
        1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((chapter.PresentationTime - leavingAt) / LeaveSeconds));

    void TurnPage(Action next)
    {
        if (leaving != null) return;
        leaving = next;
        leavingAt = chapter.PresentationTime;
    }

    void UpdatePanel()
    {
        SyncPanel();
        if (leaving == null || chapter.PresentationTime - leavingAt < LeaveSeconds) return;
        Action next = leaving;
        leaving = null;
        next();
    }

    // All coordinates, including the world input blocker, come from the same moving rectangle.
    Rect PanelBounds()
    {
        float cx = W * .5f, cy = H * .5f;
        Rect panel;
        Vector2 direction = Vector2.up;
        switch (chapter.State)
        {
            case Chapter.Page.Intro: panel = new Rect(cx - 285, cy - 115, 570, 230); break;
            case Chapter.Page.Letter: panel = new Rect(cx - 346, H - 325, 692, 292); break;
            case Chapter.Page.LensNote:
                panel = new Rect(cx - 32, cy - 180, 636, 292);
                direction = Vector2.right;
                break;
            case Chapter.Page.WaterNote: panel = new Rect(cx - 346, cy - 146, 692, 292); break;
            case Chapter.Page.Partners: panel = new Rect(cx - 520, H - 166, 1040, 138); break;
            case Chapter.Page.Place:
                panel = new Rect(cx - 608, H - 196, 464, 168);
                direction = Vector2.left;
                break;
            case Chapter.Page.Ready:
            case Chapter.Page.Result: panel = new Rect(cx - 442, cy + 138, 884, 146); break;
            case Chapter.Page.Reaction: panel = new Rect(cx - 295, cy + 144, 590, 92); break;
            case Chapter.Page.Trace:
                if (!chapter.IsReview) return Rect.zero;
                panel = new Rect(cx - 91, cy + 151, 182, 50);
                break;
            case Chapter.Page.Ending:
                if (!chapter.EndingReady) return Rect.zero;
                panel = new Rect(cx + 179, cy - 93, 427, 300);
                direction = Vector2.right;
                break;
            case Chapter.Page.Workshop: panel = new Rect(cx - 245, cy - 118, 490, 236); break;
            default: return Rect.zero;
        }
        panel.position += direction * ((1f - Visibility) * (leaving == null ? 16f : 6f));
        return panel;
    }

    void DrawPlacement(Rect r, string avatar, string title, string body)
    {
        GlassFace(r, 27, Paper, .38f, true, WorkshopGlass.Lens.Panel);
        Medallion(new Rect(r.x + 21, r.y + 15, 51, 51), avatar);
        Text(new Rect(r.x + 85, r.y + 14, r.width - 106, 48), title, 25, Ink, true);
        Text(new Rect(r.x + 24, r.y + 66, r.width - 48, 34), body, 18, Quiet);
        if (Button(new Rect(r.x + 24, r.y + 108, 186, 46), "放到桌上", true)) TurnPage(chapter.PlacePartner);
        else if (Button(new Rect(r.x + 223, r.y + 108, 204, 46), "换一位伙伴", false)) TurnPage(chapter.Back);
    }

    void DrawGardenReply(Rect r)
    {
        GlassFace(r, 29, Paper, .47f, true, WorkshopGlass.Lens.Panel);
        Medallion(new Rect(r.x + 23, r.y + 20, 63, 63), "O");
        Text(new Rect(r.x + 102, r.y + 17, r.width - 124, 26), "氧从花园寄来的信", 16, Clay, true);
        Text(new Rect(r.x + 102, r.y + 43, r.width - 124, 40), "我在花瓣上啦！", 29, Ink, true);
        Text(new Rect(r.x + 25, r.y + 100, r.width - 50, 71),
            "我和两个氢牵着手，成了一个水分子。\n好多好多水分子聚在一起，\n就是你看到的这滴水！",
            19, Ink, false, TextAnchor.UpperLeft, true);
        float w = r.width - 48, half = (w - 10) * .5f;
        if (Button(new Rect(r.x + 24, r.y + 174, w, 46), "返回工坊", true)) TurnPage(chapter.ReturnWorkshop);
        else if (Button(new Rect(r.x + 24, r.y + 229, half, 43), "再看一次", false)) TurnPage(chapter.ReplayEnding);
        else if (Button(new Rect(r.x + 34 + half, r.y + 229, half, 43), "再画一次", false)) TurnPage(chapter.Review);
    }

    void DrawWorkshopChoices(Rect r)
    {
        GlassFace(r, 31, Paper, .42f, true, WorkshopGlass.Lens.Panel);
        Text(new Rect(r.x + 20, r.y + 20, r.width - 40, 45), "还想玩什么？", 31, Ink, true, TextAnchor.MiddleCenter);
        Text(new Rect(r.x + 20, r.y + 74, r.width - 40, 72),
            "翻开桌上的图鉴，看看你遇到的伙伴。\n也可以再玩一次，换位伙伴试试。",
            20, Quiet, false, TextAnchor.MiddleCenter);
        if (Button(new Rect(r.x + 24, r.y + 161, 211, 48), "再玩一次", true)) TurnPage(chapter.Replay);
        else if (Button(new Rect(r.x + 255, r.y + 161, 211, 48), "再画一次", false)) TurnPage(chapter.Review);
    }
}
