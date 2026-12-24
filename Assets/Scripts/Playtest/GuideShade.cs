using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 화면을 덮는 어둠에 둥근 네모 구멍을 뚫는다. 구멍 안은 진짜 게임 화면이 그대로 보인다. (안내 화면 PlaytestGuideView가 쓴다)
// 구멍끼리는 겹치지 않아야 한다.
public class GuideShade : MaskableGraphic
{
    private const int CornerSteps = 8;

    private readonly List<Rect> holes = new List<Rect>();
    private float radius;

    public void SetHoles(IReadOnlyList<Rect> next, float cornerRadius)
    {
        bool same = next.Count == holes.Count && Mathf.Approximately(radius, cornerRadius);
        for (int i = 0; same && i < holes.Count; i++)
            same = holes[i] == next[i];
        if (same)
            return;
        holes.Clear();
        holes.AddRange(next);
        radius = cornerRadius;
        SetVerticesDirty();
    }

    // 구멍의 변을 따라 화면을 바둑판으로 나누고, 구멍이 아닌 칸만 칠한다. 그다음 구멍의 네 모서리를 둥글게 메운다.
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect all = rectTransform.rect;
        var xs = new List<float> { all.xMin, all.xMax };
        var ys = new List<float> { all.yMin, all.yMax };
        foreach (Rect hole in holes)
        {
            xs.Add(Mathf.Clamp(hole.xMin, all.xMin, all.xMax));
            xs.Add(Mathf.Clamp(hole.xMax, all.xMin, all.xMax));
            ys.Add(Mathf.Clamp(hole.yMin, all.yMin, all.yMax));
            ys.Add(Mathf.Clamp(hole.yMax, all.yMin, all.yMax));
        }
        xs.Sort();
        ys.Sort();
        for (int x = 0; x + 1 < xs.Count; x++)
            for (int y = 0; y + 1 < ys.Count; y++)
            {
                Rect cell = Rect.MinMaxRect(xs[x], ys[y], xs[x + 1], ys[y + 1]);
                if (cell.width > 0f && cell.height > 0f && !holes.Exists(hole => hole.Contains(cell.center)))
                    AddShape(mesh, new Vector2(cell.xMin, cell.yMin), new Vector2(cell.xMin, cell.yMax), new Vector2(cell.xMax, cell.yMax), new Vector2(cell.xMax, cell.yMin));
            }
        foreach (Rect hole in holes)
        {
            AddCorner(mesh, new Vector2(hole.xMin, hole.yMin), 1f, 1f);
            AddCorner(mesh, new Vector2(hole.xMin, hole.yMax), 1f, -1f);
            AddCorner(mesh, new Vector2(hole.xMax, hole.yMin), -1f, 1f);
            AddCorner(mesh, new Vector2(hole.xMax, hole.yMax), -1f, -1f);
        }
    }

    // 모서리 점과 둥근 호 사이를 메운다. right, up: 구멍 안쪽을 가리키는 방향
    private void AddCorner(VertexHelper mesh, Vector2 corner, float right, float up)
    {
        var points = new Vector2[CornerSteps + 2];
        points[0] = corner;
        for (int i = 0; i <= CornerSteps; i++)
        {
            float angle = Mathf.PI / 2f * i / CornerSteps;
            points[i + 1] = corner + new Vector2(right * radius * (1f - Mathf.Cos(angle)), up * radius * (1f - Mathf.Sin(angle)));
        }
        AddShape(mesh, points);
    }

    // 첫 점에서 부채꼴로 채운다
    private void AddShape(VertexHelper mesh, params Vector2[] points)
    {
        int first = mesh.currentVertCount;
        foreach (Vector2 point in points)
            mesh.AddVert(point, color, Vector2.zero);
        for (int i = 1; i + 1 < points.Length; i++)
            mesh.AddTriangle(first, first + i, first + i + 1);
    }
}
