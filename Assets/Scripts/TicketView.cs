using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 주문서 (기획서 4.2, 시안 D: Docs/UI/주문서/주문서_시안.html). 밧줄에 나무 집게로 매단 양피지.
// 줄마다 "재료 이름 · 그 재료의 키 · 개수만큼 아이콘". 넣은 것은 원래 색, 아직은 흐린 회색,
// 잘못 넣은 것은 빨간 테두리로 틀린 그 자리(그때 채우던 줄의 그 순서)에 끼어든다. 다 넣은 줄도 색을 그대로 둔다.
// 보여 주기만 한다. 주문·진행은 MakingController(지금 자리)에서, 키는 조리대(PrepTable)에서, 아이콘은 BinFoodLook에서 읽는다.
// 주문 난이도 단계(기획서 4.3)마다 모양이 다르다 (시안: Docs/UI/주문서/주문서_단계별.html):
//   0·4단계 종류별 줄 · 1단계 순서 번호, 지금 줄에 ▶ · 2단계 한 줄 아이콘 띠, 지금 칸에 ▶ · 3단계 더해진 재료에 +Extra. 4단계 제목은 Special.
// 끝없는 배고픔의 라운드 주문 (시안: Docs/UI/라운드주문_시안.html):
//   5 그림의 이름과 작은 그림(순서는 조리대에 그려진다) · 6 연타: 아이콘을 겹쳐 쌓고 남은 수 · 7 두툼한 재료의 키 앞에 노란 Shift
public class TicketView : MonoBehaviour
{
    [SerializeField] private MakingController controller;
    [SerializeField] private BinFoodLook look;
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private UiArt art;

    [Header("모양 (시안 D)")]
    [Tooltip("키와 +Extra의 글자색. 종이 자체는 그림(UiArt)이다")]
    [SerializeField] private Color paperColor = new Color(0.957f, 0.902f, 0.769f);
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color softInkColor = new Color(0.54f, 0.416f, 0.235f);
    [SerializeField] private Color wrongColor = new Color(0.84f, 0.16f, 0.10f);
    [Tooltip("아직 안 넣은 아이콘: 회색으로 바꾸고 흐리게")]
    [SerializeField] private Color todoTint = new Color(0.55f, 0.55f, 0.55f, 0.45f);
    [Header("주문 난이도 단계 (Docs/UI/주문서/주문서_단계별.html)")]
    [Tooltip("1·2단계: 지금 넣을 줄·칸의 바탕과 테두리")]
    [SerializeField] private Color nowColor = new Color(1f, 0.965f, 0.847f);
    [SerializeField] private Color nowEdgeColor = new Color(0.886f, 0.659f, 0.227f);
    [Tooltip("1·2단계: 아직 차례가 아닌 줄·칸의 흐림")]
    [SerializeField, Range(0f, 1f)] private float laterAlpha = 0.4f;
    [Tooltip("1·2단계: 차례가 아닌 키의 바탕. 지금 칠 키만 진하게 켜진다")]
    [SerializeField, Range(0f, 1f)] private float unlitKeyAlpha = 0.12f;
    [Tooltip("3단계: 레시피에 더해진 재료의 이름과 +Extra 색")]
    [SerializeField] private Color extraColor = new Color(0.25f, 0.48f, 0.11f);
    [Tooltip("2단계: 아이콘 띠 한 줄에 놓는 칸 수. 넘으면 다음 줄")]
    [SerializeField, Min(1)] private int stripPerRow = 10;
    [Tooltip("1·2단계: 지금 넣을 줄·칸 앞의 ▶ 크기. 2단계는 칸 사이를 이만큼 띄워 ▶ 자리를 둔다")]
    [SerializeField, Min(1f)] private float arrowSize = 22f;
    [Tooltip("순서 자유 주문서: 재료가 이 종류 수부터 두 단으로 나눈다. 길어지면 샌드위치를 가린다")]
    [SerializeField, Min(2)] private int twoColumnsFrom = 4;
    [Tooltip("두 단 사이 간격")]
    [SerializeField, Min(0f)] private float columnGap = 28f;
    [Header("라운드 주문 (Docs/UI/라운드주문_시안.html)")]
    [Tooltip("그림 주문: 작은 그림에서 키 한 칸의 너비")]
    [SerializeField, Min(1f)] private float pictureStep = 24f;                                     // TODO(임시)
    [SerializeField] private Color pictureLineColor = new Color(0.69f, 0.54f, 0.31f);
    [SerializeField] private Color sauceColor = new Color(1f, 0.76f, 0.1f);
    [SerializeField] private Color shiftColor = new Color(1f, 0.85f, 0.3f);
    [Tooltip("한 재료가 이만큼부터는 아이콘을 겹쳐 쌓고 남은 수를 적는다")]
    [SerializeField, Min(2)] private int pileFrom = 6;                                             // TODO(임시)
    [SerializeField] private float paperWidth = 460f;
    [SerializeField] private float topMargin = 12f;   // 화면 위에서 밧줄까지
    [Tooltip("종이의 왼쪽 끝(화면 가운데가 0). 여기서 오른쪽으로만 넓어져서 재료 이름과 키가 늘 같은 자리에서 시작한다")]
    [SerializeField] private float leftX = -420f;       // TODO(임시)
    [Tooltip("종이의 오른쪽 끝이 넘지 않을 자리(화면 가운데가 0). 잘못 넣은 재료로 더 길어지면 종이가 왼쪽으로 밀린다")]
    [SerializeField] private float rightLimit = 495f;   // TODO(임시)
    [Tooltip("종이가 이 크기를 넘으면 그만큼 작게 그린다. 0이면 줄이지 않는다 (가게의 왼쪽 판)")]
    [SerializeField] private Vector2 fitInto;
    [SerializeField] private float iconSize = 56f;
    [SerializeField] private float nameWidth = 150f;
    [SerializeField] private float titleSize = 38f;
    [SerializeField] private float nameSize = 29f;

