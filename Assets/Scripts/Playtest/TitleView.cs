using System;
using UnityEngine;
using UnityEngine.UI;

// 제목 화면 (시안 B "숲과 마녀", Docs/UI/제목화면_시안.html). 숲에 앉은 마녀를 왼쪽에 크게, 오른쪽에 제목과 버튼을 보여 준다.
//  - 가게의 세이브가 있으면 Continue와 Saves, 없으면 Start. Episodes는 에피소드 고르기 (숲을 여는 확인용에서는 Saves 대신 New Game). 웹에서는 스스로 끌 수 없어 Quit이 없다
//  - 설정창과 세이브 고르기, 감사 인사가 뜬 동안에도 뒤의 장면은 그대로이고, 제목과 버튼만 숨는다 (판은 PlaytestView)
//  - 게임으로 넘어갈 때 검은 화면이 걷힌다. 입력은 막지 않는다
// 보여 주기만 한다. 누르면 할 일은 PlaytestRun이, 숲과 방은 StagePlace가, 얼굴은 WitchView가 맡는다.
[DefaultExecutionOrder(10)]   // 대화가 끝나고 돌아가는 카메라(WitchTalkView)보다 나중에
[RequireComponent(typeof(RectTransform))]
public class TitleView : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;
    [SerializeField] private WitchView witch;
    [Tooltip("마녀 모델의 뿌리. 카메라가 이 앞에 선다")]
    [SerializeField] private Transform witchModel;
    [Tooltip("마녀 앞을 가려 숨기는 것: 조리대와 그 위의 넝쿨")]
    [SerializeField] private Renderer[] inTheWay = new Renderer[0];
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;
    [SerializeField] private Sprite logo;

    [Header("카메라 (마녀 모델에서, m)")]
    [Tooltip("손이 화면 아래로 잘릴 만큼 가깝다")]
    [SerializeField, Min(0.1f)] private float distance = 2.1f;
    [SerializeField] private float height = 2.2f;
    [Tooltip("마녀가 화면 가운데에서 왼쪽으로 비켜난 거리")]
    [SerializeField] private float left = 0.5f;
    [Tooltip("숲을 보는 방향: 마녀가 앉은 방향에서 옆으로 돌아간 각도")]
    [SerializeField, Range(-90f, 90f)] private float aside = 15f;
    [Tooltip("마녀가 화면 가운데 쪽을 바라보게 돌아앉는 각도")]
    [SerializeField, Range(-90f, 90f)] private float turn = 32f;
    [SerializeField, Range(10f, 90f)] private float fieldOfView = 30f;

    [Header("제목과 버튼 (화면 가운데가 0)")]
    [SerializeField] private Vector2 logoPosition = new Vector2(440f, 250f);
    [SerializeField] private Vector2 logoSize = new Vector2(920f, 330f);
    [SerializeField] private Vector2 firstButton = new Vector2(440f, 10f);
    [SerializeField] private Vector2 buttonSize = new Vector2(380f, 98f);
    [SerializeField, Min(0f)] private float buttonStep = 118f;
    [SerializeField, Min(1)] private int buttonTextSize = 46;
    [Tooltip("게임으로 넘어갈 때 검은 화면이 걷히는 시간")]
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.4f;   // TODO(임시)

    private Camera view;
    private bool showing;
    // 게임 카메라와 마녀의 제자리. 대화가 끝나고 올 때는 둘 다 옮겨져 있어 맨 처음 것을 쓴다
    private Vector3 homePosition;
    private Quaternion homeRotation;
    private float homeFov;
    private float homeClip;
    private Quaternion witchHome;

    private const float HalfGap = 20f;
    private const int HalfTestTextSize = 26;

    private GameObject menu;
    private Button start;
    private Button saves;
    private Button newGame;
    private Button episodes;
    private Button endless;
    private Button sprint;
    private Button settings;
    private Button quit;
    private Image black;
    private float darkness;

    private void Awake()
    {
        view = Camera.main;
        var rect = (RectTransform)transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        menu = new GameObject("Menu", typeof(RectTransform));
        menu.transform.SetParent(transform, false);
        UiArt.NewPicture(menu.transform, "Logo", logoPosition, logoSize, logo).preserveAspect = true;
        start = NewButton("Start", PlaytestSettings.StartColor, run.Continue);
        saves = NewButton("Saves", PlaytestSettings.ButtonColor, run.OpenSaves);
        newGame = NewButton("NewGame", PlaytestSettings.ButtonColor, run.NewGame);
        episodes = NewButton("Episodes", PlaytestSettings.ButtonColor, run.OpenEpisodes);
        endless = NewButton("Endless", PlaytestSettings.ButtonColor, run.StartEndless);
        sprint = NewButton("Sprint", PlaytestSettings.ButtonColor, run.StartSprint);
        settings = NewButton("Settings", PlaytestSettings.ButtonColor, run.OpenSettings);
        quit = NewButton("Quit", PlaytestSettings.QuitColor, run.Quit);

        black = TempUi.CreateImage(transform, "Black", Vector2.zero, Vector2.zero, Color.black);
        black.rectTransform.anchorMin = Vector2.zero;
        black.rectTransform.anchorMax = Vector2.one;
        black.enabled = false;
    }

    private Button NewButton(string label, Color color, Action click) =>
        PlaytestSettings.CreateButton(menu.transform, label, Vector2.zero, buttonSize, color, art.Button, font, buttonTextSize, click);

    private void Start()
    {
        view.transform.GetPositionAndRotation(out homePosition, out homeRotation);
        homeFov = view.fieldOfView;
        homeClip = view.nearClipPlane;
        witchHome = witchModel.rotation;
        run.Changed += Refresh;
        GameText.Changed += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        GameText.Changed -= Refresh;
        if (run != null)
            run.Changed -= Refresh;
    }

    private void Refresh()
    {
        if (showing && !run.AtTitle)
            Finish();   // 알림을 받은 즉시: 바로 이어지는 대화(WitchTalkView)가 게임 카메라의 자리를 기억하게
        menu.SetActive(run.State == PlaytestState.Title);
        bool saved = run.CanContinue;
        int row = 0;
        Place(start, saved ? "button.continue" : "button.start", true);
        Place(saves, "button.saves", saved && run.OpensShop);
        Place(newGame, "button.new", saved && !run.OpensShop);
        Place(episodes, "button.episodes", run.Episodes.Count > 0);
        // 시험용 모드의 버튼까지 다 들어가지 않아서, 그때만 두 개씩 한 줄에 둔다
        Place(endless, "button.endless", PlaytestRun.EndlessOpen);
        if (PlaytestRun.EndlessOpen)
            row--;
        Place(sprint, "button.sprint", PlaytestRun.EndlessOpen);
        Pair(endless, sprint, PlaytestRun.EndlessOpen, HalfTestTextSize);
        Place(settings, "settings.title", true);
        bool share = PlaytestRun.EndlessOpen && PlaytestRun.CanClose;
        if (share)
            row--;
        Place(quit, "button.quit", PlaytestRun.CanClose);
        Pair(settings, quit, share, buttonTextSize - 6);

        void Pair(Button leftOne, Button rightOne, bool share, int halfTextSize)
        {
            Halve(leftOne, -1f, share, halfTextSize);
            Halve(rightOne, 1f, share, halfTextSize);
        }

        void Halve(Button button, float side, bool share, int halfTextSize)
        {
            var rect = (RectTransform)button.transform;
            float width = share ? (buttonSize.x - HalfGap) / 2f : buttonSize.x;
            rect.sizeDelta = new Vector2(width, buttonSize.y);
            button.GetComponentInChildren<Text>().fontSize = share ? halfTextSize : buttonTextSize;
            if (share)
                rect.anchoredPosition += Vector2.right * (side * (width + HalfGap) / 2f);
        }

        void Place(Button button, string key, bool on)
        {
            button.gameObject.SetActive(on);
            if (!on)
                return;
            button.GetComponentInChildren<Text>().text = GameText.Get(key);
            ((RectTransform)button.transform).anchoredPosition = firstButton + Vector2.down * (buttonStep * row++);
        }
    }

    private void LateUpdate()
    {
        if (run.AtTitle)
        {
            if (!showing)
                Begin();
            Frame();
            witch.ShowTitleFace();
        }

        darkness = showing ? 0f : Mathf.MoveTowards(darkness, 0f, Time.deltaTime / fadeSeconds);
        black.enabled = darkness > 0f;
        black.color = new Color(0f, 0f, 0f, darkness);
    }

    private void Begin()
    {
        showing = true;
        witch.SitForTitle();
    }

    private void Frame()
    {
        Quaternion facing = Quaternion.Euler(0f, aside, 0f) * witchHome;
        Vector3 ahead = facing * Vector3.forward;
        Quaternion look = Quaternion.LookRotation(-ahead);
        witchModel.rotation = facing * Quaternion.Euler(0f, -turn, 0f);   // 마주 보므로 화면의 오른쪽이 마녀의 왼쪽이다
        view.transform.SetPositionAndRotation(witchModel.position + ahead * distance + Vector3.up * height + look * Vector3.right * left, look);
        view.fieldOfView = fieldOfView;
        view.nearClipPlane = WitchTalkView.CloseClip;
        Hide(true);
    }

    private void Finish()
    {
        showing = false;
        darkness = 1f;
        view.transform.SetPositionAndRotation(homePosition, homeRotation);
        view.fieldOfView = homeFov;
        view.nearClipPlane = homeClip;
        witchModel.rotation = witchHome;
        Hide(false);
    }

    private void Hide(bool on)
    {
        foreach (Renderer thing in inTheWay)
            thing.forceRenderingOff = on;
    }
}
