using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 안내 화면 (시안 1-A: Docs/UI/게이지안내_라운드질문_시안.html): 화면을 어둡게 하고, 알려 줄 진짜 화면만 비추며 옆에 짧은 글을 단다.
// 무엇을 언제 알려 줄지는 PlaytestRun의 Guide가 정하고, 여기서는 보여 주기만 한다. 글자는 영어(itch.io).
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

    [Header("모양 (시안 1-A)")]
    [SerializeField] private Color shadeColor = new Color(0.063f, 0.039f, 0.016f, 0.9f);
    [SerializeField] private Color titleColor = new Color(1f, 0.878f, 0.541f);
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color detailColor = new Color(0.945f, 0.894f, 0.784f);
    [SerializeField] private Color keyColor = new Color(0.957f, 0.902f, 0.769f);
    [SerializeField] private Color keyEdgeColor = new Color(0.725f, 0.612f, 0.404f);
    [SerializeField] private Color keyInkColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField, Min(0f)] private float holePadding = 16f;
    [SerializeField, Min(0f)] private float holeRadius = 26f;
    [Tooltip("게이지 안내에서 비출 자리: 마녀와 게이지 (화면 가운데가 0)")]
    [SerializeField] private Rect witchArea = new Rect(-954f, -178f, 500f, 626f);
    [Tooltip("경주 안내에서 비출 자리의 크기: 연못과 두 동물")]
    [SerializeField] private Vector2 pondSize = new Vector2(860f, 320f);
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.15f;

    private const float LineWidth = 4f;
    private const float KeyPressSeconds = 0.2f;
    private const float TitleKeyGap = 30f;
    private const int NoteSize = 46;
    private const int HerbNoteSize = 29;
    private const float BottomRowY = -470f;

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

        NewText(enterRow, "Press", 42, textColor).text = "Press";
        BuildKey(enterRow, 42, out keyText);
        afterKey = NewText(enterRow, "After", 42, textColor);
    }

    private RectTransform BuildKey(Transform parent, int size, out Text label)
    {
        Image edge = TempUi.CreateImage(parent, "Key", Vector2.zero, Vector2.zero, keyEdgeColor);
        AddRow(edge.gameObject, 0f).padding = new RectOffset(0, 0, 0, 7);
        Image top = TempUi.CreateImage(edge.transform, "KeyTop", Vector2.zero, Vector2.zero, keyColor);
        AddRow(top.gameObject, 0f).padding = new RectOffset(24, 24, 4, 4);
        label = NewText(top.transform, "KeyName", size, keyInkColor);
        return edge.rectTransform;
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
                ShowTicket("Make this sandwich!", "Press the key once for each picture", "Any order is fine");
                Rect bins = Padded(ToLocal(counter.OpenBinsOnScreen()));
                holes.Add(bins);
                PointRight(new Vector2(bins.xMax, bins.center.y + 70f), 76f, "These are your bins", "Every bin has its own key");
                ShowKey("Enter", "to start", BottomRowY, x: 160f);   // 비춘 통과 겹치지 않게
                break;
            case PlaytestGuide.Finish:
                ShowTicket("All done!");
                ShowKey("Enter", controller.CurrentZone == ZoneType.Meat ? "to go to the vegetables" : "to finish the sandwich", title.rectTransform.anchoredPosition.y - 100f);
                break;
            case PlaytestGuide.Fix:
                ShowTicket("Oops, wrong one!");
                ShowKey("Backspace", "to take it back", title.rectTransform.anchoredPosition.y - 100f);
                break;
            case PlaytestGuide.Extra:
                ShowNewTicket("Extra ingredients!", "<color=#9fd86b>+Extra</color> is added to the usual recipe", "Check every line before you press Enter");
                break;
            case PlaytestGuide.Mixed:
                ShowNewTicket("Mixed order!", "Go from left to right, one by one", "The arrow shows what comes next");
                break;
            case PlaytestGuide.Steps:
                ShowNewTicket("Step by step!", "Go from top to bottom, in order", "The arrow shows what comes next");
                break;
            case PlaytestGuide.Special:
                ShowNewTicket("Special!", "A surprise sandwich that is not on the menu", "Read it well. Every one is different");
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

    private void ShowNewTicket(string head, string text, string detail)
    {
        ShowTicket(head, text, detail);
        ShowKey("Enter", "to try it", BottomRowY);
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

    // 마녀와 진짜 게이지를 비춘다. 게이지가 차고 내려가는 모습은 WitchView가 보여 준다.
    private void ShowGauge()
    {
        holes.Add(witchArea);
        Rect gauge = ToLocal(witch.Gauge);
        SetTitle("Feed the witch!", new Vector2(witchArea.xMax + 54f, witchArea.yMax - 60f), new Vector2(0f, 0.5f));
        float left = gauge.xMax + 8f;
        float reach = witchArea.xMax + 40f - left;
        PointRight(new Vector2(left, gauge.yMax - gauge.height * 0.08f), reach, "Fill it to the top to win", "Every sandwich you make fills it up");
        PointRight(new Vector2(left, gauge.yMax - gauge.height * 0.6f), reach, "It drops while she digests", "If it runs empty, you lose");
        Rect time = ToLocal(witch.TimeLabel);
        int seconds = Mathf.RoundToInt(run.Rules.Witch.TimeLimit);
        PointRight(new Vector2(gauge.center.x + 62f, time.center.y), witchArea.xMax + 40f - gauge.center.x - 62f,
                   seconds % 60 == 0 ? $"You have {seconds / 60} minutes" : $"You have {seconds} seconds", "");
        ShowKey("Enter", "to start", BottomRowY);
    }

    // 게이지 안내와 같은 자리를 비춘다. 제목의 키가 눌릴 때마다 게이지가 깎이는 모습은 WitchView가 보여 준다.
    private void ShowPenalty()
    {
        holes.Add(witchArea);
        Rect gauge = ToLocal(witch.Gauge);
        var titleAt = new Vector2(witchArea.xMax + 54f, witchArea.yMax - 60f);
        SetTitle("Careful with", titleAt, new Vector2(0f, 0.5f));
        ShowTitleKey("Backspace", Time.time - witch.LessonPressTime < KeyPressSeconds);
        float left = gauge.xMax + 8f;
        float reach = witchArea.xMax + 40f - left;
        PointRight(new Vector2(left, gauge.yMax - gauge.height * 0.3f), reach, "It makes her hungrier", $"You lose {run.Round.BackspacePenalty} points every time you press it");
        SetNote(NextNote(), "But a wrong sandwich costs more", "Fixing one or two mistakes is still worth it",
                new Vector2(left + reach + 16f, gauge.yMax - gauge.height * 0.95f), new Vector2(0f, 0.5f), TextAnchor.MiddleLeft);
        ShowKey("Enter", "to start", BottomRowY);
    }

    // 진짜 주문서에 벌레가 와서 재료의 키나 개수를 가린다. 제목의 키가 눌리면 달아나는 모습은 TicketBugView가 보여 준다.
    private void ShowBugs()
    {
        Rect paper = Padded(ToLocal(ticket.Paper));
        holes.Add(Rect.MinMaxRect(paper.xMin, paper.yMin, paper.xMax + bugs.KeyRoom, paper.yMax));
        const float gap = 46f;
        const string head = "Shoo the bug with";
        SetTitle(head, Vector2.zero, new Vector2(0f, 0.5f));
        titleKeyText.text = TypingKeyLayout.Label(TicketBug.ChaseKey);
        float width = title.preferredWidth + TitleKeyGap + titleKey.rect.width;
        SetTitle(head, new Vector2(paper.center.x - width / 2f, paper.yMin - gap - 56f), new Vector2(0f, 0.5f));
        ShowTitleKey(titleKeyText.text, bugs.LessonChasing);
        Note note = NextNote();
        SetLine(note, new Vector2(paper.center.x, paper.yMin - gap / 2f), new Vector2(LineWidth, gap));
        SetNote(note, "It hides a key or how many you need", "One press and it runs away", new Vector2(paper.center.x, paper.yMin - gap - 170f), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter);
        ShowKey("Enter", "to start", BottomRowY);
    }

    // 4라운드 첫 장: 출발선의 토끼와 거북이를 비춘다.
    private void ShowRace()
    {
        Rect pond = PondArea();
        holes.Add(pond);
        SetTitle("Help the turtle win!", new Vector2(pond.center.x, pond.yMax + 220f), new Vector2(0.5f, 0.5f));
        SetNote(NextNote(), $"The first to run {run.Race.Laps} laps wins", "The hare is a little faster", new Vector2(pond.center.x, pond.yMax + 100f), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter);
        ShowKey("Enter", "to go on", BottomRowY);
    }

    // 둘째 장: 게이지가 가득 차면 마녀가 잠드는 모습을 WitchView가 보여 준다.
    private void ShowNap()
    {
        float start = run.Rules.Witch.StartFullness;
        string wakesAt = Mathf.Approximately(start, 0.5f) ? "half" : $"{start * 100f:F0}%";
        holes.Add(witchArea);
        Rect gauge = ToLocal(witch.Gauge);
        SetTitle("Put the witch to sleep!", new Vector2(witchArea.xMax + 54f, witchArea.yMax - 60f), new Vector2(0f, 0.5f));
        float left = gauge.xMax + 8f;
        float reach = witchArea.xMax + 40f - left;
        PointRight(new Vector2(left, gauge.yMax - gauge.height * 0.08f), reach, "Fill it to the top and she naps", $"She wakes up when it drops to {wakesAt}");
        SetNote(NextNote(), "While she naps, the leader eats", "Your sandwich goes to whoever is ahead in the race",
                new Vector2(left + reach + 16f, gauge.yMax - gauge.height * 0.75f), new Vector2(0f, 0.5f), TextAnchor.MiddleLeft);
        ShowKey("Enter", "to go on", BottomRowY);
    }

    // 셋째 장: 약초 쪽지와 연못을 함께 비춘다. 약초를 번갈아 켜고 동물이 자거나 달리는 모습은 TurtleRaceView가 보여 준다.
    private void ShowHerbs()
    {
        Rect card = Padded(ToLocal(race.HerbPaper));
        holes.Add(card);
        holes.Add(PondArea());
        float left = card.xMin - 700f;
        SetTitle("Add a herb!", new Vector2(left, card.yMax - 70f), new Vector2(0f, 0.5f));
        SetNote(NextNote(), "Press its key to turn it on", "Press it again to turn it off", new Vector2(left, card.yMax - 185f), new Vector2(0f, 0.5f), TextAnchor.MiddleLeft);
        PointAtHerb(Herb.Sleepy, card, "Animals fall asleep", "The witch digests slower");
        PointAtHerb(Herb.Zippy, card, "Animals wake up and dash", "The witch digests faster");
        ShowKey("Enter", "to start", BottomRowY);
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

    private void ShowKey(string key, string after, float y, float x = 0f)
    {
        keyText.text = key;
        afterKey.text = after;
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
