using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

internal static class JournalSetup
{
    public static void Install(Transform book, WorkshopStage stage, Vector3 tabletop, Bounds receiver)
    {
        var motion = book.gameObject.AddComponent<JournalMotion>();
        motion.stage = stage;
        motion.coverHinge = book.Find("PIVOT_JournalFrontCover");
        motion.pageBlock = book.Find("Journal_PageBlock");
        motion.signatures = book.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Journal_Signature_"))
            .OrderBy(t => t.name).ToArray();
        Transform cover = motion.coverHinge.Find("Journal_CoralFrontCover");
        Transform back = book.Find("Journal_BackBoard");
        // These seven parallel paper signatures sit at the same x/z on the authored book.
        Vector3 normal = (motion.signatures.Last().position - motion.signatures.First().position).normalized;
        Vector3 across = Vector3.ProjectOnPlane(cover.position - motion.coverHinge.position, normal).normalized;
        Vector3 spine = Vector3.Cross(across, normal).normalized;
        var basis = new GameObject("图鉴内页坐标").transform;
        basis.position = motion.coverHinge.position;
        basis.rotation = Quaternion.LookRotation(spine, normal);
        basis.SetParent(book, true);
        motion.sheets = basis;
        MeshFilter block = motion.pageBlock.GetComponent<MeshFilter>();
        Vector3[] corners = block.sharedMesh.vertices.Select(v => basis.InverseTransformPoint(block.transform.TransformPoint(v))).ToArray();
        motion.width = corners.Max(v => v.x) - .0012f;
        motion.front = corners.Min(v => v.z) + .0014f;
        motion.back = corners.Max(v => v.z) - .0014f;
        motion.bottom = corners.Min(v => v.y);
        motion.top = corners.Max(v => v.y);
        motion.coverTravel = Mathf.Abs(Vector3.Dot(cover.position - back.position, normal));
        DressInside(cover, normal, across, spine, motion);
        motion.paper = MaterialFor("JournalPaper", "Workshop/Journal Paper");
        var shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
        shadow.name = "悬浮图鉴的桌面落影";
        Object.DestroyImmediate(shadow.GetComponent<Collider>());
        shadow.transform.SetParent(stage.transform, false);
        shadow.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        motion.shadow = shadow.GetComponent<MeshRenderer>();
        motion.shadow.sharedMaterial = MaterialFor("JournalShadow", "Workshop/Journal Shadow");
        motion.shadow.shadowCastingMode = ShadowCastingMode.Off;
        motion.shadow.receiveShadows = false;
        motion.tableHeight = tabletop.y;
        motion.tableEdges = new Vector4(receiver.min.x, receiver.min.z, receiver.max.x, receiver.max.z);
        Debug.Log("JOURNAL_RIG paper width/depth/thickness: " +
            new Vector3(motion.width, motion.back - motion.front, motion.top - motion.bottom).ToString("F4"));
    }

    static void DressInside(Transform cover, Vector3 normal, Vector3 across, Vector3 spine, JournalMotion motion)
    {
        const string shader = "Workshop/Journal Interior";
        var inside = MaterialFor("JournalEndpaper", shader);
        var pageEdges = MaterialFor("JournalPageEdges", shader);
        var cloth = MaterialFor("JournalCloth", shader);
        var board = cover.GetComponent<MeshRenderer>();
        inside.mainTexture = pageEdges.mainTexture = cloth.mainTexture = board.sharedMaterial.mainTexture;
        inside.SetFloat("_UseLining", 1f);
        inside.SetVector("_Outside", cover.InverseTransformDirection(normal).normalized);
        inside.SetColor("_RepairColor", new Color32(232,130,126,255));
        pageEdges.SetColor("_RepairColor", new Color32(224,193,160,255));
        cloth.SetColor("_RepairColor", new Color32(212,122,118,255));
        Vector3[] vertices = cover.GetComponent<MeshFilter>().sharedMesh.vertices;
        Vector4 u = SurfaceAxis(cover, vertices, across, out float width);
        Vector4 v = SurfaceAxis(cover, vertices, spine, out float length);
        inside.SetVector("_Across", u);
        inside.SetVector("_Along", v);
        inside.SetVector("_Extent", new Vector4(width,length,0,0));
        BindMaterial(board, inside);
        BindMaterial(motion.pageBlock.GetComponent<MeshRenderer>(), pageEdges);
        foreach (var signature in motion.signatures) BindMaterial(signature.GetComponent<MeshRenderer>(), pageEdges);
        BindMaterial(motion.transform.Find("Journal_BentClothSpine").GetComponent<MeshRenderer>(), cloth);
        EditorUtility.SetDirty(inside);
        EditorUtility.SetDirty(pageEdges);
        EditorUtility.SetDirty(cloth);
    }

    static void BindMaterial(MeshRenderer renderer, Material material)
    {
        renderer.sharedMaterials = Enumerable.Repeat(material,renderer.sharedMaterials.Length).ToArray();
        PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
    }

    static Vector4 SurfaceAxis(Transform part, Vector3[] vertices, Vector3 direction, out float extent)
    {
        Vector3 local = part.localToWorldMatrix.transpose.MultiplyVector(direction);
        float min = vertices.Min(p => Vector3.Dot(local,p)), max = vertices.Max(p => Vector3.Dot(local,p));
        extent = max-min;
        return new Vector4(local.x,local.y,local.z,-min)/extent;
    }

    static Material MaterialFor(string name, string shaderName)
    {
        string path = "Assets/Lighting/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        var shader = Shader.Find(shaderName);
        if (!shader) throw new System.InvalidOperationException("Missing journal shader " + shaderName);
        material = new Material(shader);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
}
