using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// 가게의 안내 화면. 숲의 안내(PlaytestGuideView)와 같은 모양이다: 화면을 어둡게 하고 알려 줄 진짜 화면만 비추며, 큰 제목과 짧은 글, 아래에 누를 키를 단다. (시안 Docs/UI/가이드_시안.html)
// 무엇을 언제 알려 줄지는 ShopGuide가 정하고, 여기서는 보여 주기만 한다. 비춘 곳의 시범은 그 화면(쪽지, 재료 판)에 시켜서 보여 준다.
public class ShopGuideView : MonoBehaviour
{
    [SerializeField] private ShopGuide guide;
    [SerializeField] private ShopPause pause;
    [SerializeField] private ShopTodo todo;
    [SerializeField] private VillageTrip trip;
    [SerializeField] private Transform player;
    [SerializeField] private TicketView ticket;
    [SerializeField] private LunchGuestsView guests;
    [SerializeField] private TodoNoteView todoNote;
    [SerializeField] private TodoSignView todoSign;
    [SerializeField] private StockDeskView stockPanel;
    [SerializeField] private ShopSkillBook skillBook;
    [Tooltip("포장 손님의 시범에서 손님에게 가는 봉투")]
    [SerializeField] private Sprite bag;
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;

    [Header("모양 (숲의 안내와 같다)")]
    [SerializeField] private Color shadeColor = new Color(0.063f, 0.039f, 0.016f, 0.9f);
    [SerializeField] private Color titleColor = new Color(1f, 0.878f, 0.541f);
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color detailColor = new Color(0.945f, 0.894f, 0.784f);
    [SerializeField] private Color keyColor = new Color(0.957f, 0.902f, 0.769f);
    [SerializeField] private Color pressColor = new Color(1f, 0.85f, 0.3f);
    [SerializeField] private Color keyInkColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField, Min(0f)] private float holePadding = 16f;
    [SerializeField, Min(0f)] private float holeRadius = 26f;
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.15f;
    [Tooltip("주인공과 포장 손님을 비추는 자리의 크기")]
    [SerializeField] private Vector2 playerHole = new Vector2(280f, 330f);   // TODO(임시)
    [SerializeField] private Vector2 guestHole = new Vector2(330f, 380f);    // TODO(임시)
    [Tooltip("스킬 안내에서 가마솥을 비추는 자리의 크기")]
    [SerializeField] private Vector2 cauldronHole = new Vector2(250f, 270f); // TODO(임시)
    [Tooltip("시범의 한 걸음(초)")]
    [SerializeField, Min(0.05f)] private float stepSeconds = 0.45f;          // TODO(임시)

    private const float LineWidth = 4f;
    private const float LineLength = 76f;
    private const float TextGap = 20f;
    private const float RowY = -470f;
    private const int CartSteps = 12;
    private static readonly string[] Arrows = { "←", "↑", "↓", "→" };
    private static readonly Vector2[] PointerShape = { new Vector2(0f, 0f), new Vector2(0f, -48f), new Vector2(12f, -38f), new Vector2(21f, -56f), new Vector2(30f, -51f), new Vector2(21f, -34f), new Vector2(36f, -33f) };

    private class KeyCap
    {
        public Image Shape;
        public Text Label;
    }

    private readonly List<Rect> holes = new List<Rect>();
    private readonly List<Image> lines = new List<Image>();
    private readonly List<Text> notes = new List<Text>();
    private readonly List<KeyCap> rowKeys = new List<KeyCap>();
    private readonly List<KeyCap> cartKeys = new List<KeyCap>();
    private readonly Vector3[] corners = new Vector3[4];
    private CanvasGroup group;
    private GuideShade shade;
    private Text title, before, after;
    private RectTransform row, pointer;
    private Image bagPicture;
    private ShopLesson? shown;
    private bool titleBelow;   // 걷기: 주인공이 화면 위쪽에서 시작하면 글을 아래에 둔다
    private int usedLines, usedNotes;
    private bool visible, showsBag, showsPointer;

    private int Step => Mathf.FloorToInt((Time.unscaledTime - guide.ShownAt) / stepSeconds);

    private void Awake()
    {
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        var shadeObject = new GameObject("Shade", typeof(RectTransform), typeof(CanvasRenderer));
        shadeObject.transform.SetParent(transform, false);
        shade = shadeObject.AddComponent<GuideShade>();   // 마우스도 막는다: 안내를 읽는 동안 뒤의 버튼이 눌리지 않게
        shade.color = shadeColor;
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;

        title = NewText(transform, "Title", 80, titleColor);
        bagPicture = UiArt.NewPicture(transform, "Bag", Vector2.zero, Vector2.one * 92f, bag);
        bagPicture.raycastTarget = false;
        BuildRow();
        for (int i = 0; i < 3; i++)
        {
            KeyCap key = NewKey(transform, 40);
            key.Shape.rectTransform.pivot = new Vector2(0f, 0.5f);
            cartKeys.Add(key);
        }
        pointer = (RectTransform)new GameObject("Pointer", typeof(RectTransform)).transform;
        pointer.SetParent(transform, false);
        PathArt.Fill(pointer, PointerShape, Color.white);
        PathArt.Line(pointer, PointerShape.Append(PointerShape[0]).ToArray(), PointerShape.Length + 1, 4f, keyInkColor);
        foreach (Graphic part in pointer.GetComponentsInChildren<Graphic>())
            part.raycastTarget = false;
        SetShown(false);
    }

    private void BuildRow()
    {
        row = (RectTransform)new GameObject("KeyRow", typeof(RectTransform)).transform;
        row.SetParent(transform, false);
        AddRow(row.gameObject, 18f);
        before = NewText(row, "Before", 42, textColor);
        for (int i = 0; i < Arrows.Length; i++)
            rowKeys.Add(NewKey(row, 42));
        after = NewText(row, "After", 42, textColor);
    }

    // 비출 화면들이 자리를 잡은 뒤에 따라간다. ShopGuide는 같은 때에 바뀌므로 한 프레임 늦을 수 있지만, 걷기 말고는 멈춰 있다
    private void LateUpdate()
    {
        if (guide.Now != shown)
        {
            StopDemo();
            shown = guide.Now;
            group.alpha = 0f;
            titleBelow = shown == ShopLesson.Walk && PlayerSpot.y > 40f;
        }
        todoNote.KeepsClear = shown != null && shown != ShopLesson.Walk;
        if (visible != (shown != null && !pause.IsPaused))
            SetShown(!visible);
        if (!visible)
            return;
        group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.unscaledDeltaTime / fadeSeconds);
        holes.Clear();
        usedLines = usedNotes = 0;
        showsBag = showsPointer = false;
        foreach (KeyCap key in cartKeys)
            key.Shape.gameObject.SetActive(shown == ShopLesson.Basket);
        Draw(shown.Value);
        for (int i = 0; i < lines.Count; i++)
            lines[i].gameObject.SetActive(i < usedLines);
        for (int i = 0; i < notes.Count; i++)
            notes[i].gameObject.SetActive(i < usedNotes);
        bagPicture.gameObject.SetActive(showsBag);
        pointer.gameObject.SetActive(showsPointer);
        shade.SetHoles(holes, holeRadius);
    }

    private void OnDisable() => StopDemo();

    private void SetShown(bool show)
    {
        visible = show;
        group.blocksRaycasts = show;
        foreach (Transform part in transform)
            part.gameObject.SetActive(show);
    }

    private void StopDemo()
    {
        if (todo != null)
            todo.Demo = null;
        if (todoNote != null)
            todoNote.KeepsClear = false;
        if (stockPanel != null)
            stockPanel.DemoCart = 0;
    }

    private void Draw(ShopLesson lesson)
    {
        switch (lesson)
        {
            case ShopLesson.Walk:
                DrawWalk();
                break;
            case ShopLesson.Todo:
                DrawTodo();
                break;
            case ShopLesson.Fix:
                DrawFix();
                break;
            case ShopLesson.Takeout:
                DrawTakeout();
                break;
            case ShopLesson.Basket:
                DrawBasket();
                break;
            case ShopLesson.Skill:
                WriteLeftOf(Around(InWorld(skillBook.Spot + Vector3.up * 0.5f), cauldronHole), "guide.skill");
                ShowKeys("key.go", "Enter");
                break;
            case ShopLesson.NewItem:
                IReadOnlyList<IngredientData> items = guide.NewItems;
                bool meat = items.Any(item => item.Zone == ZoneType.Meat), vegetable = items.Any(item => item.Zone != ZoneType.Meat);
                string shop = GameText.Get(meat && vegetable ? "prep.market" : meat ? "prep.market_meat" : "prep.market_vegetable");
                WriteLeftOf(Padded(ToLocal(todoNote.Board)), "guide.new", string.Join(", ", items.Select(item => GameText.Name(item.DisplayName))), shop);
                ShowKeys("key.go", "Enter");
                break;
            default:   // 목수와 직원: 쪽지에 새로 적힌 줄을 비춘다
                WriteLeftOf(Padded(ToLocal(todoNote.Board)), ShopGuide.IdOf(lesson));
                ShowKeys("key.go", "Enter");
                break;
        }
    }

    // ---------- 한 장씩 ----------

    private void DrawWalk()
    {
        holes.Add(Around(PlayerSpot, playerHole));
        float top = titleBelow ? -150f : 390f;
        SetTitle("guide.walk.title", new Vector2(0f, top), 0.5f);
        SetNote(new Vector2(0f, top - 100f), 0.5f, GameText.Get("guide.walk.text"));
        ShowKeys("key.walk", Arrows);
    }

    // 마우스가 고기 썰기 줄(없으면 첫 줄)로 가서 누르면, 그 일이 골라지고 푯말이 뜬다. 진짜로 고른 것은 아니다
    private void DrawTodo()
    {
        Rect note = Padded(ToLocal(todoNote.Board));
        WriteLeftOf(note, "guide.todo");
        ShowKeys("key.go", "Enter");
        float time = Mathf.Repeat((Time.unscaledTime - guide.ShownAt) / stepSeconds, 9f);
        bool clicked = time > 3f;
        TodoStep target = ShopTodo.Steps.Where(step => todo.IsListed(step) && !todo.IsDone(step)).OrderBy(step => step != TodoStep.SliceMeat).FirstOrDefault();   // 첫날 아침에는 문 열기가 늘 있다
        todo.Demo = clicked ? target : (TodoStep?)null;
        Vector2 at = ToLocal(todoNote.RowOf(target)).center;
        showsPointer = true;
        pointer.anchoredPosition = Vector2.Lerp(new Vector2(note.xMin - 30f, note.yMin - 90f), at, Mathf.SmoothStep(0f, 1f, time / 2.5f));
        pointer.localScale = Vector3.one * (time > 2.8f && time < 3.3f ? 0.85f : 1f);
        if (!clicked || todoSign.Sign == null)
            return;
        Rect sign = Padded(ToLocal(todoSign.Sign));
        if (!sign.Overlaps(note))   // 구멍끼리는 겹치지 않아야 한다 (GuideShade)
            holes.Add(sign);
    }

    // 숲의 글을 그대로 쓴다
    private void DrawFix()
    {
        Rect paper = Padded(ToLocal(ticket.Paper));
        holes.Add(paper);
        const float gap = 46f;
        AddLine(new Vector2(paper.center.x, paper.yMin - gap / 2f), new Vector2(LineWidth, gap));
        SetTitle("guide.fix.title", new Vector2(paper.center.x, paper.yMin - gap - 56f), 0.5f);
        ShowKeys("key.undo", "Backspace");
    }

    private void DrawTakeout()
    {
        Vector2 head = InWorld(guests.HeadOf(guide.Takeout));
        Rect hole = Around(head + Vector2.down * 40f, guestHole);
        holes.Add(hole);
        bool right = hole.center.x < 100f;
        float edge = right ? hole.xMax : hole.xMin, way = right ? 1f : -1f, pivot = right ? 0f : 1f;
        AddLine(new Vector2(edge + way * LineLength / 2f, hole.center.y), new Vector2(LineLength, LineWidth));
        float x = edge + way * (LineLength + TextGap);
        SetTitle("guide.takeout.title", new Vector2(x, hole.center.y + 110f), pivot);
        SetNote(new Vector2(x, hole.center.y - 25f), pivot, GameText.Get("guide.takeout.text"), GameText.Get("guide.takeout.detail"));
        ShowKeys("key.go", "Enter");

        float time = Mathf.Repeat((Time.unscaledTime - guide.ShownAt) / stepSeconds, 6f);   // 바에서 나온 봉투가 손님에게 간다
        showsBag = time > 1f;
        bagPicture.rectTransform.anchoredPosition = Vector2.Lerp(new Vector2(hole.center.x, hole.yMax - 60f), new Vector2(hole.center.x + 50f, hole.center.y - 70f), Mathf.SmoothStep(0f, 1f, (time - 2f) / 1.5f));
    }

    // 담고, 빼고, 사는 시범. 진짜 장바구니는 그대로이고 판의 그림만 바뀐다
    private void DrawBasket()
    {
        var area = (RectTransform)transform;
        Rect panel = new Rect(area.rect.xMin, area.rect.yMin, stockPanel.Reach + holePadding, area.rect.height);
        holes.Add(panel);
        int step = Step % CartSteps;
        bool adds = step == 2 || step == 4 || step == 6, removes = step == 8, buys = step == 10;
        stockPanel.DemoCart = step < 2 ? 0 : step < 4 ? 1 : step < 6 ? 2 : step < 8 ? 3 : step < 10 ? 2 : 0;
        float x = panel.xMax + LineLength + TextGap;
        SetTitle("guide.basket.title", new Vector2(x, 350f), 0f);
        CartRow(0, 155f, stockPanel.DemoKey, "guide.basket.add", adds);
        CartRow(1, -20f, "Backspace", "guide.basket.remove", removes);
        CartRow(2, -195f, "Enter", "guide.basket.buy", buys);
        ShowKeys("key.try", "Enter");

        void CartRow(int index, float y, string key, string text, bool pressed)
        {
            AddLine(new Vector2(panel.xMax + LineLength / 2f, y), new Vector2(LineLength, LineWidth));
            KeyCap cap = cartKeys[index];
            cap.Label.text = key;
            cap.Shape.color = pressed ? pressColor : keyColor;
            cap.Shape.rectTransform.anchoredPosition = new Vector2(x, y);
            cap.Shape.rectTransform.localScale = Vector3.one * (pressed ? 0.9f : 1f);
            SetNote(new Vector2(x + LayoutUtility.GetPreferredWidth(cap.Shape.rectTransform) + TextGap, y), 0f, GameText.Get(text));
        }
    }

    // 화면 오른쪽의 것을 비추고 그 왼쪽에 제목과 글을 쓴다. 글은 key.title, key.text, key.detail
    private void WriteLeftOf(Rect hole, string key, params object[] values)
    {
        holes.Add(hole);
        float y = hole.yMax - 46f, x = hole.xMin - LineLength - TextGap;
        AddLine(new Vector2(hole.xMin - LineLength / 2f, y), new Vector2(LineLength, LineWidth));
        SetTitle(key + ".title", new Vector2(x, y), 1f);
        SetNote(new Vector2(x, y - 118f), 1f, GameText.Get(key + ".text", values), GameText.Get(key + ".detail", values));
    }

    // ---------- 그리기 ----------

    private void SetTitle(string key, Vector2 at, float pivot)
    {
        title.text = GameText.Get(key);
        Place(title, at, pivot);
    }

    private void SetNote(Vector2 at, float pivot, string text, string detail = "")
    {
        if (usedNotes == notes.Count)
            notes.Add(NewText(transform, "Note", 46, textColor));
        Text note = notes[usedNotes++];
        note.text = detail == "" ? text : $"{text}\n<size=32><color=#{ColorUtility.ToHtmlStringRGB(detailColor)}>{detail}</color></size>";
        Place(note, at, pivot);
    }

    private static void Place(Text text, Vector2 at, float pivot)
    {
        text.alignment = pivot == 0f ? TextAnchor.MiddleLeft : pivot == 1f ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter;
        text.rectTransform.pivot = new Vector2(pivot, 0.5f);
        text.rectTransform.anchoredPosition = at;
    }

    private void AddLine(Vector2 center, Vector2 size)
    {
        if (usedLines == lines.Count)
        {
            Image line = TempUi.CreateImage(transform, "Line", Vector2.zero, Vector2.zero, titleColor);
            line.raycastTarget = false;
            lines.Add(line);
        }
        lines[usedLines].rectTransform.anchoredPosition = center;
        lines[usedLines++].rectTransform.sizeDelta = size;
    }

    // 언어마다 키가 놓이는 자리가 다르다. 번역표의 {key} 앞뒤를 나누어 쓴다 (숲의 안내와 같다)
    private void ShowKeys(string textKey, params string[] keys)
    {
        string[] parts = GameText.Get(textKey).Split(new[] { "{key}" }, System.StringSplitOptions.None);
        before.text = parts[0].Trim();
        before.gameObject.SetActive(before.text != "");
        after.text = parts.Length > 1 ? parts[1].Trim() : "";
        for (int i = 0; i < rowKeys.Count; i++)
        {
            rowKeys[i].Shape.gameObject.SetActive(i < keys.Length);
            if (i < keys.Length)
                rowKeys[i].Label.text = keys[i];
        }
        float x = shown == ShopLesson.Basket ? 160f : 0f;   // 비춘 판과 겹치지 않게
        row.anchoredPosition = new Vector2(x, RowY);
    }

    private KeyCap NewKey(Transform parent, int size)
    {
        Image shape = TempUi.CreateImage(parent, "Key", Vector2.zero, Vector2.zero, keyColor);
        shape.raycastTarget = false;
        UiArt.Slice(shape, art.Button);
        AddRow(shape.gameObject, 0f).padding = new RectOffset(28, 34, 10, 20);   // 오른쪽과 아래에는 그림의 그늘이 있다
        return new KeyCap { Shape = shape, Label = NewText(shape.transform, "KeyName", size, keyInkColor) };
    }

    // 안의 것 크기에 맞춰 커지는 가로 줄
    private static HorizontalLayoutGroup AddRow(GameObject target, float spacing)
    {
        var layout = target.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = spacing;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        var fit = target.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return layout;
    }

    private Text NewText(Transform parent, string textName, int size, Color color)
    {
        Text text = TempUi.CreateText(parent, textName, Vector2.zero, new Vector2(1600f, 100f), size, TextAnchor.MiddleCenter, font, color);
        text.supportRichText = true;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    // ---------- 자리: 화면 가운데가 0 ----------

    private Vector2 InWorld(Vector3 world) => transform.InverseTransformPoint((Vector2)trip.View.WorldToScreenPoint(world));
    private Vector2 PlayerSpot => InWorld(player.position + Vector3.up * 0.9f);
    private static Rect Around(Vector2 center, Vector2 size) => new Rect(center - size / 2f, size);
    private Rect Padded(Rect rect) => Rect.MinMaxRect(rect.xMin - holePadding, rect.yMin - holePadding, rect.xMax + holePadding, rect.yMax + holePadding);

    // 덮어 그리는 캔버스라 월드 위치가 곧 화면 픽셀이다
    private Rect ToLocal(RectTransform target)
    {
        target.GetWorldCorners(corners);
        Vector2 min = transform.InverseTransformPoint(corners[0]), max = min;
        foreach (Vector3 corner in corners)
        {
            Vector2 at = transform.InverseTransformPoint(corner);
            min = Vector2.Min(min, at);
            max = Vector2.Max(max, at);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }
}
