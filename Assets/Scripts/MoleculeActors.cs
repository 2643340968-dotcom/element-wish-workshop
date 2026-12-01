using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Rearranges copies of the workshop's Blender meshes behind one transparent observation window.</summary>
sealed class MoleculeActors
{
    const int Layer = 29;
    const float Unit = .01f;
    readonly List<Piece>[] pools = new List<Piece>[5];
    readonly int[] used = new int[5];
    readonly WorkshopStage stage;
    readonly Transform root;
    readonly Camera lens;
    readonly RenderTexture target;
    readonly Vector2 size;
    bool dirty = true;

    sealed class Piece
    {
        public Transform holder;
        public float extent;
        public Vector2 center;
        public float diameter;
        public RoleSurfaceFrame face;
        public int revision;
    }

    public MoleculeActors(WorkshopStage stage, Vector2 size)
    {
        this.stage = stage;
        this.size = size;
        for (int i = 0; i < pools.Length; i++) pools[i] = new List<Piece>();
        root = new GameObject("分子观察台 · 独立模型").transform;
        root.SetParent(stage.transform, false);
        root.position = new Vector3(0, -50, 0);
        lens = new GameObject("分子观察镜").AddComponent<Camera>();
        lens.enabled = false;
        lens.transform.SetParent(root, false);
        lens.transform.localPosition = new Vector3(0, 0, -45);
        lens.orthographic = true;
        lens.orthographicSize = size.y * Unit * .5f;
        lens.nearClipPlane = 42;
        lens.farClipPlane = 48;
        lens.clearFlags = CameraClearFlags.SolidColor;
        lens.backgroundColor = Color.clear;
        lens.cullingMask = 1 << Layer;
        lens.useOcclusionCulling = false;
        lens.allowHDR = false;
        target = new RenderTexture(Mathf.RoundToInt(size.x * 1.5f), Mathf.RoundToInt(size.y * 1.5f), 24, RenderTextureFormat.ARGB32);
        target.name = "分子观察台 · 角色透明层";
        target.filterMode = FilterMode.Bilinear;
        target.wrapMode = TextureWrapMode.Clamp;
        target.Create();
        lens.targetTexture = target;
        lens.aspect = size.x / size.y;
    }

    public void Begin()
    {
        System.Array.Clear(used, 0, used.Length);
    }

    public bool Place(int element, bool crystal, Vector2 center, float diameter)
    {
        int key = element == 2 && crystal ? 4 : element;
        var pool = pools[key];
        if (used[key] == pool.Count)
        {
            Transform source = key == 0 ? stage.oxygen : key == 4 ? stage.crystalCarbon : stage.visitors[key - 1];
            var orientation = source ? source.Find("模型朝向") : null;
            if (!orientation) return false;
            Piece added = Copy(orientation);
            if (added == null) return false;
            pool.Add(added);
        }
        Piece piece = pool[used[key]++];
        if (!piece.holder.gameObject.activeSelf)
        {
            piece.holder.gameObject.SetActive(true);
            dirty = true;
        }
        if (piece.diameter != diameter || piece.center != center)
        {
            piece.center = center;
            piece.diameter = diameter;
            piece.holder.localPosition = new Vector3(center.x - size.x * .5f, size.y * .5f - center.y, 0) * Unit;
            piece.holder.localScale = Vector3.one * (diameter * Unit / piece.extent);
            dirty = true;
        }
        return true;
    }

    Piece Copy(Transform orientation)
    {
        Transform holder = new GameObject(orientation.parent.name).transform;
        holder.SetParent(root, false);
        Transform mesh = Object.Instantiate(orientation, holder, false);
        mesh.gameObject.SetActive(true);
        Renderer[] renderers = mesh.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            Object.Destroy(holder.gameObject);
            return null;
        }
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers)
        {
            bounds.Encapsulate(r.bounds);
            r.gameObject.layer = Layer;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
        mesh.localPosition -= holder.InverseTransformPoint(bounds.center);
        // The copied RoleSurfaceFrame applies the same per-part Cycles projection as the original.
        return new Piece { holder = holder, extent = Mathf.Max(.001f, bounds.size.x, bounds.size.y), face = mesh.GetComponent<RoleSurfaceFrame>() };
    }

    public void Draw()
    {
        int visible = 0;
        for (int key = 0; key < pools.Length; key++)
        {
            visible += used[key];
            for (int i = 0; i < used[key]; i++)
            {
                Piece p = pools[key][i];
                if (!p.face || p.revision == p.face.FaceRevision) continue;
                p.revision = p.face.FaceRevision;
                dirty = true;
            }
            for (int i = used[key]; i < pools[key].Count; i++)
            {
                GameObject model = pools[key][i].holder.gameObject;
                if (!model.activeSelf) break;
                model.SetActive(false);
                dirty = true;
            }
        }
        if (visible == 0) return;
        if (dirty || !target.IsCreated())
        {
            RenderTexture previous = RenderTexture.active;
            lens.Render();
            RenderTexture.active = previous;
            dirty = false;
        }
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(0, 0, size.x, size.y), target, ScaleMode.StretchToFill, true);
    }

    public void Dispose()
    {
        lens.targetTexture = null;
        target.Release();
        Object.Destroy(target);
        Object.Destroy(root.gameObject);
    }
}