    [Header("손님의 말풍선 (시안 Docs/UI/손님주문_시안.html B)")]
    [Tooltip("종이의 왼쪽 끝에 붙는 말풍선 꼬리")]
    [SerializeField] private Sprite tailArt;
    [Tooltip("말풍선일 때 종이의 왼쪽 위 (화면 위쪽 가운데가 0)")]
    [SerializeField] private Vector2 bubbleAt = new Vector2(8f, -136f);      // TODO(임시)
    [Tooltip("말풍선일 때 오른쪽 끝이 넘지 않을 자리")]
    [SerializeField] private float bubbleRightLimit = 938f;                  // TODO(임시)
    [Tooltip("종이 위에서 꼬리까지. 종이가 짧으면 꼬리가 올라간다")]
    [SerializeField, Min(0f)] private float tailDrop = 150f;                 // TODO(임시)

    private RectTransform paper;
    private RectTransform tail;
    private RectTransform body;      // 제목 아래 줄들
    private TMP_Text titleText;
    private TMP_Text numberText;
    private GameObject rope;
    private GameObject clip;
    private WorkSession shownSession;
    private int shownVersion = -1;
    // 줄마다 키가 있는 자리와, 가려질 끝의 두 자리. 다시 그릴 때마다 새로 적는다.
    private readonly Dictionary<int, List<RectTransform>> keySpots = new Dictionary<int, List<RectTransform>>();
    private readonly Dictionary<int, List<RectTransform>> countSpots = new Dictionary<int, List<RectTransform>>();

    // 끝의 재료를 가리는 쪽(벌레)이 덮는 자리 수. 그 밑의 진짜 재료는 하나이거나 둘이다.
    public const int TailSlots = 2;
    private const float PaperDrop = 6f;    // 밧줄에서 종이 위까지
    private const float NameKeyGap = 8f;   // 긴 이름과 키 사이에 적어도 이만큼
    private const float HangAngle = 0.6f;  // 밧줄에 걸린 종이의 기울기
    private static readonly Vector2 TailSize = new Vector2(104f, 88f);
    private const float TailOverlap = 22f;   // 꼬리가 종이의 왼쪽 테두리를 덮는 너비
    private const float TailBottom = 52f;    // 꼬리 아래에 남길 종이
    private int tailLine = -1;
    private int tailUnder;
    private bool tailChanged;

    public RectTransform Paper => paper;
    public RectTransform LastIcon { get; private set; }   // 마지막에 넣은 재료의 칸. 넣은 것이 없으면 null
    public Vector2 Nudge { get; set; }   // 종이를 제자리에서 이만큼 벗어나 그린다 (TicketFeel의 흔들림)

    // 켜면 종이를 걸지 않는다. 조리대가 주문서 노릇을 할 때 (CounterOrderView)
    public bool Hidden
    {
        get => hidden;
        set
        {
            if (hidden == value)
                return;
            hidden = value;
            HangPaper();
            tailChanged = true;   // 다시 그린다
        }
    }
    private bool hidden;

    // 켜면 밧줄에 걸지 않고 손님의 말풍선으로 띄운다 (GuestView)
    public bool Speaks
    {
        get => speaks;
        set
        {
            if (speaks == value)
                return;
            speaks = value;
            HangPaper();
        }
    }
    private bool speaks;

    private void HangPaper()
    {
        clip.SetActive(!hidden && !speaks);
        tail.gameObject.SetActive(speaks);
        paper.localRotation = Quaternion.Euler(0f, 0f, speaks ? 0f : HangAngle);
    }

    // 지금 이 작업의 주문서를 보여 주고 있나
    public bool Shows(WorkSession session) => session != null && session == shownSession;

