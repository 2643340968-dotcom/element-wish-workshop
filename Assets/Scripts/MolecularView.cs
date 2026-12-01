using UnityEngine;

/// <summary>The observation plate, drawn independently of the main story interface.</summary>
[DisallowMultipleComponent]
public sealed class MolecularView : MonoBehaviour
{
    const float Width = 640f;
    const float Height = 310f;
    static readonly Color Ink = new Color32(67, 32, 51, 255);
    static readonly Color Subtle = new Color32(94, 55, 73, 255);
    static readonly Color Cream = new Color32(255, 244, 248, 255);
    static readonly Color Berry = new Color32(130, 52, 90, 255);
    static readonly Color Link = new Color32(109, 132, 134, 255);
    static readonly Color[] AtomColors = { new Color32(226, 126, 124, 255), new Color32(251, 218, 153, 255),
        new Color32(105, 113, 127, 255), new Color32(161, 203, 181, 255) };
    static readonly string[] Symbols = { "O", "H", "C", "He" };
    static readonly Vector2 TraceO = new Vector2(244, 131);
    static readonly Vector2[] TraceH = { new Vector2(159, 197), new Vector2(329, 197) };
    static readonly Vector2[] HydrogenStart = {
        new Vector2(280, 109), new Vector2(360, 109), new Vector2(117, 192),
        new Vector2(178, 192), new Vector2(462, 192), new Vector2(523, 192) };
    static readonly Vector2[] HydrogenEnd = {
        new Vector2(196, 130), new Vector2(444, 130), new Vector2(145, 170),
        new Vector2(247, 170), new Vector2(393, 170), new Vector2(495, 170) };
    readonly Vector2[] atoms = new Vector2[6];
    struct Marker
    {
        public Vector2 center;
        public int element;
        public float radius;
    }
    readonly System.Collections.Generic.List<Marker> markers = new System.Collections.Generic.List<Marker>(12);
    MoleculeActors actors;
    WorkshopStage stage;
    Texture2D disc;
    Texture2D glow;
    Texture2D gridDots;
    Texture2D carbonSlice;
    Font font, semibold;
    GUIStyle label;
    Chapter chapter;
    Chapter.Page lastPage;
    int drag = -1; // -2 is a press on O awaiting the choice of bond.
    bool reverse;
    float dragProgress;
    float hintUntil;
    float traceEntered;
    float lastBondAt;
    int lastBond = -1;

    public static Rect GetCanvasRect()
    {
        float scale = Mathf.Min(Screen.width * .53f / Width, Screen.height * .48f / Height);
        return new Rect(Screen.width * .505f - Width * scale * .5f,
            Screen.height * .42f - Height * scale * .5f, Width * scale, Height * scale);
    }

    void Awake()
    {
        chapter = GetComponent<Chapter>();
        font = Resources.Load<Font>("WorkshopText");
        semibold = Resources.Load<Font>("WorkshopTextSemibold");
        disc = MakeTexture(false);
        glow = MakeTexture(true);
        gridDots = MakeGridTile();
    }

    void Start()
    {
        // Also support a Chapter that was added to a live GameObject with AddComponent.
        if (chapter == null) chapter = GetComponent<Chapter>();
        stage = GetComponent<WorkshopStage>();
    }

    void OnDestroy()
    {
        Destroy(disc);
        Destroy(glow);
        Destroy(gridDots);
        if (carbonSlice) Destroy(carbonSlice);
        if (actors != null) actors.Dispose();
    }

    static Texture2D MakeTexture(bool soft)
    {
        const int size = 96;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.hideFlags = HideFlags.DontSave;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (x + .5f) * 2f / size - 1f, v = (y + .5f) * 2f / size - 1f;
            float r2 = u * u + v * v, r = Mathf.Sqrt(r2);
            Color color = Color.white;
            color.a = soft ? Mathf.Pow(Mathf.Clamp01(1 - r2), 3) : Mathf.Clamp01((1f - r) * size * .5f);
            pixels[y * size + x] = color;
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    static Texture2D MakeGridTile()
    {
        const int width = 38, height = 82;
        var tile = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tile.hideFlags = HideFlags.DontSave;
        tile.wrapMode = TextureWrapMode.Repeat;
        tile.filterMode = FilterMode.Bilinear;
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            Vector2 center = y < 41 ? new Vector2(19, 20) : new Vector2(24, 61);
            float distance = Vector2.Distance(new Vector2(x + .5f, y + .5f), center);
            pixels[y * width + x] = new Color32(148, 69, 104, (byte)(43 * Mathf.Clamp01(1.65f - distance)));
        }
        tile.SetPixels32(pixels);
        tile.Apply(false, true);
        return tile;
    }

