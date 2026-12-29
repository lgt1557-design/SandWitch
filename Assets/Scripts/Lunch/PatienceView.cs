using UnityEngine;
using UnityEngine.UI;

// 맨 앞 손님의 인내심 막대. 왼쪽 판의 주문서와 샌드위치 사이에 있어서, 주문을 읽는 눈이 다른 데로 가지 않는다. 보여 주기만 한다.
public class PatienceView : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private UiArt art;

    [Header("모양")]
    [Tooltip("막대의 한가운데 (판의 가운데가 0)")]
    [SerializeField] private Vector2 position = new Vector2(20f, 20f);        // TODO(임시)
    [SerializeField] private Vector2 size = new Vector2(350f, 22f);           // TODO(임시)
    [SerializeField, Min(0f)] private float edge = 4f;                        // TODO(임시)
    [SerializeField, Min(1f)] private float faceSize = 46f;                   // TODO(임시)
    [SerializeField] private Color edgeColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color emptyColor = new Color(0.55f, 0.47f, 0.36f);
    [SerializeField] private Color calmColor = new Color(0.42f, 0.68f, 0.3f);
    [SerializeField] private Color urgentColor = new Color(0.84f, 0.16f, 0.1f);
    [Tooltip("급할 때 얼굴이 두근거리는 크기와 빠르기(1초에 몇 번)")]
    [SerializeField, Min(0f)] private float beat = 0.18f;                     // TODO(임시)
    [SerializeField, Min(0f)] private float beatsPerSecond = 2.5f;            // TODO(임시)

    private RectTransform bar;
    private Image fill;
    private Image face;

    private void Awake()
    {
        bar = TempUi.CreateImage(transform, "PatienceBar", position, size + Vector2.one * edge * 2f, edgeColor).rectTransform;
        TempUi.CreateImage(bar, "Empty", Vector2.zero, size, emptyColor);
        fill = TempUi.CreateImage(bar, "Fill", new Vector2(-size.x / 2f, 0f), size, calmColor);
        fill.rectTransform.pivot = new Vector2(0f, 0.5f);
        face = UiArt.NewPicture(bar, "Face", new Vector2(-size.x / 2f - faceSize / 2f, 0f), Vector2.one * faceSize, art.FaceHappy);
        bar.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        LunchGuest front = run.Guests.Front;
        bar.gameObject.SetActive(front != null);
        if (front == null)
            return;

        bool urgent = front.Patience < run.UrgentPatience;
        fill.rectTransform.sizeDelta = new Vector2(size.x * front.Patience, size.y);
        fill.color = urgent ? urgentColor : calmColor;
        face.sprite = urgent ? art.FaceHungry : art.FaceHappy;
        float pulse = urgent ? Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI * beatsPerSecond)) : 0f;
        face.rectTransform.localScale = Vector3.one * (1f + beat * pulse);
    }
}
