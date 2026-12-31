using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// 문과 물건 자리, 바 앞의 안내, 오갈 때 검어지는 화면, 손님이 보이지 않는 동안(마을, 가게 뒤쪽) 왼쪽 위에 뜨는 "기다리는 손님" 수. 보여 주기만 한다.
[RequireComponent(typeof(RectTransform))]
public class VillageTripView : MonoBehaviour
{
    [SerializeField] private VillageTrip trip;
    [SerializeField] private LunchRun run;
    [SerializeField] private StockDeskView stockPanel;
    [SerializeField] private ItemShopView[] itemPanels = new ItemShopView[0];
    [SerializeField] private HiringBoardView hiringPanel;
    [SerializeField] private Waiter waiter;
    [Tooltip("영주의 하인. 비어 있으면 안내가 없다")]
    [SerializeField] private CastleServant servant;
    [Tooltip("가게의 구역 카메라. 비어 있으면 가게에서는 늘 손님이 보인다")]
    [SerializeField] private AreaCamera areas;
    [SerializeField] private Font font;

    [Header("모양 (화면 가운데가 0)")]
    [Tooltip("문 자리에서 안내까지의 높이(m)")]
    [SerializeField, Min(0f)] private float hintHeight = 3.1f;                   // TODO(임시)
    [Tooltip("기다리는 손님 수가 뜨는 자리. 가게에서는 여는 버튼이 있는 곳이다. 재료 판이나 물건 판이 나오면 그만큼 비켜난다")]
    [SerializeField] private Vector2 waitingAt = new Vector2(-770f, 455f);       // TODO(임시)
    [Tooltip("가게 뒤쪽에서는 여는 버튼이 함께 보여서 그 옆으로 옮기는 만큼")]
    [SerializeField] private Vector2 besideDoorButton = new Vector2(290f, 0f);   // TODO(임시)
    [SerializeField] private Vector2 waitingSize = new Vector2(290f, 74f);       // TODO(임시)
    [SerializeField, Min(0f)] private float edge = 6f;                           // TODO(임시)
    [SerializeField, Min(1)] private int fontSize = 32;                          // TODO(임시)
    [SerializeField] private Color paperColor = new Color(1f, 0.945f, 0.81f);
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color urgentColor = new Color(0.76f, 0.23f, 0.13f);

    private Text hint;
    private RectTransform waitingBox;
    private Text waiting;
    private Image black;

    private void Awake()
    {
        Image box = TempUi.CreateImage(transform, "WaitingGuests", waitingAt, waitingSize + Vector2.one * edge * 2f, inkColor);
        TempUi.CreateImage(box.transform, "Paper", Vector2.zero, waitingSize, paperColor);
        waitingBox = box.rectTransform;
        waiting = TempUi.CreateText(box.transform, "Text", Vector2.zero, waitingSize, fontSize, TextAnchor.MiddleCenter, font, inkColor);
        hint = TempUi.CreateText(transform, "DoorHint", Vector2.zero, new Vector2(700f, 60f), fontSize, TextAnchor.MiddleCenter, font, paperColor);
        var rim = hint.gameObject.AddComponent<Outline>();
        rim.effectColor = inkColor;
        rim.effectDistance = new Vector2(3f, 3f);
        black = TempUi.CreateImage(transform, "Black", Vector2.zero, Vector2.zero, Color.black);
        black.rectTransform.anchorMin = Vector2.zero;
        black.rectTransform.anchorMax = Vector2.one;
    }

    private void LateUpdate()
    {
        black.enabled = trip.Darkness > 0f;
        black.color = new Color(0f, 0f, 0f, trip.Darkness);

        Transform spot = trip.DoorHere != null ? trip.DoorHere : itemPanels.Select(panel => panel.HintSpot).Append(stockPanel.HintSpot).Append(hiringPanel.HintSpot).Append(waiter.HintSpot).Append(servant != null ? servant.HintSpot : null).FirstOrDefault(at => at != null);
        hint.enabled = spot != null;
        if (hint.enabled)
        {
            hint.text = GameText.Get(trip.DoorHere != null ? (trip.IsOut ? "town.go_shop" : "town.go_out")
                : spot == hiringPanel.HintSpot ? "shop.staff.look"
                : spot == waiter.HintSpot ? "shop.pick_up"
                : servant != null && spot == servant.HintSpot ? "castle.servant.look" : "shop.look");
            Vector2 at = trip.View.WorldToScreenPoint(spot.position + Vector3.up * hintHeight);
            float half = (hint.preferredWidth / 2f + edge) * hint.canvas.scaleFactor;
            float top = Screen.height - hint.rectTransform.rect.height / 2f * hint.canvas.scaleFactor;
            hint.rectTransform.position = new Vector2(Mathf.Clamp(at.x, half, Screen.width - half), Mathf.Min(at.y, top));   // 화면 끝의 자리나 조리대 뒤에서도 글이 잘리지 않게
        }

        waitingBox.gameObject.SetActive(run.IsOpen && (trip.IsOut || areas != null && areas.HidesGuests));
        if (!waitingBox.gameObject.activeSelf)
            return;
        waitingBox.anchoredPosition = waitingAt + (trip.IsOut ? Vector2.zero : besideDoorButton) + Vector2.right * itemPanels.Select(panel => panel.Reach).Append(stockPanel.Reach).Max();
        waiting.text = GameText.Get("town.waiting", run.Guests.Waiting.Count + run.Guests.Ready.Count);
        waiting.color = run.Guests.Waiting.Any(guest => guest.Patience < run.UrgentPatience) ? urgentColor : inkColor;
    }
}