    void Update()
    {
        if (chapter == null) return;
        if (lastPage != chapter.State)
        {
            drag = -1;
            hintUntil = 0;
            traceEntered = Time.unscaledTime;
            lastBond = -1;
            lastPage = chapter.State;
        }
        if (chapter.AtlasVisible)
        {
            drag = -1;
            return;
        }
        if (chapter.State != Chapter.Page.Trace || chapter.Bonds == 2) return;
        Rect rect = VisibleCanvas();
        Vector2 mouse = Input.mousePosition;
        mouse.y = Screen.height - mouse.y;
        mouse = (mouse - rect.position) * (Width / rect.width);
        if (Input.GetMouseButtonDown(0)) StartStroke(mouse);
        if (drag == -1) return;
        AdvanceStroke(mouse);
        if (drag != -1 && !Input.GetMouseButton(0)) CancelStroke();
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused && drag != -1) CancelStroke();
    }

    void StartStroke(Vector2 point)
    {
        drag = -1;
        dragProgress = 0;
        reverse = false;
        if (Vector2.Distance(point, TraceO) <= 28f) drag = -2;
        for (int i = 0; i < 2; i++)
        {
            if (!chapter.BondDone(i) && Vector2.Distance(point, TraceH[i]) <= 23f)
            {
                reverse = true;
                drag = i;
            }
        }
        if (drag != -1) hintUntil = 0;
    }

    void AdvanceStroke(Vector2 point)
    {
        if (drag == -2)
        {
            Vector2 offset = point - TraceO;
            if (offset.magnitude <= 28f) return;
            int candidate = Vector2.Dot(offset, TraceH[0] - TraceO) >
                Vector2.Dot(offset, TraceH[1] - TraceO) ? 0 : 1;
            if (chapter.BondDone(candidate)) { CancelStroke(); return; }
            drag = candidate;
        }
        Vector2 start = reverse ? TraceH[drag] : TraceO;
        Vector2 end = reverse ? TraceO : TraceH[drag];
        Vector2 axis = end - start;
        float t = Mathf.Clamp01(Vector2.Dot(point - start, axis) / axis.sqrMagnitude);
        if (Vector2.Distance(point, start) <= (reverse ? 23f : 28f) && dragProgress == 0) return;
        if (Vector2.Distance(point, start + t * axis) > 21f) { CancelStroke(); return; }
        dragProgress = t;
        if (t >= .86f && Vector2.Distance(point, end) <= 18f)
        {
            chapter.SubmitBond(drag);
            lastBond = drag;
            lastBondAt = Time.unscaledTime;
            traceEntered = lastBondAt;
            drag = -1;
        }
    }

    void CancelStroke()
    {
        drag = -1;
        hintUntil = Time.unscaledTime + 2.4f;
    }

    void OnGUI()
    {
        if (chapter == null || chapter.AtlasVisible || Event.current.type != EventType.Repaint) return;
        var page = chapter.State;
        if (page != Chapter.Page.Ready && page != Chapter.Page.Reaction && page != Chapter.Page.Result &&
            page != Chapter.Page.Trace) return;
        if ((stage && stage.ObservationReveal < .01f) || chapter.LensClose >= .99f) return;

        if (label == null)
        {
            label = new GUIStyle(GUI.skin.label);
            label.padding = new RectOffset();
            label.margin = new RectOffset();
            label.wordWrap = false;
            if (font != null) label.font = font;
        }
        Rect rect = VisibleCanvas();
        Matrix4x4 oldMatrix = GUI.matrix;
        Color oldColor = GUI.color;
        int oldDepth = GUI.depth;
        GUI.depth = 4;
        GUI.color = Color.white;
        GUI.matrix = Matrix4x4.TRS(rect.position, Quaternion.identity, Vector3.one * (rect.width / Width));
        if (actors == null && stage) actors = new MoleculeActors(stage, new Vector2(Width, Height));
        if (actors != null) actors.Begin();
        markers.Clear();
        Plate();
        if (page == Chapter.Page.Trace) DrawTrace();
        else DrawReaction();
        if (actors != null) actors.Draw();
        foreach (Marker marker in markers)
        {
            float y = marker.center.y + marker.radius * 1.25f;
            float w = marker.element == 3 ? 26 : 18;
            Rect badge = new Rect(marker.center.x - w * .5f, y - 1, w, 15);
            if (!WorkshopGlass.Draw(badge, 7, Cream, .74f, false, WorkshopGlass.Lens.Button, false, .65f))
                Round(badge, 7, Cream);
            Text(badge, Symbols[marker.element], 12, Ink, TextAnchor.MiddleCenter, true);
        }
        GUI.matrix = oldMatrix;
        GUI.color = oldColor;
        GUI.depth = oldDepth;
    }

    Rect VisibleCanvas()
    {
        Rect rect = GetCanvasRect();
        float reveal = (stage ? stage.ObservationReveal : 1f) * (1f - chapter.LensClose);
        if (reveal >= 1f) return rect;
        Vector2 center = rect.center;
        rect.size *= Mathf.Lerp(.14f, 1f, reveal);
        rect.center = center;
        return rect;
    }

    void Plate()
    {
        Rect plate = new Rect(0, 0, Width, Height - 4), chamber = new Rect(10, 46, Width - 20, 205);
        if (!WorkshopGlass.Draw(plate, 25, new Color32(255, 226, 238, 255), .49f, true, WorkshopGlass.Lens.Panel))
            Round(plate, 25, Cream);
        if (!WorkshopGlass.Draw(chamber, 16, new Color32(255, 235, 242, 255), .74f, false, WorkshopGlass.Lens.Panel, false, .79f))
            Round(chamber, 16, new Color32(246, 221, 232, 255));
        GUI.color = Color.white;
        GUI.DrawTextureWithTexCoords(new Rect(12, 42, 608, 205), gridDots, new Rect(0, 0, 16, 2.5f));
        Disc(new Vector2(27, 25), 6, new Color32(198, 113, 145, 255));
        Disc(new Vector2(25, 23), 1.8f, Color.white);
    }

    void DrawReaction()
    {
        string partner = chapter.Partner;
        float p = chapter.ReactionProgress;
        bool result = chapter.State == Chapter.Page.Result;
        string heading = result ? "观察镜里的发现" : "伙伴观察镜";
        Text(new Rect(43, 5, 250, 40), heading, 20, Ink, TextAnchor.MiddleLeft, true);
        string condition = partner == "He" ? "氦和氧气碰面了" : partner == "C" ? "看看碳在充足氧气中的反应" : "看看氢气和氧气的反应";
        Text(new Rect(306, 6, 312, 38), condition, 15, Subtle, TextAnchor.MiddleRight);
        if (partner == "H") DrawHydrogen(p);
        else if (partner == "C") DrawCarbon(p);
        else DrawHelium(p);

        string formula = partner == "H" ? (result ? "2H₂ + O₂ → 2H₂O" : "2H₂ + O₂") :
            partner == "C" ? (result ? "C + O₂ → CO₂" : "C + O₂") : "He + O₂";
        string detail;
        if (partner == "H") detail = result ? "数一数，有两个水分子！" : "两对氢，一对氧";
        else if (partner == "C") detail = result ? "一个碳连着两个氧，组成了二氧化碳。" : "看看碳块，再找找成对的氧。";
        else detail = result ? "两个氧还在一起，氦自己飘着。" : "找找单独的氦，再找找成对的氧。";
        Text(new Rect(22, 253, 276, 47), formula, 23, Ink, TextAnchor.MiddleLeft, true);
        Text(new Rect(263, 253, 353, 47), detail, 15, Subtle, TextAnchor.MiddleRight);
        if (chapter.State == Chapter.Page.Reaction)
        {
            Round(new Rect(22, 244, 596, 4), 2, new Color32(220, 182, 201, 255));
            if (p > .005f) Round(new Rect(22, 244, 596 * p, 4), 2, Berry);
        }
    }

    void DrawHydrogen(float p)
    {
        float move = Smooth(.2f, .82f, p);
        for (int i = 0; i < atoms.Length; i++)
        {
            atoms[i] = Vector2.Lerp(HydrogenStart[i], HydrogenEnd[i], move);
            atoms[i].y += Mathf.Sin(Mathf.PI * move) * (i < 2 ? -17 : 19);
        }
        float old = 1 - Smooth(.12f, .44f, p), formed = Smooth(.65f, .91f, p);
        Bond(atoms[0], atoms[1], Fade(Link, old), 4, true);
        Bond(atoms[2], atoms[3], Fade(Link, old), 7);
        Bond(atoms[4], atoms[5], Fade(Link, old), 7);
        for (int i = 2; i < 6; i++)
            Bond(atoms[i < 4 ? 0 : 1], atoms[i], Fade(Link, formed), 7);
        for (int i = 0; i < 6; i++)
        {
            float pulse = Mathf.Sin(Mathf.PI * Smooth(.37f, .93f, p));
            if (pulse > .01f) Halo(atoms[i], 42, Fade(new Color(1f, .87f, .57f), pulse * .86f));
            Atom(atoms[i], i < 2 ? 0 : 1, i < 2 ? 23 : 18);
        }
        if (p >= .91f)
        {
            SmallTag(196, 212, "H₂O");
            SmallTag(444, 212, "H₂O");
        }
        else if (p < .16f)
        {
            SmallTag(148, 144, "H₂");
            SmallTag(493, 144, "H₂");
            SmallTag(320, 65, "O₂");
        }
    }

    void DrawCarbon(float p)
    {
        float t = Smooth(.2f, .83f, p);
        Vector2 center = Vector2.Lerp(new Vector2(202, 145), new Vector2(416, 151), t);
        center.y -= 26 * Mathf.Sin(t * Mathf.PI);
        Vector2 oxygen1 = Vector2.Lerp(new Vector2(418, 137), new Vector2(347, 151), t);
        Vector2 oxygen2 = Vector2.Lerp(new Vector2(481, 137), new Vector2(485, 151), t);
        oxygen1.y -= 27 * Mathf.Sin(t * Mathf.PI);
        bool crystal = chapter.CarbonForm == "Crystal";
        if (!carbonSlice) carbonSlice = MakeCarbonSlice();
        GUI.color = crystal ? new Color32(156, 124, 170, 255) : new Color32(103, 102, 115, 255);
        GUI.DrawTexture(new Rect(31, 80, 200, 124), carbonSlice);
        // A cropped bulk sample, with a few representative atoms and no implied crystal geometry.
        Atom(new Vector2(77, 144), 2, 15, false);
        Atom(new Vector2(125, 117), 2, 15, false);
        Atom(new Vector2(143, 162), 2, 16, false);
        Bond(oxygen1, oxygen2, Fade(Link, 1 - Smooth(.16f, .44f, p)), 4, true);
        Color formed = Fade(Link, Smooth(.67f, .94f, p));
        Bond(oxygen1, center, formed, 4, true);
        Bond(oxygen2, center, formed, 4, true);
        Atom(center, 2, 22);
        Atom(oxygen1, 0, 23);
        Atom(oxygen2, 0, 23);
        Text(new Rect(20, 209, 222, 30), crystal ? "放大看一小块晶体碳" : "放大看一小块深色碳", 15, Subtle);
        if (p >= .91f) SmallTag(416, 213, "CO₂");
        else if (p < .16f) SmallTag(449, 82, "O₂");
    }

    static Texture2D MakeCarbonSlice()
    {
        const int w = 200, h = 124;
        var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float u = (x + .5f) * 2 / w - 1, v = (y + .5f) * 2 / h - 1;
            float angle = Mathf.Atan2(v, u);
            float edge = .87f + .044f * Mathf.Sin(3 * angle) + .035f * Mathf.Cos(5 * angle);
            float inside = edge - Mathf.Sqrt(u * u + v * v);
            float rim = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01(inside / .04f));
            float alpha = Mathf.Clamp01(inside * 65) * (.18f + .37f * rim);
            pixels[y * w + x] = new Color(1, 1, 1, alpha);
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    void DrawHelium(float p)
    {
        float wave = p * Mathf.PI * 2f;
        Vector2 he = new Vector2(175 + Mathf.Sin(wave * 2) * 23, 144 + Mathf.Sin(wave) * 24);
        Vector2 a = new Vector2(399 + Mathf.Sin(wave) * 7, 146 - Mathf.Sin(wave) * 10);
        Vector2 b = a + new Vector2(76, Mathf.Sin(wave) * 12);
        Bond(a, b, Link, 4, true);
        Atom(a, 0, 23);
        Atom(b, 0, 23);
        Atom(he, 3, 27, false);
        SmallTag(175, 209, "He");
        SmallTag(438, 209, "O₂");
    }

    void DrawTrace()
    {
        Text(new Rect(43, 5, 340, 40), "给水分子画两条线", 20, Ink, TextAnchor.MiddleLeft, true);
        Text(new Rect(418, 6, 199, 38), "画好了 " + chapter.Bonds + " / 2 条", 16, Berry, TextAnchor.MiddleRight, true);
        // Both O-H bonds are present before tracing. The second product remains in the field.
        Water(new Vector2(502, 130), .53f);
        Text(new Rect(417, 180, 169, 39), "另一个水分子", 15, Subtle);
        for (int i = 0; i < 2; i++)
        {
            Vector2 h = TraceH[i];
            bool done = chapter.BondDone(i);
            Bond(TraceO, h, done ? new Color32(238, 162, 198, 255) : new Color32(248, 205, 217, 255), 17);
            Bond(TraceO, h, done ? Berry : new Color32(168, 103, 128, 255), 4);
            if (drag == i) Bond(reverse ? h : TraceO, Vector2.Lerp(reverse ? h : TraceO,
                    reverse ? TraceO : h, dragProgress), Berry, 9);
            if (done) Halo(h, 39, new Color32(248, 173, 209, 220));
        }
        if (drag == -1 && chapter.Bonds < 2)
        {
            Vector2 destination = TraceH[chapter.BondDone(0) ? 1 : 0];
            float loop = Mathf.Repeat((Time.unscaledTime - traceEntered) / 2.2f, 1);
            float travel = Mathf.SmoothStep(.30f, .73f, Mathf.InverseLerp(.2f, .8f, loop));
            Vector2 along = (destination - TraceO).normalized;
            Vector2 arrow = Vector2.Lerp(TraceO, destination, travel);
            Vector2 side = new Vector2(-along.y, along.x);
            Bond(arrow - along * 7 + side * 5, arrow, Cream, 4);
            Bond(arrow - along * 7 - side * 5, arrow, Cream, 4);
            SmallTag(TraceO.x, 72, "按住 O");
        }
        float age = Time.unscaledTime - lastBondAt;
        if (lastBond >= 0 && age < .65f)
        {
            Vector2 h = TraceH[lastBond];
            for (int i = 0; i < 8; i++)
            {
                float angle = 2 * Mathf.PI * i / 8;
                Vector2 ray = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 spark = h + ray * (28 + age * 19);
                Bond(spark, spark + ray * 5, Fade(Berry, 1 - age / .65f), 2);
            }
        }
        if (chapter.Bonds == 2) Halo(TraceO, 75, new Color32(248, 213, 138, 230));
        Atom(TraceO, 0, 28);
        foreach (Vector2 h in TraceH) Atom(h, 1, 20);
        string tip = chapter.Bonds == 2 ? "画好啦！一个氧连着两个氢。" : Time.unscaledTime < hintUntil ?
            "松开鼠标，再试试。这次从 O 沿着亮线慢慢拖到 H。" :
            chapter.Bonds == 1 ? "画好一条啦！再从 O 拖到另一边的 H。" : "按住中间的 O，沿箭头拖到一个 H，再松手。";
        Text(new Rect(20, 254, 600, 45), tip, 17, Ink);
    }

    void Water(Vector2 o, float s)
    {
        Vector2 left = o + new Vector2(-64, 50) * s, right = o + new Vector2(64, 50) * s;
        Bond(o, left, Link, 7 * s);
        Bond(o, right, Link, 7 * s);
        Atom(left, 1, 19 * s, false);
        Atom(right, 1, 19 * s, false);
        Atom(o, 0, 25 * s, false);
    }

    void SmallTag(float x, float y, string formula)
    {
        var pill = new Rect(x - 28, y - 11, 56, 23);
        if (!WorkshopGlass.Draw(pill, 10, Cream, .74f, false, WorkshopGlass.Lens.Button, false, .73f))
            Round(pill, 10, Cream);
        Text(new Rect(x - 28, y - 12, 56, 24), formula, 15, Subtle, TextAnchor.MiddleCenter, true);
    }

    void Atom(Vector2 center, int element, float r, bool mark = true)
    {
        if (actors == null || !actors.Place(element, chapter.CarbonForm == "Crystal", center, 2.52f * r))
            Disc(center, r, AtomColors[element]);
        if (mark)
            markers.Add(new Marker { center = center, element = element, radius = r });
    }

    void Text(Rect rect, string value, int size, Color color, TextAnchor alignment = TextAnchor.MiddleCenter, bool bold = false)
    {
        GUI.color = Color.white;
        label.fontSize = size;
        label.font = bold && semibold ? semibold : font;
        label.fontStyle = FontStyle.Normal;
        label.alignment = alignment;
        label.normal.textColor = color;
        GUI.Label(rect, value, label);
    }

    void Round(Rect rect, float r, Color color)
    {
        if (rect.width <= 0 || rect.height <= 0 || color.a <= 0) return;
        r = Mathf.Min(r, Mathf.Min(rect.width, rect.height) * .5f);
        Fill(new Rect(rect.x + r, rect.y, rect.width - 2 * r, rect.height), color);
        Fill(new Rect(rect.x, rect.y + r, r, rect.height - 2 * r), color);
        Fill(new Rect(rect.xMax - r, rect.y + r, r, rect.height - 2 * r), color);
        // Each corner uses one quarter of the disc so translucent corners never overlap the fill.
        GUI.color = color;
        GUI.DrawTextureWithTexCoords(new Rect(rect.x, rect.y, r, r), disc, new Rect(0, .5f, .5f, .5f));
        GUI.DrawTextureWithTexCoords(new Rect(rect.xMax - r, rect.y, r, r), disc, new Rect(.5f, .5f, .5f, .5f));
        GUI.DrawTextureWithTexCoords(new Rect(rect.x, rect.yMax - r, r, r), disc, new Rect(0, 0, .5f, .5f));
        GUI.DrawTextureWithTexCoords(new Rect(rect.xMax - r, rect.yMax - r, r, r), disc, new Rect(.5f, 0, .5f, .5f));
    }

    void Bond(Vector2 a, Vector2 b, Color color, float width, bool doubleLine = false)
    {
        if (color.a <= .001f) return;
        Vector2 d = b - a;
        if (d.sqrMagnitude < .01f) return;
        Matrix4x4 matrix = GUI.matrix;
        GUI.matrix = matrix * Matrix4x4.TRS(a, Quaternion.Euler(0, 0,
            Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg), Vector3.one);
        if (doubleLine)
        {
            Fill(new Rect(0, -width - 1, d.magnitude, width), color);
            Fill(new Rect(0, 1, d.magnitude, width), color);
        }
        else Fill(new Rect(0, -width * .5f, d.magnitude, width), color);
        GUI.matrix = matrix;
    }

    static void Fill(Rect rect, Color color)
    {
        if (rect.width <= 0 || rect.height <= 0) return;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
    }

    void Disc(Vector2 center, float r, Color color) { Texture(center, r, disc, color); }
    void Halo(Vector2 center, float r, Color color) { Texture(center, r, glow, color); }
    static void Texture(Vector2 center, float r, Texture2D tex, Color color)
    {
        if (r <= 0 || color.a <= .001f) return;
        GUI.color = color;
        GUI.DrawTexture(new Rect(center.x - r, center.y - r, r * 2, r * 2), tex);
    }
    static Color Fade(Color c, float alpha) { c.a *= Mathf.Clamp01(alpha); return c; }
    static float Smooth(float from, float to, float t) { return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, t)); }
}
