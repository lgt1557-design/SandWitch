using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 축제 대결의 화면: 주문서와 내 샌드위치 사이의 밀어내기 막대와 그 오른쪽의 남은 시간. (시안 Docs/UI/축제대결_정한안_시안.html)
// 왼쪽 빨강이 상대, 오른쪽 파랑이 나다. 내가 앞서면 가운데 손잡이가 상대 쪽으로 밀린다. 결과 판은 PlaytestView가 띄운다.
// 보여 주기만 한다. 점수는 PlaytestRun의 Duel에서 읽는다.
[RequireComponent(typeof(RectTransform))]
public class FairView : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;
    [SerializeField] private Font font;

    [Header("자리 (화면 가운데 위에서, 1920x1080)")]
    [SerializeField] private Vector2 barAt = new Vector2(0f, -325f);
    [SerializeField] private Vector2 barSize = new Vector2(560f, 54f);   // 왼쪽 끝이 콤보 도장에 닿지 않는 너비
    [SerializeField] private Vector2 clockAt = new Vector2(356f, -325f);
    [SerializeField] private Vector2 clockSize = new Vector2(124f, 54f);
    [SerializeField] private Vector2 knobSize = new Vector2(34f, 72f);

    [Header("모양")]
    [SerializeField] private Color rivalColor = new Color32(0xb3, 0x3a, 0x3e, 0xff);
    [SerializeField] private Color myColor = new Color32(0x3e, 0x63, 0xa0, 0xff);
    [SerializeField] private Color paperColor = new Color32(0xf6, 0xe8, 0xc8, 0xff);
    [SerializeField] private Color edgeColor = new Color32(0x1c, 0x13, 0x0e, 0xff);
    [SerializeField] private Color inkColor = new Color32(0x3d, 0x28, 0x14, 0xff);
    [SerializeField] private Color hurryColor = new Color(0.76f, 0.16f, 0.1f);
    [Tooltip("남은 시간이 이보다 적으면 빨갛게 (초)")]
    [SerializeField, Min(0f)] private float hurrySeconds = 10f;      // TODO(임시)
    [Tooltip("손잡이가 새 자리까지 밀리는 빠르기. 클수록 빠르다")]
    [SerializeField, Min(0.1f)] private float pushSpeed = 9f;        // TODO(임시)
    [Tooltip("점수가 오른 쪽의 글자가 커지는 만큼")]
    [SerializeField, Range(0f, 1f)] private float popSize = 0.25f;   // TODO(임시)

    private const float Edge = 4f, KnobRadius = 9f, PopSeconds = 0.25f;
    private const int ScoreText = 34, ClockText = 36;

    private GameObject box;
    private RectTransform rivalFill, myFill, knob;
    private Text rivalScore, myScore, clock;
    private FairDuel shown;
    private int shownRival, shownMine;
    private float push;   // 지금 보이는 밀린 정도

    private void Awake()
    {
        var area = new GameObject("Duel", typeof(RectTransform));
        box = area;
        var rect = (RectTransform)area.transform;
        rect.SetParent(transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.sizeDelta = Vector2.zero;

        Image bar = NewPaper("Bar", barAt, barSize, out RectTransform inside);
        rivalFill = NewFill(inside, "Rival", rivalColor);
        myFill = NewFill(inside, "Mine", myColor);
        TempUi.CreateImage(inside, "Middle", Vector2.zero, new Vector2(4f, inside.sizeDelta.y), new Color(edgeColor.r, edgeColor.g, edgeColor.b, 0.33f));
        knob = TempUi.CreateRounded(bar.transform, "Knob", Vector2.zero, knobSize, KnobRadius, edgeColor).rectTransform;
        TempUi.CreateRounded(knob, "Face", Vector2.zero, knobSize - Vector2.one * Edge * 2f, KnobRadius - Edge, paperColor);
        rivalScore = NewScore(bar.transform, "RivalScore", TextAnchor.MiddleLeft, 0f, 18f);
        myScore = NewScore(bar.transform, "MyScore", TextAnchor.MiddleRight, 1f, -18f);

        NewPaper("Clock", clockAt, clockSize, out RectTransform paper);
        clock = TempUi.CreateText(paper, "Time", Vector2.zero, paper.sizeDelta, ClockText, TextAnchor.MiddleCenter, font, inkColor);
        box.SetActive(false);
    }

    // 먹색 테두리를 두른 네모
    private Image NewPaper(string paperName, Vector2 position, Vector2 size, out RectTransform inside)
    {
        Image edge = TempUi.CreateImage(box.transform, paperName, position, size, edgeColor);
        inside = TempUi.CreateImage(edge.transform, "Inside", Vector2.zero, size - Vector2.one * Edge * 2f, paperColor).rectTransform;
        return edge;
    }

    private static RectTransform NewFill(Transform parent, string fillName, Color color)
    {
        RectTransform fill = TempUi.CreateImage(parent, fillName, Vector2.zero, Vector2.zero, color).rectTransform;
        fill.offsetMin = fill.offsetMax = Vector2.zero;
        return fill;
    }

    // 글자가 커질 때 막대 밖으로 나가지 않게 제 쪽 끝을 잡고 커진다
    private Text NewScore(Transform parent, string textName, TextAnchor anchor, float side, float inset)
    {
        Text text = TempUi.CreateText(parent, textName, Vector2.zero, new Vector2(200f, barSize.y), ScoreText, anchor, font, Color.white);
        RectTransform rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(side, 0.5f);
        rect.anchoredPosition = new Vector2(inset, 0f);
        return text;
    }

    private void OnDestroy()
    {
        rivalScore.transform.DOKill();
        myScore.transform.DOKill();
    }

    private void LateUpdate()
    {
        FairDuel duel = run.Duel;
        bool on = duel != null && run.State == PlaytestState.Playing && !run.IsPaused;
        if (box.activeSelf != on)
            box.SetActive(on);
        if (!on)
            return;
        if (duel != shown)
        {
            shown = duel;
            shownRival = shownMine = 0;
            push = 0f;
        }
        Pop(rivalScore, duel.RivalScore, ref shownRival);
        Pop(myScore, duel.MyScore, ref shownMine);

        push = Mathf.Lerp(push, duel.Push, 1f - Mathf.Exp(-pushSpeed * Time.deltaTime));
        float inner = barSize.x - Edge * 2f, at = -push * (barSize.x / 2f - knobSize.x);
        float share = 0.5f + at / inner;
        rivalFill.anchorMin = Vector2.zero;
        rivalFill.anchorMax = new Vector2(share, 1f);
        myFill.anchorMin = new Vector2(share, 0f);
        myFill.anchorMax = Vector2.one;
        knob.anchoredPosition = new Vector2(at, 0f);

        int seconds = Mathf.CeilToInt(duel.TimeLeft);
        clock.text = $"{seconds / 60}:{seconds % 60:00}";
        clock.color = duel.TimeLeft <= hurrySeconds ? hurryColor : inkColor;
    }

    private void Pop(Text text, int score, ref int before)
    {
        text.text = score.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
        if (score > before)
        {
            text.transform.DOKill();
            text.transform.localScale = Vector3.one * (1f + popSize);
            text.transform.DOScale(1f, PopSeconds);
        }
        before = score;
    }
}
