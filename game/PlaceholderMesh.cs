using System.Collections.Generic;
using Godot;
using Spiritseers.Simulation;

namespace Spiritseers.Game;

/// <summary>Simple shapes standing in for the real models. White parts take the tribe's colour.</summary>
public static class PlaceholderMesh
{
    private static readonly Color Bark = new(0.42f, 0.28f, 0.16f), Leaves = new(0.16f, 0.42f, 0.16f), Bush = new(0.25f, 0.5f, 0.18f),
        Berry = new(0.8f, 0.12f, 0.25f), Stone = new(0.55f, 0.56f, 0.6f), Wall = new(0.86f, 0.76f, 0.56f), Beam = new(0.5f, 0.34f, 0.2f),
        Soil = new(0.42f, 0.29f, 0.17f), Wheat = new(0.9f, 0.75f, 0.25f);

    public static ArrayMesh Person() => new Shape()
        .Cone(Vector3.Zero, 0.42f, 1.3f, 0.2f, 6, Colors.White)
        .Cone(new Vector3(0, 1.25f, 0), 0.24f, 0.55f, 0.16f, 6, new Color(0.95f, 0.8f, 0.7f))
        .Build();

    /// <summary>What someone carries on their head.</summary>
    public static ArrayMesh Bundle() => new Shape().Cone(new Vector3(0, 1.8f, 0), 0.34f, 0.4f, 0.3f, 5, Colors.White).Build();

    public static ArrayMesh Flag() => new Shape()
        .Box(new Vector3(0, 1.6f, 0), new Vector3(0.12f, 3.2f, 0.12f), Beam)
        .Box(new Vector3(0.6f, 2.75f, 0), new Vector3(1.1f, 0.75f, 0.06f), Colors.White)
        .Build();

    public static ArrayMesh Of(SourceType type) => type.Id switch
    {
        "tree" => new Shape()
            .Cone(Vector3.Zero, 0.25f, 1.2f, 0.2f, 5, Bark)
            .Cone(new Vector3(0, 1f, 0), 1.35f, 2f, 0.5f, 6, Leaves)
            .Cone(new Vector3(0, 2.5f, 0), 1f, 2f, 0f, 6, Leaves.Lightened(0.08f))
            .Build(),
        "rock" => new Shape()
            .Cone(Vector3.Zero, 0.95f, 1.1f, 0.45f, 5, Stone)
            .Cone(new Vector3(0.55f, 0, 0.35f), 0.5f, 0.6f, 0.2f, 5, Stone.Darkened(0.15f))
            .Build(),
        _ => new Shape()
            .Cone(Vector3.Zero, 0.6f, 0.75f, 0.4f, 6, Bush)
            .Cone(new Vector3(0.38f, 0.45f, 0.1f), 0.14f, 0.2f, 0.08f, 5, Berry)
            .Cone(new Vector3(-0.25f, 0.5f, 0.35f), 0.14f, 0.2f, 0.08f, 5, Berry)
            .Cone(new Vector3(-0.1f, 0.7f, -0.15f), 0.14f, 0.2f, 0.08f, 5, Berry)
            .Build(),
    };

