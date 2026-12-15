using System.Text;
using UnityEngine;
using UnityEngine.UI;

// 매장을 돌아다닐 때의 글자: E 안내와 제조 라인 상태(빵이 타는지 멀리서도 알 수 있게).
// 보여 주기만 한다. 정보는 ShopController와 MakingLine에서 읽는다.
// TODO(임시): 회색 임시 UI. 시작할 때 스스로 그린다.
[RequireComponent(typeof(RectTransform))]
public class ShopView : MonoBehaviour
{
    [SerializeField] private ShopController shop;
    [SerializeField] private MakingLine line;

    private Image promptBack;
    private Text promptText;
    private Text lineText;

    private void Awake()
    {
        promptBack = TempUi.CreateImage(transform, "Prompt", new Vector2(0f, -450f), new Vector2(560f, 64f), new Color(0f, 0f, 0f, 0.75f));
        promptText = TempUi.CreateText(promptBack.transform, "Text", Vector2.zero, new Vector2(560f, 64f), 30, TextAnchor.MiddleCenter);
        lineText = TempUi.CreateText(transform, "Line", new Vector2(-760f, 200f), new Vector2(320f, 260f), 24, TextAnchor.UpperLeft);
    }

    private void Update()
    {
        bool walking = shop.enabled && shop.CurrentZone == null;
        lineText.gameObject.SetActive(walking);
        promptBack.gameObject.SetActive(walking && shop.NearZone != null);
        if (!walking)
            return;

        lineText.text = BuildLine();
        if (shop.NearZone != null)
            promptText.text = ShopController.IsOpen(shop.NearZone)
                ? $"E: {shop.NearZone.DisplayName}"
                : $"{shop.NearZone.DisplayName} (아직 준비 중)";
    }

    private string BuildLine()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"고기 구역  {line.MeatQueue.Count}/{line.MeatQueue.Limit}");
        sb.AppendLine($"오븐  {line.Oven.Slots.Count}/{line.Oven.Capacity}");
        sb.AppendLine($"야채 구역  {line.VegetableQueue.Count}/{line.VegetableQueue.Limit}");
        sb.AppendLine($"포장 구역  {line.PackagingQueue.Count}/{line.PackagingQueue.Limit}");
        foreach (OvenSlot slot in line.Oven.Slots)
            if (line.Oven.IsBaked(slot))
                sb.AppendLine($"<color=#ff5a5a>빵이 타는 중! {line.Oven.HoldLeft(slot):F1}초</color>");
        sb.Append("\n<size=20>방향키: 걷기</size>");
        return sb.ToString();
    }
}
