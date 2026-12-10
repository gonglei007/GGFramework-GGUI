using UnityEngine;
using UnityEngine.UI;

// Procedural artwork for the sample's telemetry cards.
public sealed class UguiDemoChart : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var bounds = rectTransform.rect;
        var center = bounds.center;
        var radius = Mathf.Min(bounds.width, bounds.height) * .46f;
        if (radius <= 0) return;

        for (int band = 1; band <= 3; band++)
        {
            float ring = radius * band / 3;
            for (int sector = 0; sector < 48; sector++)
            {
                float start = sector * Mathf.PI / 24;
                float end = (sector + 1) * Mathf.PI / 24;
                Line(mesh, center + Direction(start) * ring, center + Direction(end) * ring,
                    band == 3 ? 2 : 1, color);
            }
        }

        var dim = (Color32)new Color(color.r, color.g, color.b, .33f);
        Line(mesh, center - Vector2.right * radius, center + Vector2.right * radius, 1, dim);
        Line(mesh, center - Vector2.up * radius, center + Vector2.up * radius, 1, dim);
        Line(mesh, center, center + Direction(.85f) * radius, 3, color);
        Line(mesh, center, center + Direction(3.65f) * radius * .66f, 2, color);
    }

    private static Vector2 Direction(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

    private static void Line(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color32 tint)
    {
        var direction = (to - from).normalized;
        var edge = new Vector2(-direction.y, direction.x) * width * .5f;
        int index = mesh.currentVertCount;
        mesh.AddVert(from - edge, tint, Vector2.zero);
        mesh.AddVert(from + edge, tint, Vector2.zero);
        mesh.AddVert(to + edge, tint, Vector2.zero);
        mesh.AddVert(to - edge, tint, Vector2.zero);
        mesh.AddTriangle(index, index + 1, index + 2);
        mesh.AddTriangle(index, index + 2, index + 3);
    }
}
