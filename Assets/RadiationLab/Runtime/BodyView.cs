using UnityEngine;

namespace RadiationLab.Runtime
{
    public sealed class BodyView : MonoBehaviour
    {
        public int Id;
        public Renderer Surface;
        public Renderer[] Surfaces;
        public LineRenderer[] FieldBoundaries;
        public GameObject Outline;
        public Color DisplayColor;
        public bool TintSurface = true;
        public bool UsesTexturedMagnet;
        MaterialPropertyBlock properties;

        public void SetColor(Color color, bool smooth)
        {
            DisplayColor = smooth ? Color.Lerp(DisplayColor, color, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 5)) : color;
            if (Surface == null || !TintSurface) return;
            if (properties == null) properties = new MaterialPropertyBlock();
            properties.SetColor("_Color", DisplayColor);
            if (Surfaces == null) Surface.SetPropertyBlock(properties);
            else foreach (var renderer in Surfaces) renderer.SetPropertyBlock(properties);
        }
    }
}
