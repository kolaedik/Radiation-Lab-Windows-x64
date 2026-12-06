using System;
using System.Numerics;

namespace RadiationLab.Core
{
    public static class ParticlePhysics
    {
        public static float Transmission(float coefficient, float density, float distance)
            => (float)Math.Exp(-Math.Max(0, coefficient * density * distance));

        public static float Flux(float rate, float distance, float solidAngle = 4 * (float)Math.PI)
            => rate / (Math.Max(0.001f, solidAngle) * Math.Max(0.01f, distance * distance));

        // Boris rotation preserves speed in a static magnetic field.
        public static Vector3 RotateVelocity(Vector3 velocity, Vector3 field, float chargeToMass, float dt)
        {
            Vector3 t = field * (chargeToMass * dt * 0.5f);
            Vector3 s = 2 * t / (1 + t.LengthSquared());
            Vector3 intermediate = velocity + Vector3.Cross(velocity, t);
            return velocity + Vector3.Cross(intermediate, s);
        }

        public static Vector3 RotateY(Vector3 v, float angle)
        {
            float c = (float)Math.Cos(angle), s = (float)Math.Sin(angle);
            return new Vector3(c * v.X + s * v.Z, v.Y, -s * v.X + c * v.Z);
        }

        public static Vector3 SampleDirection(Random random, Vector3 forward, BeamShape shape, float angle)
        {
            float minimumCosine = shape == BeamShape.Omnidirectional ? -1 :
                (float)Math.Cos((shape == BeamShape.Beam ? 1.5f : angle) * Math.PI / 180);
            float cosine = minimumCosine + (1 - minimumCosine) * (float)random.NextDouble();
            float sine = (float)Math.Sqrt(1 - cosine * cosine);
            float azimuth = (float)(random.NextDouble() * 2 * Math.PI);
            Vector3 axis = Math.Abs(forward.Y) < 0.95f ? Vector3.UnitY : Vector3.UnitZ;
            Vector3 right = Vector3.Normalize(Vector3.Cross(axis, forward));
            Vector3 up = Vector3.Cross(forward, right);
            return cosine * forward + sine * ((float)Math.Cos(azimuth) * right + (float)Math.Sin(azimuth) * up);
        }

        public static bool Intersect(SimulationBody body, Vector3 start, Vector3 end, out SegmentHit hit)
        {
            hit = default;
            Vector3 delta = end - start;
            if (body.IsSphere)
            {
                Vector3 offset = start - body.Position;
                float a = delta.LengthSquared();
                if (a < 1e-12f) return false;
                float b = Vector3.Dot(offset, delta);
                float c = offset.LengthSquared() - body.Radius * body.Radius;
                float discriminant = b * b - a * c;
                if (discriminant < 0) return false;
                float root = (float)Math.Sqrt(discriminant);
                float enter = (-b - root) / a, exit = (-b + root) / a;
                if (exit <= 0 || enter >= 1) return false;
                hit.Enter = Math.Max(0, enter);
                hit.Exit = Math.Min(1, exit);
                Vector3 normal = start + delta * hit.Enter - body.Position;
                hit.Normal = normal.LengthSquared() > 0 ? Vector3.Normalize(normal) : Vector3.UnitY;
                return hit.Exit > hit.Enter;
            }

            if (body.Kind == BodyKind.Graphite)
                return IntersectGraphite(body, start, delta, out hit);

            Vector3 origin = RotateY(start - body.Position, -body.Yaw);
            Vector3 direction = RotateY(delta, -body.Yaw);
            Vector3 half = body.Size * 0.5f;
            float near = 0, far = 1;
            Vector3 normalLocal = delta.LengthSquared() > 0 ? -Vector3.Normalize(direction) : Vector3.UnitX;
            for (int axis = 0; axis < 3; axis++)
            {
                float o = Component(origin, axis), d = Component(direction, axis), extent = Component(half, axis);
                if (Math.Abs(d) < 1e-8f)
                {
                    if (Math.Abs(o) > extent) return false;
                    continue;
                }
                float a = (-extent - o) / d, b = (extent - o) / d;
                Vector3 n = axis == 0 ? Vector3.UnitX : axis == 1 ? Vector3.UnitY : Vector3.UnitZ;
                n *= d > 0 ? -1 : 1;
                if (a > b) { float swap = a; a = b; b = swap; }
                if (a > near) { near = a; normalLocal = n; }
                far = Math.Min(far, b);
                if (near >= far) return false;
            }
            if (far <= 0 || near >= 1) return false;
            hit.Enter = near;
            hit.Exit = far;
            hit.Normal = RotateY(normalLocal, body.Yaw);
            return true;
        }

