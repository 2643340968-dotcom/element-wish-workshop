using UnityEngine;

public sealed partial class WorkshopHUD
{
    const float SpreadWidth = 1104f;
    const float SpreadHeight = 560f;
    Texture2D atlasPaper;
    WorkshopStage atlasStage;

    static readonly Color Print = new Color32(69, 34, 52, 255);
    static readonly Color Pencil = new Color32(85, 51, 67, 255);
    static readonly Color RoseInk = new Color32(122, 49, 78, 255);
    static readonly Color Hairline = new Color32(156, 92, 119, 85);
    static readonly string[] FieldHints = {
        "等氧停下来，点它头旁的问号。", "去看看柜子最左边住着谁。",
        "选一位站在柜子中间的伙伴。", "去看看柜子最右边住着谁。",
        "请氢和氧到观察镜里试试。", "请碳和氧到观察镜里试试。"
    };

    void DrawAtlas()
    {
        float progress = chapter.AtlasProgress;
        if (progress <= .48f) return;
        float travel = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.48f, 1f, progress));
        Fill(new Rect(0, 0, W, H), new Color(.22f, .13f, .19f, travel * .29f));

        Vector2 rest = new Vector2(W * .5f, H * .5f);
        Vector2 origin = AtlasOrigin();
        Vector2 center = Vector2.Lerp(origin, rest, travel);
        Vector2 scale = Vector2.Lerp(new Vector2(.31f, .19f), Vector2.one, travel);
        Matrix4x4 previous = GUI.matrix;
        Color previousTint = GUI.color;
        GUI.matrix = previous * Matrix4x4.TRS(center, Quaternion.Euler(0, 0, Mathf.Lerp(-6f, 0, travel)), new Vector3(scale.x, scale.y, 1))
            * Matrix4x4.Translate(new Vector3(-SpreadWidth * .5f, -SpreadHeight * .5f, 0));
        try
        {
            if (Event.current.type == EventType.Repaint)
            {
                if (!atlasPaper) atlasPaper = CreateBookPaper();
                float reveal = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .28f, travel));
                Rect spread = new Rect(0, 0, SpreadWidth, SpreadHeight);
                if (!WorkshopGlass.DrawBook(spread, atlasPaper, reveal))
                {
                    GUI.color = new Color(1, 1, 1, reveal);
                    GUI.DrawTexture(spread, atlasPaper);
                }
            }
            if (travel > .38f)
            {
                GUI.color = new Color(1, 1, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.38f, .85f, travel)));
                DrawAtlasPrint(travel);
            }
        }
        finally
        {
            GUI.matrix = previous;
            GUI.color = previousTint;
        }
        if (progress >= .99f && chapter.AtlasOpen && Event.current.type == EventType.MouseDown
            && !new Rect(rest.x - SpreadWidth * .5f, rest.y - SpreadHeight * .5f, SpreadWidth, SpreadHeight)
                .Contains(Event.current.mousePosition))
        {
            chapter.CloseAtlas();
            Event.current.Use();
        }
    }

    Vector2 AtlasOrigin()
    {
        if (!atlasStage) atlasStage = GetComponent<WorkshopStage>();
        if (atlasStage && atlasStage.journalHit && atlasStage.deskCamera)
        {
            Vector3 point = atlasStage.deskCamera.WorldToScreenPoint(atlasStage.journalHit.bounds.center);
            if (point.z > 0) return new Vector2(point.x, Screen.height - point.y) / Scale;
        }
        return new Vector2(W * .16f, H * .61f);
    }

    void DrawAtlasPrint(float travel)
    {
        const float left = 64f, right = 609f, column = 430f;
        BookIcon(new Vector2(left + 12, 66), RoseInk, .76f);
        Text(new Rect(left + 32, 49, 216, 34), "我的发现图鉴", 17, RoseInk, true);
        int found = 0;
        for (int i = 0; i < Keys.Length; i++) if (chapter.Known(Keys[i])) found++;
        Text(new Rect(right, 49, 232, 34), "已发现   " + found + " / " + Keys.Length, 17, RoseInk, true);
        Rect close = new Rect(890, 51, 139, 43);
        bool canClose = travel >= .985f && chapter.AtlasOpen;
        Color buttonInk = canClose && Hover(close) ? Berry : RoseInk;
        float polish = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.92f,1,travel));
        if (polish > 0)
            LayeredGlass(close, close.height * .5f, RGB(255,207,225), Hover(close) ? .75f : .65f, polish*.72f,
                WorkshopGlass.Lens.Button, canClose && Hover(close) && Input.GetMouseButton(0));
        Text(close, "合上图鉴", 17, buttonInk, true, TextAnchor.MiddleCenter);
        if (canClose && Hit(close)) { chapter.CloseAtlas(); return; }

        Text(new Rect(left, 96, column, 54), "元素伙伴", 34, Print, true);
        Text(new Rect(right, 96, column, 54), "镜里的新发现", 34, Print, true);
        AtlasRule(left, 152, column);
        AtlasRule(right, 152, column);

        for (int i = 0; i < 4; i++) DrawFieldEntry(left, 166 + i * 80, column, i);
        for (int i = 0; i < 2; i++) DrawSubstanceEntry(right, 175 + i * 160, column, 4 + i);
    }

    void AtlasRule(float x, float y, float width)
    {
        Fill(new Rect(x, y, width, 1.2f), Hairline);
        Fill(new Rect(x, y - .7f, 44, 2.2f), new Color32(162, 82, 111, 185));
    }

    void DrawFieldEntry(float x, float y, float width, int i)
    {
        bool known = chapter.Known(Keys[i]);
        Vector2 mark = new Vector2(x + 36, y + 34);
        AtlasImprint(mark, 34, known);
        if (known && i == 2)
        {
            DrawAtomPortrait("C", mark + new Vector2(-11, -4), 53);
            DrawAtomPortrait("C_Crystal", mark + new Vector2(12, 7), 52);
        }
        else if (known) DrawAtomPortrait(Keys[i], mark, 66);
        else DrawUnidentified(mark);
        float copy = x + 90;
        string title = known ? Names[i] + "   " + Keys[i] : "这是谁？";
        Text(new Rect(copy, y + 1, width - 90, 32), title, 21, known ? Print : Pencil, true);
        Text(new Rect(copy, y + 36, width - 90, 36), known ? Descriptions[i] : FieldHints[i], 15, Pencil,
            false, TextAnchor.UpperLeft, true);
        if (i < 3) Fill(new Rect(copy, y + 71, width - 90, 1), Hairline);
    }

    void DrawSubstanceEntry(float x, float y, float width, int i)
    {
        bool known = chapter.Known(Keys[i]);
        Vector2 mark = new Vector2(x + 58, y + 65);
        AtlasImprint(mark, 51, known);
        if (known) DrawRecordedMolecule(mark, i == 4);
        else DrawUnidentified(mark);
        float copy = x + 130;
        Text(new Rect(copy, y + 9, width - 130, 32), known ? Names[i] : "会发现什么呢？", 23, known ? Print : Pencil, true);
        if (known)
            Text(new Rect(copy, y + 43, width - 130, 25), i == 4 ? "H₂O" : "CO₂", 19, RoseInk, true);
        float note = known ? y + 75 : y + 54;
        Text(new Rect(copy, note, width - 133, 47), known ? Descriptions[i] : FieldHints[i], 16, Pencil,
            false, TextAnchor.UpperLeft, true);
        if (known && i == 4 && chapter.Completed)
            Text(new Rect(copy, y + 118, width - 130, 25), "你画的合影已经送到花园啦。", 15, RoseInk);
        if (i == 4) Fill(new Rect(x + 8, y + 151, width - 8, 1), Hairline);
    }

    void AtlasImprint(Vector2 center, float radius, bool known)
    {
        Dot(center + Vector2.down * 1.4f, radius, new Color32(148, 88, 117, 43));
        Dot(center, radius, known ? new Color32(255,239,246,170) : new Color32(255,241,246,100));
        Dot(center, radius - 1.6f, known ? new Color32(246,192,215,66) : new Color32(232,197,216,52));
    }

    void DrawUnidentified(Vector2 center)
    {
        Text(new Rect(center.x - 18, center.y - 22, 36, 43), "?", 25, RGB(161, 137, 123), true, TextAnchor.MiddleCenter);
    }

    void DrawRecordedMolecule(Vector2 mark, bool water)
    {
        Vector2 center = mark + new Vector2(0, water ? -10 : 0);
        Vector2 left = mark + new Vector2(-28, water ? 13 : 0), right = mark + new Vector2(28, water ? 13 : 0);
        Stroke(left, center, 3f, Pencil);
        Stroke(center, right, 3f, Pencil);
        if (!water)
        {
            var offset = new Vector2(0, 5);
            Stroke(left + offset, center + offset, 2f, Pencil);
            Stroke(center + offset, right + offset, 2f, Pencil);
        }
        string side = water ? "H" : "O";
        string middle = water ? "O" : chapter.CarbonForm == "Crystal" ? "C_Crystal" : "C";
        DrawAtomPortrait(side, left, 39);
        DrawAtomPortrait(side, right, 39);
        DrawAtomPortrait(middle, center, 52);
    }

    // Paint a spread once. Both long edges follow the same curved folio down into the binding.
    Texture2D CreateBookPaper()
    {
        const int w = 736, h = 374;
        var sheet = new Texture2D(w, h, TextureFormat.RGBA32, false)
            { name = "展开的图鉴纸页", hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear,
              wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[w * h];
        for (int ix = 0; ix < w; ix++)
        {
            float x = (ix + .5f) * SpreadWidth / w;
            float spine = Mathf.Abs(x - SpreadWidth * .5f);
            float u = Mathf.Clamp01(spine / 519f);
            float curve = 15 * Mathf.Sin(Mathf.PI * u) + 10 * u;
            float top = 40 - curve;
            float bottom = 519 - curve * .60f;
            float coverRound = RoundedEdge(spine, 544, 17);
            float paperRound = RoundedEdge(spine, 522, 11);
            float gutter = Mathf.Exp(-spine / 17) * 30 + Mathf.Exp(-spine / 65) * 11;
            float crown = 2.8f * Mathf.Sin(u * Mathf.PI) - 2 * u;
            float centerSeam = Mathf.Exp(-spine * .60f) * 23;
            float highlight = 5 * Mathf.Exp(-Mathf.Abs(x - SpreadWidth*.5f + 10) / 5);
            int paperValue = Mathf.RoundToInt(crown - gutter - centerSeam + highlight);
            float coverTop = top - 13 + coverRound, coverBottom = bottom + 18 - coverRound;
            float pageTop = top + paperRound, pageBottom = bottom - paperRound;
            float depthEdge = bottom + 10 - paperRound;
            for (int iy = 0; iy < h; iy++)
            {
                float y = (iy + .5f) * SpreadHeight / h;
                Color32 sample = default;
                float outside = Mathf.Max(spine - 544, Mathf.Max(coverTop + 4 - y, y - coverBottom - 6));
                if (outside < 15) sample = new Color32(70, 33, 40, (byte)Mathf.RoundToInt(52 * Mathf.Clamp01(1 - outside/15)));
                if (spine <= 544 && y >= coverTop && y <= coverBottom)
                {
                    float fromEdge = Mathf.Min(544 - spine, Mathf.Min(y - coverTop, coverBottom - y));
                    sample = fromEdge < 2 ? new Color32(156, 81, 79, 255)
                        : fromEdge < 5 ? new Color32(238, 159, 145, 255) : new Color32(218, 132, 128, 255);
                }
                if (spine <= 524 && y >= pageTop + 2 && y <= depthEdge)
                {
                    float lamina = Mathf.Repeat(y - pageBottom, 3.7f) / 3.7f;
                    int edgeValue = Mathf.RoundToInt(8 * lamina + paperValue * .34f);
                    sample = SheetColor(220, 192, 161, edgeValue);
                }
                if (spine <= 522 && y >= pageTop && y <= pageBottom)
                {
                    int grain = ((ix * 31 ^ iy * 23 ^ ix * iy) & 3) - 1;
                    float boundary = Mathf.Min(y - pageTop, Mathf.Min(pageBottom - y, 522 - spine));
                    int tone = paperValue + grain;
                    if (boundary < 1.2f) tone -= 14;
                    else if (boundary < 2.6f) tone += 6;
                    sample = SheetColor(255, 237, 245, tone);
                    sample.a = 176; // The optical shader transmits scenery only through this face.
                }
                // The cloth marker peeks out of the lower page block, above the cover.
                float across = x - 136 + (y - bottom)*.10f;
                if (across >= 0 && across < 21 && y >= bottom + .4f &&
                    y < bottom + 36 - (1 - Mathf.Abs(across - 10.5f)/10.5f)*8)
                    sample = across < 2 || across > 19 ? new Color32(184, 138, 68, 255)
                        : across < 5 ? new Color32(251, 215, 141, 255) : new Color32(235, 188, 108, 255);
                pixels[(h - 1 - iy) * w + ix] = sample;
            }
        }
        sheet.SetPixels32(pixels);
        sheet.Apply(false, true);
        masks.Add(sheet);
        return sheet;
    }

    static float RoundedEdge(float radiusFromSpine, float outer, float radius)
    {
        float distance = Mathf.Clamp(radiusFromSpine - outer + radius, 0, radius);
        return radius - Mathf.Sqrt(radius * radius - distance * distance);
    }

    static Color32 SheetColor(int r, int g, int b, int tone)
    {
        return new Color32((byte)Mathf.Clamp(r + tone, 0, 255), (byte)Mathf.Clamp(g + tone, 0, 255),
            (byte)Mathf.Clamp(b + tone, 0, 255), 255);
    }
}
