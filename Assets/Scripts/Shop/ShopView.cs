using System.Text;
using UnityEngine;
using UnityEngine.UI;

// 매장을 돌아다닐 때의 글자: E와 R 안내, 제조 라인 상태(빵이 타는지 멀리서도 알 수 있게), 부족한 재료.
// 보여 주기만 한다. 정보는 ShopController, MakingLine, BinCarrier에서 읽는다.
// TODO(임시): 회색 임시 UI. 시작할 때 스스로 그린다.
[RequireComponent(typeof(RectTransform))]
public class ShopView : MonoBehaviour
{
    [SerializeField] private ShopController shop;
    [SerializeField] private MakingLine line;
    [SerializeField] private BinCarrier carrier;

    private Image promptBack;
    private Text promptText;
    private Text lineText;
    private Image carryBack;
    private Text carryText;
    private Text messageText;

    private void Awake()
    {
        promptBack = TempUi.CreateImage(transform, "Prompt", new Vector2(0f, -450f), new Vector2(560f, 64f), new Color(0f, 0f, 0f, 0.75f));
        promptText = TempUi.CreateText(promptBack.transform, "Text", Vector2.zero, new Vector2(560f, 64f), 30, TextAnchor.MiddleCenter);
        carryBack = TempUi.CreateImage(transform, "Carry", new Vector2(0f, -380f), new Vector2(760f, 56f), new Color(0f, 0f, 0f, 0.75f));
        carryText = TempUi.CreateText(carryBack.transform, "Text", Vector2.zero, new Vector2(760f, 56f), 26, TextAnchor.MiddleCenter);
        messageText = TempUi.CreateText(transform, "Message", new Vector2(0f, -310f), new Vector2(1200f, 50f), 28, TextAnchor.MiddleCenter);
        lineText = TempUi.CreateText(transform, "Line", new Vector2(-760f, 50f), new Vector2(320f, 560f), 24, TextAnchor.UpperLeft);
    }

    private void Update()
    {
        bool walking = shop.enabled && shop.CurrentZone == null;
        lineText.gameObject.SetActive(walking);
        promptBack.gameObject.SetActive(walking && shop.NearZone != null);
        messageText.text = walking ? carrier.Message : "";
        string carryHint = carrier.ActionHint();
        carryBack.gameObject.SetActive(carryHint.Length > 0);
        carryText.text = carryHint;
        if (!walking)
            return;

        lineText.text = BuildLine();
        if (shop.NearZone != null)
            promptText.text = BuildPrompt(shop.NearZone);
    }

    private string BuildPrompt(ShopZone zone)
    {
        if (shop.ShowsClosedNotice)
            return "지금은 영업시간이 아닙니다.";
        bool drops = carrier.Held != null && shop.CanEnter(zone);   // 합칠 수 있는 통은 도착했을 때 이미 들어갔다
        return $"E: {zone.DisplayName}{(drops ? "  (통을 떨어뜨림)" : "")}";
    }

    private string BuildLine()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"고기 구역  {line.MeatQueue.Count}/{line.MeatQueue.Limit}");
        sb.AppendLine($"오븐  {line.Oven.Slots.Count}/{line.Oven.Capacity}");
        sb.AppendLine($"야채 구역  {line.VegetableQueue.Count}/{line.VegetableQueue.Limit}");
        sb.AppendLine($"포장 구역  {line.PackagingQueue.Count}/{line.PackagingQueue.Limit}");
        foreach (OvenSlot slot in line.Oven.Slots)
            if (slot.Sandwich.IsBurnt)
                sb.AppendLine("<color=#ff5a5a>빵이 탔다! (별이 깎임)</color>");
            else if (line.Oven.IsBaked(slot))
                sb.AppendLine($"<color=#ff5a5a>빵이 타는 중! {line.Oven.HoldLeft(slot):F1}초</color>");
        foreach (IngredientBin bin in carrier.FindLowBins())
            sb.AppendLine($"<color=#ffb347>{bin.Ingredient.DisplayName} {bin.Remaining}장 남음</color>");
        sb.Append("\n<size=20>방향키: 걷기</size>");
        return sb.ToString();
    }
}
