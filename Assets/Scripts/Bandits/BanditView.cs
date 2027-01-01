using System;
using UnityEngine;
using UnityEngine.UI;

// 강도단 먹이기의 화면: 자리마다 발밑의 게이지, 고른 자리의 노란 괄호와 화살표, 주문서 왼쪽의 남은 시간과 벌레를 쫓는 키, 끝난 뒤의 결과 종이. (시안 Docs/UI/강도단먹이기_정한안_시안.html)
// 보여 주기만 한다. 정보는 BanditRun의 Feast에서 읽는다. 글은 번역표의 "feast."에 있다.
[RequireComponent(typeof(RectTransform))]
public class BanditView : MonoBehaviour
{
    [SerializeField] private BanditRun run;
    [SerializeField] private BanditCrew crew;
    [Tooltip("가게를 비추는 카메라")]
    [SerializeField] private Camera view;
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;

    [Header("게이지")]
    [SerializeField] private Vector2 bossSize = new Vector2(290f, 52f);      // TODO(임시): 시안의 값
    [SerializeField] private Vector2 minionSize = new Vector2(236f, 42f);    // TODO(임시): 시안의 값
    [Tooltip("앉는 자리에서 잰 게이지의 자리(m). 앞의 상 위다")]
    [SerializeField] private Vector3 gaugeFrom = new Vector3(0f, 0.75f, 0.75f);   // TODO(임시)
    [Tooltip("앉는 자리에서 화살표까지의 높이(m). 대장은 모자까지 커서 더 높다")]
    [SerializeField, Min(0f)] private float arrowHeight = 1.85f;             // TODO(임시)
    [SerializeField, Min(0f)] private float bossArrowHeight = 2.1f;          // TODO(임시)
    [SerializeField] private Color edgeColor = new Color(0.11f, 0.075f, 0.055f);
    [SerializeField] private Color emptyColor = new Color(0.55f, 0.47f, 0.36f);
    [SerializeField] private Color bossColor = new Color(0.85f, 0.51f, 0.17f);
    [SerializeField] private Color minionColor = new Color(0.88f, 0.65f, 0.23f);
    [SerializeField] private Color fullColor = new Color(0.36f, 0.6f, 0.25f);
    [SerializeField] private Color dangerColor = new Color(0.85f, 0.22f, 0.18f);
    [SerializeField] private Color blinkColor = new Color(1f, 0.42f, 0.29f);
    [SerializeField] private Color pickColor = new Color(1f, 0.85f, 0.25f);

    [Header("남은 시간과 벌레를 쫓는 키 (화면 왼쪽 위에서, 1920x1080)")]
    [SerializeField] private Vector2 clockAt = new Vector2(415f, -63f);      // TODO(임시): 가장 넓은 주문서를 가리지 않는 자리
    [SerializeField] private Vector2 chaseAt = new Vector2(415f, -147f);     // TODO(임시)
    [Tooltip("남은 시간이 이보다 적으면 빨갛게 (초)")]
    [SerializeField, Min(0f)] private float hurrySeconds = 15f;              // TODO(임시)

    private static readonly Color InkColor = new Color(0.24f, 0.157f, 0.078f);
    private const float Edge = 5f, BlinksPerSecond = 2f;

    private class Gauge
    {
        public RectTransform Box;
        public RectTransform Fill;
        public Image Paint;
    }

    private RectTransform playing;     // 판이 도는 동안 보이는 것
    private Gauge[] gauges = Array.Empty<Gauge>();
    private RectTransform pick;        // 고른 자리의 괄호. 그 게이지를 따라다닌다
    private Text left, right;
    private Text arrow;
    private Text clock;
    private GameObject chase;
    private Image paper;
    private Text result, hint;

    private void Awake()
    {
        playing = (RectTransform)new GameObject("Playing", typeof(RectTransform)).transform;
        playing.SetParent(transform, false);
        playing.anchorMin = Vector2.zero;
        playing.anchorMax = Vector2.one;
        playing.offsetMin = playing.offsetMax = Vector2.zero;

        gauges = new Gauge[run.Rules.Numbers.Seats + 1];
        for (int i = 0; i < gauges.Length; i++)
            gauges[i] = NewGauge(i == BanditFeast.Boss ? bossSize : minionSize);
        NewDangerMark(gauges[BanditFeast.Boss]);

        pick = (RectTransform)new GameObject("Pick", typeof(RectTransform)).transform;
        pick.SetParent(playing, false);
        left = NewMark(pick, "[", 70);
        right = NewMark(pick, "]", 70);
        arrow = NewMark(playing, "▼", 54);

        Image tag = NewTag("Clock", clockAt, new Vector2(150f, 70f), art.Tag);
        clock = TempUi.CreateText(tag.transform, "Time", Vector2.zero, tag.rectTransform.sizeDelta, 38, TextAnchor.MiddleCenter, font, InkColor);
        Image key = NewTag("Chase", chaseAt, new Vector2(130f, 62f), art.Key);
        Text label = TempUi.CreateText(key.transform, "Key", new Vector2(0f, 3f), key.rectTransform.sizeDelta, 28, TextAnchor.MiddleCenter, font, InkColor);
        label.text = TypingKeyLayout.Label(TicketBug.ChaseKey);
        chase = key.gameObject;

        paper = art.NewHangingPaper(transform, "FeastResult", new Vector2Int(56, 40));
        result = NewLine("Text", 46, InkColor);
        hint = NewLine("Hint", 36, new Color(0.48f, 0.35f, 0.16f));
        playing.gameObject.SetActive(false);
        paper.gameObject.SetActive(false);
    }

