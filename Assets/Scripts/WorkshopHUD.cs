using System.Collections.Generic;
using UnityEngine;

/// <summary>Mouse-operated wish card, chapter controls, and the player's discovery book.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Chapter))]
public sealed partial class WorkshopHUD : MonoBehaviour
{
    static readonly Color Ink = RGB(67, 32, 51);
    static readonly Color Quiet = RGB(91, 54, 68);
    static readonly Color Paper = RGB(255, 225, 231);
    static readonly Color Border = RGB(213, 155, 173);
    static readonly Color Berry = RGB(119, 49, 80);
    static readonly Color Blush = RGB(255, 197, 216);
    static readonly Color Clay = RGB(131, 52, 78);
    static readonly Color White = RGB(255, 248, 249);

    static readonly string[] Keys = { "O", "H", "C", "He", "H2O", "CO2" };
    static readonly string[] Names = { "氧", "氢", "碳", "氦", "水", "二氧化碳" };
    static readonly string[] Choices = { "H", "C", "C_Crystal", "He" };
    static readonly string[] Steps = { "选伙伴", "放桌上", "看变化", "画连线" };
    static readonly string[] Descriptions =
    {
        "两个氧原子连在一起，就是一个氧分子。", "两个氢原子连在一起，就是一个氢分子。",
        "它们模样不同，里面都是碳原子。", "氦气里，氦原子一个个分开飘。",
        "一个水分子里，一个氧原子连着两个氢原子。", "一个二氧化碳分子里，一个碳原子连着两个氧原子。"
    };

    static WorkshopHUD current;
    readonly Dictionary<int, GUIStyle> textStyles = new Dictionary<int, GUIStyle>();
    readonly Dictionary<int, GUIStyle> roundStyles = new Dictionary<int, GUIStyle>();
    readonly List<Texture2D> masks = new List<Texture2D>();
    readonly Dictionary<string, Texture2D> portraits = new Dictionary<string, Texture2D>();
    Chapter chapter;
    WorkshopStage stage;
    Font font, semibold;

    void Awake()
    {
        current = this;
        chapter = GetComponent<Chapter>();
        chapter.Changed += SyncPanel;
        enteredAt = chapter.PresentationTime;
        font = Resources.Load<Font>("WorkshopText");
        semibold = Resources.Load<Font>("WorkshopTextSemibold");
        foreach (string key in new[] { "O", "H", "C", "C_Crystal", "He" })
            portraits[key] = Resources.Load<Texture2D>("Portraits/" + key);
    }

    void Start()
    {
        stage = GetComponent<WorkshopStage>();
        WorkshopGlass.Attach(stage && stage.deskCamera ? stage.deskCamera : Camera.main);
    }

    void OnDestroy()
    {
        if (current == this) current = null;
        if (chapter) chapter.Changed -= SyncPanel;
        foreach (Texture2D mask in masks) Destroy(mask);
    }

