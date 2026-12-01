using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>Announce changes to the hosting web page's accessible status area.</summary>
[RequireComponent(typeof(Chapter))]
public sealed class WebChapterStatus : MonoBehaviour
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    static extern void WorkshopAnnounce(string phase, string partner, string carbonForm, int bonds, int atlas,
        string book, string label, string stageCue);
    [DllImport("__Internal")]
    static extern void WorkshopWishHotspot(float x, float y, int hover);
    WorkshopHUD hud;
    Vector2 published = new Vector2(-1f, -1f);
    bool pointerOverWish;
    string announcedCue = "";
#endif
    Chapter chapter;
    void Start()
    {
        chapter = GetComponent<Chapter>();
#if UNITY_WEBGL && !UNITY_EDITOR
        hud = GetComponent<WorkshopHUD>();
#endif
        chapter.Changed += Announce;
        Announce();
    }
    void OnDestroy() { if (chapter != null) chapter.Changed -= Announce; }
#if UNITY_WEBGL && !UNITY_EDITOR
    void LateUpdate()
    {
        if (announcedCue != StageCue()) Announce();
        bool visible = hud.GetWishHotspot(out Vector2 point, out bool hovered);
        if (!visible) point = new Vector2(-1f, -1f);
        if ((point - published).sqrMagnitude < .0000001f && hovered == pointerOverWish) return;
        published = point;
        pointerOverWish = hovered;
        WorkshopWishHotspot(point.x, point.y, hovered ? 1 : 0);
    }
#endif
    void Announce()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        string book = chapter.AtlasOpen ? (chapter.AtlasProgress == 1f ? "open" : "opening")
            : (chapter.AtlasVisible ? "closing" : "closed");
        announcedCue = StageCue();
        string text = chapter.AtlasOpen ? "图鉴打开啦。左页是元素伙伴，右页是观察镜里的新发现。" : Caption(announcedCue);
        WorkshopAnnounce(chapter.State.ToString(), chapter.Partner, chapter.CarbonForm, chapter.Bonds,
            chapter.AtlasOpen ? 1 : 0, book, text, announcedCue);
#endif
    }
    string StageCue()
    {
        if (chapter.State != Chapter.Page.Ending) return "";
        if (chapter.EndingElapsed < 1.12f) return "arrive";
        if (chapter.EndingElapsed < WaterWishPerformance.HandsTogether) return "reach";
        if (chapter.EndingElapsed < WaterWishPerformance.FormDrop) return "hands";
        if (chapter.EndingElapsed < WaterWishPerformance.DropAlone) return "forming";
        return chapter.EndingReady ? "landed" : "falling";
    }

    string Caption(string cue)
    {
        switch (chapter.State)
        {
            case Chapter.Page.Intro: return "欢迎来到元素工坊！听听元素的小愿望，再帮它找个伙伴。点「看看谁来了」开始。";
            case Chapter.Page.Arrival: return "氧从门口飘过来啦。";
            case Chapter.Page.Welcome: return "点氧头旁的问号，看看它的小愿望。";
            case Chapter.Page.Letter: return "氧想住进花瓣上的小水滴。点「我来找伙伴」，帮它找找谁能和它组成水。";
            case Chapter.Page.Partners: return "点一个头像选伙伴，也可以把柜子里的伙伴拖到桌上。";
            case Chapter.Page.Place: return "点桌上的亮圈，放下伙伴。";
            case Chapter.Page.LensNote: return "伙伴也有一个小问题。点「打开观察镜」看看吧。";
            case Chapter.Page.Ready: return "伙伴都站好了。点「看看会怎样」，看谁和谁连在一起。";
            case Chapter.Page.Reaction: return "跟着一个氧原子，看看它和谁牵手。";
            case Chapter.Page.Result:
                if (chapter.Partner == "H") return "两个水分子出现了！点「放大水分子」仔细看看。";
                if (chapter.Partner == "C") return "碳和氧组成了二氧化碳。再选一位伙伴试试吧。";
                return "氦还是自己飘。再选一位伙伴试试吧。";
            case Chapter.Page.WaterNote: return "氧想请你给水分子画张合影。点「我来画线」试试。";
            case Chapter.Page.Trace: return "水分子的两条线，你已经画好了 " + chapter.Bonds + " 条。";
            case Chapter.Page.Ending:
                switch (cue)
                {
                    case "arrive": return "氧和两个氢回到桌上，朝彼此靠近。";
                    case "reach": return "它们转过身，向彼此伸出了手。";
                    case "hands": return "看，它们真的牵起了手！一个氧连着两个氢。";
                    case "forming": return "好多好多水分子聚在一起，小水滴出现啦！";
                    case "falling": return "小水滴落向花瓣，花儿轻轻晃了晃。";
                    default: return "氧的愿望实现啦！可以返回工坊，也可以点「再看一次」。";
                }
            default: return "回到工坊啦。可以翻开图鉴，也可以再玩一次。";
        }
    }
}
