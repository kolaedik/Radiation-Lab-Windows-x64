using System;
using System.Collections.Generic;
using System.Numerics;

namespace RadiationLab.Core
{
    internal sealed class SpatialGrid
    {
        const float CellSize = 3;
        readonly Dictionary<(int, int, int), List<int>> cells = new Dictionary<(int, int, int), List<int>>();
        int[] stamps = Array.Empty<int>();
        int stamp;

        public void Rebuild(IReadOnlyList<SimulationBody> bodies)
        {
            cells.Clear();
            stamps = new int[bodies.Count];
            for (int i = 0; i < bodies.Count; i++)
            {
                var body = bodies[i];
                if (!body.Enabled) continue;
                float c = Math.Abs((float)Math.Cos(body.Yaw)), s = Math.Abs((float)Math.Sin(body.Yaw));
                Vector3 h = body.Size * 0.5f;
                Vector3 extent = body.IsSphere ? new Vector3(body.Radius) : new Vector3(c * h.X + s * h.Z, h.Y, s * h.X + c * h.Z);
                Vector3 min = body.Position - extent, max = body.Position + extent;
                for (int x = Cell(min.X); x <= Cell(max.X); x++)
                for (int y = Cell(min.Y); y <= Cell(max.Y); y++)
                for (int z = Cell(min.Z); z <= Cell(max.Z); z++)
                {
                    var key = (x, y, z);
                    if (!cells.TryGetValue(key, out var bucket)) cells.Add(key, bucket = new List<int>());
                    bucket.Add(i);
                }
            }
        }

        public int Query(Vector3 start, Vector3 end, int[] result)
        {
            if (++stamp == int.MaxValue) { Array.Clear(stamps, 0, stamps.Length); stamp = 1; }
            Vector3 min = Vector3.Min(start, end), max = Vector3.Max(start, end);
            int count = 0;
            for (int x = Cell(min.X); x <= Cell(max.X); x++)
            for (int y = Cell(min.Y); y <= Cell(max.Y); y++)
            for (int z = Cell(min.Z); z <= Cell(max.Z); z++)
            {
                if (!cells.TryGetValue((x, y, z), out var bucket)) continue;
                foreach (int i in bucket)
                {
                    if (stamps[i] == stamp) continue;
                    stamps[i] = stamp;
                    result[count++] = i;
                }
            }
            return count;
        }

        static int Cell(float v) => (int)Math.Floor(v / CellSize);
    }
}
