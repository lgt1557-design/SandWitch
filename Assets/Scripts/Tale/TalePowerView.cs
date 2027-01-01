using UnityEngine;
using UnityEngine.UI;

// 모래의 힘을 그리는 화면: 눈이 번쩍일 때의 붉은 빛, 아래에서 차오르는 화염, 재만 남은 가게의 잿빛. 대화창(TaleView) 바로 뒤에 있다. 보여 주기만 하고 TaleStage를 읽는다.
// 그림 파일 없이 코드로 그린다. 화염은 물결치는 불꽃 세 겹이고, 한 겹이 불꽃의 끝(움직이는 그림)과 그 아래를 채운 색으로 되어 있다.
[RequireComponent(typeof(RectTransform))]
public class TalePowerView : MonoBehaviour
{
    [SerializeField] private TaleStage stage;

    [Header("번쩍임 (꼬리표 glow)")]
    [SerializeField] private Color flashColor = new Color(0.8f, 0.03f, 0.02f, 0.55f);   // TODO(임시)

    [Header("화염 (꼬리표 fire). 뒤에서 앞으로")]
    [SerializeField] private Color[] flameColors = { new Color(0.78f, 0.16f, 0.07f), new Color(0.95f, 0.45f, 0.1f), new Color(1f, 0.8f, 0.3f) };   // TODO(임시)
    [Tooltip("불꽃의 끝이 화면에서 차지하는 높이(픽셀)")]
    [SerializeField, Min(1f)] private float tongueHeight = 420f;      // TODO(임시)
    [Tooltip("뒤의 겹이 앞의 겹보다 올라온 높이(픽셀)")]
    [SerializeField, Min(0f)] private float layerGap = 130f;          // TODO(임시)
    [Tooltip("불꽃이 옆으로 흐르는 빠르기 (1초에 그림 몇 장)")]
    [SerializeField] private float flowSpeed = 0.22f;                 // TODO(임시)
    [Tooltip("불꽃이 1초에 널름거리는 횟수와 그 폭")]
    [SerializeField, Min(0f)] private float licksPerSecond = 2.4f;    // TODO(임시)
    [SerializeField, Range(0f, 0.5f)] private float lickSize = 0.16f; // TODO(임시)

    [Header("재 (꼬리표 ash)")]
    [Tooltip("재만 남은 가게의 모형이 없을 때 가게를 덮는 잿빛. 모형이 있으면 쓰지 않는다")]
    [SerializeField] private Color ashColor = new Color(0.16f, 0.15f, 0.15f, 0.72f);   // TODO(임시)

    private const float FlashFade = 4f;     // 번쩍인 빛이 사라지는 빠르기
    private const int SpotSize = 64, FlameWidth = 256, FlameHeight = 128, Tongues = 5;

    private static Sprite softSpot;

    private Image ash, flash;
    private RectTransform flames;
    private RectTransform[] layers;
    private RawImage[] tips;
    private Texture2D flameShape;

    // 줄이 나온 지 seconds초에 번쩍임이 남은 정도(1~0)
    public static float FlashAt(float seconds) => Mathf.Exp(-FlashFade * Mathf.Max(0f, seconds));

