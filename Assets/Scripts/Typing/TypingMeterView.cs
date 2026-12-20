using UnityEngine;
using UnityEngine.UI;

// 확인용: 화면 오른쪽 위에 최근 타수와 정확도를 띄운다. 측정기(TypingMeter)를 읽기만 한다.
// 측정기와 같은 오브젝트에 붙인다. 겹쳐 열린 씬의 측정기가 사라질 때 이 표시도 함께 사라져 하나만 보인다.
// TODO(임시): 회색 임시 글자. 자격증 시험·음악 단계 기준을 정하는 데 쓰고, 출시 전에 끄거나 디자인한다. (구현 중 결정 2026-12-20)
[RequireComponent(typeof(TypingMeter))]
public class TypingMeterView : MonoBehaviour
{
    [Tooltip("끄면 화면에 표시하지 않는다(측정은 계속한다)")]
    [SerializeField] private bool show = true;
    [Tooltip("켜면 밤 전투 중에도 보인다. 측정은 끄든 켜든 계속한다 (구현 중 결정 2026-12-20: 밤에는 숨김)")]
    [SerializeField] private bool showInBattle = false;
    [SerializeField] private int fontSize = 22;
    [SerializeField] private Color color = new Color(1f, 1f, 1f, 0.8f);
    [Tooltip("화면 오른쪽 위에서 떨어진 거리(픽셀)")]
    [SerializeField] private Vector2 margin = new Vector2(16f, 12f);

    private TypingMeter meter;
    private Text text;
    private GameObject canvasObject;

    private void Awake()
    {
        meter = GetComponent<TypingMeter>();
        Build();
    }

    private void Update()
    {
        bool visible = show && (showInBattle || !BattleController.AnyActive);
        canvasObject.SetActive(visible);
        if (!visible)
            return;
        string accuracy = meter.RecentPresses == 0 ? "-" : $"{meter.Accuracy * 100f:0}%";
        text.text = $"타수 {meter.KeysPerMinute:0}  정확도 {accuracy}";
    }

    private void Build()
    {
        canvasObject = new GameObject("TypingMeterCanvas", typeof(Canvas));
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;   // 다른 화면 위에

        text = TempUi.CreateText(canvasObject.transform, "Text", Vector2.zero, new Vector2(400f, 40f), fontSize, TextAnchor.UpperRight);
        text.color = color;
        RectTransform rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);   // 오른쪽 위 구석에 붙인다
        rect.anchoredPosition = new Vector2(-margin.x, -margin.y);
    }
}
