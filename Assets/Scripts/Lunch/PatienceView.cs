using UnityEngine;
using UnityEngine.UI;

// 지금 주문의 인내심 막대. 영수증 종이의 맨 아래 줄이라 종이와 함께 걸리고 움직인다. 내가 맡은 주문의 손님 것이다. 보여 주기만 한다.
public class PatienceView : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private TicketView ticket;
    [SerializeField] private UiArt art;

    [Header("모양")]
    [Tooltip("막대의 두께. 길이는 종이의 너비를 따른다")]
    [SerializeField, Min(1f)] private float thickness = 22f;                  // TODO(임시)
    [SerializeField, Min(0f)] private float edge = 4f;                        // TODO(임시)
    [SerializeField, Min(1f)] private float faceSize = 46f;                   // TODO(임시)
    [SerializeField] private Color edgeColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color emptyColor = new Color(0.55f, 0.47f, 0.36f);
    [SerializeField] private Color calmColor = new Color(0.42f, 0.68f, 0.3f);
    [SerializeField] private Color urgentColor = new Color(0.84f, 0.16f, 0.1f);
    [Tooltip("급할 때 얼굴이 두근거리는 크기와 빠르기(1초에 몇 번)")]
    [SerializeField, Min(0f)] private float beat = 0.18f;                     // TODO(임시)
    [SerializeField, Min(0f)] private float beatsPerSecond = 2.5f;            // TODO(임시)

    public const string FacePath = "Patience/Face";   // 종이에서 얼굴까지. 베낀 종이에서 찾을 때 쓴다

    private GameObject line;   // 막대와 얼굴이 놓인 줄
    private Image fill;
    private Image face;

    // 종이는 TicketView가 Awake에서 만든다
    private void Start()
    {
        var row = (RectTransform)new GameObject("Patience", typeof(RectTransform)).transform;
        line = row.gameObject;
        row.SetParent(ticket.Paper, false);
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = faceSize;

        Image bar = TempUi.CreateImage(row, "PatienceBar", Vector2.zero, Vector2.zero, edgeColor);
        Stretch(bar.rectTransform, faceSize + edge, 0f, (faceSize - thickness) / 2f - edge);
        RectTransform fillArea = TempUi.CreateImage(bar.transform, "Empty", Vector2.zero, Vector2.zero, emptyColor).rectTransform;
        Stretch(fillArea, edge, edge, edge);
        fill = TempUi.CreateImage(fillArea, "Fill", Vector2.zero, Vector2.zero, calmColor);
        Stretch(fill.rectTransform, 0f, 0f, 0f);
        face = UiArt.NewPicture(row, "Face", Vector2.zero, Vector2.one * faceSize, art.FaceHappy);
        face.rectTransform.anchorMin = face.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        face.rectTransform.anchoredPosition = new Vector2(faceSize / 2f, 0f);
    }

    // 부모를 가득 채우고 왼쪽, 오른쪽, 위아래를 이만큼 비운다
    private static void Stretch(RectTransform rect, float left, float right, float upDown)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, upDown);
        rect.offsetMax = new Vector2(-right, -upDown);
    }

    private void LateUpdate()
    {
        line.SetActive(!run.IsTreating);   // 이야기에서 만들어 줄 때는 기다리는 손님이 없다
        LunchGuest guest = run.Guests.Mine;
        if (guest == null)
            return;

        bool urgent = guest.Patience < run.UrgentPatience;
        fill.rectTransform.anchorMax = new Vector2(guest.Patience, 1f);
        fill.color = urgent ? urgentColor : calmColor;
        face.sprite = urgent ? art.FaceHungry : art.FaceHappy;
        float pulse = urgent ? Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI * beatsPerSecond)) : 0f;
        face.rectTransform.localScale = Vector3.one * (1f + beat * pulse);
    }
}
