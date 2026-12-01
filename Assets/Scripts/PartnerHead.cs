using System.Collections.Generic;
using UnityEngine;

// The imported characters have rigid painted mesh pieces. Rotate the face, hair and
// their highlights together about the neck, in each mesh parent's mirrored frame.
sealed class PartnerHead
{
    struct Piece
    {
        public Transform node;
        public Vector3 home, neck, pitch, yaw;
        public Quaternion rest;
    }

    readonly Transform actor;
    readonly Piece[] pieces;
    readonly Vector3 headCenter, neutralFacing;
    float pitch, yaw;

    public PartnerHead(Transform actor, string key)
    {
        this.actor = actor;
        var renderers = actor.Find("模型朝向").GetComponentsInChildren<Renderer>(true);
        var head = new List<Renderer>();
        var eyes = new List<Vector3>();
        foreach (Renderer renderer in renderers)
        {
            string n = renderer.name.ToLowerInvariant();
            bool mobile;
            if (key == "H") mobile = !n.Contains("littlebody") && !n.Contains("mitten") && !n.Contains("foot");
            else if (key == "O") mobile = !n.Contains("floatingwisp") && !n.Contains("cloudcollar");
            else if (key == "He") mobile = !n.Contains("foot") && !n.Contains("feet") && !n.Contains("little foot");
            else mobile = !n.Contains("boot") && !n.Contains(" leg") && !n.Contains("tunic") &&
                !n.Contains(" arm") && !n.Contains("toe") && !n.Contains("shoulder");
            if (mobile) head.Add(renderer);
            if (n.Contains("_eye.") || n.Contains("brighteye.") || n.Contains("pupil") || n.Contains("opal"))
                eyes.Add(renderer.bounds.center);
        }
        Bounds b = head[0].bounds;
        foreach (Renderer r in head) b.Encapsulate(r.bounds);
        headCenter = actor.InverseTransformPoint(b.center);
        Vector3 neck = new Vector3(b.center.x, b.min.y + b.size.y * .11f, b.center.z);
        neutralFacing = Vector3.back;
        if (eyes.Count == 2)
        {
            Vector3 across = actor.InverseTransformVector(eyes[1] - eyes[0]);
            Vector3 forward = Vector3.Cross(across, Vector3.up).normalized;
            if (forward.z > 0) forward = -forward;
            if (forward.sqrMagnitude > .8f) neutralFacing = forward;
        }
        pieces = new Piece[head.Count];
        for (int i = 0; i < head.Count; i++)
        {
            var node = head[i].transform;
            var parent = node.parent;
            float sign = Mathf.Sign(parent.localToWorldMatrix.determinant);
            pieces[i] = new Piece { node = node, home = node.localPosition, rest = node.localRotation,
                neck = parent.InverseTransformPoint(neck),
                pitch = parent.InverseTransformVector(actor.right).normalized * sign,
                yaw = parent.InverseTransformVector(actor.up).normalized * sign };
        }
    }

    public void Look(Vector3 viewer, bool engaged, float delta)
    {
        if (!engaged && pitch == 0 && yaw == 0) return;
        Vector3 toward = actor.InverseTransformDirection(viewer - actor.TransformPoint(headCenter)).normalized;
        float targetYaw = Vector3.SignedAngle(neutralFacing, Vector3.ProjectOnPlane(toward, Vector3.up), Vector3.up);
        float targetPitch = Mathf.Asin(Mathf.Clamp(toward.y, -1, 1)) * Mathf.Rad2Deg;
        float k = 1f - Mathf.Exp(-delta * (engaged ? 6.5f : 5.2f));
        pitch = Mathf.Lerp(pitch, engaged ? Mathf.Clamp(targetPitch + 5f, 15f, 30f) : 0, k);
        yaw = Mathf.Lerp(yaw, engaged ? Mathf.Clamp(targetYaw, -38f, 38f) : 0, k);
        if (!engaged && Mathf.Abs(pitch) + Mathf.Abs(yaw) < .12f) { Reset(); return; }
        foreach (var p in pieces)
        {
            Quaternion turn = Quaternion.AngleAxis(yaw, p.yaw) * Quaternion.AngleAxis(pitch, p.pitch);
            p.node.localPosition = p.neck + turn * (p.home - p.neck);
            p.node.localRotation = turn * p.rest;
        }
    }

    public void Reset()
    {
        if (pitch == 0 && yaw == 0) return;
        pitch = yaw = 0f;
        foreach (var p in pieces)
        {
            p.node.localPosition = p.home;
            p.node.localRotation = p.rest;
        }
    }
}
