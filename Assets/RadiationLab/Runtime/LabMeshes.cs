using System.Collections.Generic;
using RadiationLab.Core;
using UnityEngine;

namespace RadiationLab.Runtime
{
    public static class LabMeshes
    {
        public static Mesh FloorPlane()
        {
            var vertices = new List<Vector3>
            {
                new Vector3(-0.5f, 0, -0.5f),
                new Vector3(-0.5f, 0, 0.5f),
                new Vector3(0.5f, 0, 0.5f),
                new Vector3(0.5f, 0, -0.5f)
            };
            return Finish("Floor plane", vertices, new List<int> { 0, 1, 2, 0, 2, 3 });
        }

        public static Mesh Grid()
        {
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            const int extent = 40;
            for (int line = -extent; line <= extent; line++)
            {
                float halfWidth = line % 4 == 0 ? 0.014f : 0.007f;
                AddGridStrip(vertices, indices, line - halfWidth, -extent, line + halfWidth, extent);
                AddGridStrip(vertices, indices, -extent, line - halfWidth, extent, line + halfWidth);
            }
            return Finish("Floor grid", vertices, indices);
        }

        static void AddGridStrip(List<Vector3> vertices, List<int> indices,
            float minX, float minZ, float maxX, float maxZ)
        {
            int first = vertices.Count;
            vertices.Add(new Vector3(minX, -0.43f, minZ));
            vertices.Add(new Vector3(minX, -0.43f, maxZ));
            vertices.Add(new Vector3(maxX, -0.43f, maxZ));
            vertices.Add(new Vector3(maxX, -0.43f, minZ));
            indices.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
        }

        public static Mesh Sphere(int rings = 8, int sides = 12, bool flatFaces = true)
        {
            var vertices = new List<Vector3>(); var indices = new List<int>();
            for (int ring = 0; ring <= rings; ring++)
            for (int side = 0; side <= sides; side++)
            {
                float theta = Mathf.PI * ring / rings, phi = Mathf.PI * 2 * side / sides;
                vertices.Add(new Vector3(Mathf.Sin(theta) * Mathf.Cos(phi), Mathf.Cos(theta), Mathf.Sin(theta) * Mathf.Sin(phi)) * 0.5f);
                if (ring == rings || side == sides) continue;
                int a = ring * (sides + 1) + side, b = a + sides + 1;
                indices.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
            }
            return Finish("Dose sphere", vertices, indices, flatFaces);
        }

        public static Mesh GraphiteRod()
        {
            var vertices = new List<Vector3>(); var indices = new List<int>();
            int sides = SimulationBody.GraphiteSides;
            for (int side = 0; side < sides; side++)
            {
                float a = side * Mathf.PI * 2 / sides;
                float b = (side + 1) * Mathf.PI * 2 / sides;
                var lower = new Vector3(Mathf.Cos(a) * 0.5f, -0.5f, Mathf.Sin(a) * 0.5f);
                var nextLower = new Vector3(Mathf.Cos(b) * 0.5f, -0.5f, Mathf.Sin(b) * 0.5f);
                var upper = new Vector3(lower.x, 0.5f, lower.z);
                var nextUpper = new Vector3(nextLower.x, 0.5f, nextLower.z);
                int first = vertices.Count;
                vertices.AddRange(new[] { lower, nextLower, upper, nextUpper, new Vector3(0, -0.5f, 0), new Vector3(0, 0.5f, 0) });
                indices.AddRange(new[]
                {
                    first, first + 2, first + 1, first + 2, first + 3, first + 1,
                    first + 4, first, first + 1, first + 5, first + 3, first + 2
                });
            }
            return Finish("Graphite rod", vertices, indices, true);
        }

        public static Mesh Panel()
        {
            var vertices = new List<Vector3>(); var indices = new List<int>();
            Vector2[] edge = { new Vector2(-0.42f,-0.5f), new Vector2(0.42f,-0.5f), new Vector2(0.5f,-0.42f), new Vector2(0.5f,0.42f),
                new Vector2(0.42f,0.5f), new Vector2(-0.42f,0.5f), new Vector2(-0.5f,0.42f), new Vector2(-0.5f,-0.42f) };
            for (int y = 0; y < 2; y++) foreach (var point in edge) vertices.Add(new Vector3(point.x, y - 0.5f, point.y));
            vertices.Add(new Vector3(0,-0.5f,0)); vertices.Add(new Vector3(0,0.5f,0));
            for (int i = 0; i < 8; i++)
            {
                int j = (i + 1) % 8;
                indices.AddRange(new[] { i,j,i+8,j,j+8,i+8, 16,j,i, 17,i+8,j+8 });
            }
            // Separate faces keep a crisp manufactured silhouette.
            indices.Reverse();
            var flat = new List<Vector3>(); var order = new List<int>();
            foreach (int i in indices) { flat.Add(vertices[i]); order.Add(order.Count); }
            return Finish("Chamfered panel", flat, order);
        }

        public static Mesh Torus(float major = 0.4f, float minor = 0.08f, int segments = 16)
        {
            var vertices = new List<Vector3>(); var indices = new List<int>();
            const int tube = 6;
            for (int i = 0; i <= segments; i++)
            for (int j = 0; j <= tube; j++)
            {
                float a = i * Mathf.PI * 2 / segments, b = j * Mathf.PI * 2 / tube;
                float radius = major + minor * Mathf.Cos(b);
                vertices.Add(new Vector3(radius * Mathf.Cos(a), minor * Mathf.Sin(b), radius * Mathf.Sin(a)));
                if (i == segments || j == tube) continue;
                int k = i * (tube + 1) + j;
                indices.AddRange(new[] { k,k+tube+1,k+1,k+1,k+tube+1,k+tube+2 });
            }
            indices.Reverse();
            return Finish("Coil", vertices, indices, true);
        }

        public static Mesh Source()
        {
            var vertices = new List<Vector3>(); var indices = new List<int>();
            float[] x = { -0.75f,-0.65f,-0.2f,0.05f,0.35f,0.5f };
            float[] radius = { 0.1f,0.5f,0.5f,0.35f,0.27f,0.15f };
            const int sides = 24;
            for (int i = 0; i < x.Length; i++)
            for (int j = 0; j <= sides; j++)
            {
                float angle = j * Mathf.PI * 2 / sides;
                vertices.Add(new Vector3(x[i], radius[i] * Mathf.Cos(angle), radius[i] * Mathf.Sin(angle)));
                if (i == x.Length - 1 || j == sides) continue;
                int k = i * (sides + 1) + j;
                indices.AddRange(new[] { k,k+1,k+sides+1,k+1,k+sides+2,k+sides+1 });
            }
            return Finish("Emitter housing", vertices, indices);
        }

        static Mesh Finish(string name, List<Vector3> vertices, List<int> indices, bool flatFaces = false)
        {
            if (flatFaces)
            {
                var flatVertices = new List<Vector3>(indices.Count);
                var flatIndices = new List<int>(indices.Count);
                foreach (int index in indices)
                {
                    flatVertices.Add(vertices[index]);
                    flatIndices.Add(flatIndices.Count);
                }
                vertices = flatVertices;
                indices = flatIndices;
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices); mesh.SetTriangles(indices, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }
    }
}
