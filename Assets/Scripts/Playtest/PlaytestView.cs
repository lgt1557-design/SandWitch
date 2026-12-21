using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

// 플레이테스트 화면 (기획서 3.3). 글자는 모두 영어(itch.io).
//  - 플레이 중: 위 왼쪽에 레벨·단계·점수
//  - 그 밖(감사·소개·안내·결과): 가운데 양피지 판만. 제조 화면 UI는 숨긴다
// 보여 주기만 한다. 정보는 PlaytestRun에서 읽는다.
// TODO(임시): HTML 시안 없이 만든 임시 판 (구현 중 결정 2026-12-21).
[RequireComponent(typeof(RectTransform))]
public class PlaytestView : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;
    [Tooltip("판이 떠 있는 동안 숨길 화면 (제조 화면 UI 묶음)")]
    [SerializeField] private GameObject[] hideOutsidePlay = new GameObject[0];
    [SerializeField] private Font font;

    [Header("모양 (임시)")]
    [SerializeField] private Color panelColor = new Color(0.93f, 0.86f, 0.7f, 0.97f);
    [SerializeField] private Color panelTextColor = new Color(0.25f, 0.16f, 0.08f);
    [SerializeField] private Color hudColor = Color.white;
    [SerializeField] private Vector2 panelSize = new Vector2(900f, 620f);

    private Text hudText;
    private Image panel;
    private Text panelText;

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

        panel = TempUi.CreateImage(transform, "PlaytestPanel", Vector2.zero, panelSize, panelColor);
        panelText = TempUi.CreateText(panel.transform, "Text", Vector2.zero, panelSize - new Vector2(80f, 60f), 30, TextAnchor.MiddleCenter);
        panelText.color = panelTextColor;
        panelText.supportRichText = true;
        panelText.horizontalOverflow = HorizontalWrapMode.Wrap;

        if (font != null)
        {
            hudText.font = font;
            panelText.font = font;
        }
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
        bool playing = run.State == PlaytestState.Playing;
        foreach (GameObject screen in hideOutsidePlay)
            if (screen != null)
                screen.SetActive(playing);

        hudText.text = playing ? BuildHud() : "";
        panel.gameObject.SetActive(!playing);
        panelText.text = run.State switch
        {
            PlaytestState.Thanks => run.Rules.ThanksText + Continue("start"),
            PlaytestState.Intro => run.Rules.IntroText + Continue("begin"),
            PlaytestState.Notice => BuildNotice(),
            PlaytestState.LevelResult => BuildResult(),
            PlaytestState.Finished => BuildFinished(),
            _ => ""
        };
    }

    private static string Continue(string what) => $"\n\n<color=#7a5a2a>Press <b>Enter</b> to {what}</color>";

    private string BuildHud()
    {
        PlaytestLevel level = run.Level;
        var sb = new StringBuilder();
        sb.AppendLine($"Level {run.LevelIndex + 1}/{run.Rules.Levels.Count}  ·  {level.BinCount} bins  ·  Stage {run.Stage}  ·  Order {run.OrderInStage + 1}/{run.Rules.OrdersPerStage}");
        sb.Append($"Score {run.LevelScore}");
        if (level.PassScore > 0)
            sb.Append($" / {level.PassScore}");
        if (run.LastZoneScore > 0)
            sb.Append($"   +{run.LastZoneScore}");
        return sb.ToString();
    }

    // 레벨 시작: 새로 열린 칸과 재료 + 그 단계의 규칙. 단계만 바뀔 때: 그 단계의 규칙.
    private string BuildNotice()
    {
        PlaytestLevel level = run.Level;
        var sb = new StringBuilder();
        if (run.NoticeIsLevelStart)
        {
            sb.AppendLine($"<b>Level {run.LevelIndex + 1}  ·  {level.BinCount} bins</b>");
            if (run.AttemptOf(run.LevelIndex) > 1)
                sb.AppendLine($"Try {run.AttemptOf(run.LevelIndex)}");
            sb.AppendLine();
            string keys = string.Join(" ", run.NewKeys.Select(TypingKeyLayout.Label));
            sb.AppendLine(run.LevelIndex == 0 ? $"Your keys: <b>{keys}</b>" : $"New keys: <b>{keys}</b>");
            sb.AppendLine($"Meat counter: {Names(ZoneType.Meat)}");
            sb.AppendLine($"Vegetable counter: {Names(ZoneType.Vegetable)}");
            if (level.PassScore > 0)
                sb.AppendLine($"\nTarget score: <b>{level.PassScore}</b>");
            sb.AppendLine();
        }
        sb.Append(run.Rules.StageNote(run.Stage));
        sb.Append(Continue("start"));
        return sb.ToString();
    }

    private string Names(ZoneType zone) => string.Join(", ", run.NewIngredients(zone).Select(i => i.DisplayName));

    private string BuildResult()
    {
        PlaytestLevel level = run.Level;
        string verdict = run.LastLevelPassed ? "<color=#3f7a1c>Level clear!</color>" : "<color=#a02a1a>Not quite</color>";
        string target = level.PassScore > 0 ? $"  (target {level.PassScore})" : "";
        string next = run.LastLevelPassed ? "go to the next level" : "try again";
        return $"<b>Level {run.LevelIndex + 1}</b>  {verdict}\n\nScore <b>{run.LevelScore}</b>{target}\nBest {run.BestScoreOf(run.LevelIndex)}  ·  Try {run.AttemptOf(run.LevelIndex)}" + Continue(next);
    }

    private string BuildFinished()
    {
        var sb = new StringBuilder("<b>All levels clear!</b>\n\n");
        int total = 0;
        for (int i = 0; i < run.Rules.Levels.Count; i++)
        {
            int best = run.BestScoreOf(i);
            total += best;
            sb.AppendLine($"Level {i + 1} ({run.Rules.Levels[i].BinCount} bins): {best}");
        }
        sb.Append($"\nTotal <b>{total}</b>\n\n{run.Rules.ThanksText}");
        sb.Append(Continue("play again"));
        return sb.ToString();
    }
}
