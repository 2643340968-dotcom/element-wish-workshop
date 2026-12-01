using UnityEngine;

public sealed partial class WorkshopHUD
{
    static readonly Color LetterRule = new Color32(148, 84, 112, 86);
    static readonly Color LetterRose = RGB(122, 54, 84);
    static readonly Color LetterInk = RGB(66, 35, 53);

    void DrawIntro()
    {
        Rect panel = PanelBounds();
        GlassFace(panel, 35, RGB(255,236,244), .43f, true, WorkshopGlass.Lens.Panel);
        Text(new Rect(panel.x + 26, panel.y + 22, panel.width - 52, 50),
            "欢迎来到元素工坊", 34, LetterInk, true, TextAnchor.MiddleCenter);
        Text(new Rect(panel.x + 26, panel.y + 82, panel.width - 52, 64),
            "元素伙伴会来这里许愿。\n点点它头旁的问号，听听愿望，再帮它找个伙伴吧！",
            21, LetterInk, false, TextAnchor.MiddleCenter);
        Rect invite = new Rect(panel.center.x - 105f, panel.y + 155f, 210f, 50f);
        if (StoryAction(invite, "看看谁来了")) TurnPage(chapter.InviteVisitor);
    }

    void DrawStory()
    {
        Chapter.Page page = chapter.State;
        Rect paper = PanelBounds();

        string sender, title, message, action;
        if (page == Chapter.Page.Letter)
        {
            sender = "氧的小愿望";
            title = "我想住进小水滴";
            message = "雨停啦，花瓣上的小水滴亮晶晶的。\n我也想变成水，落在软软的花瓣上！\n你能帮我找到牵手的伙伴吗？";
            action = "我来找伙伴";
        }
        else if (page == Chapter.Page.LensNote)
        {
            sender = MaterialName() + "想知道";
            if (chapter.Partner == "H")
            {
                title = "氧也牵着手吗？";
                message = "我是氢，正牵着另一个氢呢！\n氧身边也有个伙伴吗？\n打开观察镜，我们一起找找。";
            }
            else if (chapter.Partner == "C")
            {
                title = "氧会和我组成什么？";
                message = "我是一块碳，身体里有好多碳原子。\n打开观察镜看看，\n哪个碳原子会靠近氧呢？";
            }
            else
            {
                title = "我会牵谁的手呢？";
                message = "我是氦，平时喜欢自己飘来飘去。\n碰见氧，我会牵它的手吗？\n打开观察镜看看吧。";
            }
            action = "打开观察镜";
        }
        else
        {
            sender = "氧想请你帮个忙";
            title = "帮我们画张合影吧";
            message = "看，我在中间，两个氢在我两边！\n沿着我们牵手的地方画两条线吧。\n我想把这张合影带去花园。";
            action = "我来画线";
        }

        GlassFace(paper, 34, RGB(255,236,244), .43f, true, WorkshopGlass.Lens.Panel);

        DrawStoryStamp(new Rect(paper.x + 23, paper.y + 23, 168, 246), page);
        float split = paper.x + 212f;
        Fill(new Rect(split, paper.y + 22, 1.2f, paper.height - 44), LetterRule);
        float x = split + 22f;
        float width = paper.xMax - x - 26f;
        Text(new Rect(x, paper.y + 15, width, 26), sender, 16, LetterRose, true);
        Text(new Rect(x, paper.y + 43, width, 46), title, 30, LetterInk, true);
        Fill(new Rect(x, paper.y + 96, width, 1.1f), LetterRule);
        Text(new Rect(x, paper.y + 110, width, 92), message, 21, LetterInk, false, TextAnchor.UpperLeft, true);

        Rect button = new Rect(x, paper.y + 214f, 204f, 50f);
        if (StoryAction(button, action)) TurnPage(chapter.AdvanceStory);
    }

    bool StoryAction(Rect r, string text)
    {
        bool over = Hover(r);
        LayeredGlass(r, r.height*.5f, RGB(251,186,212), over ? .65f : .52f, .88f, WorkshopGlass.Lens.Button,
            over && Input.GetMouseButton(0));
        Text(r, text, 19, Ink, true, TextAnchor.MiddleCenter);
        return Hit(r);
    }