    // 가운데가 밝고 가장자리로 스러지는 하얀 점
    public static Sprite SoftSpot
    {
        get
        {
            if (softSpot != null)
                return softSpot;
            var shape = new Texture2D(SpotSize, SpotSize, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < SpotSize; y++)
                for (int x = 0; x < SpotSize; x++)
                {
                    float far = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Vector2.one * SpotSize / 2f) / (SpotSize / 2f);
                    float light = Mathf.Clamp01(1f - far);
                    shape.SetPixel(x, y, new Color(1f, 1f, 1f, light * light));
                }
            shape.Apply();
            return softSpot = Sprite.Create(shape, new Rect(0, 0, SpotSize, SpotSize), new Vector2(0.5f, 0.5f));
        }
    }

    private void Awake()
    {
        ash = NewSheet(transform, "Ash");
        flash = NewSheet(transform, "Flash");
        flames = (RectTransform)new GameObject("Flames", typeof(RectTransform)).transform;
        flames.SetParent(transform, false);
        Fill(flames);

        flameShape = NewFlameShape();
        layers = new RectTransform[flameColors.Length];
        tips = new RawImage[flameColors.Length];
        for (int i = 0; i < layers.Length; i++)
        {
            Image body = TempUi.CreateImage(flames, $"Flame_{i}", Vector2.zero, Vector2.zero, flameColors[i]);
            layers[i] = body.rectTransform;
            layers[i].anchorMin = new Vector2(0f, 0f);
            layers[i].anchorMax = new Vector2(1f, 0f);
            layers[i].pivot = new Vector2(0.5f, 1f);   // 채운 색의 윗변을 자리로 삼는다

            tips[i] = new GameObject("Tips", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            tips[i].texture = flameShape;
            tips[i].color = flameColors[i];
            tips[i].raycastTarget = false;
            RectTransform tip = tips[i].rectTransform;
            tip.SetParent(layers[i], false);
            tip.anchorMin = new Vector2(0f, 1f);
            tip.anchorMax = Vector2.one;
            tip.pivot = new Vector2(0.5f, 0f);
            tip.sizeDelta = new Vector2(0f, tongueHeight);
            tip.anchoredPosition = Vector2.down;   // 채운 색과의 사이에 금이 보이지 않게 1픽셀 겹친다
        }
    }

    private void OnDestroy() => Destroy(flameShape);

    private void LateUpdate()
    {
        ash.enabled = stage.IsAsh && !stage.HasAshShop;
        ash.color = ashColor;

        float light = stage.Line != null && stage.Line.Glows ? FlashAt(stage.LineSeconds) : 0f;
        flash.enabled = light > 0.01f;
        flash.color = new Color(flashColor.r, flashColor.g, flashColor.b, flashColor.a * light);

        flames.gameObject.SetActive(stage.Flames > 0f);
        if (stage.Flames <= 0f)
            return;
        float screen = flames.rect.height;
        // 0이면 가장 높은 뒤 겹의 불꽃 끝까지 화면 아래에 숨고, 1이면 맨 앞 겹의 채운 색이 화면을 다 덮는다
        float hidden = -tongueHeight * (1f + lickSize) - layerGap * (layers.Length - 1);
        float front = Mathf.Lerp(hidden, screen + 2f, stage.Flames);
        for (int i = 0; i < layers.Length; i++)
        {
            layers[i].sizeDelta = new Vector2(0f, screen * 2f);
            layers[i].anchoredPosition = new Vector2(0f, front + layerGap * (layers.Length - 1 - i));
            float side = i % 2 == 0 ? 1f : -1f;
            tips[i].uvRect = new Rect(i * 0.37f + Time.time * flowSpeed * side, 0f, 1.6f, 1f);
            tips[i].rectTransform.localScale = new Vector3(1f, 1f + lickSize * Mathf.Sin(Time.time * licksPerSecond * Mathf.PI * 2f + i * 2.1f), 1f);
        }
    }

    // 옆으로 이어지는 불꽃의 끝. 높이가 다른 뾰족한 혀가 늘어서고, 가장자리는 조금 어둡다
    private static Texture2D NewFlameShape()
    {
        var shape = new Texture2D(FlameWidth, FlameHeight, TextureFormat.RGBA32, false) { wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp };
        float[] heights = { 0.95f, 0.6f, 0.8f, 0.5f, 0.72f };
        for (int x = 0; x < FlameWidth; x++)
        {
            float along = (float)x / FlameWidth * Tongues;
            int tongue = (int)along;
            float near = 1f - Mathf.Abs((along - tongue) * 2f - 1f);       // 혀의 가운데에서 1, 사이에서 0
            float top = heights[tongue] * near * near * (3f - 2f * near) * 0.94f + 0.03f;
            for (int y = 0; y < FlameHeight; y++)
            {
                float inside = top - (y + 0.5f) / FlameHeight;
                float shade = inside < 0.05f ? 0.72f : 1f;
                shape.SetPixel(x, y, new Color(shade, shade, shade, Mathf.Clamp01(inside * FlameHeight * 0.5f + 0.5f)));
            }
        }
        shape.Apply();
        return shape;
    }

    private static Image NewSheet(Transform parent, string sheetName)
    {
        Image sheet = TempUi.CreateImage(parent, sheetName, Vector2.zero, Vector2.zero, Color.clear);
        Fill(sheet.rectTransform);
        sheet.enabled = false;
        return sheet;
    }

    private static void Fill(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
