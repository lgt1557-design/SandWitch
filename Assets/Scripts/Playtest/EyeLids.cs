using UnityEngine;
using UnityEngine.UI;

// 주인공의 눈꺼풀: 화면 위아래에서 둥글게 덮는 검은 그림. 얼마나 떴는지만 받아서 그린다. (첫 장면, WitchTalkView)
[RequireComponent(typeof(CanvasRenderer))]
public class EyeLids : MaskableGraphic
{
    private const int Steps = 32;
    private const float Curve = 0.55f;   // 눈꼬리 쪽이 가운데보다 얼마나 더 덮이나
    private const float Blur = 0.12f;    // 가장자리가 흐려지는 폭 (화면 높이의 비율)

    private float open = 1f;   // 0이면 감았고 1이면 다 떴다

    public float Open
    {
        set
        {
            open = value;
            enabled = open < 1f;
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect area = rectTransform.rect;
        Color32 solid = color, clear = new Color(color.r, color.g, color.b, 0f);
        foreach (float side in new[] { 1f, -1f })
            for (int i = 0; i <= Steps; i++)
            {
                float across = i / (float)Steps * 2f - 1f;
                // 다 뜨면 가장자리까지 화면 밖으로 나간다
                float gap = open * (1f + Curve) * 0.5f - Curve * 0.5f * across * across * Mathf.Min(1f, open * 4f);
                float x = area.center.x + across * area.width / 2f;
                int first = mesh.currentVertCount;
                mesh.AddVert(new Vector3(x, Y(0.5f + Curve + Blur)), solid, Vector2.zero);
                mesh.AddVert(new Vector3(x, Y(gap + Blur * Mathf.Min(1f, open * 4f))), solid, Vector2.zero);
                mesh.AddVert(new Vector3(x, Y(gap)), clear, Vector2.zero);
                if (i == 0)
                    continue;
                for (int row = 0; row < 2; row++)
                {
                    mesh.AddTriangle(first - 3 + row, first + row, first + 1 + row);
                    mesh.AddTriangle(first - 3 + row, first + 1 + row, first - 2 + row);
                }

                float Y(float fromMiddle) => area.center.y + side * fromMiddle * area.height;
            }
    }
}