    // Allow a mounted lens to transmit the panel and binding already drawn beneath it.
    void LayeredGlass(Rect r, float radius, Color tint, float density, float opacity, WorkshopGlass.Lens lens,
        bool pressed = false)
    {
        if (!WorkshopGlass.Draw(r, radius, tint, density, true, lens, pressed, opacity * drawingOpacity))
        {
            Round(r, new Color(1f, .96f, .98f, .68f), Mathf.RoundToInt(radius));
            tint.a = .66f;
            Round(Inset(r, 1.6f), tint, Mathf.RoundToInt(radius) - 1);
        }
    }

    void DrawStoryStamp(Rect stamp, Chapter.Page page)
    {
        if (Event.current.type != EventType.Repaint) return;
        LayeredGlass(stamp, 25, RGB(255,221,234), .55f, .63f, WorkshopGlass.Lens.Panel);
        Rect illustration = new Rect(stamp.x + 11, stamp.y + 11, stamp.width - 22, stamp.height - 62);
        Vector2 c = illustration.center;
        string caption;
        if (page == Chapter.Page.Letter)
        {
            DrawGardenStamp(c);
            caption = "雨后的花园";
        }
        else if (page == Chapter.Page.LensNote)
        {
            DrawLensStamp(c);
            caption = "镜下的" + MaterialName();
        }
        else
        {
            DrawWaterStamp(c);
            caption = "水分子  H₂O";
        }
        float right = stamp.xMax - 11;
        Fill(new Rect(stamp.x + 12, illustration.yMax + 8, right - stamp.x - 12, 1), LetterRule);
        Text(new Rect(stamp.x + 9, illustration.yMax + 11, stamp.width - 18, 33), caption, 17, Quiet, true, TextAnchor.MiddleCenter);
    }

    void DrawGardenStamp(Vector2 c)
    {
        Dot(c + new Vector2(38, -50), 23, RGB(250, 233, 187));
        DrawAtomPortrait("O", c + new Vector2(-4, 2), 114);
        Vector2 left = c + new Vector2(-50, 50), right = c + new Vector2(42, 48);
        Color stem = RGB(119, 148, 113);
        Stroke(left, left + new Vector2(10, 29), 2.3f, stem);
        Stroke(right, right + new Vector2(-7, 27), 2.3f, stem);
        Stroke(right + new Vector2(-3, 13), right + new Vector2(5, 7), 2.4f, stem);
        Flower(left, 1.24f, RGB(231, 155, 174));
        Flower(right, 1.52f, RGB(255, 244, 228));
        Dot(right + new Vector2(9, -8), 5.7f, RGB(117, 184, 187));
        Dot(right + new Vector2(8, -10), 1.7f, White);
    }

    void DrawLensStamp(Vector2 c)
    {
        Vector2 lens = c + new Vector2(-10, -8);
        Color brass = RGB(172, 119, 91);
        Vector2 end = lens + new Vector2(61, 65);
        Stroke(lens + new Vector2(32, 34), end, 12, brass);
        Dot(end, 6, brass);
        Dot(lens, 56, brass);
        Dot(lens, 52, RGB(251, 239, 222));
        Dot(lens, 48, RGB(225, 238, 230));
        DrawAtomPortrait(PartnerAvatar(), lens, 82);
        Dot(lens + new Vector2(-34, -25), 4, White);
        Dot(lens + new Vector2(-38, -15), 2, White);
    }

    void DrawWaterStamp(Vector2 c)
    {
        Vector2 o = c + new Vector2(0, -23);
        Vector2 hLeft = c + new Vector2(-46, 16), hRight = c + new Vector2(46, 16);
        Color bond = RGB(127, 149, 156);
        Stroke(o, hLeft, 5, bond);
        Stroke(o, hRight, 5, bond);
        DrawAtomPortrait("H", hLeft, 47);
        DrawAtomPortrait("H", hRight, 47);
        DrawAtomPortrait("O", o, 61);
        Text(new Rect(hLeft.x - 13, hLeft.y + 22, 26, 24), "H", 15, Quiet, true, TextAnchor.MiddleCenter);
        Text(new Rect(hRight.x - 13, hRight.y + 22, 26, 24), "H", 15, Quiet, true, TextAnchor.MiddleCenter);
        Text(new Rect(o.x - 13, o.y - 47, 26, 23), "O", 15, Quiet, true, TextAnchor.MiddleCenter);
    }
}
