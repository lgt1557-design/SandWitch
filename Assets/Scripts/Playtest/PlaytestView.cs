using System.Text;
using UnityEngine;
using UnityEngine.UI;

// 플레이테스트 화면 (기획서 3.3). 글자는 모두 영어(itch.io).
//  - 플레이 중: 위 왼쪽에 Esc 쪽지(설정). 튜토리얼에서만 그 아래에 몇 번째 샌드위치인지. 라운드와 점수는 결과 화면에만 나온다. 설정창이 뜨면 주문서도 숨긴다(멈춰 놓고 미리 읽지 못하게)
//  - 그 밖(감사·설정·결과, 확인용 칸 수와 라운드 고르기): 가운데 양피지 판만. 제조 화면 UI는 숨긴다
// 보여 주기만 한다. 정보는 PlaytestRun에서 읽는다.
// 모양은 시안 C (Docs/UI/UI통일_게이지_시안.html).
[RequireComponent(typeof(RectTransform))]
public class PlaytestView : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;
    [Tooltip("판이 떠 있는 동안 숨길 화면 (제조 화면 UI 묶음)")]
    [SerializeField] private GameObject[] hideOutsidePlay = new GameObject[0];
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;

    [Header("모양")]
    [Tooltip("판이 떠 있는 동안 뒤 화면을 어둡게")]
    [SerializeField] private Color dimColor = new Color(0.1f, 0.06f, 0.04f, 0.35f);
    [SerializeField] private Color panelTextColor = new Color(0.25f, 0.16f, 0.08f);
    [SerializeField] private Color hintColor = new Color(0.48f, 0.35f, 0.16f);
    [Tooltip("판의 안쪽 여백. 판 크기는 내용에 맞춰 저절로 정해진다")]
    [SerializeField] private Vector2Int panelPadding = new Vector2Int(56, 40);
    [SerializeField, Min(1)] private int panelTextSize = 46;
    [SerializeField] private Vector2 binButtonSize = new Vector2(170f, 130f);
    [SerializeField, Min(1)] private int binButtonTextSize = 64;

    private static readonly Vector2 TagSize = new Vector2(156f, 84f);
    private const float TagTop = -22f;    // 주문서가 걸린 밧줄 바로 아래
    private const float TagTextY = -5f;   // 집게를 피해 조금 아래
    private static readonly Color CordColor = new Color(0.39f, 0.26f, 0.12f);

    private Image progressTag;   // 튜토리얼에서 몇 번째 샌드위치인지
    private Text progressText;
    private Image dim;
    private Image panel;
    private GameObject binChoice;     // 칸 수 버튼들
    private GameObject roundChoice;   // 라운드 버튼들과 Back
    private Text panelText;
    private bool waitingResult;   // 라운드는 끝났지만 결과 판을 아직 띄우지 않는다
    private PlaytestSettings settings;
    private Button settingsButton;   // 플레이 중 위 왼쪽
    private Text hintText;   // "Press Enter to ..."

    private void Awake()
    {
        var rect = (RectTransform)transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        settingsButton = PlaytestSettings.CreateButton(transform, "Esc", Vector2.zero, TagSize, Color.white, art.Tag, font, 31, () => run.SetPaused(true));
        HangTag((RectTransform)settingsButton.transform, TagTop);
        ColorBlock colors = settingsButton.colors;   // 다른 쪽지와 같은 밝기. 마우스를 올리면 노랗게
        colors.normalColor = colors.selectedColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.9f, 0.62f);
        settingsButton.colors = colors;
        Text label = settingsButton.GetComponentInChildren<Text>();
        label.color = panelTextColor;
        label.rectTransform.anchoredPosition = new Vector2(20f, TagTextY);
        UiArt.NewPicture(settingsButton.transform, "Gear", new Vector2(-40f, TagTextY), new Vector2(40f, 40f), art.Gear);

        progressTag = UiArt.NewPicture(transform, "Progress", Vector2.zero, new Vector2(270f, TagSize.y), art.Tag);
        progressTag.type = Image.Type.Sliced;
        HangTag(progressTag.rectTransform, TagTop - TagSize.y - 10f);   // Esc 아래: 좁은 화면에서도 주문서와 겹치지 않게
        progressText = TempUi.CreateText(progressTag.transform, "Text", new Vector2(-3f, TagTextY), progressTag.rectTransform.sizeDelta, 31, TextAnchor.MiddleCenter);
        progressText.color = panelTextColor;
        progressText.fontStyle = FontStyle.Bold;
        if (font != null)
            progressText.font = font;

        BuildPanel();
    }

    // 화면 왼쪽 위에 쪽지를 집게로 매단다
    private void HangTag(RectTransform hanging, float top)
    {
        hanging.anchorMin = hanging.anchorMax = hanging.pivot = new Vector2(0f, 1f);
        hanging.anchoredPosition = new Vector2(20f, top);
        art.NewClip(hanging, new Vector2(-3f, hanging.sizeDelta.y / 2f - 3f));
    }

    // 위에서부터 글 · 설정 · Enter 안내. 화면마다 필요한 것만 켜고, 판은 켠 것에 맞춰 커지고 작아진다.
    private void BuildPanel()
    {
        dim = TempUi.CreateImage(transform, "PanelDim", Vector2.zero, Vector2.zero, dimColor);
        dim.rectTransform.anchorMin = Vector2.zero;
        dim.rectTransform.anchorMax = Vector2.one;

        panel = TempUi.CreateImage(transform, "PlaytestPanel", Vector2.zero, Vector2.zero, Color.white);
        UiArt.Slice(panel, art.WidePaper);
        AddHanger(0.22f);
        AddHanger(0.78f);
        var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(panelPadding.x, panelPadding.x + 6, panelPadding.y + 10, panelPadding.y + 24);   // 아래는 찢긴 자리와 그늘
        layout.spacing = 34f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        var fit = panel.gameObject.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        panelText = NewPanelText("Text", panelTextColor);
        settings = PlaytestSettings.Create(panel.transform, font, 42, panelTextColor, run, art);
        BuildChoices();
        hintText = NewPanelText("Hint", hintColor);
    }

    // 판을 위에서 매단 끈과 집게. 판의 크기가 바뀌어도 위쪽 끝에 붙어 있다.
    private void AddHanger(float across)
    {
        Image cord = TempUi.CreateImage(panel.transform, "Cord", Vector2.zero, new Vector2(5f, 900f), CordColor);
        cord.rectTransform.pivot = new Vector2(0.5f, 0f);
        Image clip = art.NewClip(panel.transform, new Vector2(0f, -4f));
        foreach (Image part in new[] { cord, clip })
        {
            part.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            part.rectTransform.anchorMin = part.rectTransform.anchorMax = new Vector2(across, 1f);
        }
    }

    // 고를 수 있는 칸 수와 라운드만큼 버튼을 한 줄씩. 칸 수를 누르면 라운드를 고르고, 라운드를 누르면 바로 시작한다.
    private void BuildChoices()
    {
        binChoice = NewChoiceRow("BinChoice");
        for (int i = 0; i < run.Rules.Levels.Count; i++)
        {
            int index = i;
            NewChoice(binChoice, run.Rules.Levels[i].BinCount.ToString(), binButtonTextSize, () => run.ChooseBins(index));
        }
        roundChoice = NewChoiceRow("RoundChoice");
        for (int i = 0; i < run.Rules.Rounds.Count; i++)
        {
            int index = i;
            NewChoice(roundChoice, (i + 1).ToString(), binButtonTextSize, () => run.ChooseRound(index));
        }
        NewChoice(roundChoice, "Back", binButtonTextSize * 2 / 3, run.BackToBins);
    }

    private void NewChoice(GameObject parent, string label, int textSize, System.Action onClick) =>
        PlaytestSettings.CreateButton(parent.transform, label, Vector2.zero, binButtonSize, PlaytestSettings.ButtonColor, art.Button, font, textSize, onClick);

    private GameObject NewChoiceRow(string rowName)
    {
        var choice = new GameObject(rowName, typeof(RectTransform));
        choice.transform.SetParent(panel.transform, false);
        var row = choice.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 28f;
        row.childControlWidth = row.childControlHeight = false;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        return choice;
    }

    private Text NewPanelText(string textName, Color color)
    {
        Text text = TempUi.CreateText(panel.transform, textName, Vector2.zero, Vector2.zero, panelTextSize, TextAnchor.MiddleCenter);
        text.color = color;
        text.supportRichText = true;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        if (font != null)
            text.font = font;
        return text;
    }

    private void Start()
    {
        run.Changed += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        if (run != null)
            run.Changed -= Refresh;
    }

    private void Update()
    {
        if (waitingResult && run.ResultReady)
            Refresh();
    }

    private void Refresh()
    {
        bool playing = run.State == PlaytestState.Playing && !run.IsPaused;
        waitingResult = run.State is PlaytestState.RoundResult or PlaytestState.Finished && !run.ResultReady;
        foreach (GameObject screen in hideOutsidePlay)
            if (screen != null)
                screen.SetActive(playing);

        settingsButton.gameObject.SetActive(playing);
        progressTag.gameObject.SetActive(playing && run.InTutorial);
        progressText.text = $"Sandwich {run.OrderNumber}/{run.Rules.TutorialStages.Count}";
        dim.gameObject.SetActive(!playing && !waitingResult);
        panel.gameObject.SetActive(!playing && !waitingResult);
        panelText.text = run.State switch
        {
            PlaytestState.Thanks => run.Rules.ThanksText,
            PlaytestState.Settings or PlaytestState.Playing => "<b>Settings</b>",
            PlaytestState.ChooseBins => $"<b>How many bins?</b>\nFeed the witch until she is full!",
            PlaytestState.ChooseRound => $"<b>Which round?</b>\n{run.Level.BinCount} bins",
            PlaytestState.RoundResult or PlaytestState.Finished => BuildResult(),
            _ => ""
        };
        settings.gameObject.SetActive(run.State == PlaytestState.Settings || run.IsPaused);
        settings.ShowButtons(inGame: run.IsPaused);
        binChoice.SetActive(run.State == PlaytestState.ChooseBins);
        roundChoice.SetActive(run.State == PlaytestState.ChooseRound);

        string next = run.State switch
        {
            PlaytestState.Thanks => "continue",
            PlaytestState.RoundResult => run.InTutorial ? "meet the witch" : "go to the next round",
            PlaytestState.Finished => run.Cleared ? "play again" : "try again",
            _ => ""   // 설정과 칸 수는 버튼으로 (시작 전에는 Enter도 된다)
        };
        hintText.text = $"Press <b>Enter</b> to {next}";
        hintText.gameObject.SetActive(next != "");
    }

    private bool OneRound => run.Rules.Rounds.Count == 1;

    // 라운드 하나의 결과
    private string BuildResult()
    {
        if (run.InTutorial)
            return $"<b><color=#3f7a1c>Great! You can make sandwiches!</color></b>\n\nSpeed <b>{run.SecondsPerKey:F2}s</b> per key\n\nSomeone is <b>very hungry</b> in the forest...";
        string title = run.Witch.Result switch
        {
            FeedResult.Full when run.Round.Race => "<color=#3f7a1c>The turtle wins! Forest clear!</color>",
            FeedResult.HareWon => "<color=#b03a2e>The hare won the race...</color>",
            FeedResult.Full => "<color=#3f7a1c>She is full! Clear!</color>",
            FeedResult.Starved => "<color=#b03a2e>She is starving...</color>",
            _ => "<color=#b03a2e>Time's up! She is still hungry...</color>"
        };
        var sb = new StringBuilder($"<b>{title}</b>\n{(OneRound ? "" : $"Round {run.RoundIndex + 1}/{run.Rules.Rounds.Count}  ·  ")}{run.Level.BinCount} bins  ·  Try {run.Attempt}\n\n");
        sb.AppendLine(run.Cleared ? $"Time <b>{run.Witch.Elapsed:F0}s</b>{(run.BestTime < float.MaxValue ? $"  ·  Best {run.BestTime:F0}s" : "")}" : $"Gauge <b>{run.Witch.Fullness * 100f:F0}%</b>");
        sb.AppendLine($"Sandwiches <b>{run.SandwichesFed}</b>");
        if (run.SecondsPerKey > 0f)
            sb.AppendLine($"Speed <b>{run.SecondsPerKey:F2}s</b> per key");
        sb.AppendLine($"Score <b>{run.RoundScore}</b>");

        if (run.State == PlaytestState.Finished && run.Cleared)
            sb.Append($"\n{run.Rules.ThanksText}");
        return sb.ToString();
    }
}