    // 이 줄의 끝 두 자리가 가려진다. 밑에 진짜 재료가 under개이고 모자라는 자리는 빈칸으로 비워 둔다.
    // 그래야 종이 너비나 맨 뒤의 +Extra 자리로 개수를 알 수 없다. 가리는 줄이 없으면 -1.
    public void HideTail(int line, int under)
    {
        if (line == tailLine && under == tailUnder)
            return;
        tailLine = line;
        tailUnder = under;
        tailChanged = true;
    }

    // 주문서의 한 줄에서 키(또는 HideTail로 정한 끝의 두 자리)가 보이는 자리들. 그 위를 가리는 쪽(벌레)이 읽는다. 없으면 빈 목록.
    public IReadOnlyList<RectTransform> SpotsOf(int line, bool count) =>
        (count ? countSpots : keySpots).TryGetValue(line, out List<RectTransform> spots) ? spots : (IReadOnlyList<RectTransform>)System.Array.Empty<RectTransform>();

    private static void AddSpot(Dictionary<int, List<RectTransform>> spots, int line, RectTransform spot)
    {
        if (!spots.TryGetValue(line, out List<RectTransform> list))
            spots[line] = list = new List<RectTransform>();
        list.Add(spot);
    }

    private void Awake()
    {
        var root = (RectTransform)transform;
        root.anchorMin = new Vector2(0f, 1f);
        root.anchorMax = new Vector2(1f, 1f);
        root.pivot = new Vector2(0.5f, 1f);
        root.anchoredPosition = Vector2.zero;
        root.sizeDelta = new Vector2(0f, 0f);

        Image ropeImage = NewImage("Rope", transform, Color.white);
        ropeImage.sprite = art.Rope;
        ropeImage.type = Image.Type.Tiled;
        rope = ropeImage.gameObject;
        var ropeRect = (RectTransform)rope.transform;
        ropeRect.anchorMin = new Vector2(0f, 1f);
        ropeRect.anchorMax = new Vector2(1f, 1f);
        ropeRect.pivot = new Vector2(0.5f, 0.5f);
        ropeRect.sizeDelta = new Vector2(0f, 16f);
        ropeRect.anchoredPosition = new Vector2(0f, -topMargin);

        Image paperImage = NewImage("Paper", transform, Color.white);
        UiArt.Slice(paperImage, art.TornPaper);
        paper = (RectTransform)paperImage.transform;
        paper.anchorMin = paper.anchorMax = new Vector2(0.5f, 1f);
        paper.pivot = new Vector2(0f, 1f);
        paper.anchoredPosition = new Vector2(leftX, -topMargin - PaperDrop);
        paper.localRotation = Quaternion.Euler(0f, 0f, HangAngle);
        var layout = paper.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(24, 30, 32, 38)   /* 오른쪽과 아래에는 그림의 그늘이 있다 */;
        layout.spacing = 4f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        var fit = paper.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;   // 긴 줄(스페셜 등)이 있으면 종이가 넓어진다
        paper.sizeDelta = new Vector2(paperWidth, 0f);

        // 제목 줄: 메뉴 이름 ··· #주문 번호, 아래 점선 대신 가는 줄
        RectTransform title = NewRow("Title", paper, 0f);
        title.gameObject.AddComponent<LayoutElement>().minWidth = paperWidth - layout.padding.horizontal;   // 종이 최소 폭
        titleText = NewText("Name", title, titleSize, inkColor, TextAlignmentOptions.Left);
        titleText.GetComponent<LayoutElement>().flexibleWidth = 1f;
        numberText = NewText("Number", title, nameSize * 0.8f, softInkColor, TextAlignmentOptions.BottomRight);
        Image rule = NewImage("Rule", paper, inkColor);
        rule.sprite = art.Rule;
        rule.gameObject.AddComponent<LayoutElement>().preferredHeight = 6f;

        body = (RectTransform)new GameObject("Lines", typeof(RectTransform)).transform;
        body.SetParent(paper, false);
        AddLineLayout(body);

        clip = art.NewClip(transform, Vector2.zero).gameObject;
        var clipRect = (RectTransform)clip.transform;
        clipRect.anchorMin = clipRect.anchorMax = new Vector2(0.5f, 1f);
        clipRect.pivot = new Vector2(0.5f, 1f);
        clipRect.anchoredPosition = new Vector2(leftX + paperWidth / 2f, -topMargin + 10f);

        tail = UiArt.NewPicture(paper, "Tail", Vector2.zero, TailSize, tailArt).rectTransform;
        tail.anchorMin = tail.anchorMax = new Vector2(0f, 1f);
        tail.pivot = new Vector2(1f, 1f);
        tail.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        tail.gameObject.SetActive(false);

        paper.gameObject.SetActive(false);
        GameText.Changed += RedrawTicket;
    }

    private void RedrawTicket() => tailChanged = true;

    private void OnDestroy() => GameText.Changed -= RedrawTicket;