    public static ArrayMesh Of(BuildingType type)
    {
        switch (type.Id)
        {
            case "house":
                return new Shape()
                    .Cone(Vector3.Zero, 1.45f, 1.5f, 1.4f, 10, Wall)
                    .Cone(new Vector3(0, 1.4f, 0), 1.95f, 1.9f, 0f, 10, Colors.White)
                    .Box(new Vector3(0, 0.55f, 1.4f), new Vector3(0.7f, 1.1f, 0.2f), Beam)
                    .Build();
            case "depot":
                var depot = new Shape().Box(new Vector3(0, 0.15f, 0), new Vector3(3, 0.3f, 3), Beam);
                foreach (var (x, z) in new[] { (-1.3f, -1.3f), (1.3f, -1.3f), (-1.3f, 1.3f), (1.3f, 1.3f) })
                    depot.Box(new Vector3(x, 1.2f, z), new Vector3(0.22f, 2f, 0.22f), Beam);
                return depot
                    .Box(new Vector3(-0.5f, 0.65f, -0.4f), new Vector3(1.1f, 0.7f, 0.9f), Wall)
                    .Box(new Vector3(0.65f, 0.55f, 0.4f), new Vector3(0.8f, 0.5f, 0.8f), Beam.Lightened(0.2f))
                    .Cone(new Vector3(0, 2.1f, 0), 2.4f, 1.1f, 0f, 4, Colors.White)
                    .Build();
            case "granary":
                return new Shape()
                    .Box(new Vector3(0, 0.25f, 0), new Vector3(2.6f, 0.5f, 2.6f), Beam)
                    .Cone(new Vector3(0, 0.5f, 0), 1.05f, 1.7f, 1.2f, 8, Wheat.Lightened(0.25f))
                    .Cone(new Vector3(0, 2.2f, 0), 1.5f, 1f, 0f, 8, Colors.White)
                    .Build();
            case "woodshed":
                var shed = new Shape().Box(new Vector3(0, 0.1f, 0), new Vector3(3, 0.2f, 2.6f), Soil);
                for (int i = 0; i < 4; i++)
                for (int level = 0; level < 3; level++)
                    shed.Box(new Vector3(-0.95f + i * 0.63f, 0.45f + level * 0.5f, 0), new Vector3(0.52f, 0.42f, 2.2f), level % 2 == 0 ? Bark : Bark.Lightened(0.15f));
                return shed.Box(new Vector3(0, 2f, 0), new Vector3(3, 0.22f, 2.8f), Colors.White).Build();
            case "stoneyard":
                return new Shape()
                    .Box(new Vector3(0, 0.1f, 0), new Vector3(3, 0.2f, 3), Soil)
                    .Box(new Vector3(-0.6f, 0.6f, -0.5f), new Vector3(1.3f, 0.8f, 1.2f), Stone)
                    .Box(new Vector3(0.75f, 0.5f, 0.3f), new Vector3(1f, 0.6f, 1.3f), Stone.Darkened(0.12f))
                    .Box(new Vector3(-0.5f, 1.25f, -0.4f), new Vector3(0.9f, 0.5f, 0.8f), Stone.Lightened(0.1f))
                    .Box(new Vector3(1.3f, 1.2f, -1.3f), new Vector3(0.16f, 2.4f, 0.16f), Beam)
                    .Box(new Vector3(0.8f, 2.1f, -1.3f), new Vector3(1f, 0.6f, 0.06f), Colors.White)
                    .Build();
            case "ramp":
                // One stake for each cell still to dig.
                return new Shape()
                    .Box(new Vector3(0, 0.5f, 0), new Vector3(0.14f, 1f, 0.14f), Beam)
                    .Box(new Vector3(0, 0.9f, 0), new Vector3(0.3f, 0.26f, 0.3f), Colors.White)
                    .Build();
            case "field":
                var field = new Shape();
                for (int row = -2; row <= 2; row++)
                {
                    field.Box(new Vector3(0, 0.06f, row), new Vector3(4.8f, 0.24f, 0.7f), Soil);
                    for (int i = -4; i <= 4; i++) field.Cone(new Vector3(i * 0.52f, 0.15f, row), 0.12f, 0.75f, 0.2f, 4, Wheat);
                }
                foreach (var (x, z) in new[] { (-2.4f, -2.4f), (2.4f, -2.4f), (-2.4f, 2.4f), (2.4f, 2.4f) })
                    field.Box(new Vector3(x, 0.5f, z), new Vector3(0.16f, 1f, 0.16f), Colors.White);
                return field.Build();
            default:
                // A building added in the data files, still without a model of its own.
                float side = type.HalfSize * 2 + 1;
                return new Shape()
                    .Box(new Vector3(0, side / 4, 0), new Vector3(side, side / 2, side), Wall)
                    .Cone(new Vector3(0, side / 2, 0), side * 0.72f, side / 3, 0f, 4, Colors.White)
                    .Build();
        }
    }

    private sealed class Shape
    {
        private readonly List<Vector3> _points = [], _normals = [];
        private readonly List<Color> _colors = [];

        public Shape Cone(Vector3 foot, float bottom, float height, float top, int sides, Color color)
        {
            var centre = foot + new Vector3(0, height / 2, 0);
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Rim(i, bottom, 0), b = Rim(i + 1, bottom, 0), c = Rim(i + 1, top, height), d = Rim(i, top, height);
                Triangle(a, b, top > 0 ? c : foot + new Vector3(0, height, 0), centre, color);
                if (top <= 0) continue;
                Triangle(a, c, d, centre, color);
                Triangle(d, c, foot + new Vector3(0, height, 0), centre, color);
            }
            return this;

            Vector3 Rim(int i, float radius, float y) =>
                foot + new Vector3(Mathf.Cos(Mathf.Tau * (i + 0.5f) / sides) * radius, y, Mathf.Sin(Mathf.Tau * (i + 0.5f) / sides) * radius);
        }

        public Shape Box(Vector3 centre, Vector3 size, Color color)
        {
            var half = size / 2;
            for (int axis = 0; axis < 3; axis++)
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 n = Vector3.Zero, u = Vector3.Zero, v = Vector3.Zero;
                n[axis] = half[axis] * side;
                u[(axis + 1) % 3] = half[(axis + 1) % 3];
                v[(axis + 2) % 3] = half[(axis + 2) % 3];
                Triangle(centre + n - u - v, centre + n + u - v, centre + n + u + v, centre, color);
                Triangle(centre + n - u - v, centre + n + u + v, centre + n - u + v, centre, color);
            }
            return this;
        }

        // Turned to face away from the centre, whatever the order of the points.
        private void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 centre, Color color)
        {
            var n = (c - a).Cross(b - a).Normalized();
            if (n.Dot((a + b + c) / 3 - centre) < 0) { (b, c) = (c, b); n = -n; }
            _points.AddRange([a, b, c]);
            _normals.AddRange([n, n, n]);
            _colors.AddRange([color, color, color]);
        }

        public ArrayMesh Build()
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
            arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
            arrays[(int)Mesh.ArrayType.Color] = _colors.ToArray();
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            return mesh;
        }
    }
}
