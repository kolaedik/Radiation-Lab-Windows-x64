using System;
using System.Collections.Generic;
using System.Numerics;

namespace RadiationLab.Core
{
    public sealed class SimulationWorld
    {
        public const int Capacity = 20000;
        public const float FixedStep = 1f / 120;
        readonly Particle[] particles = new Particle[Capacity];
        readonly List<SimulationBody> bodies = new List<SimulationBody>();
        readonly SpatialGrid grid = new SpatialGrid();
        readonly Random random;
        int[] candidates = Array.Empty<int>();
        int nextId = 1;
        float emissionRemainder;

        public EmitterSettings Emitter { get; set; } = new EmitterSettings();
        public IReadOnlyList<SimulationBody> Bodies => bodies;
        public int ParticleCount { get; private set; }
        public long Emitted { get; private set; }
        public long CapacityDrops { get; private set; }
        public double Time { get; private set; }
        public ref readonly Particle GetParticle(int index) => ref particles[index];

        public SimulationWorld(int seed = 7341) { random = new Random(seed); }

        public int AddBody(SimulationBody body)
        {
            if (body.Interaction == null) throw new ArgumentException("Body needs an interaction.");
            body.Id = nextId++;
            bodies.Add(body);
            RebuildIndex();
            return body.Id;
        }

        public SimulationBody FindBody(int id) => bodies.Find(body => body.Id == id);
        public void RemoveBody(int id) { bodies.RemoveAll(body => body.Id == id); RebuildIndex(); }
        public void RebuildIndex()
        {
            if (candidates.Length < bodies.Count) candidates = new int[bodies.Count + 32];
            grid.Rebuild(bodies);
        }

        public void ClearDose()
        {
            foreach (var body in bodies)
            {
                body.Dose = 0; body.Reserve = 0; body.Activated = false; body.EmissionRemainder = 0;
            }
        }

        public bool Inject(Particle particle)
        {
            if (ParticleCount >= particles.Length) { CapacityDrops++; return false; }
            particles[ParticleCount++] = particle;
            Emitted++;
            return true;
        }

        public void Step(float dt)
        {
            if (dt <= 0 || dt > 0.05f) throw new ArgumentOutOfRangeException(nameof(dt));
            Time += dt;
            if (Emitter.Enabled)
            {
                emissionRemainder += Emitter.Rate * dt;
                int count = (int)emissionRemainder;
                emissionRemainder -= count;
                for (int i = 0; i < count; i++) Emit(Emitter.Position, Emitter.Direction, Emitter.Shape, 0, Emitter.Weight, false);
            }

            foreach (var body in bodies)
            {
                if (!body.Enabled || !body.Activated || body.Kind != BodyKind.Graphite) continue;
                body.EmissionRemainder += body.SecondaryRate * dt;
                int count = (int)body.EmissionRemainder;
                body.EmissionRemainder -= count;
                const float weight = 0.2f;
                for (int i = 0; i < count && body.Reserve >= weight; i++)
                {
                    if (Emit(body.Position, Vector3.UnitX, BeamShape.Omnidirectional, body.Id, weight, true))
                        body.Reserve -= weight;
                }
            }

            for (int i = ParticleCount - 1; i >= 0; i--)
            {
                ref Particle particle = ref particles[i];
                particle.Lifetime -= dt;
                if (particle.Lifetime <= 0 || !Move(ref particle, dt) || particle.Position.LengthSquared() > 2500)
                    particles[i] = particles[--ParticleCount];
            }
        }

        bool Emit(Vector3 position, Vector3 forward, BeamShape shape, int sourceId, float weight, bool secondary)
        {
            Vector3 direction = ParticlePhysics.SampleDirection(random, forward, shape, Emitter.ConeAngle);
            if (!secondary && shape != BeamShape.Omnidirectional)
            {
                Vector3 right = Vector3.Normalize(Vector3.Cross(Math.Abs(forward.Y) < 0.95f ? Vector3.UnitY : Vector3.UnitZ, forward));
                Vector3 up = Vector3.Cross(forward, right);
                float radius = Emitter.Aperture * (float)Math.Sqrt(random.NextDouble());
                float angle = (float)(random.NextDouble() * Math.PI * 2);
                position += radius * ((float)Math.Cos(angle) * right + (float)Math.Sin(angle) * up);
            }
            return Inject(new Particle
            {
                Position = position,
                Velocity = direction * Emitter.Speed * (secondary ? 0.65f : 1),
                Lifetime = Emitter.MinLifetime + (float)random.NextDouble() * (Emitter.MaxLifetime - Emitter.MinLifetime),
                Weight = weight,
                ChargeToMass = Emitter.Charge / Emitter.Mass,
                SourceBodyId = sourceId,
                Secondary = secondary
            });
        }

        bool Move(ref Particle particle, float dt)
        {
            Vector3 field = Vector3.Zero;
            int count = grid.Query(particle.Position, particle.Position, candidates);
            for (int i = 0; i < count; i++)
            {
                var body = bodies[candidates[i]];
                field += body.Interaction.MagneticField(body, particle.Position);
            }
            particle.Velocity = ParticlePhysics.RotateVelocity(particle.Velocity, field, particle.ChargeToMass, dt);
            float remaining = dt;
            for (int bounce = 0; bounce < 6 && remaining > 1e-7f; bounce++)
            {
                Vector3 start = particle.Position, end = start + particle.Velocity * remaining;
                count = grid.Query(start, end, candidates);
                float fraction = 1;
                SimulationBody surface = null;
                Vector3 normal = Vector3.Zero;
                for (int i = 0; i < count; i++)
                {
                    var body = bodies[candidates[i]];
                    if (!body.Interaction.IsSurface || body.Id == particle.SourceBodyId) continue;
                    if (!ParticlePhysics.Intersect(body, start, end, out var hit) || hit.Enter >= fraction) continue;
                    fraction = hit.Enter; surface = body; normal = hit.Normal;
                }
                Vector3 stop = Vector3.Lerp(start, end, fraction);
                float length = Vector3.Distance(start, stop);
                for (int i = 0; i < count; i++)
                {
                    var body = bodies[candidates[i]];
                    if (body.Interaction.IsSurface || body.Id == particle.SourceBodyId) continue;
                    if (ParticlePhysics.Intersect(body, start, stop, out var hit))
                        body.Interaction.CrossVolume(body, ref particle, length * (hit.Exit - hit.Enter));
                }
                particle.Position = stop;
                if (particle.Weight < 0.002f) return false;
                if (surface == null) return true;
                if (!surface.Interaction.HitSurface(surface, ref particle, normal)) return false;
                particle.Position += normal * 0.001f;
                remaining *= 1 - fraction;
            }
            return true;
        }
    }
}