    // 주문이 바뀌거나 키를 누르거나 지웠을 때만 다시 그린다.
    private void LateUpdate()
    {
        Place();
        MakingStation station = controller.IsInZone ? controller.CurrentStation : null;
        WorkSession session = station?.Session;
        int version = session?.Version ?? -1;
        if (session == shownSession && version == shownVersion && !tailChanged)
            return;
        tailChanged = false;
        shownSession = session;
        shownVersion = version;

        paper.gameObject.SetActive(session != null && !hidden);
        if (session != null && !hidden)
            Rebuild(station, session);
    }

    // Free: 순서와 상관없거나 이미 넣은 것, Now: 순서대로 할 때 지금 넣을 것(▶), Later: 아직 차례가 아닌 것(흐리게)
    private enum LineState { Free, Now, Later }

    private void Rebuild(MakingStation station, WorkSession session)
    {
        for (int i = body.childCount - 1; i >= 0; i--)
            Destroy(body.GetChild(i).gameObject);
        LastIcon = null;
        keySpots.Clear();
        countSpots.Clear();

        Sandwich sandwich = station.Current;
        OrderShape shape = sandwich?.Order.Shape;
        KeyPicture picture = shape?.PictureIn(station.Zone.Type);
        titleText.text = sandwich != null ? TitleOf(sandwich, picture, session.Order) : session.Order.Title;
        numberText.text = sandwich != null ? $"#{sandwich.Order.Number}" : "";

        if (picture != null)
            BuildPicture(session, picture);
        else if (session.Order.InOrder && shape != null && shape.Stage is 2 or OrderShape.DuoStage)
            BuildStrip(station, session);
        else if (session.Order.InOrder)
            BuildSteps(station, session);
        else
            BuildGroups(station, session, shape);
        LayoutRebuilder.ForceRebuildLayoutImmediate(paper);
        float scale = 1f;
        if (fitInto.x > 0f)
            scale = Mathf.Min(scale, fitInto.x / paper.rect.width);
        if (fitInto.y > 0f)
            scale = Mathf.Min(scale, fitInto.y / paper.rect.height);
        paper.localScale = Vector3.one * scale;
        Place();
    }

    private static string TitleOf(Sandwich sandwich, KeyPicture picture, WorkOrder order)
    {
        if (picture != null)
            return GameText.Name(picture.DisplayName);
        switch (sandwich.Order.Shape.Stage)
        {
            case OrderShape.BurstStage:
                WorkOrderLine most = order.Lines.OrderByDescending(line => line.Required).First();
                return GameText.Get("ticket.burst", GameText.Name(most.Label));
            case OrderShape.ThickStage:
                return GameText.Get("ticket.thick");
            case OrderShape.DuoStage:
                return GameText.Get("ticket.duo");
            default:
                return Spaced(GameText.Name(sandwich.MenuName));
        }
    }

    // 5 그림: 작은 그림과 할 일만 적는다. 어디를 칠지는 조리대의 그림(CounterPictureView)이 보여 준다. 잘못 넣은 것은 그 아래에.
    private void BuildPicture(WorkSession session, KeyPicture picture)
    {
        List<Vector2> points = picture.Keys.Select(key => Vector2.Scale(TypingKeyLayout.Position(key), new Vector2(pictureStep, -pictureStep * 1.25f))).ToList();
        var low = new Vector2(points.Min(p => p.x), points.Min(p => p.y));
        Vector2 size = new Vector2(points.Max(p => p.x), points.Max(p => p.y)) - low;
        for (int i = 0; i < points.Count; i++)
            points[i] -= low + size / 2f;
        const float width = 9f;

        RectTransform row = NewRow("Picture", body, 0f);
        row.GetComponent<HorizontalLayoutGroup>().spacing = 24f;
        var frame = (RectTransform)new GameObject("Small", typeof(RectTransform)).transform;
        frame.SetParent(row, false);
        var element = frame.gameObject.AddComponent<LayoutElement>();
        element.preferredWidth = size.x + width * 2f;
        element.preferredHeight = pictureStep * 2.5f + width * 2f;
        if (session.IsExact && picture.Filled)
            PathArt.Fill(frame, points, sauceColor);
        PathArt.Line(frame, points, points.Count, width, pictureLineColor);
        PathArt.Line(frame, points, session.MatchedCount, width, inkColor);

        NewText("Hint", row, nameSize * 0.85f, softInkColor, TextAlignmentOptions.Left).text = GameText.Get(session.IsExact ? "ticket.picture.done" : "ticket.picture.draw");

        RectTransform wrongs = null;
        for (int i = 0; i < session.Entries.Count; i++)
        {
            if (!session.IsWrong(i))
                continue;
            wrongs ??= NewRow("Wrong", body, iconSize);
            RectTransform icon = NewIcon(wrongs, session.Entries[i].Item as IngredientData, wrong: true);
            LastIcon = i == session.Entries.Count - 1 ? icon : null;
        }
        if (wrongs != null)
            NewText("Backspace", wrongs, nameSize, wrongColor, TextAlignmentOptions.Left).text = " Backspace";
    }

