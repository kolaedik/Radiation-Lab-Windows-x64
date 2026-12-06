using RadiationLab.Core;
using UnityEngine;

namespace RadiationLab.Runtime
{
    [CreateAssetMenu(menuName = "Radiation Lab/Equipment models")]
    public sealed class EquipmentModels : ScriptableObject
    {
        [Tooltip("Prefabs use a one-metre bounding box, centered pivot and +X forward.")]
        public GameObject emitter, shield, absorber, mirror, moderator, magnet, dosimeter, graphite;
        public GameObject For(BodyKind kind)
        {
            switch (kind)
            {
                case BodyKind.Shield: return shield;
                case BodyKind.Absorber: return absorber;
                case BodyKind.Mirror: return mirror;
                case BodyKind.Moderator: return moderator;
                case BodyKind.Magnet: return magnet;
                case BodyKind.Dosimeter: return dosimeter;
                default: return graphite;
            }
        }
    }
}