        static bool IntersectGraphite(SimulationBody body, Vector3 start, Vector3 delta, out SegmentHit hit)
        {
            hit = default;
            if (delta.LengthSquared() < 1e-12f) return false;
            Vector3 origin = RotateY(start - body.Position, -body.Yaw);
            Vector3 direction = RotateY(delta, -body.Yaw);
            float radius = body.Size.X * 0.5f;
            float sideLimit = radius * (float)Math.Cos(Math.PI / SimulationBody.GraphiteSides);
            float near = 0, far = 1;
            Vector3 normal = -Vector3.Normalize(direction);
            for (int side = 0; side < SimulationBody.GraphiteSides; side++)
            {
                double angle = (side + 0.5) * 2 * Math.PI / SimulationBody.GraphiteSides;
                var sideNormal = new Vector3((float)Math.Cos(angle), 0, (float)Math.Sin(angle));
                if (!Clip(sideNormal, sideLimit, origin, direction, ref near, ref far, ref normal)) return false;
            }
            float halfHeight = body.Size.Y * 0.5f;
            if (!Clip(Vector3.UnitY, halfHeight, origin, direction, ref near, ref far, ref normal)) return false;
            if (!Clip(-Vector3.UnitY, halfHeight, origin, direction, ref near, ref far, ref normal)) return false;
            hit.Enter = near;
            hit.Exit = far;
            hit.Normal = RotateY(normal, body.Yaw);
            return true;
        }

        static bool Clip(Vector3 normal, float limit, Vector3 origin, Vector3 direction,
            ref float near, ref float far, ref Vector3 enterNormal)
        {
            float distance = limit - Vector3.Dot(normal, origin);
            float speed = Vector3.Dot(normal, direction);
            if (Math.Abs(speed) < 1e-8f) return distance >= 0;
            float t = distance / speed;
            if (speed < 0)
            {
                if (t > near) { near = t; enterNormal = normal; }
            }
            else far = Math.Min(far, t);
            return near < far;
        }

        static float Component(Vector3 v, int axis) => axis == 0 ? v.X : axis == 1 ? v.Y : v.Z;
    }

    public sealed class OpaqueShield : ParticleInteraction
    {
        public override bool IsSurface => true;
        public override bool HitSurface(SimulationBody body, ref Particle particle, Vector3 normal)
        {
            body.Dose += particle.Weight;
            particle.Weight = 0;
            return false;
        }
    }

    public sealed class AttenuatingMaterial : ParticleInteraction
    {
        public override void CrossVolume(SimulationBody body, ref Particle particle, float distance)
        {
            float before = particle.Weight;
            particle.Weight *= ParticlePhysics.Transmission(body.Attenuation, body.Density, distance);
            float deposited = before - particle.Weight;
            body.Dose += deposited;
            if (body.Kind != BodyKind.Graphite) return;
            body.Reserve += deposited;
            if (body.Dose >= body.CriticalDose) body.Activated = true;
        }
    }

    public sealed class ReflectingSurface : ParticleInteraction
    {
        public override bool IsSurface => true;
        public override bool HitSurface(SimulationBody body, ref Particle particle, Vector3 normal)
        {
            particle.Velocity = Vector3.Reflect(particle.Velocity, normal);
            body.Dose += particle.Weight * (1 - body.Reflectivity);
            particle.Weight *= body.Reflectivity;
            return particle.Weight > 0.002f;
        }
    }

    public sealed class GasModerator : ParticleInteraction
    {
        public override void CrossVolume(SimulationBody body, ref Particle particle, float distance)
        {
            float speed = particle.Velocity.Length();
            float slowed = Math.Max(0.15f, speed * (float)Math.Exp(-body.Drag * body.Density * distance));
            particle.Velocity *= slowed / Math.Max(0.0001f, speed);
        }
    }

    public sealed class MagneticRegion : ParticleInteraction
    {
        public override Vector3 MagneticField(SimulationBody body, Vector3 position)
            => Vector3.DistanceSquared(body.Position, position) <= body.Radius * body.Radius
                ? Vector3.UnitY * body.FieldStrength : Vector3.Zero;
    }

    public sealed class DoseProbe : ParticleInteraction
    {
        public override void CrossVolume(SimulationBody body, ref Particle particle, float distance)
        {
            double volume = 4.0 / 3.0 * Math.PI * body.Radius * body.Radius * body.Radius;
            body.Dose += particle.Weight * distance / volume;
        }
    }
}
