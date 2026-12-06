using System;
using System.Numerics;

namespace RadiationLab.Core
{
    public enum BeamShape { Omnidirectional, Cone, Beam }
    public enum BodyKind { Shield, Absorber, Mirror, Moderator, Magnet, Dosimeter, Graphite }

    [Serializable]
    public sealed class EmitterSettings
    {
        public Vector3 Position = new Vector3(-9, 1.5f, 0);
        public Vector3 Direction = Vector3.UnitX;
        public BeamShape Shape = BeamShape.Cone;
        public float Rate = 900;
        public float Speed = 9;
        public float ConeAngle = 18;
        public float Aperture = 0.12f;
        public float MinLifetime = 3;
        public float MaxLifetime = 6;
        public float Weight = 1;
        public float Charge = 1;
        public float Mass = 1;
        public bool Enabled = true;

        public EmitterSettings Copy() => (EmitterSettings)MemberwiseClone();

        public void Validate()
        {
            Rate = Math.Clamp(Rate, 0, 10000);
            Speed = Math.Clamp(Speed, 0.2f, 30);
            ConeAngle = Math.Clamp(ConeAngle, 1, 89);
            Aperture = Math.Clamp(Aperture, 0, 1);
            MinLifetime = Math.Clamp(MinLifetime, 0.1f, 20);
            MaxLifetime = Math.Clamp(MaxLifetime, MinLifetime, 30);
            Weight = Math.Clamp(Weight, 0.01f, 5);
            Mass = Math.Clamp(Mass, 0.1f, 10);
            Charge = Math.Clamp(Charge, -3, 3);
            Direction = Direction.LengthSquared() < 0.0001f ? Vector3.UnitX : Vector3.Normalize(Direction);
        }
    }

    public struct Particle
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public float Lifetime;
        public float Weight;
        public float ChargeToMass;
        public int SourceBodyId;
        public bool Secondary;
    }

    public sealed class SimulationBody
    {
        public const int GraphiteSides = 12;
        public int Id;
        public string Name;
        public BodyKind Kind;
        public Vector3 Position;
        public Vector3 Size = Vector3.One;
        public float Yaw;
        public float Density = 1;
        public float Attenuation = 0.65f;
        public float FieldStrength = 2;
        public float Drag = 1.6f;
        public float Reflectivity = 0.96f;
        public float CriticalDose = 30;
        public float SecondaryRate = 120;
        public bool Enabled = true;
        public bool IsGridProbe;
        public double Dose;
        public double Reserve;
        public bool Activated;
        internal float EmissionRemainder;
        public IParticleInteraction Interaction;

        public bool IsSphere => Kind == BodyKind.Dosimeter || Kind == BodyKind.Magnet;
        public float Radius => Size.X * 0.5f;
        public SimulationBody Copy() => (SimulationBody)MemberwiseClone();
    }

    public struct SegmentHit
    {
        public float Enter;
        public float Exit;
        public Vector3 Normal;
    }

    public interface IParticleInteraction
    {
        bool IsSurface { get; }
        Vector3 MagneticField(SimulationBody body, Vector3 position);
        void CrossVolume(SimulationBody body, ref Particle particle, float distance);
        bool HitSurface(SimulationBody body, ref Particle particle, Vector3 normal);
    }

    public abstract class ParticleInteraction : IParticleInteraction
    {
        public virtual bool IsSurface => false;
        public virtual Vector3 MagneticField(SimulationBody body, Vector3 position) => Vector3.Zero;
        public virtual void CrossVolume(SimulationBody body, ref Particle particle, float distance) { }
        public virtual bool HitSurface(SimulationBody body, ref Particle particle, Vector3 normal) => true;
    }
}
