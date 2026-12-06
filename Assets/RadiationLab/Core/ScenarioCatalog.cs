using System;
using System.Numerics;

namespace RadiationLab.Core
{
    public static class ScenarioCatalog
    {
        public static readonly string[] Names = { "Бетон и толщина", "Отражение и магнит", "Вторичная эмиссия" };
        public static readonly string[] Descriptions =
        {
            "Конус проходит через три бетонных щита. Сравните дозу за толщинами 0,45 / 1,0 / 1,8 м.",
            "Зеркало поворачивает луч к магниту. Активен только M1: он направляет поток в боковой канал камеры.",
            "Газ замедляет поток перед графитом. Накопленная энергия запускает локальную всенаправленную эмиссию."
        };

        public static SimulationBody CreateBody(BodyKind kind, Vector3 position)
        {
            var body = new SimulationBody { Kind = kind, Position = position };
            switch (kind)
            {
                case BodyKind.Shield:
                    body.Name = "Глухой щит"; body.Size = new Vector3(0.35f, 3.2f, 3); body.Interaction = new OpaqueShield(); break;
                case BodyKind.Absorber:
                    body.Name = "Бетонный щит"; body.Size = new Vector3(1, 3.2f, 2.6f); body.Density = 1.5f;
                    body.Interaction = new AttenuatingMaterial(); break;
                case BodyKind.Mirror:
                    body.Name = "Зеркало"; body.Size = new Vector3(0.12f, 2.4f, 3); body.Interaction = new ReflectingSurface(); break;
                case BodyKind.Moderator:
                    body.Name = "Газовый замедлитель"; body.Size = new Vector3(2, 2.8f, 3);
                    body.Interaction = new GasModerator(); break;
                case BodyKind.Magnet:
                    body.Name = "Магнит"; body.Size = new Vector3(4); body.Interaction = new MagneticRegion(); break;
                case BodyKind.Dosimeter:
                    body.Name = "Дозиметр"; body.Size = new Vector3(0.7f); body.Interaction = new DoseProbe(); break;
                case BodyKind.Graphite:
                    body.Name = "Графитовый стержень"; body.Size = new Vector3(0.8f, 3, 0.8f);
                    body.Density = 2; body.CriticalDose = 25; body.Interaction = new AttenuatingMaterial(); break;
            }
            return body;
        }

        public static SimulationWorld Create(int scenario)
        {
            var world = new SimulationWorld();
            var source = world.Emitter;
            if (scenario == 0)
            {
                source.ConeAngle = 22; source.Rate = 1500; source.MinLifetime = 2.5f; source.MaxLifetime = 5;
                float[] thickness = { 0.45f, 1, 1.8f };
                for (int i = 0; i < 3; i++)
                {
                    float z = (i - 1) * 2.8f;
                    var wall = CreateBody(BodyKind.Absorber, new Vector3(0, 1.5f, z));
                    wall.Size = new Vector3(thickness[i], 4.5f, 2.5f);
                    wall.Name = "Бетонный щит · " + thickness[i].ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " м";
                    world.AddBody(wall);
                    AddProbe(world, new Vector3(-1.6f, 1.5f, z), "До щита " + (i + 1));
                    AddProbe(world, new Vector3(2.4f, 1.5f, z), "После щита " + (i + 1));
                }
            }
            else if (scenario == 1)
            {
                source.Position = new Vector3(-9, 1.5f, -4);
                source.Shape = BeamShape.Beam; source.Rate = 700; source.Speed = 8; source.Aperture = 0.035f;
                source.MinLifetime = 4; source.MaxLifetime = 6;
                var mirror = CreateBody(BodyKind.Mirror, new Vector3(-3, 1.5f, -4));
                mirror.Yaw = (float)Math.PI / 4; world.AddBody(mirror);
                var magnet = CreateBody(BodyKind.Magnet, new Vector3(-3, 1.5f, 2.9f));
                magnet.Name = "M1 · поворот"; magnet.Size = new Vector3(4); magnet.FieldStrength = -4;
                world.AddBody(magnet);
                for (int i = 0; i < 2; i++)
                {
                    var spare = CreateBody(BodyKind.Magnet, new Vector3(3 + 4 * i, 1.5f, -4.5f));
                    spare.Name = "M" + (i + 2) + " · резерв"; spare.Enabled = false; spare.Size = new Vector3(3);
                    world.AddBody(spare);
                }
                // A shielded chamber with a narrow entrance on the west face.
                AddWall(world, new Vector3(8, 1.5f, 2.9f), new Vector3(0.25f, 3.6f, 4.4f));
                AddWall(world, new Vector3(5.5f, 1.5f, 0.7f), new Vector3(5.2f, 3.6f, 0.25f));
                AddWall(world, new Vector3(5.5f, 1.5f, 5.1f), new Vector3(5.2f, 3.6f, 0.25f));
                AddWall(world, new Vector3(3, 1.5f, 1.15f), new Vector3(0.25f, 3.6f, 0.9f));
                AddWall(world, new Vector3(3, 1.5f, 4.65f), new Vector3(0.25f, 3.6f, 0.9f));
                var roof = AddWall(world, new Vector3(5.5f, 3.4f, 2.9f), new Vector3(5.2f, 0.2f, 4.4f));
                roof.Name = "Крышка камеры (каркас)";
                AddWall(world, new Vector3(5.5f, -0.4f, 2.9f), new Vector3(5.2f, 0.2f, 4.4f));
                AddProbe(world, new Vector3(5.3f, 1.5f, 2.9f), "Доза внутри камеры", 1.4f);
            }
            else
            {
                source.Position = new Vector3(-8, 1.5f, 0); source.Shape = BeamShape.Beam;
                source.Rate = 500; source.Speed = 10; source.MinLifetime = 10; source.MaxLifetime = 16;
                var gas = CreateBody(BodyKind.Moderator, new Vector3(-3.5f, 1.5f, 0));
                gas.Drag = 0.65f; world.AddBody(gas);
                var graphite = CreateBody(BodyKind.Graphite, new Vector3(-0.5f, 1.5f, 0));
                graphite.SecondaryRate = 200; world.AddBody(graphite);
                for (int i = 0; i < 10; i++)
                {
                    double angle = i * Math.PI * 2 / 10;
                    AddProbe(world, new Vector3(-0.5f + 3 * (float)Math.Cos(angle), 1.5f, 3 * (float)Math.Sin(angle)), "Вторичная доза " + (i + 1), 0.9f);
                }
            }
            source.Validate();
            return world;
        }

        static SimulationBody AddWall(SimulationWorld world, Vector3 position, Vector3 size)
        {
            var body = CreateBody(BodyKind.Shield, position); body.Size = size; body.Name = "Защитная камера";
            world.AddBody(body); return body;
        }

        static void AddProbe(SimulationWorld world, Vector3 position, string name, float size = 0.9f)
        {
            var body = CreateBody(BodyKind.Dosimeter, position); body.Name = name; body.Size = new Vector3(size);
            world.AddBody(body);
        }
    }
}
