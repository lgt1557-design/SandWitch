using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 안내 화면 (시안 1-A: Docs/UI/게이지안내_라운드질문_시안.html): 화면을 어둡게 하고, 알려 줄 진짜 화면만 비추며 옆에 짧은 글을 단다.
// 무엇을 언제 알려 줄지는 PlaytestRun의 Guide가 정하고, 여기서는 보여 주기만 한다. 글은 번역표(GameText)에서 읽는다.
[RequireComponent(typeof(RectTransform))]
public class PlaytestGuideView : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;
    [SerializeField] private MakingController controller;
    [SerializeField] private TicketView ticket;
    [Tooltip("첫 안내에서 비출 조리대 (고기)")]
    [SerializeField] private CounterKeyGrid counter;
    [SerializeField] private WitchView witch;
    [SerializeField] private TicketBugView bugs;
    [SerializeField] private TurtleRaceView race;
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;

    [Header("모양 (시안 1-A)")]
    [SerializeField] private Color shadeColor = new Color(0.063f, 0.039f, 0.016f, 0.9f);
    [SerializeField] private Color titleColor = new Color(1f, 0.878f, 0.541f);
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color detailColor = new Color(0.945f, 0.894f, 0.784f);
    [SerializeField] private Color keyColor = new Color(0.957f, 0.902f, 0.769f);
    [SerializeField] private Color keyInkColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField, Min(0f)] private float holePadding = 16f;
    [SerializeField, Min(0f)] private float holeRadius = 26f;
    [Tooltip("게이지 안내에서 비출 자리: 마녀와 게이지 (화면 가운데가 0)")]
    [SerializeField] private Rect witchArea = new Rect(-954f, -178f, 534f, 710f);
    [Tooltip("경주 안내에서 비출 자리의 크기: 연못과 두 동물")]
    [SerializeField] private Vector2 pondSize = new Vector2(860f, 320f);
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.15f;

    private const float LineWidth = 4f;
    private const float KeyPressSeconds = 0.2f;
    private const float TitleKeyGap = 30f;
    private const int NoteSize = 46;
    private const int HerbNoteSize = 29;
    private const float BottomRowY = -470f;
    // 게이지 안내의 글: 병이 작아 가리킬 곳이 서로 가까우므로, 글은 제목 아래로 간격을 두고 줄이 비스듬히 잇는다
    private const float GaugeNoteX = 150f;       // 비춘 자리의 오른쪽 끝에서
    private const float GaugeNoteTop = 185f;     // 비춘 자리의 위 끝에서 첫 글까지
    private const float GaugeNoteGap = 140f;
    private static readonly Key[] HerbKeys = { PlaytestRun.SleepyKey, PlaytestRun.ZippyKey };

    // 가리키는 줄 하나와 그 옆의 글
    private class Note
    {
        public Image Line;
        public Text Text;
    }

    private readonly List<Note> notes = new List<Note>();
    private readonly List<Rect> holes = new List<Rect>();
    private readonly Vector3[] corners = new Vector3[4];
    private CanvasGroup group;
    private GuideShade shade;
    private Text title;
    private RectTransform enterRow;   // "Press [Enter] to ..."
    private RectTransform titleKey;   // 제목 끝에 붙는 키. Backspace 안내에서 게이지가 깎일 때 같이 눌린다
    private Text titleKeyText;
    private Text keyText;
    private Text beforeKey;
    private Text afterKey;
    private PlaytestGuide shown;
    private int usedNotes;

    private void Awake()
    {
        var rect = (RectTransform)transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        group = gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;   // 안내 중에도 설정 버튼은 눌린다
        group.alpha = 0f;

        var shadeObject = new GameObject("Shade", typeof(RectTransform), typeof(CanvasRenderer));
        shadeObject.transform.SetParent(transform, false);
        shade = shadeObject.AddComponent<GuideShade>();
        shade.raycastTarget = false;
        shade.color = shadeColor;
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;

        title = NewText(transform, "Title", 80, titleColor);
        BuildEnterRow();
        titleKey = BuildKey(transform, 58, out titleKeyText);
        titleKey.pivot = new Vector2(0f, 0.5f);
    }

    private void BuildEnterRow()
    {
        enterRow = (RectTransform)new GameObject("EnterRow", typeof(RectTransform)).transform;
        enterRow.SetParent(transform, false);
        AddRow(enterRow.gameObject, 18f);

        beforeKey = NewText(enterRow, "Before", 42, textColor);
        BuildKey(enterRow, 42, out keyText);
        afterKey = NewText(enterRow, "After", 42, textColor);
    }

    private RectTransform BuildKey(Transform parent, int size, out Text label)
    {
        Image shape = TempUi.CreateImage(parent, "Key", Vector2.zero, Vector2.zero, keyColor);
        UiArt.Slice(shape, art.Button);
        AddRow(shape.gameObject, 0f).padding = new RectOffset(28, 34, 10, 20);   // 오른쪽과 아래에는 그림의 그늘이 있다
        label = NewText(shape.transform, "KeyName", size, keyInkColor);
        return shape.rectTransform;
    }

    // 안의 것 크기에 맞춰 커지는 가로 줄
    private static HorizontalLayoutGroup AddRow(GameObject target, float spacing)
    {
        var row = target.AddComponent<HorizontalLayoutGroup>();
        row.spacing = spacing;
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        var fit = target.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return row;
    }

    private Text NewText(Transform parent, string textName, int size, Color color)
    {
        Text text = TempUi.CreateText(parent, textName, Vector2.zero, new Vector2(1600f, 100f), size, TextAnchor.MiddleCenter);
        text.color = color;
        text.supportRichText = true;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        if (font != null)
            text.font = font;
        return text;
    }

    // 주문서와 게이지가 자리를 잡은 뒤에 따라간다. 주문서는 주문마다 크기가 다르다.
    private void LateUpdate()
    {
        PlaytestGuide guide = run.Guide;
        if (guide != shown)
        {
            shown = guide;
            group.alpha = 0f;
        }
        if (guide == PlaytestGuide.None)
            return;
        group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.unscaledDeltaTime / fadeSeconds);
        holes.Clear();
        usedNotes = 0;
        titleKey.gameObject.SetActive(guide is PlaytestGuide.Penalty or PlaytestGuide.Bugs);
        Draw(guide);
        for (int i = 0; i < notes.Count; i++)
        {
            notes[i].Line.gameObject.SetActive(i < usedNotes && notes[i].Line.rectTransform.sizeDelta != Vector2.zero);
            notes[i].Text.gameObject.SetActive(i < usedNotes);
        }
        shade.SetHoles(holes, holeRadius);
    }

    private void Draw(PlaytestGuide guide)
    {
        switch (guide)
        {
            case PlaytestGuide.Basics:
                ShowTicket(GameText.Get("guide.basics.title"), GameText.Get("guide.basics.text"), GameText.Get("guide.basics.detail"));
                Rect bins = Padded(ToLocal(counter.OpenBinsOnScreen()));
                holes.Add(bins);
                PointRight(new Vector2(bins.xMax, bins.center.y + 70f), 76f, GameText.Get("guide.basics.bins"), GameText.Get("guide.basics.bins_detail"));
                ShowKey("Enter", "key.start", BottomRowY, x: 160f);   // 비춘 통과 겹치지 않게
                break;
            case PlaytestGuide.Finish:
                ShowTicket(GameText.Get("guide.finish.title"));
                ShowKey("Enter", controller.CurrentZone == ZoneType.Meat ? "key.vegetables" : "key.finish", title.rectTransform.anchoredPosition.y - 100f);
                break;
            case PlaytestGuide.Fix:
                ShowTicket(GameText.Get("guide.fix.title"));
                ShowKey("Backspace", "key.undo", title.rectTransform.anchoredPosition.y - 100f);
                break;
            case PlaytestGuide.Extra:
                ShowNewTicket("guide.extra", "guide.extra.detail");
                break;
            case PlaytestGuide.Mixed:
                ShowNewTicket("guide.mixed", "guide.arrow");
                break;
            case PlaytestGuide.Steps:
                ShowNewTicket("guide.steps", "guide.arrow");
                break;
            case PlaytestGuide.Special:
                ShowNewTicket("guide.special", "guide.special.detail");
                break;
            case PlaytestGuide.NewBins:
                ShowNewBins(run.NewKeys, GameText.Get("guide.bins.text", string.Join(", ", run.NewKeys.Select(TypingKeyLayout.Label))), GameText.Get("guide.bins.detail"));
                break;
            case PlaytestGuide.HerbBins:
                ShowNewBins(HerbKeys, GameText.Get("guide.herb_bins.text", TypingKeyLayout.Label(PlaytestRun.SleepyKey), TypingKeyLayout.Label(PlaytestRun.ZippyKey)), GameText.Get("guide.herb_bins.detail"));
                break;
            case PlaytestGuide.Gauge:
                ShowGauge();
                break;
            case PlaytestGuide.Penalty:
                ShowPenalty();
                break;
            case PlaytestGuide.Bugs:
                ShowBugs();
                break;
            case PlaytestGuide.Race:
                ShowRace();
                break;
            case PlaytestGuide.Nap:
                ShowNap();
                break;
            case PlaytestGuide.Herbs:
                ShowHerbs();
                break;
        }
    }

    private void ShowNewTicket(string guide, string detail)
    {
        ShowTicket(GameText.Get(guide + ".title"), GameText.Get(guide + ".text"), GameText.Get(detail));
        ShowKey("Enter", "key.try", BottomRowY);
    }

    // 주문서를 비추고 바로 아래에 제목과 글을 쓴다.
    private void ShowTicket(string head, string text = "", string detail = "")
    {
        Rect paper = Padded(ToLocal(ticket.Paper));
        holes.Add(paper);
        const float gap = 46f;
        SetTitle(head, new Vector2(paper.center.x, paper.yMin - gap - 56f), new Vector2(0.5f, 0.5f));
        Note note = NextNote();
        SetLine(note, new Vector2(paper.center.x, paper.yMin - gap / 2f), new Vector2(LineWidth, gap));
        SetNote(note, text, detail, new Vector2(paper.center.x, paper.yMin - gap - 160f), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter);
    }

    // 새로 열린 통만 비추고 바로 위에 제목과 글을 쓴다. 뚜껑이 열리는 모습은 CounterLidOpener가 보여 준다.
    private void ShowNewBins(IEnumerable<Key> keys, string text, string detail)
    {
        Rect bins = ToLocal(counter.BinsOnScreen(keys));
        LightBins(keys);
        const float gap = 46f;
        Note note = NextNote();
        SetLine(note, new Vector2(bins.center.x, bins.yMax + gap / 2f), new Vector2(LineWidth, gap));
        SetNote(note, text, detail, new Vector2(bins.center.x, bins.yMax + gap + 50f), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter);
        SetTitle(GameText.Get("guide.bins.title"), new Vector2(bins.center.x, bins.yMax + gap + 170f), new Vector2(0.5f, 0.5f));
        ShowKey("Enter", "key.go", BottomRowY, x: 160f);   // 비춘 통과 겹치지 않게
    }

    // 줄마다 옆으로 밀려 있어서, 옆 칸이 함께 밝아지지 않게 줄마다 구멍을 따로 뚫는다. 구멍끼리는 겹치면 안 된다 (GuideShade).
    private void LightBins(IEnumerable<Key> keys)
    {
        int first = holes.Count;
        foreach (Rect bin in keys.Select(key => ToLocal(counter.BinsOnScreen(new[] { key }))).OrderBy(rect => rect.center.y).ThenBy(rect => rect.xMin))
        {
            Rect hole = bin;
            if (holes.Count > first)
            {
                Rect last = holes[holes.Count - 1];
                if (Mathf.Abs(bin.center.y - last.center.y) < bin.height / 2f)   // 같은 줄이면 하나로 잇는다
                {
                    holes[holes.Count - 1] = Rect.MinMaxRect(Mathf.Min(last.xMin, bin.xMin), Mathf.Min(last.yMin, bin.yMin), Mathf.Max(last.xMax, bin.xMax), Mathf.Max(last.yMax, bin.yMax));
                    continue;
                }
                if (hole.yMin < last.yMax)
                {
                    float middle = (hole.yMin + last.yMax) / 2f;
                    last.yMax = middle;
                    holes[holes.Count - 1] = last;
                    hole.yMin = middle;
                }
            }
            holes.Add(hole);
        }
    }

    // 마녀와 진짜 게이지를 비춘다. 게이지가 차고 내려가는 모습은 WitchView가 보여 준다.
    private void ShowGauge()
    {
        holes.Add(witchArea);
        Rect gauge = ToLocal(witch.Gauge);
        SetTitle(run.TextOf("guide.gauge.title"), new Vector2(witchArea.xMax + 54f, witchArea.yMax - 60f), new Vector2(0f, 0.5f));
        PointAtGauge(0, OnGauge(gauge, 0.92f), GameText.Get("guide.gauge.fill"), GameText.Get("guide.gauge.fill_detail"));
        PointAtGauge(1, OnGauge(gauge, 0.37f), run.TextOf("guide.gauge.drop"), GameText.Get("guide.gauge.drop_detail"));
        Rect time = ToLocal(witch.TimeLabel);
        int seconds = Mathf.RoundToInt(run.WitchNumbers.TimeLimit);
        PointAtGauge(2, new Vector2(time.xMax + 6f, time.center.y),
                     seconds % 60 == 0 ? GameText.Get("guide.gauge.minutes", seconds / 60) : GameText.Get("guide.gauge.seconds", seconds), "");
        ShowKey("Enter", "key.start", BottomRowY);
    }

    // 게이지 안내와 같은 자리를 비춘다. 제목의 키가 눌릴 때마다 게이지가 깎이는 모습은 WitchView가 보여 준다.
    private void ShowPenalty()
    {
        holes.Add(witchArea);
        Rect gauge = ToLocal(witch.Gauge);
        var titleAt = new Vector2(witchArea.xMax + 54f, witchArea.yMax - 60f);
        SetTitle(GameText.Get("guide.penalty.title"), titleAt, new Vector2(0f, 0.5f));
        ShowTitleKey("Backspace", Time.time - witch.LessonPressTime < KeyPressSeconds);
        PointAtGauge(0, OnGauge(gauge, 0.78f), run.TextOf("guide.penalty.text"), GameText.Get("guide.penalty.detail", run.Round.BackspacePenalty));
        SetNote(NextNote(), GameText.Get("guide.penalty.wrong"), GameText.Get("guide.penalty.wrong_detail"), GaugeNoteAt(1), new Vector2(0f, 0.5f), TextAnchor.MiddleLeft);
        ShowKey("Enter", "key.start", BottomRowY);
    }

    // 진짜 주문서에 벌레가 와서 재료의 키나 개수를 가린다. 제목의 키가 눌리면 달아나는 모습은 TicketBugView가 보여 준다.
    private void ShowBugs()
    {
        Rect paper = Padded(ToLocal(ticket.Paper));
        holes.Add(paper);
        const float gap = 46f;
        string head = GameText.Get("guide.bugs.title");
        SetTitle(head, Vector2.zero, new Vector2(0f, 0.5f));
        titleKeyText.text = TypingKeyLayout.Label(TicketBug.ChaseKey);
        float width = title.preferredWidth + TitleKeyGap + titleKey.rect.width;
        SetTitle(head, new Vector2(paper.center.x - width / 2f, paper.yMin - gap - 56f), new Vector2(0f, 0.5f));
        ShowTitleKey(titleKeyText.text, bugs.LessonChasing);
        Note note = NextNote();
        SetLine(note, new Vector2(paper.center.x, paper.yMin - gap / 2f), new Vector2(LineWidth, gap));
        SetNote(note, GameText.Get("guide.bugs.text"), GameText.Get("guide.bugs.detail"), new Vector2(paper.center.x, paper.yMin - gap - 170f), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter);
        ShowKey("Enter", "key.start", BottomRowY);
    }

    // 4라운드 첫 장: 출발선의 토끼와 거북이를 비춘다.
    private void ShowRace()
    {
        Rect pond = PondArea();
        holes.Add(pond);
        SetTitle(GameText.Get("guide.race.title"), new Vector2(pond.center.x, pond.yMax + 220f), new Vector2(0.5f, 0.5f));
        SetNote(NextNote(), GameText.Get("guide.race.text", run.Race.Laps), GameText.Get(run.Race.HareIsFaster ? "guide.race.detail" : "guide.race.detail_turtle"), new Vector2(pond.center.x, pond.yMax + 100f), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter);
        ShowKey("Enter", "key.go", BottomRowY);
    }

    // 둘째 장: 게이지가 가득 차면 마녀가 잠드는 모습을 WitchView가 보여 준다.
    private void ShowNap()
    {
        float start = run.Rules.Witch.StartFullness;
        string wakes = Mathf.Approximately(start, 0.5f) ? run.TextOf("guide.nap.half") : run.TextOf("guide.nap.percent", start * 100f);
        holes.Add(witchArea);
        Rect gauge = ToLocal(witch.Gauge);
        SetTitle(run.TextOf("guide.nap.title"), new Vector2(witchArea.xMax + 54f, witchArea.yMax - 60f), new Vector2(0f, 0.5f));
        PointAtGauge(0, OnGauge(gauge, 0.92f), run.TextOf("guide.nap.text"), wakes);
        SetNote(NextNote(), run.TextOf("guide.nap.leader"), GameText.Get("guide.nap.leader_detail"), GaugeNoteAt(1), new Vector2(0f, 0.5f), TextAnchor.MiddleLeft);
        ShowKey("Enter", "key.go", BottomRowY);
    }

    // 셋째 장: 약초 쪽지와 연못을 함께 비춘다. 약초를 번갈아 켜고 동물이 자거나 달리는 모습은 TurtleRaceView가 보여 준다.
    private void ShowHerbs()
    {
        Rect card = Padded(ToLocal(race.HerbPaper));
        holes.Add(card);
        holes.Add(PondArea());
        float left = card.xMin - 635f;   // 주문서 옆의 병과 겹치지 않게
        SetTitle(GameText.Get("guide.herbs.title"), new Vector2(left, card.yMax - 70f), new Vector2(0f, 0.5f));
        SetNote(NextNote(), GameText.Get("guide.herbs.text"), GameText.Get("guide.herbs.detail"), new Vector2(left, card.yMax - 185f), new Vector2(0f, 0.5f), TextAnchor.MiddleLeft);
        PointAtHerb(Herb.Sleepy, card, GameText.Get("guide.herbs.sleepy"), run.TextOf("guide.herbs.sleepy_witch"));
        PointAtHerb(Herb.Zippy, card, GameText.Get("guide.herbs.zippy"), run.TextOf("guide.herbs.zippy_witch"));
        ShowKey("Enter", "key.start", BottomRowY);
    }

    // 두 줄이 약초 띠 하나의 높이 안에 들어가게 작게 쓴다
    private void PointAtHerb(Herb herb, Rect card, string text, string detail)
    {
        PointRight(new Vector2(card.xMax + 8f, ToLocal(race.HerbRow(herb)).center.y), 40f, $"{text}\n<color=#{ColorUtility.ToHtmlStringRGB(titleColor)}>{detail}</color>", "");
        notes[usedNotes - 1].Text.fontSize = HerbNoteSize;
    }

    private Rect PondArea() => new Rect(race.PondOnScreen - pondSize / 2f, pondSize);

    // ---------- 자리 잡기 ----------

    // 제목 바로 뒤에 붙는 키. 시범에서 누르는 순간 작아진다.
    private void ShowTitleKey(string key, bool pressed)
    {
        titleKeyText.text = key;
        titleKey.anchoredPosition = title.rectTransform.anchoredPosition + Vector2.right * (title.preferredWidth + TitleKeyGap);
        titleKey.localScale = Vector3.one * (pressed ? 0.9f : 1f);
    }

    private void PointRight(Vector2 from, float length, string text, string detail)
    {
        Note note = NextNote();
        SetLine(note, from + Vector2.right * (length / 2f), new Vector2(length, LineWidth));
        float drop = detail == "" ? 0f : 31f;   // 줄이 큰 글씨 한가운데를 가리키게
        SetNote(note, text, detail, from + new Vector2(length + 16f, -drop), new Vector2(0f, 0.5f), TextAnchor.MiddleLeft);
    }

    private static Vector2 OnGauge(Rect gauge, float fullness) => new Vector2(gauge.xMax + 8f, Mathf.Lerp(gauge.yMin, gauge.yMax, fullness));
    private Vector2 GaugeNoteAt(int row) => new Vector2(witchArea.xMax + GaugeNoteX, witchArea.yMax - GaugeNoteTop - row * GaugeNoteGap);

    // 게이지의 한 곳(from)에서 row번째 글까지 비스듬한 줄
    private void PointAtGauge(int row, Vector2 from, string text, string detail)
    {
        Note note = NextNote();
        Vector2 at = GaugeNoteAt(row);
        Vector2 to = at + new Vector2(-16f, detail == "" ? 0f : 31f);   // 줄이 큰 글씨 한가운데를 가리키게
        SetLine(note, (from + to) / 2f, new Vector2(Vector2.Distance(from, to), LineWidth));
        note.Line.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(to.y - from.y, to.x - from.x) * Mathf.Rad2Deg);
        SetNote(note, text, detail, at, new Vector2(0f, 0.5f), TextAnchor.MiddleLeft);
    }

    private Note NextNote()
    {
        if (usedNotes == notes.Count)
            notes.Add(new Note
            {
                Line = TempUi.CreateImage(transform, "Line", Vector2.zero, Vector2.zero, titleColor),
                Text = NewText(transform, "Note", NoteSize, textColor)
            });
        notes[usedNotes].Text.fontSize = NoteSize;
        SetLine(notes[usedNotes], Vector2.zero, Vector2.zero);   // 가리킬 것이 없는 글은 줄이 없다
        return notes[usedNotes++];
    }

    private static void SetLine(Note note, Vector2 center, Vector2 size)
    {
        note.Line.rectTransform.anchoredPosition = center;
        note.Line.rectTransform.sizeDelta = size;
        note.Line.transform.localRotation = Quaternion.identity;
    }

    private void SetNote(Note note, string text, string detail, Vector2 at, Vector2 pivot, TextAnchor alignment)
    {
        note.Text.text = detail == "" ? text : $"{text}\n<size=32><color=#{ColorUtility.ToHtmlStringRGB(detailColor)}>{detail}</color></size>";
        note.Text.alignment = alignment;
        note.Text.rectTransform.pivot = pivot;
        note.Text.rectTransform.anchoredPosition = at;
    }

    private void SetTitle(string text, Vector2 at, Vector2 pivot)
    {
        title.text = text;
        title.alignment = pivot.x == 0f ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
        title.rectTransform.pivot = pivot;
        title.rectTransform.anchoredPosition = at;
    }

    // 언어마다 키가 놓이는 자리가 다르다. 번역표의 {key} 앞뒤를 나누어 쓴다: "Press [Enter] to start", "[Enter]를 눌러 시작"
    private void ShowKey(string key, string textKey, float y, float x = 0f)
    {
        string[] parts = GameText.Get(textKey).Split(new[] { "{key}" }, System.StringSplitOptions.None);
        beforeKey.text = parts[0].Trim();
        beforeKey.gameObject.SetActive(beforeKey.text != "");
        keyText.text = key;
        afterKey.text = parts[1].Trim();
        enterRow.anchoredPosition = new Vector2(x, y);
    }

    private Rect Padded(Rect rect) =>
        Rect.MinMaxRect(rect.xMin - holePadding, rect.yMin - holePadding, rect.xMax + holePadding, rect.yMax + holePadding);

    // 덮어 그리는 캔버스라 월드 위치가 곧 화면 픽셀이다
    private Rect ToLocal(RectTransform target)
    {
        target.GetWorldCorners(corners);
        Vector2 min = corners[0], max = corners[0];
        foreach (Vector3 corner in corners)
        {
            min = Vector2.Min(min, corner);
            max = Vector2.Max(max, corner);
        }
        return ToLocal(Rect.MinMaxRect(min.x, min.y, max.x, max.y));
    }

    private Rect ToLocal(Rect screen)
    {
        Vector2 min = transform.InverseTransformPoint(screen.min);
        Vector2 max = transform.InverseTransformPoint(screen.max);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }
}
