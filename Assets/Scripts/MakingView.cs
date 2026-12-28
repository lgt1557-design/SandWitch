using System.Collections.Generic;
using System.Linq;
using System.Text;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 제조 화면의 글자들 (기획서 4.2 배치: 위 영수증 줄, 가운데 왼쪽 도마, 아래 키 격자).
// 보여 주기만 한다. 정보는 MakingController·MakingLine에서 읽는다.
// TODO(임시): 회색 임시 UI(legacy Text). 2주차에 HTML 시안으로 골라서 바꾼다.
public class MakingView : MonoBehaviour
{
    [SerializeField] private MakingController controller;
    [SerializeField] private MakingLine line;

    [Header("글자")]
    [SerializeField] private Text receiptText;        // 지금 만드는 영수증 (가운데, 강조)
    [SerializeField] private Text nextReceiptsText;   // 다음 영수증들 (오른쪽)
    [SerializeField] private Text boardText;          // 도마 위 샌드위치
    [SerializeField] private Text verdictText;        // 등급: Miss ~ Marvelous (샌드위치 바로 위, 구현 중 결정 2026-12-14)
    [Tooltip("넣으면 판정 글자가 이 주문서 바로 아래에 뜬다. 비우면 씬에 놓인 자리에 그대로")]
    [SerializeField] private TicketView verdictUnder;
    [Tooltip("종이의 왼쪽 아래 끝에서 판정 글자의 왼쪽 위 끝까지. 왼쪽에는 콤보 도장이 매달린다")]
    [SerializeField] private Vector2 verdictOffset = new Vector2(136f, -6f);   // TODO(임시)
    [Tooltip("종이를 걸지 않을 때(조리대가 주문서): 도마 위에서 판정 글자의 왼쪽 위 끝 (화면 가운데가 0)")]
    [SerializeField] private Vector2 verdictOnBoard = new Vector2(262f, -78f);   // TODO(임시)
    [Tooltip("넣으면 조리대를 빨리 끝낼수록 Great 글자가 크게 튄다. 비우면 늘 같다")]
    [SerializeField] private TicketFeel feel;
    [Tooltip("비우면 콤보를 글자로 안 쓴다 (플레이테스트는 주문서에 매달린 도장이 대신한다)")]
    [SerializeField] private Text comboText;
    [SerializeField] private Text statusText;         // 구역, 대기열, 오븐
    [SerializeField] private Text messageText;
    [SerializeField] private Text lastResultText;

    [Header("판정 연출 (입력을 막지 않는다)")]
    [SerializeField] private Color marvelousColor = new Color(1f, 0.55f, 0.95f);   // TODO(임시)
    [SerializeField] private Color perfectColor = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private Color greatColor = new Color(0.45f, 0.85f, 1f);        // TODO(임시)
    [SerializeField] private Color goodColor = new Color(0.5f, 0.9f, 0.5f);
    [SerializeField] private Color badColor = new Color(0.95f, 0.35f, 0.35f);
    [SerializeField] private Color missColor = new Color(0.65f, 0.65f, 0.65f);      // TODO(임시)
    [SerializeField] private Color blockedColor = new Color(0.45f, 0.82f, 1f);      // TODO(임시)
    [SerializeField, Min(0f)] private float verdictHoldSeconds = 0.5f;
    [SerializeField, Min(0f)] private float verdictFadeSeconds = 0.4f;
    [Tooltip("보통 판정 글자와 콤보 숫자가 톡 튀는 크기")]
    [SerializeField, Min(0f)] private float popScale = 0.3f;
    [Tooltip("Perfect·Marvelous가 뜰 때 순간적으로 커지는 배수. 곧 제 크기로 돌아온다")]
    [SerializeField, Min(1f)] private float perfectScale = 1.6f;     // TODO(임시)
    [SerializeField, Min(1f)] private float marvelousScale = 2f;     // TODO(임시)
    [SerializeField, Min(0.01f)] private float growSeconds = 0.08f;    // TODO(임시)
    [SerializeField, Min(0.01f)] private float shrinkSeconds = 0.25f;  // TODO(임시)
    [Tooltip("Perfect·Marvelous 때 퍼지는 반짝임. 비우면 없음")]
    [SerializeField] private VerdictBurst burst;
    [SerializeField, Min(0)] private int maxNextReceipts = 3;

