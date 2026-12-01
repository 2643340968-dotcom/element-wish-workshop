using UnityEngine;

// The Cycles footprint follows a moving model on the worktop or its display cushion.
[ExecuteAlways]
[RequireComponent(typeof(MeshRenderer))]
public sealed class MovingFootprint : MonoBehaviour
{
    public Transform caster;
    public Vector3 receiver;
    public Vector2 shelfAxis;
    public float homeScale, homeHeight;
    public bool onCushion;
    MaterialPropertyBlock uniforms;
    MeshRenderer meshRenderer;

    void OnEnable() { Refresh(); }
    void LateUpdate() { Refresh(); }

    public void Refresh()
    {
        if (!caster || homeScale<=0) return;
        if (!meshRenderer) meshRenderer=GetComponent<MeshRenderer>();
        if (!caster.gameObject.activeInHierarchy)
        {
            meshRenderer.enabled = false;
            return;
        }
        if (uniforms==null) uniforms=new MaterialPropertyBlock();
        Vector3 foot=caster.position;
        float height=homeHeight*caster.localScale.y/homeScale;
        float gap=Mathf.Max(0,foot.y-receiver.y);
        float span=height*1.9f+gap*.42f;
        float opacity=1-Mathf.SmoothStep(0,1,gap/Mathf.Max(.12f,height));
        if (onCushion)
        {
            float d=Vector2.Distance(new Vector2(foot.x,foot.z),new Vector2(receiver.x,receiver.z));
            opacity*=1-Mathf.SmoothStep(0,1,d/.16f);
        }
        meshRenderer.enabled=opacity>.003f;
        if (!meshRenderer.enabled) return;
        transform.position=new Vector3(foot.x+gap*.12f,receiver.y+.0008f,foot.z+gap*.07f);
        transform.localScale=new Vector3(span,span,1);
        uniforms.SetFloat("_Opacity",opacity);
        uniforms.SetFloat("_InCubby",onCushion?1:0);
        uniforms.SetVector("_ReceiverOrigin",new Vector4(receiver.x,receiver.z,0,0));
        uniforms.SetVector("_ReceiverAxis",new Vector4(shelfAxis.x,shelfAxis.y,-shelfAxis.y,shelfAxis.x));
        meshRenderer.SetPropertyBlock(uniforms);
    }
}
