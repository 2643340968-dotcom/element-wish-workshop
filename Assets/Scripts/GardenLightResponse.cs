using UnityEngine;

// The Blender clip bends the flower and moves the water independently. Follow those
// transforms so the drop shades its current petal, including the bounce on landing.
public sealed class GardenLightResponse : MonoBehaviour
{
    public Renderer water;
    public Renderer[] clay;
    MaterialPropertyBlock block;
    Vector4 previousContact;
    static readonly int Contact = Shader.PropertyToID("_DewContact");

    void LateUpdate()
    {
        if (!water || clay == null) return;
        Bounds b = water.bounds;
        float radius = (b.extents.x + b.extents.z) * .5f;
        Vector4 contact = new Vector4(b.center.x, b.min.y + b.size.y * .33f, b.center.z, radius);
        if (contact.Equals(previousContact)) return;
        previousContact = contact;
        if (block == null) block = new MaterialPropertyBlock();
        water.GetPropertyBlock(block);
        block.SetVector(Contact, contact);
        water.SetPropertyBlock(block);
        foreach (Renderer target in clay)
        {
            target.GetPropertyBlock(block);
            block.SetVector(Contact, contact);
            target.SetPropertyBlock(block);
        }
    }
}