    [Header("플레이테스트(기획서 3.3)")]
    [Tooltip("주문서 맨 아래 가격 줄을 보일까")]
    [SerializeField] private bool showPrice = true;
    [Tooltip("맡은 주문이 없을 때 영수증 자리에 쓰는 글")]
    [SerializeField] private string emptyReceiptText = "대기 중인 주문 없음";

    private readonly Vector3[] paperCorners = new Vector3[4];

    private void Start()
    {
        controller.ZoneSubmitted += ShowVerdict;
        controller.KeyJudged += OnKey;
        verdictText.text = "";
        if (verdictUnder != null)
        {
            // 커질 때 오른쪽과 아래로만 커져서 도장과 주문서를 가리지 않는다
            verdictText.rectTransform.pivot = new Vector2(0f, 1f);
            verdictText.alignment = TextAnchor.MiddleLeft;
        }
        if (comboText != null)
            comboText.text = "";
    }

    private void OnDestroy()
    {
        if (controller == null)
            return;
        controller.ZoneSubmitted -= ShowVerdict;
        controller.KeyJudged -= OnKey;
    }

    private void Update()
    {
        MakingStation station = controller.CurrentStation;

        receiptText.text = station.Session != null
            ? WorkSheetText.Build(station.Session.Order, station.Session, showPrice)
            : emptyReceiptText;

        nextReceiptsText.text = BuildNextReceipts(station);
        boardText.text = BuildBoard(station);
        statusText.text = BuildStatus();
        messageText.text = controller.Message;
        if (comboText != null && controller.Combo.Combo == 0)
            comboText.text = "";   // 새 판을 시작하면 앞 판의 콤보 글자를 바로 지운다
        lastResultText.text = line.LastResult != null ? line.LastResult.ToString() : "";
    }

    // 주문서가 다시 그려진 뒤에 자리를 맞춘다.
    private void LateUpdate()
    {
        if (verdictUnder == null || (!verdictUnder.Hidden && !verdictUnder.Paper.gameObject.activeInHierarchy))
            return;
        RectTransform rect = verdictText.rectTransform;
        if (verdictUnder.Hidden)
        {
            rect.localPosition = verdictOnBoard;
        }
        else
        {
            verdictUnder.Paper.GetWorldCorners(paperCorners);
            rect.localPosition = (Vector2)rect.parent.InverseTransformPoint(paperCorners[0]) + verdictOffset;
        }
        if (burst != null)
            burst.transform.localPosition = rect.localPosition + new Vector3(verdictText.preferredWidth / 2f, -rect.rect.height / 2f);
    }

    // 틀린 키: 떠 있던 판정을 지운다. 방패가 막았으면 그 자리에 잠깐 알린다.
    private void OnKey(UnityEngine.InputSystem.Key key, KeyResult result)
    {
        if (result == KeyResult.Right)
            return;
        verdictText.DOKill();
        verdictText.text = "";   // 틀렸는데 앞 조리대의 "Great!"가 남아 있지 않게
        if (result == KeyResult.Wrong)
            return;
        verdictText.text = GameText.Get("combo.blocked");
        verdictText.color = blockedColor;
        Pop(verdictText.transform);
        verdictText.DOFade(0f, verdictFadeSeconds).SetDelay(verdictHoldSeconds);
    }

    private void ShowVerdict(ZoneWork work)
    {
        (string text, Color color) = controller.LastGrade switch
        {
            TypingGrade.Marvelous => ("Marvelous!!", marvelousColor),
            TypingGrade.Perfect => ("Perfect!", perfectColor),
            TypingGrade.Great => ("Great!", greatColor),
            TypingGrade.Good => ("Good", goodColor),
            TypingGrade.Bad => ("Bad", badColor),
            _ => ("Miss", missColor)
        };
        verdictText.text = text;

        verdictText.DOKill();
        verdictText.color = color;
        if (controller.LastGrade >= TypingGrade.Perfect)
        {
            float scale = controller.LastGrade == TypingGrade.Marvelous ? marvelousScale : perfectScale;
            GrowAndReturn(verdictText.transform, scale);
            if (burst != null)
                burst.Play(color, scale / perfectScale);
        }
        else if (feel != null && controller.LastGrade == TypingGrade.Great)
        {
            GrowAndReturn(verdictText.transform, feel.VerdictScaleOf(work));
        }
        else
        {
            Pop(verdictText.transform);
        }
        verdictText.DOFade(0f, verdictFadeSeconds).SetDelay(verdictHoldSeconds);

        if (comboText == null)
            return;
        int combo = controller.Combo.Combo;
        comboText.text = combo >= 2 ? $"{combo} Combo" : "";
        Pop(comboText.transform);
    }

