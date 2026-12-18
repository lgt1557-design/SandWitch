using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

// 하루의 화면: 낮에는 왼쪽 위 시계, 마감 뒤에는 리뷰·정산·하루 끝 화면. (기획서 4.0, 4.4)
// 보여 주기만 한다. 정보는 DayController에서 읽는다.
// TODO(임시): 회색 임시 UI. 시작할 때 스스로 그린다. 디자인은 HTML 시안으로 고른다.
[RequireComponent(typeof(RectTransform))]
public class DayView : MonoBehaviour
{
    [SerializeField] private DayController controller;

    private Text clockText;
    private Text goalText;
    private Image page;
    private Text titleText;
    private Text bodyText;
    private Text hintText;

    private void Awake()
    {
        clockText = TempUi.CreateText(transform, "Clock", new Vector2(-640f, 420f), new Vector2(560f, 200f), 26, TextAnchor.UpperLeft);
        goalText = TempUi.CreateText(transform, "Goals", new Vector2(740f, 420f), new Vector2(360f, 200f), 26, TextAnchor.UpperLeft);

        page = TempUi.CreateImage(transform, "Page", Vector2.zero, new Vector2(4000f, 4000f), new Color(0.12f, 0.12f, 0.15f));
        titleText = TempUi.CreateText(page.transform, "Title", new Vector2(0f, 420f), new Vector2(1400f, 80f), 52, TextAnchor.MiddleCenter);
        bodyText = TempUi.CreateText(page.transform, "Body", new Vector2(0f, 10f), new Vector2(1400f, 680f), 28, TextAnchor.UpperLeft);
        hintText = TempUi.CreateText(page.transform, "Hint", new Vector2(0f, -430f), new Vector2(1400f, 50f), 28, TextAnchor.MiddleCenter);
    }

    private void Update()
    {
        Day day = controller.Day;
        bool making = day.Phase <= DayPhase.Closing;
        clockText.gameObject.SetActive(making);
        goalText.gameObject.SetActive(making && controller.IsWalking);   // 구역 안에서는 영수증·손질 목록과 겹친다
        // 발주는 SupplyView가, 밤은 전투 화면이 보여 준다
        page.gameObject.SetActive(day.Phase > DayPhase.Closing && day.Phase != DayPhase.Order && day.Phase != DayPhase.Night);

        if (making)
        {
            clockText.text = BuildClock(day);
            goalText.text = $"<b>오늘의 목표</b>\n{BuildGoals()}";
        }
        else
        {
            ShowPage(day.Phase);
        }
    }

    private string BuildGoals() => string.Join("\n", controller.Rules.goals.Select(goal =>
    {
        int progress = goal.ProgressOf(controller.Ledger);
        string text = goal.Describe(progress);
        return progress >= goal.target ? $"<color=#7CFC8A>{text}  달성!</color>" : text;
    }));

    private string BuildClock(Day day)
    {
        var sb = new StringBuilder();
        if (day.Phase == DayPhase.Closing)
        {
            sb.AppendLine($"<b>{controller.DayNumber}일차  마감  {day.ClockText()}</b>");
            sb.AppendLine("남은 주문을 모두 내보내면 하루를 정리합니다");
        }
        else
        {
            int left = Mathf.CeilToInt(day.SecondsLeft);
            sb.AppendLine($"<b>{controller.DayNumber}일차  {day.Period.name}  {day.ClockText()}</b>   (남은 시간 {left / 60}:{left % 60:00})");
            if (controller.CanOpenEarly)
                sb.AppendLine("Enter: 바로 가게 열기");
        }

        sb.AppendLine($"기다리는 손님 {day.Waiting}/{controller.Rules.waitingLimit}");
        if (day.Period != null)   // 마감에는 새 손님이 없으므로 품절을 알리지 않는다
            AppendSoldOut(sb);
        if (controller.Ledger.MissedCustomers > 0)
            sb.AppendLine($"<color=#ff5a5a>재료가 없어 못 받은 손님 {controller.Ledger.MissedCustomers}명</color>");
        if (controller.Ledger.SoldOutRefundCount > 0)
            sb.AppendLine($"<color=#ff5a5a>재료가 떨어져 환불한 주문 {controller.Ledger.SoldOutRefundCount}건</color>");
        if (Debug.isDebugBuild)
            sb.Append("<size=18>F6: 다음 시간대로 (테스트)</size>");
        return sb.ToString();
    }

    private void AppendSoldOut(StringBuilder sb)
    {
        List<SandwichRecipe> menu = controller.Rules.menu;
        List<string> soldOut = menu.Where(recipe => !controller.Stock.CanMake(recipe)).Select(recipe => recipe.DisplayName).ToList();
        if (soldOut.Count == menu.Count)
            soldOut = new List<string> { "모든 메뉴" };
        soldOut.AddRange(menu.Select(recipe => recipe.Bread).Distinct().Where(bread => !controller.Stock.HasBread(bread)).Select(bread => $"{bread.DisplayName} 빵"));
        soldOut.AddRange(controller.Rules.sides.Sides.Where(side => !controller.Stock.HasSpare(side)).Select(side => side.DisplayName));
        if (soldOut.Count > 0)
            sb.AppendLine($"<size=20><color=#ffb347>품절: {string.Join(", ", soldOut)}</color></size>");
    }

