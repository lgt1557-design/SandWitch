using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 화면 왼쪽 위의 가게 열기/마감 버튼. 마우스로 누르거나 Tab을 누른다. 하루에 한 번 열고, 마감하면 새 손님만 안 온다. (Docs/가게_초안.md 8장)
// 왼쪽 판(손질대)이 나와 있으면 가리지 않게 그 오른쪽으로 비켜난다. 조리대는 화면 가운데에 나와서 비켜날 필요가 없다.
public class ShopDoorButton : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private ShopDay day;
    [SerializeField] private CuttingBoard board;
    [SerializeField] private Font font;

    [Header("모양 (화면 가운데가 0)")]
    [SerializeField] private Vector2 position = new Vector2(-790f, 455f);      // TODO(임시)
    [SerializeField] private Vector2 size = new Vector2(250f, 74f);            // TODO(임시)
    [SerializeField, Min(0f)] private float edge = 6f;                         // TODO(임시)
    [SerializeField, Min(1)] private int fontSize = 36;                        // TODO(임시)
    [Tooltip("왼쪽 판이 나오면 오른쪽으로 비켜나는 거리와 걸리는 시간(초)")]
    [SerializeField, Min(0f)] private float asideDistance = 495f;              // TODO(임시)
    [SerializeField, Min(0.01f)] private float asideSeconds = 0.22f;           // TODO(임시)
    [Tooltip("연 뒤 이만큼은 마감을 듣지 않는다(초). 두 번 누른 손이 열자마자 하루 영업을 끝내지 않게")]
    [SerializeField, Min(0f)] private float closeDelay = 1f;                   // TODO(임시)
    [SerializeField] private Color openColor = new Color(0.36f, 0.6f, 0.26f);
    [SerializeField] private Color closeColor = new Color(0.76f, 0.3f, 0.2f);
    [SerializeField] private Color closingColor = new Color(0.5f, 0.44f, 0.36f);
    [SerializeField] private Color edgeColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color textColor = new Color(1f, 0.945f, 0.81f);

    private RectTransform box;
    private Button button;
    private Text label;
    private float aside;         // 0 제자리, 1 다 비켜남
    private float closableAt;   // 이때부터 마감할 수 있다

    private bool CanPress => !run.HandsBusy && (run.IsPreparing || run.IsDoorOpen && Time.time >= closableAt);
    // Tab은 Q 옆이다. 재료 키를 치는 동안 잘못 눌러 하루 영업이 끝나지 않게 듣지 않는다. 마우스로는 언제든 된다.
    private bool HearsTab => board.Here == null && !(run.AtCounter && run.IsOpen);

    private void Awake()
    {
        box = TempUi.CreateImage(transform, "ShopDoorButton", position, size + Vector2.one * edge * 2f, edgeColor).rectTransform;
        label = TempUi.CreateButton(box, "Door", Vector2.zero, size, fontSize, Press);
        label.font = font;
        label.color = textColor;
        button = label.GetComponentInParent<Button>();
    }

    private void Update()
    {
        if (Time.timeScale == 0f)   // 일시정지. 키를 듣지 않는다
            return;
        if (!run.IsDoorOpen)
            closableAt = Time.time + closeDelay;   // 안내를 읽고 나서 열릴 때도 있어서, 열린 때부터 센다
        Keyboard keyboard = Keyboard.current;
        if (HearsTab && keyboard != null && keyboard.tabKey.wasPressedThisFrame && !keyboard.altKey.isPressed)   // Alt+Tab은 창을 바꾸는 키다
            Press();
    }

    private void Press()
    {
        if (!CanPress)
            return;
        if (run.IsPreparing)
            day.OpenShop();
        else
            run.CloseDoor();
    }

    private void LateUpdate()
    {
        box.gameObject.SetActive(run.IsPreparing || run.IsOpen);   // 정산 뒤에는 오늘 다시 열 수 없다
        aside = Mathf.MoveTowards(aside, board.Here != null ? 1f : 0f, Time.deltaTime / asideSeconds);
        box.anchoredPosition = position + Vector2.right * asideDistance * (1f - (1f - aside) * (1f - aside));
        button.interactable = CanPress;
        button.image.color = run.IsPreparing ? openColor : run.IsDoorOpen ? closeColor : closingColor;
        label.text = GameText.Get(run.IsPreparing ? "shop.door.open" : run.IsDoorOpen ? "shop.door.close" : "shop.door.closing")
                   + (CanPress && HearsTab ? "  <size=22>Tab</size>" : "");
    }
}