    private void Place()
    {
        Vector2 at = speaks ? bubbleAt : new Vector2(leftX, -topMargin - PaperDrop);
        at.x = Mathf.Min(at.x, (speaks ? bubbleRightLimit : rightLimit) - paper.rect.width * paper.localScale.x);
        paper.anchoredPosition = at + Nudge;
        tail.anchoredPosition = new Vector2(TailOverlap, -Mathf.Min(tailDrop, paper.rect.height - TailSize.y - TailBottom));
    }

    // 0·3·4단계 (순서 자유): 종류별 머리글 아래 줄들. 3단계에서 더해진 재료는 +Extra.
    private void BuildGroups(MakingStation station, WorkSession session, OrderShape shape)
    {
        WorkOrder order = session.Order;
        int perColumn = order.Lines.Count >= twoColumnsFrom ? (order.Lines.Count + 1) / 2 : order.Lines.Count;
        Transform columns = perColumn < order.Lines.Count ? NewColumns() : null;
        Transform column = body;
        int placed = 0;
        foreach (string group in order.Groups)
        {
            bool first = true;
            for (int i = 0; i < order.Lines.Count; i++)
            {
                WorkOrderLine line = order.Lines[i];
                if (line.Group != group)
                    continue;
                if (columns != null && placed % perColumn == 0)
                {
                    column = NewColumn(columns);
                    first = true;   // 오른쪽 단에서 이어지는 종류도 머리글을 다시 쓴다
                }
                placed++;
                if (first)
                    NewGroupHead(column, group);
                first = false;
                bool extra = shape != null && line.Item is IngredientData item && shape.IsExtra(item);
                BuildLine(column, station, session, i, LineState.Free, 0, extra);
            }
        }
        BuildEmptyOrder(session);
    }

    // 두 단: 왼쪽 단을 위에서 아래로 읽고 오른쪽 단으로 넘어간다 (구현 중 결정 2026-12-22)
    private Transform NewColumns()
    {
        RectTransform row = NewRow("Columns", body, 0f);
        var layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = columnGap;
        layout.childAlignment = TextAnchor.UpperLeft;
        return row;
    }

    private static Transform NewColumn(Transform parent)
    {
        Transform column = new GameObject("Column", typeof(RectTransform)).transform;
        column.SetParent(parent, false);
        AddLineLayout(column);
        return column;
    }

    private static void AddLineLayout(Component target)
    {
        var layout = target.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 2f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
    }

    // 이 구역에 넣을 것이 하나도 없는 주문: 잘못 넣은 것만 빈 줄에 보인다.
    private void BuildEmptyOrder(WorkSession session)
    {
        if (session.Order.Lines.Count > 0)
            return;
        RectTransform row = NewRow("Line", body, iconSize);
        foreach (WorkEntry entry in session.Entries)
            LastIcon = NewIcon(row, entry.Item as IngredientData, wrong: true);
    }

    // 1단계 (순서가 생김): 줄마다 순서 번호. 지금 넣을 줄은 ▶와 밝은 바탕, 아직 차례가 아닌 줄은 흐리게.
    private void BuildSteps(MakingStation station, WorkSession session)
    {
        WorkOrder order = session.Order;
        int now = -1;
        for (int i = 0; i < order.Lines.Count; i++)
        {
            bool done = session.FilledAt(i) >= order.Lines[i].Required;
            if (!done && now < 0)
                now = i;
            LineState state = done ? LineState.Free : i == now ? LineState.Now : LineState.Later;
            BuildLine(body, station, session, i, state, i + 1, false);
        }
        BuildEmptyOrder(session);
    }

    // 2단계 (순서가 뒤섞임): 종류별 줄 대신 한 줄로 늘어선 아이콘 띠, 아이콘마다 아래에 키.
    // 넣은 것을 누른 순서대로(틀린 것은 빨간 칸) 놓고, 이어서 아직 넣을 것을 놓는다. 다음에 넣을 칸은 ▶와 밝은 바탕.
    private void BuildStrip(MakingStation station, WorkSession session)
    {
        RectTransform row = null;
        int cells = 0;
        bool duo = station.Current.Order.Shape.Stage == OrderShape.DuoStage, rightHand = false;
        RectTransform NextRow(IngredientData item, bool wrong = false)
        {
            // 8 양손: 왼손 묶음과 오른손 묶음 사이를 띄우고, 다시 왼손이 되면 줄을 바꾼다. 잘못 넣은 재료는 묶음을 나누지 않는다.
            bool nowRight = duo && (wrong ? rightHand : KeyOf(station, item) is Key key && TypingKeyLayout.IsRightHand(key));
            if (nowRight && !rightHand && row != null)
                NewHandGap(row);
            bool nextTurn = rightHand && !nowRight;
            rightHand = nowRight;
            if (row == null || nextTurn || !duo && cells % stripPerRow == 0)
            {
                row = NewRow("Strip", body, iconSize * 1.6f);
                var layout = row.GetComponent<HorizontalLayoutGroup>();
                layout.spacing = arrowSize;   // 칸 사이가 ▶ 자리. 진행해도 칸이 움직이지 않는다
                layout.padding.left = Mathf.RoundToInt(arrowSize);
            }
            cells++;
            return row;
        }

        for (int i = 0; i < session.Entries.Count; i++)
        {
            var entered = session.Entries[i].Item as IngredientData;
            NewCell(NextRow(entered, session.IsWrong(i)), station, entered, LineState.Free, session.IsWrong(i), last: i == session.Entries.Count - 1);
        }

        var sequence = new List<int>();   // 칸마다 몇 번째 줄의 재료인가
        for (int i = 0; i < session.Order.Lines.Count; i++)
            for (int n = 0; n < session.Order.Lines[i].Required; n++)
                sequence.Add(i);
        for (int i = session.MatchedCount; i < sequence.Count; i++)
        {
            var item = session.Order.Lines[sequence[i]].Item as IngredientData;
            AddSpot(keySpots, sequence[i], NewCell(NextRow(item), station, item, i == session.MatchedCount ? LineState.Now : LineState.Later, false));
        }
    }

