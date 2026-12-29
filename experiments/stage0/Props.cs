using System.Collections.Generic;
using Godot;

namespace Stage0;

/// <summary>Placeholder meshes and the instanced sets that draw them.</summary>
public static class Props
{
    private sealed class Builder
    {
        private readonly List<Vector3> _v = [], _n = [];
        private readonly List<Color> _c = [];

        // Winding does not matter: triangles are flipped to face away from the given centre.
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 centre, Color color)
        {
            var n = (c - a).Cross(b - a).Normalized();
            if (n.Dot((a + b + c) / 3 - centre) < 0) { (b, c) = (c, b); n = -n; }
            _v.AddRange([a, b, c]); _n.AddRange([n, n, n]); _c.AddRange([color, color, color]);
        }

        public void Cone(float y0, float r0, float y1, float r1, int sides, Color color)
        {
            var centre = new Vector3(0, (y0 + y1) / 2, 0);
            for (int i = 0; i < sides; i++)
            {
                Vector3 P(int k, float r, float y) =>
                    new(Mathf.Cos(Mathf.Tau * k / sides) * r, y, Mathf.Sin(Mathf.Tau * k / sides) * r);
                Tri(P(i, r0, y0), P(i + 1, r0, y0), P(i + 1, r1, y1), centre, color);
                if (r1 > 0) Tri(P(i, r0, y0), P(i + 1, r1, y1), P(i, r1, y1), centre, color);
            }
        }

        public ArrayMesh Build()
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = _v.ToArray();
            arrays[(int)Mesh.ArrayType.Normal] = _n.ToArray();
            arrays[(int)Mesh.ArrayType.Color] = _c.ToArray();
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            return mesh;
        }
    }

    public static ArrayMesh Tree()
    {
        var b = new Builder();
        b.Cone(-0.5f, 0.3f, 1.4f, 0.2f, 5, new Color(0.30f, 0.20f, 0.12f));
        b.Cone(1.1f, 1.7f, 3.6f, 0.5f, 7, new Color(0.10f, 0.27f, 0.11f));
        b.Cone(2.9f, 1.2f, 5.6f, 0f, 7, new Color(0.14f, 0.34f, 0.13f));
        return b.Build();
    }

    public static ArrayMesh Hut()
    {
        var b = new Builder();
        b.Cone(-1f, 2.3f, 2.1f, 2.2f, 9, new Color(0.62f, 0.45f, 0.28f));
        b.Cone(1.8f, 3.1f, 5.2f, 0f, 9, new Color(0.72f, 0.58f, 0.27f));
        return b.Build();
    }

    public static ArrayMesh Obelisk()
    {
        var b = new Builder();
        b.Cone(-1f, 3.4f, 0.5f, 3.0f, 6, new Color(0.45f, 0.45f, 0.50f));
        b.Cone(0.5f, 3.0f, 0.7f, 0f, 6, new Color(0.45f, 0.45f, 0.50f));
        b.Cone(0.5f, 1.2f, 8f, 0.7f, 4, new Color(0.40f, 0.42f, 0.55f));
        b.Cone(8f, 0.7f, 9.4f, 0f, 4, new Color(0.35f, 0.85f, 0.95f));
        return b.Build();
    }

    /// <summary>White body, so the instance colour shows the tribe.</summary>
    public static ArrayMesh Person()
    {
        var b = new Builder();
        b.Cone(0f, 0.42f, 1.3f, 0.2f, 6, Colors.White);
        b.Cone(1.25f, 0.24f, 1.8f, 0.16f, 6, new Color(0.95f, 0.8f, 0.7f));
        return b.Build();
    }

    public static ArrayMesh Marker()
    {
        var b = new Builder();
        b.Cone(0.2f, 0f, 2.2f, 0.7f, 4, new Color(1f, 0.85f, 0.2f));
        return b.Build();
    }

    /// <summary>Measuring dot, centred on its origin.</summary>
    public static ArrayMesh Dot()
    {
        var b = new Builder();
        b.Cone(-1f, 0f, 0f, 1f, 8, new Color(1f, 0f, 1f));
        b.Cone(0f, 1f, 1f, 0f, 8, new Color(1f, 0f, 1f));
        return b.Build();
    }

    public static MultiMeshInstance3D Instances(Mesh mesh, IReadOnlyList<Transform3D> places, bool glow = false)
    {
        var multi = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = mesh,
            InstanceCount = places.Count,
        };
        for (int i = 0; i < places.Count; i++) multi.SetInstanceTransform(i, places[i]);
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/props.gdshader") };
        material.SetShaderParameter("glow", glow);
        return new MultiMeshInstance3D
        {
            Multimesh = multi,
            MaterialOverride = material,
            CustomAabb = Main.WholePlanet,
        };
    }
}
