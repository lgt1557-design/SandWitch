using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 화면 왼쪽 위의 가게 열기/마감 버튼. 마우스로 누르거나 Tab을 누른다. 하루에 한 번 열고, 마감하면 새 손님만 안 온다. (Docs/가게_초안.md 8장)
// 나무 판에 붙인 작은 종이 문패다. 빨강은 급한 손님과 틀림에만 쓴다. (시안 Docs/UI/가게화면_새단장_시안.html 3번)
// 왼쪽 판(손질대)이 나와 있으면 가리지 않게 그 오른쪽으로 비켜난다. 조리대는 화면 가운데에 나와서 비켜날 필요가 없다.
public class ShopDoorButton : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private ShopDay day;
    [SerializeField] private CuttingBoard board;
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;

    [Header("모양 (화면 가운데가 0)")]
    [SerializeField] private Vector2 signAt = new Vector2(-808f, 478f);        // TODO(임시)
    [SerializeField] private Vector2 signSize = new Vector2(236f, 74f);        // TODO(임시)
    [SerializeField, Min(1)] private int letterSize = 32;                      // TODO(임시)
    [Tooltip("왼쪽 판이 나오면 오른쪽으로 비켜나는 거리와 걸리는 시간(초)")]
    [SerializeField, Min(0f)] private float asideDistance = 700f;              // TODO(임시)
    [SerializeField, Min(0.01f)] private float asideSeconds = 0.22f;           // TODO(임시)
    [Tooltip("연 뒤 이만큼은 마감을 듣지 않는다(초). 두 번 누른 손이 열자마자 하루 영업을 끝내지 않게")]
    [SerializeField, Min(0f)] private float closeDelay = 1f;                   // TODO(임시)
    [Tooltip("글자의 색: 열기, 마감하기, 마감 중")]
    [SerializeField] private Color openInk = new Color(0.25f, 0.48f, 0.11f);
    [SerializeField] private Color closeInk = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color closingInk = new Color(0.5f, 0.4f, 0.27f);

    public event System.Action<bool> Pressed;   // 눌렸다. 참이면 열기, 거짓이면 마감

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
        Image board = art.NewBackedCard(transform, "ShopDoorButton", signAt, signSize, out Image sign);
        UiArt.HangBoard(board, 60f);
        box = board.rectTransform;
        button = TempUi.MakeButton(sign, Press);
        label = TempUi.CreateText(box, "Label", new Vector2(-3f, 3f), signSize - new Vector2(34f, 12f), letterSize, TextAnchor.MiddleCenter, font, closeInk);
        label.Shrink(18);
        GameText.Changed += Write;   // 일시정지 동안에는 이 부품이 꺼져 있어서(ShopPause) LateUpdate가 글을 바꾸지 못한다
    }

    private void OnDestroy() => GameText.Changed -= Write;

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
        bool opening = run.IsPreparing;
        if (opening)
            day.OpenShop();
        else
            run.CloseDoor();
        Pressed?.Invoke(opening);
    }

    private void LateUpdate()
    {
        box.gameObject.SetActive(run.IsPreparing || run.IsOpen);   // 정산 뒤에는 오늘 다시 열 수 없다
        aside = Mathf.MoveTowards(aside, board.Here != null ? 1f : 0f, Time.deltaTime / asideSeconds);
        box.anchoredPosition = signAt + Vector2.right * asideDistance * (1f - (1f - aside) * (1f - aside));
        button.interactable = CanPress;
        label.color = run.IsPreparing ? openInk : run.IsDoorOpen ? closeInk : closingInk;
        Write();
    }

    private void Write()
    {
        label.text = GameText.Get(run.IsPreparing ? "shop.door.open" : run.IsDoorOpen ? "shop.door.close" : "shop.door.closing")
                   + (CanPress && HearsTab ? "  <size=22>Tab</size>" : "");
    }
}