    private static void NewHandGap(RectTransform row)
    {
        var gap = new GameObject("HandGap", typeof(RectTransform), typeof(LayoutElement));
        gap.transform.SetParent(row, false);
        gap.GetComponent<LayoutElement>().preferredWidth = 6f;   // 양옆의 칸 사이와 더해진다
    }

    // 칸의 키 자리를 돌려준다.
    private RectTransform NewCell(RectTransform row, MakingStation station, IngredientData ingredient, LineState state, bool wrong, bool last = false)
    {
        Image cell = NewImage("Cell", row, wrong ? WithAlpha(wrongColor, 0.25f) : state == LineState.Now ? nowColor : Color.clear);
        if (wrong || state == LineState.Now)
            AddOutline(cell, wrong ? wrongColor : nowEdgeColor);
        var layout = cell.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(3, 3, 3, 3);
        layout.spacing = 2f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;

        RectTransform icon = NewIcon((RectTransform)cell.transform, ingredient, wrong: false, todo: state == LineState.Later);
        if (last)
            LastIcon = icon;
        // 틀린 칸에는 키를 안 쓴다. 눌러야 할 키로 착각하기 때문이다 (구현 중 결정 2026-12-22). 자리는 비워 둬서 줄이 흔들리지 않는다.
        RectTransform badge = NewKeyBadge(cell.transform, KeyOf(station, ingredient), 0.6f, lit: state == LineState.Now, hidden: wrong);

        if (state == LineState.Now)   // 칸 왼쪽 바깥, 칸 사이에 놓는다
        {
            Image arrow = NewArrow(cell.transform, true);
            arrow.GetComponent<LayoutElement>().ignoreLayout = true;
            RectTransform rect = arrow.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.sizeDelta = new Vector2(arrowSize, arrowSize);
            rect.anchoredPosition = new Vector2(-2f, 0f);
        }
        return badge;
    }

    // 지금 넣을 것을 가리키는 ▶. 글꼴에 없는 글자라 그림으로 그린다. 안 보일 때도 자리는 차지해 줄이 맞는다.
    private Image NewArrow(Transform parent, bool visible)
    {
        Image arrow = NewImage("Arrow", parent, visible ? inkColor : Color.clear);
        arrow.sprite = PathArt.Arrow;
        arrow.preserveAspect = true;
        var element = arrow.gameObject.AddComponent<LayoutElement>();
        element.preferredWidth = element.preferredHeight = arrowSize;
        return arrow;
    }