    static Color RGB(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);
    static float Scale => Mathf.Max(.01f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
    static float W => Screen.width / Scale;
    static float H => Screen.height / Scale;
    static Rect Book => new Rect(W - 166, 25, 139, 48);
    static Rect StepBar => new Rect((W - 476) * .5f, 29, 476, 42);

    /// <summary>Accepts Unity screen coordinates, whose origin is the lower-left corner.</summary>
    public static bool BlocksWorld(Vector2 screenPosition)
    {
        if (current == null || current.chapter == null || !current.isActiveAndEnabled) return false;
        if (current.chapter.AtlasVisible || current.leaving != null) return true;
        Vector2 p = new Vector2(screenPosition.x, Screen.height - screenPosition.y) / Scale;
        if (Book.Contains(p)) return true;
        if (current.chapter.State == Chapter.Page.Arrival) return false;
        if (current.chapter.State == Chapter.Page.Welcome) return current.WishControlContains(p);
        if (current.PanelBounds().Contains(p) || (current.ShowsSteps && StepBar.Contains(p))) return true;
        Chapter.Page page = current.chapter.State;
        if (page != Chapter.Page.Ready && page != Chapter.Page.Reaction && page != Chapter.Page.Result &&
            page != Chapter.Page.Trace) return false;
        return MolecularView.GetCanvasRect().Contains(new Vector2(screenPosition.x, Screen.height - screenPosition.y));
    }

    void OnGUI()
    {
        if (chapter == null) return;
        Matrix4x4 oldMatrix = GUI.matrix;
        Color oldColor = GUI.color;
        int oldDepth = GUI.depth;
        GUI.depth = -35;
        GUI.color = Color.white;
        GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
        try
        {
            if (chapter.AtlasVisible) DrawAtlas();
            else
            {
                DrawHeader();
                if (!chapter.AtlasVisible)
                {
                    if (chapter.State == Chapter.Page.Welcome) DrawWishPrompt();
                    else
                    {
                        drawingOpacity = Visibility;
                        GUI.color = new Color(1, 1, 1, drawingOpacity);
                        if (chapter.State == Chapter.Page.Intro) DrawIntro();
                        else if (chapter.IsStory) DrawStory();
                        else if (chapter.State != Chapter.Page.Arrival &&
                            (chapter.State != Chapter.Page.Ending || chapter.EndingReady)) DrawWish();
                    }
                }
            }
        }
        finally
        {
            drawingOpacity = 1f;
            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
            GUI.depth = oldDepth;
        }
    }

    void DrawHeader()
    {
        Rect a = Book;
        Surface(a, 23, Hover(a) ? Blush : Paper);
        BookIcon(new Vector2(a.x + 21, a.center.y), Berry);
        Text(new Rect(a.x + 43, a.y, a.width - 47, a.height), "我的图鉴", 17, Berry, true);
        if (Hit(a) && leaving == null) chapter.ToggleAtlas();
        if (ShowsSteps) DrawSteps();
    }

    bool ShowsSteps => chapter.State != Chapter.Page.Intro && chapter.State != Chapter.Page.Arrival &&
            chapter.State != Chapter.Page.Welcome && chapter.State != Chapter.Page.Workshop &&
            chapter.State != Chapter.Page.Ending && !chapter.IsReview && !chapter.IsStory;

    void DrawSteps()
    {
        int active = StepIndex(chapter.State);
        Rect bar = StepBar;
        Surface(bar, 21);
        float width = (bar.width - 8) / Steps.Length;
        int from = StepIndex(previousPage);
        float shown = Mathf.Lerp(from < 0 ? active : from, active, Entrance);
        GlassFace(new Rect(bar.x + 4 + shown * width, bar.y + 4, width, bar.height - 8),
            17, RGB(250, 176, 202), .57f, false);
        for (int i = 0; i < Steps.Length; i++)
        {
            Rect item = new Rect(bar.x + 4 + i * width, bar.y + 4, width, bar.height - 8);
            Vector2 mark = new Vector2(item.x + 19, item.center.y);
            if (i < active)
            {
                Stroke(mark + new Vector2(-5, 0), mark + new Vector2(-1.5f, 3), 2, Berry);
                Stroke(mark + new Vector2(-1.5f, 3), mark + new Vector2(5, -4), 2, Berry);
            }
            else Dot(mark, i == active ? 4 : 2, i == active ? Berry : Border);
            Text(new Rect(item.x + 31, item.y, item.width - 33, item.height), Steps[i],
                16, i == active ? Ink : Quiet, i == active);
        }
    }

    static int StepIndex(Chapter.Page page)
    {
        switch (page)
        {
            case Chapter.Page.Partners: return 0;
            case Chapter.Page.Place: return 1;
            case Chapter.Page.Ready:
            case Chapter.Page.Reaction:
            case Chapter.Page.Result: return 2;
            case Chapter.Page.Trace: return 3;
            default: return -1;
        }
    }

    void DrawWish()
    {
        Rect r = PanelBounds();
        if (chapter.State == Chapter.Page.Ending) { DrawGardenReply(r); return; }
        if (chapter.State == Chapter.Page.Workshop) { DrawWorkshopChoices(r); return; }
        if (chapter.State == Chapter.Page.Trace)
        {
            if (chapter.IsReview && Button(r, "看好了", false)) TurnPage(chapter.Continue);
            return;
        }
        string avatar = "O", subtitle, title, body;
        float actions = 210;
        switch (chapter.State)
        {
            case Chapter.Page.Partners:
                subtitle = "氧问你"; title = "你想请谁来和我试试？";
                body = "点一个头像选伙伴，也可以把右边柜子里的伙伴拖到桌上。";
                actions = 406; break;
            case Chapter.Page.Place:
                avatar = PartnerAvatar(); subtitle = MaterialName() + "来了";
                title = "把我放到亮起来的地方吧";
                body = "点一下桌上的亮圈，我就能站到氧身边了。";
                break;
            case Chapter.Page.Ready:
                avatar = PartnerAvatar(); subtitle = MaterialName() + "和氧气";
                title = "你猜，接下来会怎样？";
                body = chapter.Partner == "H" ? "先看一眼，氢和氢手拉着手，氧和氧也是。等一会儿，它们会牵住谁？" :
                    chapter.Partner == "C" ? "在镜子左边找找碳。等一会儿，谁会连到它身上？" :
                    "找到独自飘着的氦。等一会儿，它身边会多一位伙伴吗？";
                break;
            case Chapter.Page.Reaction:
                avatar = PartnerAvatar(); subtitle = "观察镜里";
                title = chapter.Partner == "He" ? "看，氦飘过去了" : "跟着一个氧原子看";
                body = chapter.Partner == "He" ? "两个氧还牵着手吗？再找找氦，它牵着谁？"
                    : "看准一个氧伙伴，瞧瞧它最后跟谁连在一起。"; break;
            case Chapter.Page.Result:
                avatar = PartnerAvatar(); subtitle = "你发现了";
                if (chapter.Partner == "H")
                {
                    title = "两个小小的水分子！";
                    body = "每个氧都牵着两个氢。我们把一个水分子放大，看看它长什么样。";
                }
                else if (chapter.Partner == "C")
                {
                    title = "碳和氧组成了二氧化碳";
                    body = "一个碳连着两个氧！图鉴已经记下了。想帮氧找到水，再请氢来试试吧。";
                }
                else
                {
                    title = "氦还是自己飘";
                    body = "两个氧还牵着手，氦从旁边飘过。图鉴已经记下了。再请氢来试试吧。";
                }
                break;
            default: return;
        }
        if (chapter.State == Chapter.Page.Place)
        {
            DrawPlacement(r, avatar, title, body);
            return;
        }
        GlassFace(r, 29, RGB(255, 230, 239), .28f, true, WorkshopGlass.Lens.Panel);
        if (chapter.State == Chapter.Page.Reaction)
        {
            Text(new Rect(r.x + 16, r.y + 6, r.width - 32, 32), title, 22, Ink, true, TextAnchor.MiddleCenter);
            Text(new Rect(r.x + 16, r.y + 36, r.width - 32, 27), body, 17, Quiet, false, TextAnchor.MiddleCenter);
            Progress(new Rect(r.center.x - 116, r.yMax - 16, 232, 6), chapter.ReactionProgress);
            return;
        }
        Rect portrait = new Rect(r.x + 23, r.y + 24, 98, 98);
        Medallion(portrait, avatar);
        float x = r.x + 145, ax = r.xMax - actions - 28, tw = ax - x - 24;
        Text(new Rect(x, r.y + 12, tw, 25), subtitle, 15, Clay, true);
        Text(new Rect(x, r.y + 38, tw, 40), title, 28, Ink, true);
        Text(new Rect(x, r.y + 79, tw, 56), body, 18, Quiet, false, TextAnchor.UpperLeft, true);
        switch (chapter.State)
        {
            case Chapter.Page.Partners:
                for (int i = 0; i < Choices.Length; i++)
                {
                    string key = Choices[i];
                    if (PartnerChip(new Rect(ax + i * 103, r.y + 25, 97, 96), key))
                    { TurnPage(() => chapter.Choose(key)); break; }
                }
                break;
            case Chapter.Page.Ready:
                if (Button(new Rect(ax, r.y + 22, actions, 50), "看看会怎样", true)) TurnPage(chapter.StartReaction);
                else if (Button(new Rect(ax, r.y + 84, actions, 40), "换一位伙伴", false)) TurnPage(chapter.Back);
                break;
            case Chapter.Page.Result:
                if (Button(new Rect(ax, r.y + 47, actions, 50), chapter.Partner == "H" ? "放大水分子" : "再选一位伙伴", true))
                    TurnPage(chapter.Continue);
                break;
        }
    }

    string PartnerAvatar() => chapter.Partner == "C" && chapter.CarbonForm == "Crystal" ? "C_Crystal" : chapter.Partner;
    string MaterialName() => ChoiceName(PartnerAvatar());
    static string ChoiceName(string key)
    {
        switch (key)
        {
            case "H": return "氢气";
            case "C": return "深色碳";
            case "C_Crystal": return "晶体碳";
            default: return "氦气";
        }
    }

    bool PartnerChip(Rect r, string key)
    {
        Color tint = Color.Lerp(Tint(key), Blush, Hover(r) ? .62f : .30f);
        GlassFace(r, 20, tint, Hover(r) ? .41f : .25f, true, WorkshopGlass.Lens.Button,
            Hover(r) && Input.GetMouseButton(0));
        Rect face = new Rect(r.center.x - 26, r.y + 4, 52, 52);
        if (portraits.TryGetValue(key, out Texture2D portrait) && portrait)
            GUI.DrawTexture(face, portrait, ScaleMode.ScaleToFit, true);
        else Text(face, key == "H" ? "H₂" : key == "C_Crystal" ? "C" : key, 22, Ink, true, TextAnchor.MiddleCenter);
        Text(new Rect(r.x, r.y + 56, r.width, 30), ChoiceName(key), 17, Ink, true, TextAnchor.MiddleCenter);
        return Hit(r);
    }

    static Color Tint(string key)
    {
        if (key == "H") return RGB(248, 231, 163);
        if (key == "C_Crystal") return RGB(227, 222, 243);
        if (key == "C" || key == "CO2") return RGB(224, 215, 235);
        if (key == "He") return RGB(239, 221, 231);
        if (key == "H2O") return RGB(205, 231, 233);
        return key == "?" ? RGB(230, 208, 218) : RGB(250, 215, 226);
    }

    void Medallion(Rect r, string key)
    {
        GlassFace(r, r.width * .5f, Tint(key), .46f, false);
        if (portraits.TryGetValue(key, out Texture2D portrait) && portrait)
            GUI.DrawTexture(Inset(r, 1), portrait, ScaleMode.ScaleToFit, true);
        else if (key == "H2O" || key == "CO2")
        {
            Vector2 c = r.center;
            float size = r.width * .16f, off = r.width * .25f;
            Vector2 left = c + new Vector2(-off, key == "H2O" ? off * .46f : 0);
            Vector2 right = c + new Vector2(off, key == "H2O" ? off * .46f : 0);
            if (key == "H2O") c.y -= size * .55f;
            Stroke(c, left, r.width * .07f, Berry);
            Stroke(c, right, r.width * .07f, Berry);
            string outer = key == "H2O" ? "H" : "O";
            string middle = key == "H2O" ? "O" : chapter.CarbonForm == "Crystal" ? "C_Crystal" : "C";
            DrawAtomPortrait(outer, left, size * 2.1f);
            DrawAtomPortrait(outer, right, size * 2.1f);
            DrawAtomPortrait(middle, c, size * 2.8f);
        }
        else Text(r, "?", 25, Quiet, true, TextAnchor.MiddleCenter);
    }

    void DrawAtomPortrait(string element, Vector2 center, float diameter)
    {
        if (portraits.TryGetValue(element, out Texture2D art) && art)
            GUI.DrawTexture(new Rect(center.x - diameter*.5f, center.y - diameter*.5f, diameter, diameter),
                art, ScaleMode.ScaleToFit, true);
    }

    void Progress(Rect r, float fraction)
    {
        Round(r, RGB(219, 178, 193), 4);
        if (fraction > .005f) Round(new Rect(r.x, r.y, r.width * fraction, r.height), Berry, 4);
    }

    bool Button(Rect r, string label, bool primary, bool dialogue = true)
    {
        bool hover = Hover(r);
        if (dialogue)
        {
            Color tint = primary ? RGB(253, 190, 216) : RGB(255, 241, 246);
            float density = (primary ? .38f : .15f) + (hover ? .08f : 0f);
            GlassFace(r, r.height*.5f, tint, density, true, WorkshopGlass.Lens.Button, hover && Input.GetMouseButton(0));
        }
        else GlassFace(r, r.height*.5f, hover ? Blush : Paper, .47f, false);
        Text(r, label, primary ? 19 : 17, primary ? Ink : Berry, true, TextAnchor.MiddleCenter);
        return Hit(r);
    }

    static bool Hover(Rect r) => r.Contains(Event.current.mousePosition);
    static bool Hit(Rect r) => GUI.Button(r, GUIContent.none, GUIStyle.none);
    static Rect Inset(Rect r, float n) => new Rect(r.x + n, r.y + n, r.width - n * 2, r.height - n * 2);

    void Surface(Rect r, int radius, Color? fill = null)
    {
        GlassFace(r, radius, fill ?? Paper, .35f, true, WorkshopGlass.Lens.Panel);
    }

    void GlassFace(Rect r, float radius, Color tint, float density, bool shadow,
        WorkshopGlass.Lens lens = WorkshopGlass.Lens.None, bool pressed = false)
    {
        if (WorkshopGlass.Draw(r, radius, tint, density, shadow, lens, pressed, drawingOpacity)) return;
        Round(r, new Color(1,.94f,.97f,.95f), Mathf.RoundToInt(radius));
        Round(Inset(r, 1.3f), tint, Mathf.RoundToInt(radius) - 1);
    }

    void BookIcon(Vector2 c, Color color, float scale = 1)
    {
        float z = scale;
        Round(new Rect(c.x - 11*z, c.y - 9*z, 10*z, 18*z), color, 2);
        Round(new Rect(c.x + 1*z, c.y - 9*z, 10*z, 18*z), color, 2);
        Fill(new Rect(c.x - 8*z, c.y - 5*z, 5*z, 1.5f*z), Paper);
        Fill(new Rect(c.x + 3*z, c.y - 5*z, 5*z, 1.5f*z), Paper);
    }

    void Flower(Vector2 c, float scale, Color color)
    {
        for (int i = 0; i < 5; i++)
        {
            float a = (i * 72 - 90) * Mathf.Deg2Rad;
            Dot(c + scale * 8 * new Vector2(Mathf.Cos(a), Mathf.Sin(a)), 5.6f * scale, color);
        }
        Dot(c, scale * 4.3f, RGB(220, 167, 98));
    }

    void Dot(Vector2 c, float radius, Color color)
    {
        Round(new Rect(c.x - radius, c.y - radius, radius * 2, radius * 2), color, Mathf.CeilToInt(radius));
    }

    void Stroke(Vector2 a, Vector2 b, float thickness, Color color)
    {
        if (Event.current.type != EventType.Repaint) return;
        Matrix4x4 matrix = GUI.matrix;
        Vector2 delta = b - a;
        GUI.matrix = matrix * Matrix4x4.TRS(a,
            Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg), Vector3.one);
        Fill(new Rect(0, -thickness / 2, delta.magnitude, thickness), color);
        GUI.matrix = matrix;
    }

