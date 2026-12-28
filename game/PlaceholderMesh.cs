using System.Collections.Generic;
using Godot;

namespace Spiritseers.Game;

/// <summary>Simple shapes standing in for the real models.</summary>
public static class PlaceholderMesh
{
    /// <summary>White body, so the instance colour shows the tribe.</summary>
    public static ArrayMesh Person()
    {
        var points = new List<Vector3>();
        var normals = new List<Vector3>();
        var colors = new List<Color>();
        AddCone(0f, 0.42f, 1.3f, 0.2f, Colors.White);
        AddCone(1.25f, 0.24f, 1.8f, 0.16f, new Color(0.95f, 0.8f, 0.7f));

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = normals.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = colors.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;

        void AddCone(float bottom, float bottomRadius, float top, float topRadius, Color color)
        {
            const int Sides = 6;
            var centre = new Vector3(0, (bottom + top) / 2, 0);
            for (int i = 0; i < Sides; i++)
            {
                AddTriangle(Rim(i, bottomRadius, bottom), Rim(i + 1, bottomRadius, bottom), Rim(i + 1, topRadius, top), centre, color);
                AddTriangle(Rim(i, bottomRadius, bottom), Rim(i + 1, topRadius, top), Rim(i, topRadius, top), centre, color);
                AddTriangle(Rim(i, topRadius, top), Rim(i + 1, topRadius, top), new Vector3(0, top, 0), centre, color);
            }

            static Vector3 Rim(int i, float radius, float y) =>
                new(Mathf.Cos(Mathf.Tau * i / Sides) * radius, y, Mathf.Sin(Mathf.Tau * i / Sides) * radius);
        }

        // Turned to face away from the centre, whatever the order of the points.
        void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Vector3 centre, Color color)
        {
            var n = (c - a).Cross(b - a).Normalized();
            if (n.Dot((a + b + c) / 3 - centre) < 0) { (b, c) = (c, b); n = -n; }
            points.AddRange([a, b, c]);
            normals.AddRange([n, n, n]);
            colors.AddRange([color, color, color]);
        }
    }
}
