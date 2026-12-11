using UnityEngine;
using UnityEngine.UI;

/// <summary>Small vector icons used by the world-space cafe menus.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class CafeMenuIconGraphic : MaskableGraphic
{
    public enum IconKind { Play, Pause, Gear, Exit, Home, Back, Light, Finish, Horizon, Sun, Texture, Shade, Sound, Music }
    public IconKind icon;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Vector2 center = rectTransform.rect.center;
        float u = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height);
        switch (icon)
        {
            case IconKind.Play:
                AddTriangle(vh, center + new Vector2(-0.19f, -0.29f) * u,
                    center + new Vector2(0.30f, 0f) * u, center + new Vector2(-0.19f, 0.29f) * u);
                break;
            case IconKind.Pause:
                AddRect(vh, center + new Vector2(-0.12f, 0f) * u, new Vector2(0.13f, 0.58f) * u);
                AddRect(vh, center + new Vector2(0.12f, 0f) * u, new Vector2(0.13f, 0.58f) * u);
                break;
            case IconKind.Gear:
                AddRing(vh, center, 0.24f * u, 0.13f * u, 20);
                AddCircle(vh, center, 0.095f * u, 16);
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * 45f;
                    Vector2 direction = Direction(angle);
                    AddRect(vh, center + direction * (0.32f * u), new Vector2(0.13f, 0.12f) * u, angle);
                }
                break;
            case IconKind.Exit:
                AddRect(vh, center, new Vector2(0.14f, 0.68f) * u, 45f);
                AddRect(vh, center, new Vector2(0.14f, 0.68f) * u, -45f);
                break;
            case IconKind.Home:
                AddTriangle(vh, center + new Vector2(-0.33f, 0.02f) * u,
                    center + new Vector2(0f, 0.34f) * u, center + new Vector2(0.33f, 0.02f) * u);
                AddRect(vh, center + new Vector2(0f, -0.20f) * u, new Vector2(0.43f, 0.36f) * u);
                AddRect(vh, center + new Vector2(0f, -0.20f) * u, new Vector2(0.11f, 0.24f) * u, 0f);
                break;
            case IconKind.Back:
                AddRect(vh, center + new Vector2(0.08f, 0f) * u, new Vector2(0.47f, 0.13f) * u);
                AddTriangle(vh, center + new Vector2(-0.34f, 0f) * u,
                    center + new Vector2(-0.02f, 0.30f) * u, center + new Vector2(-0.02f, -0.30f) * u);
                break;
            case IconKind.Light:
                AddCircle(vh, center + new Vector2(0f, 0.09f) * u, 0.21f * u, 20);
                AddRect(vh, center + new Vector2(0f, -0.20f) * u, new Vector2(0.21f, 0.09f) * u);
                AddRect(vh, center + new Vector2(0f, -0.31f) * u, new Vector2(0.15f, 0.06f) * u);
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * 45f;
                    AddLine(vh, center + Direction(angle) * (0.27f * u), center + Direction(angle) * (0.37f * u), 0.045f * u);
                }
                break;
            case IconKind.Finish:
                AddRect(vh, center + new Vector2(0f, -0.24f) * u, new Vector2(0.58f, 0.12f) * u);
                AddRect(vh, center + new Vector2(0f, -0.03f) * u, new Vector2(0.58f, 0.12f) * u);
                AddRect(vh, center + new Vector2(0f, 0.18f) * u, new Vector2(0.58f, 0.12f) * u);
                AddCircle(vh, center + new Vector2(-0.22f, -0.24f) * u, 0.035f * u, 10);
                AddCircle(vh, center + new Vector2(0.22f, -0.03f) * u, 0.035f * u, 10);
                AddCircle(vh, center + new Vector2(-0.22f, 0.18f) * u, 0.035f * u, 10);
                break;
            case IconKind.Horizon:
                AddCircle(vh, center + new Vector2(0f, 0.13f) * u, 0.17f * u, 20);
                AddLine(vh, center + new Vector2(-0.35f, -0.04f) * u, center + new Vector2(0.35f, -0.04f) * u, 0.07f * u);
                AddLine(vh, center + new Vector2(-0.28f, -0.20f) * u, center + new Vector2(0.28f, -0.20f) * u, 0.05f * u);
                AddLine(vh, center + new Vector2(-0.18f, -0.32f) * u, center + new Vector2(0.18f, -0.32f) * u, 0.04f * u);
                break;
            case IconKind.Sun:
                AddCircle(vh, center, 0.18f * u, 20);
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * 45f;
                    AddLine(vh, center + Direction(angle) * (0.26f * u), center + Direction(angle) * (0.37f * u), 0.045f * u);
                }
                break;
            case IconKind.Texture:
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                        AddCircle(vh, center + new Vector2(x, y) * (0.19f * u), 0.055f * u, 12);
                break;
            case IconKind.Shade:
                AddTriangle(vh, center + new Vector2(-0.37f, 0.02f) * u,
                    center + new Vector2(0f, 0.29f) * u, center + new Vector2(0.37f, 0.02f) * u);
                AddLine(vh, center + new Vector2(-0.35f, -0.02f) * u, center + new Vector2(0.35f, -0.02f) * u, 0.06f * u);
                AddRect(vh, center + new Vector2(-0.22f, -0.19f) * u, new Vector2(0.07f, 0.30f) * u);
                AddRect(vh, center + new Vector2(0.22f, -0.19f) * u, new Vector2(0.07f, 0.30f) * u);
                break;
            case IconKind.Sound:
                AddRect(vh, center + new Vector2(-0.22f, 0f) * u, new Vector2(0.15f, 0.25f) * u);
                AddTriangle(vh, center + new Vector2(-0.13f, -0.21f) * u,
                    center + new Vector2(0.17f, -0.37f) * u, center + new Vector2(0.17f, 0.37f) * u);
                AddLine(vh, center + new Vector2(0.18f, 0.20f) * u, center + new Vector2(0.31f, 0.08f) * u, 0.045f * u);
                AddLine(vh, center + new Vector2(0.31f, 0.08f) * u, center + new Vector2(0.31f, -0.08f) * u, 0.045f * u);
                AddLine(vh, center + new Vector2(0.31f, -0.08f) * u, center + new Vector2(0.18f, -0.20f) * u, 0.045f * u);
                break;
            case IconKind.Music:
                AddRect(vh, center + new Vector2(0.13f, 0.12f) * u, new Vector2(0.07f, 0.46f) * u, -12f);
                AddLine(vh, center + new Vector2(0.13f, 0.35f) * u, center + new Vector2(0.31f, 0.40f) * u, 0.06f * u);
                AddCircle(vh, center + new Vector2(-0.02f, -0.20f) * u, 0.10f * u, 16);
                AddCircle(vh, center + new Vector2(0.24f, -0.16f) * u, 0.10f * u, 16);
                break;
        }
    }

    private static Vector2 Direction(float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
    }

    private void AddRect(VertexHelper vh, Vector2 center, Vector2 size, float angle = 0f)
    {
        Vector2 axisX = Direction(angle) * (size.x * 0.5f);
        Vector2 axisY = Direction(angle + 90f) * (size.y * 0.5f);
        AddQuad(vh, center - axisX - axisY, center + axisX - axisY, center + axisX + axisY, center - axisX + axisY);
    }

    private void AddLine(VertexHelper vh, Vector2 start, Vector2 end, float thickness)
    {
        Vector2 direction = end - start;
        AddRect(vh, (start + end) * 0.5f, new Vector2(thickness, direction.magnitude), Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + 90f);
    }

    private void AddCircle(VertexHelper vh, Vector2 center, float radius, int segments)
    {
        for (int i = 0; i < segments; i++)
        {
            float first = i * Mathf.PI * 2f / segments;
            float second = (i + 1) * Mathf.PI * 2f / segments;
            AddTriangle(vh, center,
                center + new Vector2(Mathf.Cos(first), Mathf.Sin(first)) * radius,
                center + new Vector2(Mathf.Cos(second), Mathf.Sin(second)) * radius);
        }
    }

    private void AddRing(VertexHelper vh, Vector2 center, float outerRadius, float innerRadius, int segments)
    {
        for (int i = 0; i < segments; i++)
        {
            float first = i * Mathf.PI * 2f / segments;
            float second = (i + 1) * Mathf.PI * 2f / segments;
            Vector2 a = center + new Vector2(Mathf.Cos(first), Mathf.Sin(first)) * outerRadius;
            Vector2 b = center + new Vector2(Mathf.Cos(second), Mathf.Sin(second)) * outerRadius;
            Vector2 c = center + new Vector2(Mathf.Cos(second), Mathf.Sin(second)) * innerRadius;
            Vector2 d = center + new Vector2(Mathf.Cos(first), Mathf.Sin(first)) * innerRadius;
            AddQuad(vh, a, b, c, d);
        }
    }

    private void AddTriangle(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c)
    {
        int first = vh.currentVertCount;
        vh.AddVert(a, color, Vector2.zero);
        vh.AddVert(b, color, Vector2.zero);
        vh.AddVert(c, color, Vector2.zero);
        vh.AddTriangle(first, first + 1, first + 2);
    }

    private void AddQuad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        int first = vh.currentVertCount;
        vh.AddVert(a, color, Vector2.zero);
        vh.AddVert(b, color, Vector2.zero);
        vh.AddVert(c, color, Vector2.zero);
        vh.AddVert(d, color, Vector2.zero);
        vh.AddTriangle(first, first + 1, first + 2);
        vh.AddTriangle(first, first + 2, first + 3);
    }
}
