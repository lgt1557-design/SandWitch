using System.Text;
using UnityEngine;
using UnityEngine.UI;

// 플레이테스트 화면 (기획서 3.3). 글자는 모두 영어(itch.io).
//  - 플레이 중: 위 왼쪽에 라운드·주문·점수, 위 오른쪽에 설정 버튼. 설정창이 뜨면 주문서도 숨긴다(멈춰 놓고 미리 읽지 못하게)
//  - 그 밖(감사·조작법·설정·칸 수와 라운드 고르기·결과): 가운데 양피지 판만. 제조 화면 UI는 숨긴다
// 보여 주기만 한다. 정보는 PlaytestRun에서 읽는다.
// TODO(임시): HTML 시안 없이 만든 임시 판 (구현 중 결정 2026-12-21).
[RequireComponent(typeof(RectTransform))]
public class PlaytestView : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;
    [Tooltip("판이 떠 있는 동안 숨길 화면 (제조 화면 UI 묶음)")]
    [SerializeField] private GameObject[] hideOutsidePlay = new GameObject[0];
    [SerializeField] private Font font;
    [Tooltip("조작법 그림의 재료 아이콘")]
    [SerializeField] private BinFoodLook look;

    [Header("모양 (임시)")]
    [SerializeField] private Color panelColor = new Color(0.93f, 0.86f, 0.7f, 0.97f);
    [SerializeField] private Color panelTextColor = new Color(0.25f, 0.16f, 0.08f);
    [SerializeField] private Color hintColor = new Color(0.48f, 0.35f, 0.16f);
    [SerializeField] private Color hudColor = Color.white;
    [Tooltip("판의 안쪽 여백. 판 크기는 내용에 맞춰 저절로 정해진다")]
    [SerializeField] private Vector2Int panelPadding = new Vector2Int(56, 40);
    [SerializeField, Min(1)] private int panelTextSize = 46;
    [SerializeField] private Vector2 binButtonSize = new Vector2(170f, 130f);
    [SerializeField, Min(1)] private int binButtonTextSize = 64;

    private Text hudText;
    private Image panel;
    private GameObject binChoice;     // 칸 수 버튼들
    private GameObject roundChoice;   // 라운드 버튼들과 Back
    private Text panelText;
    private PlaytestHowTo howTo;
    private PlaytestSettings settings;
    private Button settingsButton;   // 플레이 중 위 오른쪽
    private Text hintText;   // "Press Enter to ..."

    private void Awake()
    {
        var rect = (RectTransform)transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        hudText = TempUi.CreateText(transform, "PlaytestHud", Vector2.zero, new Vector2(700f, 120f), 26, TextAnchor.UpperLeft);
        var hudRect = (RectTransform)hudText.transform;
        hudRect.anchorMin = hudRect.anchorMax = hudRect.pivot = new Vector2(0f, 1f);
        hudRect.anchoredPosition = new Vector2(24f, -20f);
        hudText.color = hudColor;
        var shadow = hudText.gameObject.AddComponent<Shadow>();
        shadow.effectDistance = new Vector2(2f, -2f);

        settingsButton = PlaytestSettings.CreateButton(transform, "Settings (Esc)", new Vector2(-150f, -52f), new Vector2(252f, 60f),
                                                       PlaytestSettings.ButtonColor, font, 30, () => run.SetPaused(true));
        var buttonRect = (RectTransform)settingsButton.transform;
        buttonRect.anchorMin = buttonRect.anchorMax = Vector2.one;

        BuildPanel();

        if (font != null)
            hudText.font = font;
    }

    // 위에서부터 글 · 조작법 그림 · 설정 · Enter 안내. 화면마다 필요한 것만 켜고, 판은 켠 것에 맞춰 커지고 작아진다.
    private void BuildPanel()
    {
        panel = TempUi.CreateImage(transform, "PlaytestPanel", Vector2.zero, Vector2.zero, panelColor);
        var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(panelPadding.x, panelPadding.x, panelPadding.y, panelPadding.y);
        layout.spacing = 34f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        var fit = panel.gameObject.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        panelText = NewPanelText("Text", panelTextColor);
        howTo = PlaytestHowTo.Create(panel.transform, font, panelTextColor, look, run.Rules.Levels[0].MeatBins);
        settings = PlaytestSettings.Create(panel.transform, font, 42, panelTextColor, run);
        BuildChoices();
        hintText = NewPanelText("Hint", hintColor);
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
        PlaytestSettings.CreateButton(parent.transform, label, Vector2.zero, binButtonSize, PlaytestSettings.ButtonColor, font, textSize, onClick);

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

    // 앞 라운드를 건너뛰면 결과 화면의 안내를 못 보므로, 고르는 화면에 라운드마다의 안내를 모아 보여 준다.
    private string BuildRoundChoice()
    {
        var sb = new StringBuilder($"<b>Which round?</b>\n{run.Level.BinCount} bins");
        for (int i = 0; i < run.Rules.Rounds.Count; i++)
            if (run.Rules.Rounds[i].Notice != "")
                sb.Append($"\n<size={panelTextSize * 3 / 4}>Round {i + 1}  {run.Rules.Rounds[i].Notice}</size>");
        return sb.ToString();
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

    private void Refresh()
    {
        bool playing = run.State == PlaytestState.Playing && !run.IsPaused;
        foreach (GameObject screen in hideOutsidePlay)
            if (screen != null)
                screen.SetActive(playing);

        settingsButton.gameObject.SetActive(playing);
        hudText.text = playing ? BuildHud() : "";
        panel.gameObject.SetActive(!playing);
        panelText.text = run.State switch
        {
            PlaytestState.Thanks => run.Rules.ThanksText,
            PlaytestState.Intro => run.Rules.IntroText,
            PlaytestState.Settings or PlaytestState.Playing => "<b>Settings</b>",
            PlaytestState.ChooseBins => $"<b>How many bins?</b>\nFeed the witch until she is full!",
            PlaytestState.ChooseRound => BuildRoundChoice(),
            PlaytestState.RoundResult or PlaytestState.Finished => BuildResult(),
            _ => ""
        };
        howTo.gameObject.SetActive(run.State == PlaytestState.Intro);
        settings.gameObject.SetActive(run.State == PlaytestState.Settings || run.IsPaused);
        settings.ShowButtons(inGame: run.IsPaused);
        binChoice.SetActive(run.State == PlaytestState.ChooseBins);
        roundChoice.SetActive(run.State == PlaytestState.ChooseRound);

        string next = run.State switch
        {
            PlaytestState.Thanks or PlaytestState.Intro => "continue",
            PlaytestState.RoundResult => "go to the next round",
            PlaytestState.Finished => run.Cleared ? "play again" : "try again",
            _ => ""   // 설정과 칸 수는 버튼으로 (시작 전에는 Enter도 된다)
        };
        hintText.text = $"Press <b>Enter</b> to {next}";
        hintText.gameObject.SetActive(next != "");
    }

    private string BuildHud()
    {
        var sb = new StringBuilder();
        string round = OneRound ? "" : $"Round {run.RoundIndex + 1}/{run.Rules.Rounds.Count}  ·  ";
        sb.AppendLine($"{round}{run.Level.BinCount} bins  ·  Order {Mathf.Max(1, run.OrderNumber)}  ·  Try {run.Attempt}");
        sb.Append($"Score {run.RoundScore}");
        return sb.ToString();
    }

    private bool OneRound => run.Rules.Rounds.Count == 1;

    // 라운드 하나의 결과와, 이어서 할 라운드의 안내 한 줄.
    private string BuildResult()
    {
        string title = run.Witch.Result switch
        {
            FeedResult.Full when run.Round.Race => "<color=#3f7a1c>What a sandwich! Forest clear!</color>",
            FeedResult.Dust => "<color=#b03a2e>Yuck! She ate metal dust!</color>",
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
        {
            sb.Append($"\n{run.Rules.ThanksText}");
            return sb.ToString();
        }
        PlaytestRound next = run.Cleared ? run.NextRound : run.Round;
        // 경주를 이긴 뒤에 졌으면 경주 안내 대신, 왜 졌고 어디부터 하는지
        string notice = !run.Cleared && run.RaceWon
            ? (run.Witch.Result == FeedResult.Dust ? "That was not your axe. Honest cooks say no!\n" : "") + "The race is won. Start again from the axe."
            : next.Notice;
        if (notice != "")
            sb.Append($"\n<color=#b03a2e><b>{notice}</b></color>");
        return sb.ToString();
    }
}
