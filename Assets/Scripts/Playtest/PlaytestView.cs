using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

// 플레이테스트 화면 (기획서 3.3). 글은 번역표(GameText)에서 읽는다.
//  - 플레이 중: 위 왼쪽에 Esc 쪽지(설정). 튜토리얼에서만 그 아래에 몇 번째 샌드위치인지. 라운드와 점수는 결과 화면에만 나온다. 설정창이 뜨면 주문서도 숨긴다(멈춰 놓고 미리 읽지 못하게)
//  - 제목 화면은 TitleView가 보여 준다. 그 밖(감사·설정·결과, 확인용 칸 수와 라운드 고르기): 가운데 양피지 판만. 제조 화면 UI는 숨긴다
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
    [Tooltip("제목 화면의 장면 위에서는 왼쪽의 마녀 얼굴을 가리지 않게 판을 이만큼 오른쪽에 둔다")]
    [SerializeField] private float besideWitchX = 300f;   // 더 크면 16:10 화면에서 설정 종이가 잘린다
    [SerializeField] private Vector2 binButtonSize = new Vector2(170f, 130f);
    [SerializeField, Min(1)] private int binButtonTextSize = 64;

    private static readonly Vector2 TagSize = new Vector2(156f, 84f);
    private const float TagTop = -22f;    // 주문서가 걸린 밧줄 바로 아래
    private const float TagTextY = -5f;   // 집게를 피해 조금 아래

    private Image progressTag;   // 튜토리얼에서 몇 번째 샌드위치인지
    private Text progressText;
    private Image dim;
    private Image panel;
    private GameObject binChoice;     // 칸 수 버튼들
    private GameObject roundChoice;   // 라운드 버튼들과 Back
    private Text panelText;
    private bool waitingResult;   // 라운드는 끝났지만 결과 판을 아직 띄우지 않는다

    private PlaytestSettings settings;
    private PlaytestNameField nameField;
    private ShopSlotsView slots;
    private Button settingsButton;   // 플레이 중 위 왼쪽
    private Text backText;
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

        EpisodesView.Create(transform, font, run, art);
        EndlessView.Create(transform, font, run, art);   // 설정창과 결과 판이 그 위에 오게 먼저 만든다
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

        panel = art.NewHangingPaper(transform, "PlaytestPanel", panelPadding);

        panelText = NewPanelText("Text", panelTextColor);
        settings = PlaytestSettings.Create(panel.transform, font, 42, panelTextColor, art,
            new (string, Color, System.Action)[] { ("button.back", PlaytestSettings.StartColor, run.Continue) },
            new (string key, Color, System.Action)[]
            {
                ("button.resume", PlaytestSettings.StartColor, () => run.SetPaused(false)),
                ("button.retry", PlaytestSettings.ButtonColor, run.Retry),
                ("button.quit", PlaytestSettings.QuitColor, run.Quit),
            });
        slots = ShopSlotsView.Create(panel.transform, font, 42, panelTextColor, art, run);
        nameField = PlaytestNameField.Create(panel.transform, font, 54, panelTextColor, run);
        nameField.gameObject.SetActive(false);
        BuildChoices();
        hintText = NewPanelText("Hint", hintColor);
    }

    // 고를 수 있는 칸 수와 라운드만큼 버튼을 한 줄씩. 칸 수를 누르면 라운드를 고르고, 라운드를 누르면 바로 시작한다.
    private void BuildChoices()
    {
        binChoice = NewChoiceRow("BinChoice");
        for (int i = 0; i < run.Rules.Levels.Count; i++)
        {
            if (run.Rules.Levels[i].HasOwnKeys)
                continue;   // 끝없는 배고픔의 라운드에만 쓰는 칸
            int index = i;
            NewChoice(binChoice, run.Rules.Levels[i].BinCount.ToString(), binButtonTextSize, () => run.ChooseBins(index));
        }
        roundChoice = NewChoiceRow("RoundChoice");
        for (int i = 0; i < run.Rules.Rounds.Count; i++)
        {
            int index = i;
            NewChoice(roundChoice, (i + 1).ToString(), binButtonTextSize, () => run.ChooseRound(index));
        }
        backText = NewChoice(roundChoice, "Back", binButtonTextSize * 2 / 3, run.BackToBins);
    }

    private Text NewChoice(GameObject parent, string label, int textSize, System.Action onClick) =>
        PlaytestSettings.CreateButton(parent.transform, label, Vector2.zero, binButtonSize, PlaytestSettings.ButtonColor, art.Button, font, textSize, onClick).GetComponentInChildren<Text>();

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
        GameText.Changed += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        GameText.Changed -= Refresh;
        if (run != null)
            run.Changed -= Refresh;
    }

    private void Update()
    {
        if (waitingResult && run.ResultReady)
            Refresh();
        if (run.LastBite && settingsButton.gameObject.activeSelf)
            settingsButton.gameObject.SetActive(false);   // 이때는 열리지 않고, 다가간 마녀를 가린다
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
        progressText.text = GameText.Get("progress", run.OrderNumber, run.Rules.TutorialStages.Count);
        bool showPanel = !playing && !waitingResult && run.State is not (PlaytestState.Title or PlaytestState.Episodes or PlaytestState.Talking or PlaytestState.Fainting);   // 대화는 WitchTalkView가, 쓰러지는 장면은 FaintScene이 보여 준다
        dim.gameObject.SetActive(showPanel && !run.WitchFull);
        panel.gameObject.SetActive(showPanel);
        panel.rectTransform.anchoredPosition = new Vector2(run.AtTitle ? besideWitchX : 0f, 0f);
        panelText.text = run.State switch
        {
            PlaytestState.Thanks => GameText.Get("thanks"),
            PlaytestState.Settings or PlaytestState.Playing => $"<b>{GameText.Get("settings.title")}</b>",
            PlaytestState.Naming => GameText.Get("name.title"),
            PlaytestState.Saves => $"<b>{GameText.Get("button.saves")}</b>",
            PlaytestState.ChooseBins => GameText.Get("choose.bins"),
            PlaytestState.ChooseRound => GameText.Get("choose.round", run.Level.BinCount),
            PlaytestState.RoundResult or PlaytestState.Finished => BuildResult(),
            _ => ""
        };
        settings.gameObject.SetActive(run.State == PlaytestState.Settings || run.IsPaused);
        slots.gameObject.SetActive(run.State == PlaytestState.Saves);
        nameField.gameObject.SetActive(run.State == PlaytestState.Naming);
        settings.ShowButtons(inGame: run.IsPaused);
        binChoice.SetActive(run.State == PlaytestState.ChooseBins);
        backText.text = GameText.Get("button.back");
        roundChoice.SetActive(run.State == PlaytestState.ChooseRound);

        string next = run.State switch
        {
            PlaytestState.Thanks => "hint.continue",
            PlaytestState.Naming => "hint.name",
            PlaytestState.RoundResult => run.InTutorial ? "hint.continue" : "hint.next",
            PlaytestState.Finished => run.Endless != null ? "hint.endless" : run.Cleared ? "hint.continue" : "hint.retry",
            PlaytestState.Playing when run.IsPaused && run.IsAway => EpisodePlay.IsOn ? "episode.quit" : run.InFair ? "fair.quit" : "villa.quit",   // 버튼 아래에 한 줄
            _ => ""   // 설정과 칸 수는 버튼으로 (제목 화면에서 연 설정창은 Enter나 Esc로도 닫힌다)
        };
        hintText.text = next != "" ? GameText.Get(next) : "";
        hintText.gameObject.SetActive(next != "");
    }

    private bool OneRound => run.Rounds.Count == 1;

    private string BuildEndlessResult()
    {
        int seconds = Mathf.FloorToInt(run.Witch.Elapsed);
        var sb = new StringBuilder($"<b>{GameText.Get("result.starved")}</b>\n{(run.Endless.Rules.GivesGifts ? $"{GameText.Get("endless.level", run.Endless.Level)}  ·  {GameText.Get("result.bins", run.Level.BinCount)}" : GameText.Get($"button.{run.Endless.Rules.Id}"))}\n\n");
        sb.AppendLine(GameText.Get("endless.result.time", $"{seconds / 60}:{seconds % 60:00}"));
        sb.AppendLine(GameText.Get("result.sandwiches", run.SandwichesFed));
        sb.AppendLine(GameText.Get("result.score", run.RoundScore));
        if (run.Endless.Owned.Count > 0)
            sb.AppendLine($"<size=32>{string.Join(" · ", run.Endless.Owned.Select(k => $"{EndlessRun.NameOf(k)} {run.Endless.LevelOf(k)}"))}</size>");
        return sb.ToString();
    }

    // 축제의 점수 대결: 누가 이겼나, 두 사람의 점수, 몇 번째 도전인가
    private string BuildDuelResult()
    {
        var sb = new StringBuilder($"<b>{GameText.Get(run.Cleared ? "fair.result.won" : "fair.result.lost")}</b>\n{GameText.Get("result.try", run.Attempt)}\n\n");
        sb.AppendLine(GameText.Get("fair.result.scores", run.Duel.MyScore, run.Duel.RivalScore));
        sb.AppendLine(GameText.Get("result.sandwiches", run.Served));
        if (run.SecondsPerKey > 0f)
            sb.AppendLine(GameText.Get("result.speed", run.SecondsPerKey));
        return sb.ToString();
    }

    // 라운드 하나의 결과
    private string BuildResult()
    {
        if (run.InTutorial)
            return GameText.Get("result.tutorial", run.SecondsPerKey);
        if (run.Endless != null)
            return BuildEndlessResult();
        if (run.Duel != null)
            return BuildDuelResult();
        string title = run.Witch.Result switch
        {
            FeedResult.Full when run.Round.Race => "result.turtle",
            FeedResult.HareWon => "result.hare",
            FeedResult.Full => "result.full",
            FeedResult.Starved => "result.starved",
            _ => "result.time"
        };
        string tries = "  ·  " + GameText.Get("result.try", run.Attempt);
        var sb = new StringBuilder($"<b>{run.TextOf(title)}</b>\n{(OneRound ? "" : GameText.Get("result.round", run.RoundIndex + 1, run.Rounds.Count) + "  ·  ")}{GameText.Get("result.bins", run.Level.BinCount)}{tries}\n\n");
        sb.AppendLine(run.Cleared ? GameText.Get("result.seconds", run.Witch.Elapsed) + (run.BestTime < float.MaxValue ? "  ·  " + GameText.Get("result.best", run.BestTime) : "")
                                  : GameText.Get("result.gauge", run.Witch.Fullness * 100f));
        sb.AppendLine(GameText.Get("result.sandwiches", run.SandwichesFed));
        if (run.SecondsPerKey > 0f)
            sb.AppendLine(GameText.Get("result.speed", run.SecondsPerKey));
        sb.AppendLine(GameText.Get("result.score", run.RoundScore));
        return sb.ToString();
    }
}
