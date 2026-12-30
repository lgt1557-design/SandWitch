using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// 가게를 멈췄을 때의 설정 종이. 숲과 같은 종이와 내용(PlaytestSettings)이고 버튼만 계속하기, 시작 화면, 게임 끄기다. 영업 중에 나가려고 하면 정말 나갈지 묻는다.
// 보여 주기만 하고, 멈추고 나가는 일은 ShopPause가 한다. 캔버스의 맨 아래(가장 앞)에 둔다.
[RequireComponent(typeof(RectTransform))]
public class ShopPauseView : MonoBehaviour
{
    [SerializeField] private ShopPause pause;
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;
    [Tooltip("멈춘 동안 숨길 화면: 주문서. 멈춰 놓고 미리 읽지 못하게 (숲과 같음)")]
    [SerializeField] private GameObject[] hideWhilePaused = new GameObject[0];

    [Header("모양 (숲의 PlaytestView와 같은 값)")]
    [SerializeField] private Color dimColor = new Color(0.1f, 0.06f, 0.04f, 0.35f);
    [SerializeField] private Color textColor = new Color(0.25f, 0.16f, 0.08f);
    [SerializeField] private Vector2Int padding = new Vector2Int(56, 40);
    [SerializeField, Min(1)] private int titleSize = 46;
    [SerializeField, Min(1)] private int textSize = 42;

    private static readonly Vector2 ButtonSize = new Vector2(300f, 92f);
    private const float ButtonGap = 40f;

    private Image dim;
    private Text title;
    private PlaytestSettings settings;
    private GameObject askButtons;
    private Text backLabel;
    private Text leaveLabel;

    private void Awake()
    {
        var rect = (RectTransform)transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        dim = TempUi.CreateImage(transform, "PauseDim", Vector2.zero, Vector2.zero, dimColor);
        dim.rectTransform.anchorMin = Vector2.zero;
        dim.rectTransform.anchorMax = Vector2.one;
        dim.raycastTarget = true;   // 뒤의 열기/마감 버튼이 눌리지 않게

        Image paper = art.NewHangingPaper(dim.transform, "PausePaper", padding);
        title = TempUi.CreateText(paper.transform, "Title", Vector2.zero, Vector2.zero, titleSize, TextAnchor.MiddleCenter);
        title.color = textColor;
        title.font = font;
        title.horizontalOverflow = HorizontalWrapMode.Overflow;

        (string, Color, Action) resume = ("button.resume", PlaytestSettings.StartColor, pause.Resume);
        (string, Color, Action) quit = ("button.close", PlaytestSettings.QuitColor, pause.Quit);
        (string, Color, Action) toTitle = ("button.title", PlaytestSettings.ButtonColor, pause.GoToTitle);
        settings = PlaytestSettings.Create(paper.transform, font, textSize, textColor, art,
            new (string, Color, Action)[0], PlaytestRun.CanClose ? new[] { resume, toTitle, quit } : new[] { resume, toTitle });
        settings.ShowButtons(inGame: true);
        BuildAskButtons(paper.transform);
    }

    private void BuildAskButtons(Transform paper)
    {
        askButtons = new GameObject("AskButtons", typeof(RectTransform), typeof(LayoutElement));
        askButtons.transform.SetParent(paper, false);
        var layout = askButtons.GetComponent<LayoutElement>();
        layout.preferredWidth = ButtonSize.x * 2f + ButtonGap;
        layout.preferredHeight = ButtonSize.y;
        float side = (ButtonSize.x + ButtonGap) / 2f;
        backLabel = NewButton(-side, PlaytestSettings.StartColor, pause.CancelLeave);
        leaveLabel = NewButton(side, PlaytestSettings.QuitColor, pause.ConfirmLeave);
    }

    private Text NewButton(float x, Color color, Action click) =>
        PlaytestSettings.CreateButton(askButtons.transform, "", new Vector2(x, 0f), ButtonSize, color, art.Button, font, textSize, click).GetComponentInChildren<Text>();

    private void Start()
    {
        pause.Changed += Refresh;
        GameText.Changed += Refresh;
        dim.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        GameText.Changed -= Refresh;
        if (pause != null)
            pause.Changed -= Refresh;
    }

    private void Refresh()
    {
        dim.gameObject.SetActive(pause.IsPaused);
        foreach (GameObject screen in hideWhilePaused.Where(screen => screen != null))
            screen.SetActive(!pause.IsPaused);
        settings.gameObject.SetActive(!pause.IsAsking);
        askButtons.SetActive(pause.IsAsking);
        title.text = pause.IsAsking ? GameText.Get("shop.quit.ask") : $"<b>{GameText.Get("settings.title")}</b>";
        backLabel.text = GameText.Get("button.back");
        leaveLabel.text = GameText.Get("button.quit");
    }
}
