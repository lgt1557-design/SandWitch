using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 화면에 둥근 선, 화살표, 안이 칠해진 모양을 그리는 도구. 조리대의 그림(CounterPictureView)과 주문서의 작은 그림(TicketView)이 함께 쓴다.
// 점은 모두 부모의 한가운데가 (0, 0)인 자리다.
public static class PathArt
{
    private static Sprite round;
    private static Sprite arrow;

    // 양 끝이 동그란 막대의 재료: 동그라미를 가운데에서 늘린다
    private static Sprite Round
    {
        get
        {
            if (round != null)
                return round;
            Texture2D circle = TempUi.Circle.texture;
            float half = circle.width / 2f;
            return round = Sprite.Create(circle, new Rect(0, 0, circle.width, circle.height), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect, Vector4.one * half);
        }
    }

    // 오른쪽을 가리키는 흰 세모. 색은 Image가 입힌다.
    public static Sprite Arrow
    {
        get
        {
            if (arrow != null)
                return arrow;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // 세로 가운데에서 멀수록 짧다. 가장자리 한 점은 부드럽게.
                    float tip = (size - 2) * (1f - Mathf.Abs(y + 0.5f - size / 2f) / (size / 2f));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(tip - x)));
                }
            tex.SetPixels32(pixels);
            tex.Apply();
            return arrow = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }

    // 앞에서부터 count개의 점을 잇는 선
    public static void Line(Transform parent, IReadOnlyList<Vector2> points, int count, float width, Color color)
    {
        for (int i = 1; i < count; i++)
            Segment(parent, points[i - 1], points[i], width, color);
    }

    // 두 점을 잇는 막대. from 쪽 끝이 붙박이라, 너비(sizeDelta.x)를 늘리면 to 쪽으로 자란다.
    public static Image Segment(Transform parent, Vector2 from, Vector2 to, float width, Color color)
    {
        Vector2 way = to - from;
        Image image = UiArt.NewPicture(parent, "Segment", Vector2.zero, new Vector2(way.magnitude + width, width), Round);
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = Round.rect.width / width;   // 둥근 끝이 막대의 너비에 딱 맞게
        image.color = color;
        RectTransform rect = image.rectTransform;
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = from - way.normalized * (width / 2f);
        rect.localRotation = Along(way);
        return image;
    }

    // 오른쪽을 보는 그림을 way 쪽으로 돌린다
    public static Quaternion Along(Vector2 way) => Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);

    public static Image Dot(Transform parent, Vector2 at, float size, Color color)
    {
        Image dot = UiArt.NewPicture(parent, "Dot", at, Vector2.one * size, TempUi.Circle);
        dot.color = color;
        return dot;
    }

    // 점들을 차례로 이은 테두리의 안쪽을 칠한다
    public static PathFill Fill(Transform parent, IReadOnlyList<Vector2> points, Color color)
    {
        var fill = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<PathFill>();
        fill.transform.SetParent(parent, false);
        fill.raycastTarget = false;
        fill.color = color;
        fill.SetPoints(points);
        return fill;
    }
}