    // 한 줄: [▶ 순서 번호] 이름 · [키] · 아이콘 × 필요 개수 [+Extra]
    // 아이콘은 이 줄에서 누른 순서대로: 맞은 것은 원래 색, 틀린 것은 빨간 테두리로 그 사이에. 이어서 아직 넣을 것.
    private void BuildLine(Transform parent, MakingStation station, WorkSession session, int lineIndex, LineState state, int step, bool extra)
    {
        WorkOrderLine line = session.Order.Lines[lineIndex];
        int filled = session.FilledAt(lineIndex);
        RectTransform row = NewRow("Line", parent, iconSize);
        if (state == LineState.Now)
        {
            Image glow = row.gameObject.AddComponent<Image>();
            glow.color = nowColor;
            glow.raycastTarget = false;
            AddOutline(glow, nowEdgeColor);
        }
        float alpha = state == LineState.Later ? laterAlpha : 1f;

        if (step > 0)
        {
            NewArrow(row, state == LineState.Now);
            TMP_Text number = NewText("Step", row, nameSize * 0.75f, WithAlpha(state == LineState.Now ? nowEdgeColor : softInkColor, alpha), TextAlignmentOptions.Center);
            number.text = step.ToString();
            number.GetComponent<LayoutElement>().preferredWidth = iconSize * 0.5f;
        }

        TMP_Text name = NewText("Name", row, nameSize, WithAlpha(extra ? extraColor : inkColor, alpha), TextAlignmentOptions.Left);
        name.text = GameText.Name(line.Label);
        name.enableAutoSizing = true;   // 긴 이름(Honey Mustard)은 키에 닿지 않게 글자를 조금 줄인다
        name.margin = new Vector4(0f, 0f, NameKeyGap, 0f);
        name.fontSizeMin = nameSize * 0.6f;
        name.fontSizeMax = nameSize;
        name.GetComponent<LayoutElement>().preferredWidth = nameWidth;

        var ingredient = line.Item as IngredientData;
        NewShiftBadge(row, session.Order, line);
        AddSpot(keySpots, lineIndex, NewKeyBadge(row, KeyOf(station, ingredient), 0.75f, lit: step == 0 || state == LineState.Now));

        int icons = 0;
        bool pile = line.Required >= pileFrom;
        RectTransform iconRow = row;
        if (pile)
        {
            iconRow = NewRow("Pile", row, iconSize);
            iconRow.GetComponent<HorizontalLayoutGroup>().spacing = -iconSize * 0.62f;
        }
        for (int i = 0; i < session.Entries.Count; i++)
            if (session.LineOf(i) == lineIndex)
            {
                RectTransform icon = NewIcon(iconRow, session.Entries[i].Item as IngredientData, session.IsWrong(i), thick: session.Entries[i].Thick);
                if (i == session.Entries.Count - 1)
                    LastIcon = icon;
                icons++;
            }
        for (int i = filled; i < line.Required; i++, icons++)
            NewIcon(iconRow, ingredient, wrong: false, todo: true, thick: line.Thick);
        if (pile)
            NewText("Left", row, nameSize * 1.2f, inkColor, TextAlignmentOptions.Left).text =
                filled < line.Required ? $" ×{line.Required - filled}" : " " + GameText.Get("ticket.pile.done");

        if (lineIndex == tailLine)
        {
            AddSpot(countSpots, lineIndex, NewTailSpot(row, step > 0, Mathf.Max(0, icons - tailUnder)));
            for (int i = tailUnder; i < TailSlots; i++)
                NewBlank(row);
        }

        if (extra)
        {
            Image tag = NewImage("Extra", row, extraColor);
            UiArt.Slice(tag, art.Key);
            var tagLayout = tag.gameObject.AddComponent<LayoutElement>();
            tagLayout.preferredWidth = iconSize * 1.2f;
            tagLayout.preferredHeight = iconSize * 0.5f;
            TMP_Text label = NewText("Label", tag.transform, nameSize * 0.55f, paperColor, TextAlignmentOptions.Center);
            label.text = GameText.Get("ticket.extra");
            Stretch((RectTransform)label.transform);
        }
    }

    // 재료 하나만큼의 빈칸
    private void NewBlank(Transform row)
    {
        var element = new GameObject("Blank", typeof(RectTransform)).AddComponent<LayoutElement>();
        element.transform.SetParent(row, false);
        element.preferredWidth = element.preferredHeight = iconSize;
    }

    // 가려질 끝의 두 자리: first번째 그림부터. 배치에는 끼지 않는다.
    private RectTransform NewTailSpot(RectTransform row, bool hasStep, int first)
    {
        var spot = (RectTransform)new GameObject("TailSpot", typeof(RectTransform)).transform;
        spot.SetParent(row, false);
        spot.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        float gap = row.GetComponent<HorizontalLayoutGroup>().spacing;
        float left = nameWidth + iconSize * 0.75f + gap * 2f;
        if (hasStep)
            left += arrowSize + iconSize * 0.5f + gap * 2f;
        left += first * (iconSize + gap);
        spot.anchorMin = Vector2.zero;
        spot.anchorMax = new Vector2(0f, 1f);
        spot.offsetMin = new Vector2(left, 0f);
        spot.offsetMax = new Vector2(left + TailSlots * iconSize + (TailSlots - 1) * gap, 0f);
        return spot;
    }

    // 두툼한 재료의 키 앞에 붙는 노란 Shift. 섞여 있는 보통 재료는 자리만 비워 두어 키가 한 줄로 맞는다.
    private void NewShiftBadge(RectTransform row, WorkOrder order, WorkOrderLine line)
    {
        if (!order.Lines.Any(other => other.Thick))
            return;
        Image badge = NewImage("Shift", row, line.Thick ? inkColor : Color.clear);
        UiArt.Slice(badge, art.Key);
        var element = badge.gameObject.AddComponent<LayoutElement>();
        element.preferredWidth = iconSize * 1.3f;
        element.preferredHeight = iconSize * 0.75f;
        if (!line.Thick)
            return;
        Image face = NewImage("Face", badge.transform, shiftColor);
        UiArt.Slice(face, art.Key);
        Stretch(face.rectTransform);
        face.rectTransform.offsetMin = Vector2.one * 3f;
        face.rectTransform.offsetMax = Vector2.one * -3f;
        TMP_Text label = NewText("Label", face.transform, nameSize * 0.8f, inkColor, TextAlignmentOptions.Center);
        label.text = "Shift";
        Stretch((RectTransform)label.transform);
    }

