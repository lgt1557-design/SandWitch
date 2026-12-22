using System.Text;
using UnityEngine;
using UnityEngine.UI;

// 플레이테스트 화면 (기획서 3.3). 글자는 모두 영어(itch.io).
//  - 플레이 중: 위 왼쪽에 라운드·주문·점수, 위 오른쪽에 설정 버튼. 설정창이 뜨면 주문서도 숨긴다(멈춰 놓고 미리 읽지 못하게)
//  - 그 밖(감사·조작법·설정·칸 수 고르기·결과): 가운데 양피지 판만. 제조 화면 UI는 숨긴다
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
    private GameObject binChoice;   // 칸 수 버튼들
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
        BuildBinChoice();
        hintText = NewPanelText("Hint", hintColor);
    }

    // 고를 수 있는 칸 수만큼 버튼을 한 줄로. 누르면 바로 시작한다.
    private void BuildBinChoice()
    {
        binChoice = new GameObject("BinChoice", typeof(RectTransform));
        binChoice.transform.SetParent(panel.transform, false);
        var row = binChoice.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 28f;
        row.childControlWidth = row.childControlHeight = false;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        for (int i = 0; i < run.Rules.Levels.Count; i++)
        {
            int index = i;
            PlaytestSettings.CreateButton(binChoice.transform, run.Rules.Levels[i].BinCount.ToString(), Vector2.zero, binButtonSize,
                                          PlaytestSettings.ButtonColor, font, binButtonTextSize, () => run.ChooseBins(index));
        }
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
            PlaytestState.ChooseBins => $"<b>How many bins?</b>\n{GameLength()} with the bins you pick",
            PlaytestState.RoundResult => BuildResult(),
            PlaytestState.Finished => BuildFinished(),
            _ => ""
        };
        howTo.gameObject.SetActive(run.State == PlaytestState.Intro);
        settings.gameObject.SetActive(run.State == PlaytestState.Settings || run.IsPaused);
        settings.ShowButtons(inGame: run.IsPaused);
        binChoice.SetActive(run.State == PlaytestState.ChooseBins);

        string next = run.State switch
        {
            PlaytestState.Thanks or PlaytestState.Intro => "continue",
            PlaytestState.RoundResult => "go to the next round",
            PlaytestState.Finished => "play again",
            _ => ""   // 설정과 칸 수는 버튼으로 (시작 전에는 Enter도 된다)
        };
        hintText.text = $"Press <b>Enter</b> to {next}";
        hintText.gameObject.SetActive(next != "");
    }

    private string BuildHud()
    {
        var sb = new StringBuilder();
        string round = OneRound ? "" : $"Round {run.RoundIndex + 1}/{run.Rules.RoundsPerGame}  ·  ";
        sb.AppendLine($"{round}{run.Level.BinCount} bins  ·  Order {run.OrderInRound + 1}/{run.Rules.OrdersPerRound}");
        sb.Append($"Score {run.RoundScore}");
        if (run.LastZoneScore > 0)
            sb.Append($"   +{run.LastZoneScore}");
        return sb.ToString();
    }

    private bool OneRound => run.Rules.RoundsPerGame == 1;
    private string GameLength() => OneRound ? $"{run.Rules.OrdersPerRound} orders" : $"{run.Rules.RoundsPerGame} rounds";

    private string BuildResult() =>
        $"<b>Round {run.RoundIndex + 1}/{run.Rules.RoundsPerGame}</b>  <color=#3f7a1c>Clear!</color>\n\nScore <b>{run.RoundScore}</b>";

    private string BuildFinished()
    {
        var sb = new StringBuilder($"<b>{run.Level.BinCount} bins: clear!</b>\n\n");
        for (int i = 0; i < run.RoundScores.Count && !OneRound; i++)
            sb.AppendLine($"Round {i + 1}: {run.RoundScores[i]}");
        sb.AppendLine($"{(OneRound ? "Score" : "\nTotal")} <b>{run.TotalScore}</b>  ·  Best {run.BestTotalOf(run.LevelIndex)}");
        sb.Append($"\n{run.Rules.ThanksText}");
        return sb.ToString();
    }
}
