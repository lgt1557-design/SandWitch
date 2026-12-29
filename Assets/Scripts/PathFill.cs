using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// 점들을 이은 테두리의 안쪽을 칠하는 그림 (PathArt.Fill). 점의 높이마다 가로로 잘라서, 자른 띠마다 테두리 안에 드는 사다리꼴을 칠한다.
public class PathFill : MaskableGraphic
{
    private const float Thin = 0.5f;   // 이보다 얇은 띠는 건너뛴다

    private readonly List<Vector2> points = new List<Vector2>();

    public void SetPoints(IReadOnlyList<Vector2> path)
    {
        points.Clear();
        points.AddRange(path);
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        List<float> heights = points.Select(point => point.y).Distinct().OrderBy(y => y).ToList();
        for (int band = 1; band < heights.Count; band++)
        {
            float low = heights[band - 1], high = heights[band];
            if (high - low < Thin)
                continue;
            // 이 띠를 가로지르는 변들의 아래쪽 x와 위쪽 x. 왼쪽부터 둘씩 짝지으면 그 사이가 안쪽이다
            var sides = new List<Vector2>();
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 a = points[i], b = points[(i + 1) % points.Count];
                if (Mathf.Min(a.y, b.y) <= low && Mathf.Max(a.y, b.y) >= high)
                    sides.Add(new Vector2(XAt(a, b, low), XAt(a, b, high)));
            }
            sides.Sort((p, q) => (p.x + p.y).CompareTo(q.x + q.y));
            for (int i = 1; i < sides.Count; i += 2)
            {
                int first = mesh.currentVertCount;
                mesh.AddVert(new Vector3(sides[i - 1].x, low), color, Vector2.zero);
                mesh.AddVert(new Vector3(sides[i - 1].y, high), color, Vector2.zero);
                mesh.AddVert(new Vector3(sides[i].y, high), color, Vector2.zero);
                mesh.AddVert(new Vector3(sides[i].x, low), color, Vector2.zero);
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first, first + 2, first + 3);
            }
        }
    }

    private static float XAt(Vector2 a, Vector2 b, float y) => Mathf.Lerp(a.x, b.x, (y - a.y) / (b.y - a.y));
}