    private void ShowPage(DayPhase phase)
    {
        switch (phase)
        {
            case DayPhase.Review:
                titleText.text = $"오늘의 리뷰  ({controller.ReviewPage + 1}/{controller.ReviewPageCount})";
                bodyText.text = BuildReviews();
                hintText.text = "Enter: 계속";
                break;
            case DayPhase.Settlement:
                titleText.text = "정산";
                bodyText.text = BuildSettlement();
                hintText.text = "Enter: 밤으로";
                break;
            case DayPhase.Finished:
                titleText.text = $"{controller.DayNumber}일차 끝";
                bodyText.text = BuildSummary();
                hintText.text = $"Enter: {controller.DayNumber + 1}일차 아침으로";
                break;
        }
    }

    private string BuildReviews()
    {
        DayLedger ledger = controller.Ledger;
        if (ledger.Results.Count == 0)
            return "오늘은 리뷰가 없습니다.";

        IEnumerable<string> lines = ledger.Results
            .Skip(controller.ReviewPage * DayController.ReviewsPerPage)
            .Take(DayController.ReviewsPerPage)
            .Select(BuildReviewLine);
        return $"평균 별점 {ledger.AverageStars:F1} / 6\n\n{string.Join("\n", lines)}";
    }

    private static string BuildReviewLine(SandwichResult result)
    {
        string stars = new string('★', result.TotalStars) + new string('☆', SandwichResult.MaxStars - result.TotalStars);
        string refund = result.IsRefund ? "  <color=#ff5a5a>환불</color>" : "";
        return $"{stars}  #{result.OrderNumber} {result.MenuName}{refund}   <size=22>{BuildReason(result)}</size>";
    }

    // 별이 깎인 이유. 예: 햄 1 더 넣음, 양상추 2 빠짐, 늦음 (75초)
    private static string BuildReason(SandwichResult result)
    {
        var reasons = new List<string>();
        foreach (IngredientDiff diff in result.Diffs)
        {
            if (diff.Missing > 0)
                reasons.Add($"{diff.Ingredient.DisplayName} {diff.Missing} 빠짐{BuildMaker(result, diff)}");
            else if (diff.Extra > 0)
                reasons.Add($"{diff.Ingredient.DisplayName} {diff.Extra} 더 넣음{BuildMaker(result, diff)}");
        }

        if (result.SoldOutWishes.Count > 0)
            reasons.Add($"원하던 {string.Join(", ", result.SoldOutWishes)} 품절");
        if (result.IsBurnt)
            reasons.Add("빵이 탐");
        if (!result.HasStar(StarCategory.Speed))
            reasons.Add($"늦음 ({result.ElapsedSeconds:F0}초)");
        return reasons.Count > 0 ? string.Join(", ", reasons) : "완벽해요!";
    }

    // 누가 만들었는지. 예: " (직원)"
    private static string BuildMaker(SandwichResult result, IngredientDiff diff)
    {
        string maker = result.MakerOf(diff.Ingredient);
        return maker.Length > 0 ? $" ({maker})" : "";
    }

    private string BuildSettlement()
    {
        DayLedger ledger = controller.Ledger;
        return $"판매   {ledger.Sales:N0}원\n" +
               $"팁   +{ledger.Tips:N0}원\n" +
               $"환불 {ledger.RefundCount}건   -{ledger.RefundLoss:N0}원\n" +
               $"재료가 떨어져 환불 {ledger.SoldOutRefundCount}건   -{ledger.SoldOutRefundLoss:N0}원\n" +
               $"탄 빵 {ledger.BurnedCount}개 (그대로 팔고 별이 깎임)\n" +
               $"전기세   -{ledger.Electricity:N0}원\n" +
               $"인건비   -{ledger.Wages:N0}원\n" +
               $"발주   -{ledger.SupplyCost:N0}원\n" +
               $"재료가 없어 못 받은 손님   {ledger.MissedCustomers}명\n\n" +
               $"<b><size=40>순이익   {ledger.NetProfit:N0}원</size></b>\n" +
               $"보유 금액   {BuildMoney()}\n\n" +
               $"<b>오늘의 목표</b>\n{BuildGoals()}";
    }

    private string BuildSummary()
    {
        string night = controller.NightOutcome switch
        {
            BattleOutcome.Win => "승리",
            BattleOutcome.Retreat => "후퇴",
            _ => "패배"
        };
        return $"만든 샌드위치   {controller.Ledger.Results.Count}개\n" +
               $"평균 별점   {controller.Ledger.AverageStars:F1} / 6\n" +
               $"순이익   {controller.Ledger.NetProfit:N0}원\n" +
               $"보유 금액   {BuildMoney()}\n" +
               $"밤 전투   {night}";
    }

    private string BuildMoney() => controller.Money < 0
        ? $"<color=#ff5a5a>{controller.Money:N0}원</color>"
        : $"{controller.Money:N0}원";
}
