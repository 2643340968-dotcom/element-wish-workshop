using UnityEngine;

/// <summary>Handles the first-person tabletop, the four physical partner models, and mouse placement.</summary>
[DefaultExecutionOrder(40)]
public sealed class WorkshopStage : MonoBehaviour
{
    public Camera deskCamera;
    public Transform oxygen, crystalCarbon;
    public Transform[] visitors;
    public BoxCollider journalHit, benchHit, crystalHit;
    public BoxCollider[] visitorHits;

    static readonly string[] Keys = { "H", "C", "He", "C_Crystal" };
    static readonly string[] Names = { "氢气", "深色碳", "氦气", "晶体碳" };
    Transform[] figures;
    BoxCollider[] hits;
    Vector3[] homes, sizes;
    PartnerHead[] heads;
    PartnerHead oxygenHead;
    Chapter chapter;
    Vector3 eye, oxygenHome, oxygenSize, localWishAnchor;
    Quaternion gaze, oxygenRotation;
    Renderer oxygenShadow;
    MaterialPropertyBlock shadowBlock;
    static readonly int ShadowOpacity = Shader.PropertyToID("_Opacity");
    Vector2 downAt, lastPointer;
    bool hasPointer, dragging;
    int held = -1;
    Collider pressed, hovered;
    string hint;
    GUIStyle hintStyle;
    Chapter.Page lastPage;
    float stageTime, enteredAt, retryUntil;
    const float LensJourney = .78f;
    float lensTime;
    Vector3 oxygenTakeoff, oxygenTakeoffScale, partnerTakeoff, partnerTakeoffScale;
    WaterWishPerformance garden;
    Vector3 dollyStart;
    Quaternion dollyRotation;
    float lastEndingTime = -1;