    // 카메라가 움직인 다음에 자리를 읽는다
    private void LateUpdate()
    {
        BanditFeast feast = run.Feast;
        playing.gameObject.SetActive(feast != null && !run.IsOver);
        paper.gameObject.SetActive(run.IsOver && (run.IsWon || !run.IsWaitingForTale));   // 지면 이 자리에서 대사가 나온다
        if (feast == null)
            return;
        if (run.IsOver)
        {
            ShowResult(feast);
            return;
        }
        for (int seat = 0; seat < gauges.Length; seat++)
            Draw(gauges[seat], feast, seat);

        RectTransform chosen = gauges[feast.Selected].Box;
        pick.position = chosen.position;
        float half = chosen.sizeDelta.x / 2f + 20f;
        left.rectTransform.anchoredPosition = new Vector2(-half, 4f);
        right.rectTransform.anchoredPosition = new Vector2(half, 4f);
        arrow.rectTransform.position = OnScreen(crew.SeatAt(feast.Selected).position + Vector3.up * (feast.Selected == BanditFeast.Boss ? bossArrowHeight : arrowHeight));
        arrow.rectTransform.anchoredPosition += Vector2.up * (6f * Mathf.Sin(Time.time * 5f));

        int seconds = Mathf.CeilToInt(feast.TimeLeft);
        clock.text = $"{seconds / 60}:{seconds % 60:00}";
        clock.color = feast.TimeLeft < hurrySeconds ? dangerColor : InkColor;
        chase.SetActive(run.Bug != null && run.Bug.Visible);
    }

    private void Draw(Gauge gauge, BanditFeast feast, int seat)
    {
        gauge.Box.position = OnScreen(crew.SeatAt(seat).TransformPoint(gaugeFrom));
        float fullness = feast.FullnessAt(seat);
        gauge.Fill.anchorMax = new Vector2(fullness, 1f);
        bool isBoss = seat == BanditFeast.Boss;
        bool blink = Mathf.Repeat(Time.time * BlinksPerSecond, 1f) < 0.5f;
        gauge.Paint.color = isBoss ? feast.BossInDanger ? blink ? blinkColor : dangerColor : bossColor
                                   : feast.IsFull(feast.MinionAt(seat)) ? fullColor : minionColor;
    }

    private void ShowResult(BanditFeast feast)
    {
        string title = feast.Result switch
        {
            FeastResult.Won => "feast.result.won",
            FeastResult.Starved => "feast.result.starved",
            _ => "feast.result.time"
        };
        bool won = feast.Result == FeastResult.Won;
        result.text = $"<b>{GameText.Get(title)}</b>\n\n" + (won ? GameText.Get("feast.time_left", Mathf.FloorToInt(feast.TimeLeft)) : feast.Left > 0 ? GameText.Get("feast.left", feast.Left) : GameText.Get("feast.only_boss"));
        hint.text = run.CanGoOn ? GameText.Get(won ? "hint.continue" : "hint.retry") : " ";
    }

    private Vector2 OnScreen(Vector3 at) => view.WorldToScreenPoint(at);

    // ---------- 만들기 ----------

    private Gauge NewGauge(Vector2 size)
    {
        Image box = TempUi.CreateImage(playing, "Gauge", Vector2.zero, size, edgeColor);
        Image empty = TempUi.CreateImage(box.transform, "Empty", Vector2.zero, size - Vector2.one * Edge * 2f, emptyColor);
        Image fill = TempUi.CreateImage(empty.transform, "Fill", Vector2.zero, Vector2.zero, minionColor);
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = Vector2.one;
        fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
        return new Gauge { Box = box.rectTransform, Fill = fill.rectTransform, Paint = fill };
    }

    // 이 아래로 내려가면 위급한 자리의 눈금
    private void NewDangerMark(Gauge gauge)
    {
        float at = run.Rules.Numbers.BossDanger;
        RectTransform mark = TempUi.CreateImage(gauge.Fill.parent, "Danger", Vector2.zero, Vector2.zero, edgeColor).rectTransform;
        mark.anchorMin = new Vector2(at, 0f);
        mark.anchorMax = new Vector2(at, 1f);
        mark.sizeDelta = new Vector2(4f, 0f);
    }

    private Text NewMark(Transform parent, string mark, int size)
    {
        Text text = TempUi.CreateText(parent, mark, Vector2.zero, new Vector2(80f, 80f), size, TextAnchor.MiddleCenter, font, pickColor);
        text.text = mark;
        var outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = edgeColor;
        outline.effectDistance = new Vector2(3f, 3f);
        return text;
    }

    private Image NewTag(string tagName, Vector2 at, Vector2 size, Sprite sprite)
    {
        Image tag = UiArt.NewPicture(playing, tagName, Vector2.zero, size, sprite);
        tag.type = Image.Type.Sliced;
        tag.rectTransform.anchorMin = tag.rectTransform.anchorMax = new Vector2(0f, 1f);
        tag.rectTransform.anchoredPosition = at;
        return tag;
    }

    private Text NewLine(string lineName, int size, Color color)
    {
        Text text = TempUi.CreateText(paper.transform, lineName, Vector2.zero, Vector2.zero, size, TextAnchor.MiddleCenter, font, color);
        text.supportRichText = true;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        return text;
    }
}