    private void Pop(Transform target)
    {
        target.DOKill();
        target.localScale = Vector3.one;
        target.DOPunchScale(Vector3.one * popScale, 0.2f);
    }

    private void GrowAndReturn(Transform target, float scale)
    {
        target.DOKill();
        target.localScale = Vector3.one;
        DOTween.Sequence().SetTarget(target)
            .Append(target.DOScale(scale, growSeconds).SetEase(Ease.OutQuad))
            .Append(target.DOScale(1f, shrinkSeconds).SetEase(Ease.InOutQuad));
    }

    private string BuildNextReceipts(MakingStation station)
    {
        IEnumerable<Sandwich> next = station.Queue.Items
                                            .Where(s => s.ReservedZone == null)   // 직원이 만드는 것은 내 차례가 아니다
                                            .Take(maxNextReceipts);
        return string.Join("\n\n", next.Select(s => WorkSheetText.Build(s.BuildWorkOrder(station.Zone.Type), null, showPrice)));
    }

    private static string BuildBoard(MakingStation station)
    {
        Sandwich sandwich = station.Current;
        if (sandwich == null)
            return "(도마 비어 있음)";

        var sb = new StringBuilder();
        sb.AppendLine($"빵: {sandwich.Bread.DisplayName}");

        string stacked = string.Join(", ", sandwich.Confirmed.Select(pair => $"{pair.Key.DisplayName} x{pair.Value}"));
        sb.AppendLine($"쌓임: {(stacked.Length > 0 ? stacked : "-")}");

        string floating = string.Join(" ", sandwich.Floating.Select(p => p.Ingredient.DisplayName));
        sb.Append($"떠 있음: {(floating.Length > 0 ? floating : "-")}");
        return sb.ToString();
    }

    private string BuildStatus()
    {
        var sb = new StringBuilder();
        string zoneName = line.QueueOf(controller.CurrentZone).Name;
        sb.AppendLine($"<b>{zoneName}</b>   ({(controller.ArrowZonesForTest ? "← →: 구역 이동, F5 통 채우기" : "Esc: 매장으로")})");
        sb.AppendLine($"고기 {line.MeatQueue.Count}/{line.MeatQueue.Limit} → 오븐 {line.Oven.Slots.Count}/{line.Oven.Capacity} → 야채 {line.VegetableQueue.Count}/{line.VegetableQueue.Limit} → 포장 {line.PackagingQueue.Count}/{line.PackagingQueue.Limit}");

        foreach (OvenSlot slot in line.Oven.Slots)
        {
            if (slot.Sandwich.IsBurnt)
                sb.AppendLine($"<color=#ff5a5a>빵이 탔다! #{slot.Sandwich.Order.Number} (별 -{line.Rules.BurntStarPenalty})</color>");
            else if (line.Oven.IsBaked(slot))
                sb.AppendLine($"<color=#ff5a5a>빵이 타는 중! #{slot.Sandwich.Order.Number} {line.Oven.HoldLeft(slot):F1}초</color>");
            else
                sb.AppendLine($"오븐 #{slot.Sandwich.Order.Number} {line.Oven.BakeSeconds - slot.Elapsed:F1}초");
        }

        foreach (ZoneType zone in System.Enum.GetValues(typeof(ZoneType)))
        {
            if (zone == controller.CurrentZone)
                continue;
            MakingStation other = controller.StationOf(zone);
            if (other.Current != null && other.LeftAt.HasValue)
            {
                float left = line.Rules.AbandonSeconds - (Time.time - other.LeftAt.Value);
                sb.AppendLine($"두고 온 샌드위치 #{other.Current.Order.Number} ({left:F0}초 뒤 재료 반환)");
            }
        }

        sb.Append($"Great {controller.Combo.GreatCount} | 최고 콤보 {controller.Combo.BestCombo} | 탄 빵 {line.BurnedCount}");
        return sb.ToString();
    }
}