    public float ObservationReveal => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.51f, LensJourney, lensTime));

    void Start()
    {
        chapter = GetComponent<Chapter>();
        eye = deskCamera.transform.position;
        gaze = deskCamera.transform.rotation;
        oxygenHome = oxygen.position;
        oxygenSize = oxygen.localScale;
        oxygenRotation = oxygen.localRotation;
        LocateWishAnchor();
        foreach (var footprint in FindObjectsOfType<MovingFootprint>())
        {
            if (footprint.caster != oxygen || footprint.onCushion) continue;
            oxygenShadow = footprint.GetComponent<Renderer>();
            shadowBlock = new MaterialPropertyBlock();
            break;
        }
        lastPage = chapter.State;
        lastPointer = Input.mousePosition;
        figures = new[] { visitors[0], visitors[1], visitors[2], crystalCarbon };
        hits = new[] { visitorHits[0], visitorHits[1], visitorHits[2], crystalHit };
        homes = new Vector3[figures.Length];
        sizes = new Vector3[figures.Length];
        heads = new PartnerHead[figures.Length];
        oxygenHead = new PartnerHead(oxygen, "O");
        for (int i = 0; i < figures.Length; i++)
            if (figures[i])
            {
                homes[i] = figures[i].position;
                sizes[i] = figures[i].localScale;
                heads[i] = new PartnerHead(figures[i], Keys[i]);
            }
        garden = new WaterWishPerformance(this, oxygenSize, sizes[0], DropPoint,
            benchHit.bounds.max.y);
        if (lastPage == Chapter.Page.Intro) oxygen.gameObject.SetActive(false);
        else if (lastPage == Chapter.Page.Arrival) AnimateArrival(chapter.ArrivalProgress);
#if UNITY_WEBGL && !UNITY_EDITOR
        Application.targetFrameRate = -1;
#else
        Application.targetFrameRate = 60;
#endif
    }

    void LocateWishAnchor()
    {
        Transform art = oxygen.Find("模型朝向");
        Renderer[] parts = art ? art.GetComponentsInChildren<Renderer>() : null;
        if (parts == null || parts.Length == 0)
        {
            localWishAnchor = oxygen.InverseTransformPoint(oxygenHome + new Vector3(.26f, .40f, 0));
            return;
        }
        Bounds bounds = parts[0].bounds;
        for (int i = 1; i < parts.Length; i++) bounds.Encapsulate(parts[i].bounds);
        float height = bounds.size.y;
        // Inset past the detached droplets so the thought bubble sits beside the head.
        Vector3 corner = new Vector3(bounds.max.x - height * .095f, bounds.max.y - height * .025f, bounds.center.z);
        localWishAnchor = oxygen.InverseTransformPoint(corner);
    }

    public bool TryWishAnchor(out Vector3 worldPoint)
    {
        worldPoint = Vector3.zero;
        if (!chapter || !oxygen || chapter.State != Chapter.Page.Welcome || chapter.AtlasVisible) return false;
        worldPoint = oxygen.TransformPoint(localWishAnchor);
        return true;
    }

    static float ArrivalTravel(float progress) =>
        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.04f, .75f, progress));

    void AnimateArrival(float progress)
    {
        float travel = ArrivalTravel(progress);
        float arc = Mathf.Sin(Mathf.PI * travel);
        float settle = Mathf.InverseLerp(.75f, 1f, progress);
        float rebound = Mathf.Sin(Mathf.PI * settle);
        // Start just inside the Blender room's arched doorway and curve past its left jamb.
        Vector3 doorway = oxygenHome + new Vector3(-.354f, -.13f, 3.99f);
        Vector3 spot = Vector3.Lerp(doorway, oxygenHome, travel);
        spot.x -= .25f * arc;
        spot.y += .24f * arc + .031f * rebound * (1f - settle);
        oxygen.position = spot;

        float appear = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.025f, .17f, progress));
        float size = Mathf.Max(.001f, appear) * Mathf.Lerp(.70f, 1f, travel);
        float tuck = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.69f, .84f, progress));
        float stretch = .026f * arc - .070f * tuck + .020f * rebound;
        oxygen.localScale = Vector3.Scale(oxygenSize, new Vector3(1f - stretch * .45f, 1f + stretch, 1f - stretch * .45f)) * size;
        float roll = Mathf.Lerp(-9f, 11f, travel) * arc + 2.3f * Mathf.Sin(settle * 2f * Mathf.PI) * (1f - settle);
        oxygen.localRotation = oxygenRotation * Quaternion.Euler(0, 0, roll);
    }

    void LateUpdate()
    {
        if (!oxygenShadow || chapter.State != Chapter.Page.Arrival || !oxygenShadow.enabled) return;
        // This baked shadow receives only on the workbench. Let it form as the visitor crosses the back edge.
        float onTable = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.73f, .94f, ArrivalTravel(chapter.ArrivalProgress)));
        oxygenShadow.GetPropertyBlock(shadowBlock);
        shadowBlock.SetFloat(ShadowOpacity, shadowBlock.GetFloat(ShadowOpacity) * onTable);
        oxygenShadow.SetPropertyBlock(shadowBlock);
    }

    bool IsDeskPage => !chapter.AtlasVisible && (chapter.State == Chapter.Page.Welcome ||
        chapter.State == Chapter.Page.Partners || chapter.State == Chapter.Page.Place || chapter.State == Chapter.Page.Ready ||
        chapter.State == Chapter.Page.Workshop || chapter.State == Chapter.Page.Ending);

    Vector3 DropPoint => benchHit.bounds.center + new Vector3(.015f, .035f, -.10f);
    float UIScale => Mathf.Min(Screen.width / 1280f, Screen.height / 720f);

    Rect DropLabel()
    {
        Vector3 p = deskCamera.WorldToScreenPoint(DropPoint);
        float s = UIScale;
        return new Rect(p.x - 87f*s, Screen.height - p.y - 15f*s, 174f*s, 30f*s);
    }

    void Update()
    {
        Vector2 mouse = Input.mousePosition;
        if (chapter.PresentationDelta <= 0) return;
        float smoothing = 1f - Mathf.Exp(-chapter.PresentationDelta * 5f);
        if ((mouse - lastPointer).sqrMagnitude > 1f) hasPointer = true;
        lastPointer = mouse;
        Vector2 lean = Vector2.zero;
        if (IsDeskPage && hasPointer && Application.isFocused &&
            mouse.x >= 0 && mouse.y >= 0 && mouse.x < Screen.width && mouse.y < Screen.height)
            lean = new Vector2(mouse.x / Screen.width * 2f - 1f, mouse.y / Screen.height * 2f - 1f);
        if (!chapter.AtlasVisible && chapter.State == Chapter.Page.Ending)
            FrameGarden();
        else if (!chapter.AtlasVisible)
        {
            lastEndingTime = -1;
            deskCamera.transform.position = Vector3.Lerp(deskCamera.transform.position, eye + new Vector3(lean.x * .013f, lean.y * .007f, 0), smoothing);
            deskCamera.transform.rotation = Quaternion.Slerp(deskCamera.transform.rotation, gaze * Quaternion.Euler(-lean.y * .65f, lean.x * 1.05f, 0), smoothing);
        }

        HandleMouse(mouse);
        UpdateFigures(mouse, smoothing);
    }

    void FrameGarden()
    {
        float t = chapter.EndingElapsed;
        Transform camera = deskCamera.transform;
        // Starting again from the letter keeps the lens at its current distance.
        if (lastEndingTime < 0 || t < lastEndingTime)
        {
            dollyStart = camera.position;
            dollyRotation = camera.rotation;
        }
        lastEndingTime = t;
        float push = Mathf.SmoothStep(0, 1, t / 1.15f);
        float followDrop = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(WaterWishPerformance.FormDrop + .61f,
            WaterWishPerformance.FormDrop + 3f, t));
        Vector3 nearEye = eye + new Vector3(.018f + .018f * followDrop, -.023f, .20f);
        Vector3 focus = DropPoint + new Vector3(.014f * followDrop, .255f - .026f * followDrop, .10f);
        camera.SetPositionAndRotation(Vector3.Lerp(dollyStart, nearEye, push),
            Quaternion.Slerp(dollyRotation, Quaternion.LookRotation(focus - nearEye), push));
    }

    void HandleMouse(Vector2 mouse)
    {
        bool free = !chapter.AtlasVisible && !WorkshopHUD.BlocksWorld(mouse);
        hovered = null;
        hint = null;
        if (free)
        {
            if (Physics.Raycast(deskCamera.ScreenPointToRay(mouse), out RaycastHit hit, 12f) &&
                (IsDeskPage || hit.collider == journalHit || System.Array.IndexOf(hits, hit.collider) >= 0))
                hovered = hit.collider;
            if ((chapter.State == Chapter.Page.Place || dragging) && DropLabel().Contains(new Vector2(mouse.x, Screen.height - mouse.y)))
                hovered = benchHit;
            if (hovered == journalHit) hint = "翻开图鉴";
            if (chapter.State == Chapter.Page.Partners && hovered && !dragging)
                for (int i = 0; i < hits.Length; i++) if (hovered == hits[i]) hint = "点一点，选" + Names[i];
            if (chapter.State == Chapter.Page.Ready && hovered == benchHit) hint = "点一点，看看会怎样";
        }
        if (Input.GetMouseButtonDown(0))
        {
            pressed = hovered;
            downAt = mouse;
            held = chapter.State == Chapter.Page.Partners && pressed ? System.Array.IndexOf(hits, pressed) : -1;
        }
        if (held >= 0 && Input.GetMouseButton(0) && (mouse - downAt).sqrMagnitude > 49f * UIScale * UIScale)
            dragging = true;
        if (!Input.GetMouseButtonUp(0)) return;
        if (held >= 0 && chapter.State == Chapter.Page.Partners && !chapter.AtlasVisible)
        {
            if (dragging && free && hovered == benchHit)
            {
                chapter.Choose(Keys[held]);
                chapter.PlacePartner();
            }
            else if (!dragging && free && hovered == pressed) chapter.Choose(Keys[held]);
            else if (dragging) retryUntil = Time.unscaledTime + 2.6f;
        }
        else if (free && pressed && hovered == pressed)
        {
            if (pressed == journalHit) chapter.ToggleAtlas();
            else if (pressed == benchHit && chapter.State == Chapter.Page.Place) chapter.PlacePartner();
            else if (pressed == benchHit && chapter.State == Chapter.Page.Ready) chapter.StartReaction();
        }
        ResetPress();
    }

    void ResetPress() { pressed = null; held = -1; dragging = false; }
    void OnApplicationFocus(bool focused) { if (!focused) ResetPress(); }

    void UpdateFigures(Vector2 mouse, float smoothing)
    {
        if (!chapter.AtlasVisible) stageTime += chapter.PresentationDelta;
        float t = stageTime;
        Chapter.Page page = chapter.State;
        if (page != lastPage)
        {
            if (UsesObservation(page) || page == Chapter.Page.Ending)
            {
                oxygenHead.Reset();
                foreach (var head in heads) head?.Reset();
            }
            if (page == Chapter.Page.WaterNote) garden.Prepare();
            if (lastPage == Chapter.Page.Ending) garden.Hide();
            if (UsesObservation(page) && !UsesObservation(lastPage))
            {
                lensTime = chapter.IsReview ? LensJourney : 0f;
                oxygenTakeoff = oxygen.position;
                oxygenTakeoffScale = oxygen.localScale;
                int partner = System.Array.IndexOf(Keys, chapter.SelectedKey);
                if (partner >= 0)
                {
                    partnerTakeoff = figures[partner].position;
                    partnerTakeoffScale = figures[partner].localScale;
                }
            }
            enteredAt = t;
            lastPage = page;
        }
        if (chapter.AtlasVisible) return;
        if (page == Chapter.Page.Ending)
        {
            garden.Sample(chapter.EndingElapsed, chapter.PresentationDelta);
            return;
        }
        bool atLens = UsesObservation(page);
        if (atLens) lensTime = Mathf.Min(LensJourney, lensTime + chapter.PresentationDelta);
        else lensTime = 0;
        float since = t - enteredAt;
        bool centreClear = chapter.IsStory || page == Chapter.Page.Partners || page == Chapter.Page.Place;
        bool readingTogether = page == Chapter.Page.LensNote;
        Vector3 viewer = deskCamera.transform.position;
        float follow = 1f - Mathf.Exp(-chapter.PresentationDelta * (dragging ? 16f : 8f));
        Vector3 hostSpot = oxygenHome + (centreClear ? new Vector3(-.35f, 0, .06f) : Vector3.zero);
        if (page == Chapter.Page.Intro) oxygen.gameObject.SetActive(false);
        else if (atLens) EnterLens(oxygen, oxygenTakeoff, oxygenTakeoffScale, -.042f);
        else
        {
            oxygen.gameObject.SetActive(true);
            if (page == Chapter.Page.Arrival) AnimateArrival(chapter.ArrivalProgress);
            else
            {
                oxygen.localScale = Vector3.Lerp(oxygen.localScale, oxygenSize, smoothing);
                oxygen.localRotation = Quaternion.Slerp(oxygen.localRotation, oxygenRotation, smoothing);
                Vector3 drift = readingTogether ? ReadingFloat(t, 0f) : Vector3.up * (.004f * (1f + Mathf.Sin(t * 2f)));
                oxygen.position = Vector3.Lerp(oxygen.position, hostSpot + drift, smoothing);
                oxygenHead.Look(viewer, readingTogether, chapter.PresentationDelta);
            }
        }
        for (int i = 0; i < figures.Length; i++)
        {
            if (!figures[i]) continue;
            if (atLens && chapter.SelectedKey == Keys[i])
            {
                EnterLens(figures[i], partnerTakeoff, partnerTakeoffScale, .042f);
                continue;
            }
            figures[i].gameObject.SetActive(true);
            Vector3 spot = homes[i];
            float size = 1f;
            float tilt = 0f;
            if (dragging && i == held)
            {
                float depth = deskCamera.WorldToScreenPoint(DropPoint).z;
                spot = deskCamera.ScreenToWorldPoint(new Vector3(mouse.x, mouse.y - 26f * UIScale, depth));
                spot.y = Mathf.Max(spot.y, DropPoint.y);
                size = 1.5f;
                tilt = Mathf.Clamp((figures[i].position.x - spot.x) * 45f, -7f, 7f);
            }
            else if (chapter.State == Chapter.Page.Partners)
            {
                float hop = Mathf.Clamp01((since - .1f*i) / .55f);
                spot.y += Mathf.Sin(hop*Mathf.PI)*.012f;
                if (hovered == hits[i])
                {
                    spot.y += .009f;
                    tilt = -4f;
                }
            }
            else if (chapter.SelectedKey == Keys[i] && chapter.State == Chapter.Page.Place)
            {
                spot += new Vector3(-.035f, .043f, -.105f);
                size = 1.22f;
            }
            else if (chapter.SelectedKey == Keys[i] && readingTogether)
            {
                spot = DropPoint + new Vector3(-.21f, .013f, .10f) + ReadingFloat(t, 2.3f);
                size = 1.65f;
                tilt = Mathf.Sin(t * 1.8f + 2.3f) * 2.0f;
            }
            bool onShelf = !dragging && !(chapter.SelectedKey == Keys[i] &&
                (readingTogether || page == Chapter.Page.Place));
            bool watching = (readingTogether && chapter.SelectedKey == Keys[i]) || (onShelf && hovered == hits[i]);
            figures[i].localRotation = Quaternion.Slerp(figures[i].localRotation, Quaternion.Euler(0, 0, tilt), follow);
            figures[i].position = Vector3.Lerp(figures[i].position, spot, follow);
            figures[i].localScale = Vector3.Lerp(figures[i].localScale, sizes[i] * size, smoothing);
            heads[i].Look(viewer, watching, chapter.PresentationDelta);
        }
    }

    static Vector3 ReadingFloat(float seconds, float phase) => new Vector3(
        .021f * Mathf.Sin(1.65f * seconds + phase), .014f + .011f * Mathf.Sin(2.15f * seconds + phase), 0);

    static bool UsesObservation(Chapter.Page page) => page == Chapter.Page.Ready || page == Chapter.Page.Reaction ||
        page == Chapter.Page.Result || page == Chapter.Page.WaterNote || page == Chapter.Page.Trace;

    void EnterLens(Transform actor, Vector3 start, Vector3 scale, float side)
    {
        float progress = lensTime / LensJourney;
        if (progress >= 1f)
        {
            actor.localScale = scale * .005f;
            actor.gameObject.SetActive(false);
            return;
        }
        actor.gameObject.SetActive(true);
        float ease = Mathf.SmoothStep(0, 1, progress);
        float depth = deskCamera.WorldToViewportPoint(DropPoint).z;
        Vector3 portal = deskCamera.ViewportToWorldPoint(new Vector3(.505f, .58f, depth));
        actor.position = Vector3.Lerp(start, portal + Vector3.right * side, ease) +
            Vector3.up * (.095f * Mathf.Sin(Mathf.PI * ease));
        float size = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.13f, 1f, progress));
        actor.localScale = scale * Mathf.Max(.005f, size);
        actor.localRotation = Quaternion.Euler(0, 0, -Mathf.Sign(side) * 12f * Mathf.Sin(Mathf.PI * ease));
    }

    void OnGUI()
    {
        if (!chapter || chapter.AtlasVisible || Event.current.type != EventType.Repaint) return;
        if (hintStyle == null)
        {
            hintStyle = new GUIStyle(GUI.skin.label) { font = Resources.Load<Font>("WorkshopTextSemibold"), alignment = TextAnchor.MiddleCenter };
            hintStyle.normal.textColor = new Color32(73, 37, 55, 255);
        }
        hintStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(16f*UIScale), 11, 24);
        if (chapter.State == Chapter.Page.Place || (chapter.State == Chapter.Page.Partners && (dragging || Time.unscaledTime < retryUntil)))
            DrawTarget();
        if (string.IsNullOrEmpty(hint) || dragging) return;
        Vector2 m = Event.current.mousePosition;
        float w = hintStyle.CalcSize(new GUIContent(hint)).x + 23*UIScale;
        Rect bubble = new Rect(Mathf.Min(m.x + 12, Screen.width - w - 2), Mathf.Min(m.y + 15, Screen.height - 34), w, 30*UIScale);
        WorkshopGlass.Draw(bubble, bubble.height/2f, new Color(1f,.87f,.92f), .44f, true, WorkshopGlass.Lens.Button);
        GUI.Label(bubble, hint, hintStyle);
    }

    void DrawTarget()
    {
        Rect label = DropLabel();
        Vector3 center = DropPoint;
        Color previous = GUI.color;
        Matrix4x4 initial = GUI.matrix;
        float pulse = (1f + Mathf.Sin(Time.unscaledTime * 3f)) * .5f;
        GUI.color = new Color(.59f, .26f, .37f, .57f + .21f*pulse);
        const int segments = 48;
        Vector2 previousPoint = Vector2.zero;
        for (int i = 0; i <= segments; i++)
        {
            float radians = i * 2f * Mathf.PI / segments;
            Vector3 p = deskCamera.WorldToScreenPoint(center + new Vector3(.161f*Mathf.Cos(radians), 0, .123f*Mathf.Sin(radians)));
            Vector2 point = new Vector2(p.x, Screen.height - p.y);
            if (i % 4 != 0 && i > 0)
            {
                Vector2 d = point - previousPoint;
                GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, previousPoint);
                GUI.DrawTexture(new Rect(previousPoint.x, previousPoint.y, d.magnitude + .5f, 2.3f*UIScale), Texture2D.whiteTexture);
                GUI.matrix = initial;
            }
            previousPoint = point;
        }
        GUI.color = previous;
        WorkshopGlass.Draw(label, label.height/2f, new Color(1f,.87f,.92f), .46f, true, WorkshopGlass.Lens.Button);
        string action = "把伙伴拖进圈里";
        if (dragging && hovered == benchHit) action = "松开鼠标，让它站好";
        else if (chapter.State == Chapter.Page.Place) action = "点这里，放下伙伴";
        GUI.Label(label, action, hintStyle);
    }
}
