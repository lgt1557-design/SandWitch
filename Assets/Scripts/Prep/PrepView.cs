using System.Linq;
using System.Text;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 손질 화면의 글자: 지금 재료의 작업서, 다음 재료, 판정, 창고 상태. (기획서 4.5)
// 보여 주기만 한다. 정보는 PrepController에서 읽는다.
// TODO(임시): 회색 임시 UI. 시작할 때 스스로 그린다. 디자인은 HTML 시안으로 고른다.
[RequireComponent(typeof(RectTransform))]
public class PrepView : MonoBehaviour
{
    [SerializeField] private PrepController controller;

    [Header("판정 연출 (입력을 막지 않는다)")]
    [SerializeField] private Color perfectColor = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private Color goodColor = new Color(0.5f, 0.9f, 0.5f);
    [SerializeField, Min(0f)] private float verdictHoldSeconds = 0.5f;
    [SerializeField, Min(0f)] private float verdictFadeSeconds = 0.4f;

    private Text sheetText;
    private Text nextText;
    private Text verdictText;
    private Text comboText;
    private Text stockText;
    private Text messageText;
    private Image lookImage;   // 오른쪽: 손질되어 가는 재료의 그림. 그림이 없으면 회색 칸에 글자
    private Text lookText;
    private Sprite shownSprite;

    [Header("오른쪽 재료 모습 (TODO(임시): 자리와 크기는 UI 시안으로 정함)")]
    [SerializeField] private Vector2 lookPosition = new Vector2(680f, -70f);   // 다음 재료 목록 아래, 키 격자 위
    [SerializeField] private Vector2 lookSize = new Vector2(380f, 280f);
    [SerializeField] private Color lookEmptyColor = new Color(1f, 1f, 1f, 0.12f);
    [SerializeField, Min(0f)] private float lookPunch = 0.08f;

    private void Awake()
    {
        Image shade = TempUi.CreateImage(transform, "Shade", Vector2.zero, new Vector2(4000f, 4000f), new Color(0f, 0f, 0f, 0.55f));
        shade.transform.SetAsFirstSibling();   // 키 격자보다 뒤에 그린다

        sheetText = TempUi.CreateText(transform, "Sheet", new Vector2(0f, 180f), new Vector2(900f, 120f), 36, TextAnchor.MiddleCenter);
        nextText = TempUi.CreateText(transform, "Next", new Vector2(700f, 180f), new Vector2(400f, 400f), 26, TextAnchor.UpperLeft);
        verdictText = TempUi.CreateText(transform, "Verdict", new Vector2(0f, 330f), new Vector2(600f, 90f), 60, TextAnchor.MiddleCenter);
        comboText = TempUi.CreateText(transform, "Combo", new Vector2(0f, 275f), new Vector2(600f, 40f), 28, TextAnchor.MiddleCenter);
        stockText = TempUi.CreateText(transform, "Stock", new Vector2(-700f, 80f), new Vector2(440f, 520f), 22, TextAnchor.UpperLeft);
        messageText = TempUi.CreateText(transform, "Message", new Vector2(0f, 60f), new Vector2(900f, 50f), 28, TextAnchor.MiddleCenter);
        lookImage = TempUi.CreateImage(transform, "Look", lookPosition, lookSize, lookEmptyColor);
        lookImage.preserveAspect = true;
        lookText = TempUi.CreateText(lookImage.transform, "LookText", Vector2.zero, lookSize - new Vector2(30f, 30f), 26, TextAnchor.MiddleCenter);
        lookText.horizontalOverflow = HorizontalWrapMode.Wrap;

        controller.IngredientFinished += ShowVerdict;
    }

    private void OnDestroy()
    {
        if (controller != null)
            controller.IngredientFinished -= ShowVerdict;
    }

    private void Update()
    {
        sheetText.text = controller.Session != null
            ? WorkSheetText.Build(controller.Session.Order, controller.Session)
            : BuildNothingLeft();
        nextText.text = $"<b>다음 재료</b>\n{string.Join("\n", controller.Tray.Skip(1).Select(item => item.DisplayName))}";
        stockText.text = BuildStock();
        messageText.text = controller.IsReadyToFinish ? "Enter: 완료"
            : !string.IsNullOrEmpty(controller.Message) ? controller.Message
            : controller.SupplyWarning;
        ShowLook(controller.CurrentLook);
    }

    // 모습이 바뀌면 살짝 튕긴다. 입력을 막지 않는다.
    private void ShowLook(PrepLook look)
    {
        bool hasLook = look != null;
        lookImage.enabled = hasLook;
        lookText.enabled = hasLook;
        if (!hasLook)
            return;

        string text = look.sprite == null ? look.text : "";
        if (look.sprite == shownSprite && lookText.text == text)
            return;

        shownSprite = look.sprite;
        lookImage.sprite = look.sprite;
        lookImage.color = look.sprite != null ? Color.white : lookEmptyColor;
        lookText.text = text;
        lookImage.transform.DOKill(true);
        lookImage.transform.DOPunchScale(Vector3.one * lookPunch, 0.15f);
    }

    private string BuildNothingLeft() => controller.Stock.BackupSpace <= 0
        ? "백업 냉장고가 꽉 찼습니다."
        : "손질할 재료가 없습니다.";

    private string BuildStock()
    {
        StockRoom stock = controller.Stock;
        var sb = new StringBuilder();
        sb.AppendLine("<b>손질대</b>   (Esc: 매장으로)");
        sb.AppendLine($"백업 냉장고 {stock.BackupCount}/{stock.BackupLimit}");
        sb.AppendLine("<size=18>재료: 백업 통 (손질 전)</size>");
        foreach (IngredientData ingredient in controller.Rules.Ingredients)
            sb.AppendLine($"{ingredient.DisplayName}: {stock.BackupOf(ingredient)} ({stock.RawOf(ingredient)})");
        return sb.ToString();
    }

    private void ShowVerdict(TypingVerdict verdict)
    {
        bool perfect = verdict == TypingVerdict.Perfect;   // 틀린 키가 들어가지 않으므로 Bad는 없다
        verdictText.DOKill();
        verdictText.transform.DOKill();
        verdictText.text = perfect ? "Perfect!" : "Good";
        verdictText.color = perfect ? perfectColor : goodColor;
        verdictText.transform.localScale = Vector3.one;
        verdictText.transform.DOPunchScale(Vector3.one * 0.3f, 0.2f);
        verdictText.DOFade(0f, verdictFadeSeconds).SetDelay(verdictHoldSeconds);

        int combo = controller.Combo.Combo;
        comboText.text = combo >= 2 ? $"{combo} Combo" : "";
    }
}