    void Text(Rect r, string value, int size, Color color, bool bold = false,
        TextAnchor align = TextAnchor.MiddleLeft, bool wrap = false)
    {
        if (Event.current.type != EventType.Repaint) return;
        int key = (size * 16 + (int)align) * 4 + (bold ? 2 : 0) + (wrap ? 1 : 0);
        if (!textStyles.TryGetValue(key, out GUIStyle style))
        {
            style = new GUIStyle(GUI.skin.label);
            if (font) style.font = bold && semibold ? semibold : font;
            style.fontSize = size;
            style.fontStyle = FontStyle.Normal;
            style.alignment = align;
            style.wordWrap = wrap;
            style.padding = new RectOffset();
            style.clipping = TextClipping.Clip;
            textStyles[key] = style;
        }
        style.normal.textColor = color;
        GUI.Label(r, value, style);
    }

    static void Fill(Rect r, Color color)
    {
        if (Event.current.type != EventType.Repaint) return;
        Color before = GUI.color;
        color.a *= before.a;
        GUI.color = color;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = before;
    }

    // Small icons and the first camera frame can draw without the scenery capture.
    void Round(Rect r, Color color, int radius)
    {
        if (Event.current.type != EventType.Repaint || r.width <= 0 || r.height <= 0) return;
        radius = Mathf.Clamp(radius, 1, Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(r.width, r.height) / 2)));
        if (!roundStyles.TryGetValue(radius, out GUIStyle style))
        {
            int n = radius * 2 + 2;
            Texture2D mask = new Texture2D(n, n, TextureFormat.RGBA32, false);
            mask.hideFlags = HideFlags.HideAndDontSave;
            mask.wrapMode = TextureWrapMode.Clamp;
            mask.filterMode = FilterMode.Bilinear;
            Color32[] pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = Mathf.Max(Mathf.Abs(x + .5f - n / 2f) - 1, 0);
                    float dy = Mathf.Max(Mathf.Abs(y + .5f - n / 2f) - 1, 0);
                    byte alpha = (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(radius + .5f - Mathf.Sqrt(dx * dx + dy * dy)));
                    pixels[y * n + x] = new Color32(255, 255, 255, alpha);
                }
            mask.SetPixels32(pixels);
            mask.Apply(false, true);
            masks.Add(mask);
            style = new GUIStyle();
            style.normal.background = mask;
            style.border = new RectOffset(radius, radius, radius, radius);
            roundStyles[radius] = style;
        }
        Color oldColor = GUI.color;
        color.a *= oldColor.a;
        GUI.color = color;
        style.Draw(r, false, false, false, false);
        GUI.color = oldColor;
    }
}