    private void NewGroupHead(Transform parent, string group) =>
        NewText("Group", parent, nameSize * 0.6f, softInkColor, TextAlignmentOptions.Left).text = GameText.Name(group);

    // lit: 지금 쳐도 되는 키(진한 바탕). 순서가 있는 주문서에서 지났거나 아직인 키는 꺼진다. hidden: 자리만 차지한다.
    private RectTransform NewKeyBadge(Transform parent, Key? key, float scale, bool lit, bool hidden = false)
    {
        float labelScale = key.HasValue ? TypingKeyLayout.LabelScale(key.Value) : 1f;
        Image badge = NewImage("Key", parent, WithAlpha(inkColor, hidden ? 0f : lit ? 1f : unlitKeyAlpha));
        UiArt.Slice(badge, art.Key);
        var badgeLayout = badge.gameObject.AddComponent<LayoutElement>();
        badgeLayout.preferredWidth = badgeLayout.preferredHeight = iconSize * scale;
        TMP_Text keyText = NewText("Label", badge.transform, nameSize * scale * 1.1f * labelScale, lit ? paperColor : softInkColor, TextAlignmentOptions.Center);
        keyText.text = hidden ? "" : key.HasValue ? TypingKeyLayout.Label(key.Value) : "?";
        Stretch((RectTransform)keyText.transform);
        if (labelScale > 1f)
        {
            // 기호는 글자 모양 자체를 칸 가운데에 맞춘다. ' 는 조금 위에 둔다.
            keyText.fontStyle = FontStyles.Bold;
            keyText.alignment = TextAlignmentOptions.MidlineGeoAligned;
            float shift = key == Key.Quote ? 0.15f : 0f;
            ((RectTransform)keyText.transform).anchoredPosition = new Vector2(0f, iconSize * scale * shift);
        }
        return (RectTransform)badge.transform;
    }

    private static Key? KeyOf(MakingStation station, IngredientData ingredient) =>
        ingredient != null && station.Zone.TryGetBinOf(ingredient, out IngredientBin bin) ? bin.Key : (Key?)null;

    private static void AddOutline(Graphic graphic, Color color)
    {
        var outline = graphic.gameObject.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(2f, -2f);
    }

    private RectTransform NewIcon(RectTransform row, IngredientData ingredient, bool wrong, bool todo = false, bool thick = false)
    {
        Image frame = NewImage("Icon", row, wrong ? WithAlpha(wrongColor, 0.25f) : Color.clear);
        var element = frame.gameObject.AddComponent<LayoutElement>();
        element.preferredWidth = element.preferredHeight = iconSize;
        if (wrong)
            AddOutline(frame, wrongColor);

        BinFoodLook.Entry food = ingredient != null && look != null ? look.Find(ingredient) : null;
        Image icon = NewImage("Picture", frame.transform, todo ? todoTint : food != null ? food.tint : Color.white);
        icon.sprite = food?.icon;
        icon.preserveAspect = true;
        if (icon.sprite == null)
            icon.color = todo ? todoTint : softInkColor;   // 아이콘이 없는 재료는 색 네모
        Stretch(icon.rectTransform);
        if (thick)   // 두툼한 재료는 칸보다 조금 크게
        {
            icon.rectTransform.offsetMin = Vector2.one * -6f;
            icon.rectTransform.offsetMax = Vector2.one * 6f;
        }
        return (RectTransform)frame.transform;
    }

    private RectTransform NewRow(string rowName, Transform parent, float height)
    {
        var go = new GameObject(rowName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var layout = go.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 4f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        if (height > 0f)
            go.AddComponent<LayoutElement>().minHeight = height;
        return (RectTransform)go.transform;
    }

    private TMP_Text NewText(string textName, Transform parent, float size, Color color, TextAlignmentOptions alignment)
    {
        var go = new GameObject(textName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<TextMeshProUGUI>();
        if (font != null)
            text.font = font;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        go.AddComponent<LayoutElement>();
        return text;
    }

    private static Image NewImage(string imageName, Transform parent, Color color)
    {
        var go = new GameObject(imageName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, color.a * alpha);

    // "HamSandwich" → "Ham Sandwich". TODO(임시): 레시피 이름을 데이터에서 띄어 쓰면 지운다.
    private static string Spaced(string name)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < name.Length; i++)
        {
            if (i > 0 && char.IsUpper(name[i]) && !char.IsUpper(name[i - 1]) && name[i - 1] != ' ')
                sb.Append(' ');
            sb.Append(name[i]);
        }
        return sb.ToString();
    }
}
