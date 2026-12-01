using UnityEngine;

/// <summary>Moves the authored desk book and turns its cover on the modeled binding.</summary>
public sealed class JournalMotion : MonoBehaviour
{
    public WorkshopStage stage;
    public Transform coverHinge, pageBlock, sheets;
    public Transform[] signatures;
    public Material paper;
    public MeshRenderer shadow;
    public Vector4 tableEdges;
    public float tableHeight, width, front, back, top, bottom, coverTravel;
    Chapter chapter;
    BoxCollider hit;
    Renderer[] originalParts;
    Vector3 rest, hingeRest, blockRest, blockScale, paperUp, spinAxis, slide;
    Quaternion restRotation, coverRotation;
    Vector3[] signatureRest;
    int blockThicknessAxis;
    JournalLeaf right, left, turning;
    MaterialPropertyBlock shadowSettings, insideSettings;
    float hover, lastProgress = -1;

    void Start()
    {
        chapter = stage.GetComponent<Chapter>();
        hit = stage.journalHit;
        originalParts = GetComponentsInChildren<MeshRenderer>();
        rest = transform.position;
        restRotation = transform.rotation;
        hingeRest = coverHinge.localPosition;
        coverRotation = coverHinge.localRotation;
        blockRest = pageBlock.localPosition;
        blockScale = pageBlock.localScale;
        paperUp = transform.InverseTransformVector(sheets.up);
        spinAxis = transform.InverseTransformDirection(sheets.forward);
        Vector3 localNormal = pageBlock.InverseTransformDirection(sheets.up);
        blockThicknessAxis = Mathf.Abs(localNormal.x) > Mathf.Abs(localNormal.y) ? 0 : 1;
        if (Mathf.Abs(localNormal.z) > Mathf.Abs(localNormal[blockThicknessAxis])) blockThicknessAxis = 2;
        signatureRest = new Vector3[signatures.Length];
        for (int i=0; i<signatures.Length; i++) signatureRest[i] = signatures[i].localPosition;
        Vector3 forward = Vector3.ProjectOnPlane(stage.deskCamera.transform.forward, Vector3.up).normalized;
        slide = stage.deskCamera.transform.right * (width*1.24f) + forward * .055f + Vector3.up * .024f;
        right = new JournalLeaf("图鉴 · 右页", sheets, paper, width, front, back);
        left = new JournalLeaf("图鉴 · 左页页芯", sheets, paper, width, front, back);
        turning = new JournalLeaf("图鉴 · 翻过的书页", sheets, paper, width*.994f, front+.001f, back-.001f);
        shadowSettings = new MaterialPropertyBlock();
        shadowSettings.SetVector("_TableEdges", tableEdges);
        insideSettings = new MaterialPropertyBlock();
    }

    void LateUpdate()
    {
        if (!chapter) return;
        float p = chapter.AtlasProgress;
        float open = Ease(p, 0, .66f);
        Vector2 pointer = Input.mousePosition;
        bool underMouse = !chapter.AtlasVisible && !WorkshopHUD.BlocksWorld(pointer) &&
            hit.Raycast(stage.deskCamera.ScreenPointToRay(pointer), out _, 12f);
        hover = Mathf.MoveTowards(hover, underMouse ? 1 : 0, chapter.PresentationDelta*3.8f);
        float phase = chapter.PresentationTime*1.65f;
        float bob = (.0085f*Mathf.Sin(phase) + .012f*hover)*(1-open);
        transform.position = rest + slide*open + Vector3.up*bob;
        transform.rotation = Quaternion.AngleAxis((1-open)*1.10f*Mathf.Sin(phase*.71f), stage.deskCamera.transform.right) * restRotation;
        if (p != lastProgress)
        {
            // The closed-room bake contains occlusion beneath the cover. Reveal the original
            // board's warm lining and cut-paper edges as daylight enters the opening.
            insideSettings.SetFloat("_Expose", Ease(p, 0, .055f));
            foreach (var part in originalParts) part.SetPropertyBlock(insideSettings);
            float thickness = top-bottom;
            coverHinge.localPosition = hingeRest - paperUp * (coverTravel*open);
            coverHinge.localRotation = Quaternion.AngleAxis(177f*open, spinAxis)*coverRotation;
            float compression = .47f*open;
            Vector3 scale = blockScale;
            scale[blockThicknessAxis] *= 1-compression;
            pageBlock.localScale = scale;
            pageBlock.localPosition = blockRest - paperUp*(thickness*.5f*compression);
            for (int i=0; i<signatures.Length; i++)
            {
                float h = Vector3.Dot(transform.TransformVector(signatureRest[i]-hingeRest), sheets.up) - bottom;
                signatures[i].localPosition = signatureRest[i] - paperUp*(h*compression);
            }
            float level = top - thickness*compression;
            bool show = p>.016f;
            right.Set(show, 0f, level+.0004f, .0008f, .0041f*open);
            left.Set(show, 175f*Ease(p,.085f,.765f), level-.006f*open,
                .0006f + thickness*.40f*open, .007f*open);
            float turn = Ease(p,.18f,.85f);
            turning.Set(show && turn>.001f, 172.5f*turn, level+.0005f, .0007f,
                -.016f*Mathf.Sin(Mathf.PI*turn)-.003f*turn);
            lastProgress = p;
        }
        Bounds bounds = originalParts[0].bounds;
        for (int i=1; i<originalParts.Length; i++) bounds.Encapsulate(originalParts[i].bounds);
        hit.transform.position = bounds.center;
        hit.size = bounds.size + Vector3.one*.006f;
        Vector3 shadowCenter = bounds.center;
        shadowCenter.y = tableHeight+.0018f;
        shadow.transform.position = shadowCenter + new Vector3(.012f, 0, .018f);
        shadow.transform.localScale = new Vector3(width*(1.7f+.98f*open), (back-front)*1.44f, 1);
        shadowSettings.SetFloat("_Weight", .56f - bob*5f - open*.08f);
        shadow.SetPropertyBlock(shadowSettings);
    }

    static float Ease(float value, float lo, float hi) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(lo,hi,value));
    void OnDestroy() { right?.Dispose(); left?.Dispose(); turning?.Dispose(); }
}
