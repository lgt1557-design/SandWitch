using UnityEngine;
using UnityEngine.UI;

// 조리대가 주문서일 때 통 왼쪽 위의 키캡과, 지금 칠 통의 테두리. (사용자 결정 2026-12-28: 흰 키캡, 통의 4분의 1 크기)
// 테두리는 통 안쪽에만 그려서 옆 통과 재료를 가리지 않는다.
public class BinKeyCap
{
    private const float Rim = 4f;         // 키캡 둘레 (통의 글자 크기 120 기준)
    private const float Lip = 5f;         // 키캡 아래쪽의 두께
    private const float FrameWidth = 7f;

    private static readonly Color Ink = new Color(0.14f, 0.08f, 0.04f);
    private static readonly Color White = new Color(1f, 0.99f, 0.96f);
    private static readonly Color Dim = new Color(0.8f, 0.77f, 0.7f);
    private static readonly Color Dark = new Color(0.29f, 0.26f, 0.23f);
    private static readonly Color DarkText = new Color(0.68f, 0.63f, 0.56f);
    private static readonly Color WrongText = new Color(0.83f, 0.1f, 0.04f);

    private readonly GameObject frame;
    private readonly GameObject cap;
    private readonly Image face;
    private readonly Text letter;

    public BinKeyCap(RectTransform parent, float width, string label, float labelScale, Sprite sprite, Font font, Color frameColor)
    {
        frame = new GameObject("Frame", typeof(RectTransform));
        frame.transform.SetParent(parent, false);
        float edge = (width - FrameWidth) / 2f;
        for (int side = -1; side <= 1; side += 2)
        {
            TempUi.CreateImage(frame.transform, "Edge", new Vector2(side * edge, 0f), new Vector2(FrameWidth, width), frameColor);
            TempUi.CreateImage(frame.transform, "Edge", new Vector2(0f, side * edge), new Vector2(width, FrameWidth), frameColor);
        }

        float size = width / 2f;   // 가로세로가 통의 절반이면 넓이는 4분의 1
        Image rim = UiArt.NewPicture(parent, "KeyCap", new Vector2(-size / 2f, size / 2f), Vector2.one * size, sprite);
        rim.type = Image.Type.Sliced;
        rim.color = Ink;
        cap = rim.gameObject;
        face = UiArt.NewPicture(cap.transform, "Face", new Vector2(0f, Lip / 2f), new Vector2(size - Rim * 2f, size - Rim * 2f - Lip), sprite);
        face.type = Image.Type.Sliced;
        letter = TempUi.CreateText(face.transform, "Letter", Vector2.zero, Vector2.one * size, Mathf.RoundToInt(44 * Mathf.Min(labelScale, 1.3f)), TextAnchor.MiddleCenter);
        letter.text = label;
        letter.alignByGeometry = true;
        letter.horizontalOverflow = HorizontalWrapMode.Overflow;
        if (font != null)
            letter.font = font;
        Show(BinLight.None);
    }

    public void Show(BinLight light)
    {
        frame.SetActive(light == BinLight.Now);
        cap.SetActive(light != BinLight.None);
        face.color = light switch
        {
            BinLight.Now or BinLight.Wrong => White,
            BinLight.Off => Dark,
            _ => Dim
        };
        letter.color = light == BinLight.Wrong ? WrongText : light == BinLight.Off ? DarkText : Ink;
    }
}
