using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 채용창: 마을의 알림판을 가까이서 본 모습. 윗줄은 서빙 직원, 아랫줄은 조리 직원이다. 종이 한 장이 한 사람이고, 얼굴, 두 점수, 숙련도, 특성 둘, 계약금과 시급을 적는다. 뽑은 사람에게는 "내일부터", 영업 중에 내보낸 직원에게는 "오늘까지"가 붙는다. 보여 주기만 하고, 탭을 누르면 HiringBoard에 알린다. (시안 Docs/UI/채용창_시안.html 2번)
// 자리는 시안처럼 왼쪽 위에서 재서 적는다.
public class HiringBoardView : MonoBehaviour
{
    private const float RowHeight = 284f;
    private static readonly Vector2 BoardSize = new Vector2(1380f, 912f);
    private static readonly Vector2 CardSize = new Vector2(596f, 252f);

    // 종이 한 장
    private class Card
    {
        public RectTransform Root;
        public Image Edge, Paper, Glow, Pin, Face;
        public GameObject Person;
        public Text Name, Level, Role, SkillLabel, Good, Bad, When, EmptyTitle, EmptyText;
        public Text[] Values;
        public Image[][] Pips;
        public CoinText Fee, Wage;
    }

    [SerializeField] private HiringBoard board;
    [SerializeField] private ShopDay day;
    [SerializeField] private ShopStaffRules rules;
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;
    [Tooltip("서빙 직원: 털의 색마다의 얼굴")]
    [SerializeField] private Sprite[] faces = new Sprite[0];
    [Tooltip("조리 직원: 등딱지의 색마다의 얼굴. 비어 있으면 얼굴 없이 나온다")]
    [SerializeField] private Sprite[] cookFaces = new Sprite[0];

    [Header("모양")]
    [SerializeField] private Vector2 position = new Vector2(0f, -40f);            // TODO(임시)
    [SerializeField] private Color shadeColor = new Color(0.12f, 0.07f, 0.03f, 0.45f);
    [SerializeField] private Color lineColor = new Color(0.13f, 0.075f, 0.043f);
    [SerializeField] private Color frameColor = new Color(0.576f, 0.341f, 0.2f);
    [SerializeField] private Color woodColor = new Color(0.757f, 0.463f, 0.255f);
    [SerializeField] private Color cardColor = new Color(1f, 0.984f, 0.914f);
    [SerializeField] private Color cookCardColor = new Color(0.992f, 0.933f, 0.612f);
    [SerializeField] private Color cookPinColor = new Color(0.29f, 0.525f, 0.769f);
    [SerializeField] private Color emptyColor = new Color(0.67f, 0.396f, 0.212f);
    [SerializeField] private Color tabColor = new Color(0.788f, 0.655f, 0.478f);
    [SerializeField] private Color paperColor = new Color(1f, 0.945f, 0.81f);
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color pickColor = new Color(0.91f, 0.255f, 0.169f);
    [SerializeField] private Color pointColor = new Color(0.88f, 0.627f, 0.173f);
    [SerializeField] private Color priceColor = new Color(0.72f, 0.48f, 0.06f);
    [SerializeField] private Color shortColor = new Color(0.76f, 0.23f, 0.13f);
    [SerializeField] private Color goodColor = new Color(0.25f, 0.48f, 0.11f);

    private readonly List<Card> cards = new List<Card>();
    private Image shade, workersTab, applicantsTab;
    private Text workersLabel, applicantsLabel, applicantsNote, hint, keys, warning;
    private CoinText money, wages, missing;

    public Transform HintSpot => board.IsHere && !board.IsOpen ? board.transform : null;   // "E를 눌러 직원 알림판 보기"를 띄울 자리

    private void Awake()
    {
        shade = TempUi.CreateImage(transform, "HiringShade", Vector2.zero, new Vector2(4000f, 4000f), shadeColor);
        RectTransform root = Box(TempUi.CreateRounded(shade.transform, "Board", position, BoardSize, 16f, lineColor), frameColor, 7f, 12f);
        Box(TempUi.CreateImage(root, "Wood", Vector2.zero, BoardSize - Vector2.one * 68f, lineColor), woodColor, 6f, 0f);
        for (float top = 34f + 138f; top < BoardSize.y - 40f; top += 138f)
            TempUi.CreateImage(root, "Plank", Spot(BoardSize, 40f, top, BoardSize.x - 80f, 4f), new Vector2(BoardSize.x - 80f, 4f), lineColor);

        (workersTab, workersLabel) = Tab("Workers", 82f, 300f, true);
        (applicantsTab, applicantsLabel) = Tab("Applicants", 400f, 340f, false);
        money = Coins(root, "Money", BoardSize, 842f, 50f, 460f, 36, 1f, paperColor);
        wages = Coins(root, "Wages", BoardSize, 842f, 100f, 460f, 26, 1f, paperColor);
        applicantsNote = Line(root, "ApplicantsNote", BoardSize, 842f, 100f, 460f, 26, TextAnchor.MiddleRight, paperColor);
        for (int i = 0; i < HiringBoard.Rows.Length * HiringBoard.Columns; i++)
            cards.Add(NewCard(root, HiringBoard.Rows[i / HiringBoard.Columns], 74f + i % HiringBoard.Columns * 622f, 176f + i / HiringBoard.Columns * RowHeight));

        RectTransform foot = Foot("Hint", 74f, 650f);
        hint = Line(foot, "Text", foot.sizeDelta, 14f, 12f, 622f, 32, TextAnchor.MiddleCenter, inkColor);
        missing = Coins(foot, "Missing", foot.sizeDelta, 14f, 12f, 622f, 32, 0.5f, shortColor);
        RectTransform help = Foot("Keys", 742f, 550f);
        keys = Line(help, "Text", help.sizeDelta, 10f, 16f, 530f, 27, TextAnchor.MiddleCenter, inkColor);
        warning = Line(root, "Warning", BoardSize, 74f, BoardSize.y, 1218f, 28, TextAnchor.MiddleCenter, paperColor);
        shade.gameObject.SetActive(false);

        (Image, Text) Tab(string tabName, float left, float width, bool workers)
        {
            var size = new Vector2(width, 80f);
            Image edge = TempUi.CreateImage(root, tabName, Spot(BoardSize, left, 60f, size.x, size.y), size, lineColor);
            RectTransform paper = Box(edge, tabColor, 5f, 0f);
            TempUi.MakeButton(edge, () => board.ClickTab(workers)).targetGraphic = paper.GetComponent<Image>();
            return (paper.GetComponent<Image>(), Line(paper, "Text", size, 0f, 12f, width, 34, TextAnchor.MiddleCenter, inkColor));
        }
        RectTransform Foot(string footName, float left, float width)
        {
            var size = new Vector2(width, 82f);
            Image edge = TempUi.CreateImage(root, footName, Spot(BoardSize, left, 758f, size.x, size.y), size, lineColor);
            RectTransform paper = Box(edge, paperColor, 5f, 0f);
            paper.sizeDelta = size - Vector2.one * 10f;
            return paper;
        }
    }

    private void Start()
    {
        board.Hired += OnHired;
        board.Refused += OnRefused;
    }

    private void OnDestroy()
    {
        if (board != null)
        {
            board.Hired -= OnHired;
            board.Refused -= OnRefused;
        }
        foreach (Card card in cards)
            card.Root.DOKill();
    }

    private void LateUpdate()
    {
        shade.gameObject.SetActive(board.IsOpen);
        if (board.IsOpen)
            Refresh();
    }

    private void Refresh()
    {
        ShopStaff staff = day.Progress.Staff;
        workersTab.color = board.ShowsWorkers ? paperColor : tabColor;
        applicantsTab.color = board.ShowsWorkers ? tabColor : paperColor;
        workersLabel.text = GameText.Get("shop.staff.tab.workers", staff.Count);
        applicantsLabel.text = GameText.Get("shop.staff.tab.applicants", staff.Applicants.Count);
        money.Show(day.Progress.Money, GameText.Get("shop.staff.money"));
        wages.gameObject.SetActive(board.ShowsWorkers);
        wages.Show(staff.WagesDue(rules), GameText.Get("shop.staff.wages"));
        applicantsNote.text = board.ShowsWorkers ? "" : GameText.Get("shop.staff.day", day.Progress.Day);
        IReadOnlyList<ShopWorker> cells = board.Cells;
        for (int i = 0; i < cards.Count; i++)
            Show(cards[i], i, cells[i]);
        ShowHint();
        keys.text = GameText.Get("shop.staff.keys");
        warning.text = day.SaveFailed ? GameText.Get("shop.save.failed") : "";
    }

    private void Show(Card card, int cell, ShopWorker worker)
    {
        bool someone = worker != null, cooks = HiringBoard.Rows[cell / HiringBoard.Columns] == ShopJob.Cook;
        int column = cell % HiringBoard.Columns;
        Color paper = cooks ? cookCardColor : cardColor;
        card.Person.SetActive(someone);
        card.Pin.gameObject.SetActive(someone);
        card.Glow.enabled = someone && board.Selected == cell;
        card.Paper.color = someone ? paper : emptyColor;
        card.EmptyTitle.gameObject.SetActive(!someone);
        card.EmptyText.gameObject.SetActive(!someone);
        if (!someone)
        {
            string slot = !board.ShowsWorkers ? "hired" : column < day.StaffSlots ? "empty" : "locked";
            card.EmptyTitle.text = GameText.Get("shop.staff.slot." + slot);
            card.EmptyText.text = GameText.Get($"shop.staff.slot.{slot}.{(slot == "locked" ? (column + 1).ToString() : "text")}");
            return;
        }
        Sprite[] looks = cooks ? cookFaces : faces;
        card.Face.enabled = looks.Length > 0;
        card.Face.sprite = looks.Length > 0 ? looks[worker.Color % looks.Length] : null;
        card.Name.text = worker.Name;
        card.Role.text = GameText.Get(cooks ? "shop.staff.job.cook" : "shop.staff.job.server");
        card.SkillLabel.text = GameText.Get(cooks ? "shop.staff.accuracy" : "shop.staff.kindness");
        card.Values[0].text = cooks ? GameText.Get("shop.staff.speed.cook", rules.CookSecondsOf(worker).ToString("0.#"))
                                    : GameText.Get("shop.staff.speed.server", rules.CarrySecondsOf(worker).ToString("0.#"));
        card.Values[1].text = cooks ? GameText.Get("shop.staff.accuracy.cook", Mathf.RoundToInt(rules.HitRateOf(worker) * 100f))
                                    : GameText.Get("shop.staff.tips", Signed(rules.TipOf(worker)));
        for (int i = 0; i < ShopStaffRules.MaxPoint; i++)
        {
            card.Pips[0][i].color = i < worker.Speed ? pointColor : paper;
            card.Pips[1][i].color = i < worker.Skill ? pointColor : paper;
        }
        int level = rules.LevelOf(worker);
        card.Level.text = worker.Job == ShopJob.Server ? GameText.Get("shop.staff.level.server", level, rules.CarryLimitOf(worker)) : GameText.Get("shop.staff.level", level);
        card.Good.text = TraitText(worker, worker.Good, "good");
        card.Bad.text = TraitText(worker, worker.Bad, "bad");
        card.Fee.gameObject.SetActive(!board.ShowsWorkers);
        card.Fee.Show(rules.FeeOf(worker), GameText.Get("shop.staff.fee"));
        card.Wage.Show(rules.WageOf(worker), GameText.Get("shop.staff.wage"));
        ((RectTransform)card.Wage.transform).anchoredPosition = Spot(CardSize, board.ShowsWorkers ? 212f : 404f, 190f, 180f, 48f);
        ShowWhen(card, worker);
    }

    // 특성 하나를 짧게. 글은 번역표의 shop.staff.trait.{종류}.{good이나 bad}, {0}은 바뀌는 크기(%)다
    private string TraitText(ShopWorker worker, ShopTrait kind, string side) =>
        GameText.Get($"shop.staff.trait.{kind.ToString().ToLowerInvariant()}.{side}", Mathf.RoundToInt(Mathf.Abs(rules.EffectOf(worker, kind)) * 100f));

    private static string Signed(float rate) => Mathf.RoundToInt(rate * 100f).ToString("+0;-0;+0");

    // 내일부터 일하거나 오늘까지 일하는 사람
    private void ShowWhen(Card card, ShopWorker worker)
    {
        ShopStaff staff = day.Progress.Staff;
        bool leaves = staff.IsLeaving(worker);
        card.When.enabled = board.ShowsWorkers && (leaves || staff.IsJoining(worker));
        if (!card.When.enabled)
            return;
        ShopWorker instead = staff.Seats(worker.Job, day.StaffSlots).Find(seat => seat.worker == worker).instead;
        card.When.text = leaves ? GameText.Get("shop.staff.until_today")
            : instead != null ? GameText.Get("shop.staff.from_tomorrow.instead", instead.Name)
            : GameText.Get("shop.staff.from_tomorrow");
        card.When.color = leaves ? shortColor : goodColor;
    }

    // 고른 사람에게 할 수 있는 일이나 할 수 없는 까닭
    private void ShowHint()
    {
        ShopWorker worker = board.Picked;
        HiringBlock block = worker == null || board.ShowsWorkers ? HiringBlock.None : day.BlockOf(worker);
        bool isShort = board.NoticeId == "" && block == HiringBlock.Money;
        missing.gameObject.SetActive(isShort);
        if (isShort)
            missing.Show(rules.FeeOf(worker) - day.Progress.Money, GameText.Get("shop.staff.short"));
        (string id, Color color) = board.NoticeId != "" ? (board.NoticeId, goodColor)
            : worker == null ? (board.ShowsWorkers ? "shop.staff.none" : "shop.staff.no_applicants", inkColor)
            : board.ShowsWorkers ? HintToFire(worker)
            : block == HiringBlock.Small ? ("shop.staff.small", shortColor)
            : block == HiringBlock.Full ? ("shop.staff.full", shortColor)
            : ("shop.staff.hire.tomorrow", inkColor);
        hint.text = isShort ? "" : GameText.Get(id, board.NoticeId != "" ? board.NoticeName : worker?.Name);
        hint.color = color;
    }

    private (string id, Color color) HintToFire(ShopWorker worker)
    {
        ShopStaff staff = day.Progress.Staff;
        if (staff.IsLeaving(worker))
            return ("shop.staff.leaving", inkColor);
        bool later = day.FiresAfterToday && !staff.IsJoining(worker);
        string id = board.AsksToFire ? "shop.staff.fire.ask" : "shop.staff.fire";
        return (later ? id + ".today" : id, board.AsksToFire ? shortColor : inkColor);
    }

    private void OnHired() => cards[0].Root.parent.DOPunchScale(Vector3.one * 0.03f, 0.3f, 2, 0.3f);

    private void OnRefused()
    {
        RectTransform card = cards[Mathf.Clamp(board.Selected, 0, cards.Count - 1)].Root;
        card.DOKill(true);
        card.DOShakeAnchorPos(0.25f, new Vector2(16f, 0f), 25, 0f);
    }

    private Card NewCard(Transform parent, ShopJob job, float left, float top)
    {
        var card = new Card { Root = (RectTransform)new GameObject("Card", typeof(RectTransform)).transform };
        card.Root.SetParent(parent, false);
        card.Root.sizeDelta = CardSize;
        card.Root.anchoredPosition = Spot(BoardSize, left, top, CardSize.x, CardSize.y);
        TempUi.CreateImage(card.Root, "Shadow", new Vector2(7f, -8f), CardSize, new Color(lineColor.r, lineColor.g, lineColor.b, 0.35f));
        card.Glow = TempUi.CreateImage(card.Root, "Picked", Vector2.zero, CardSize + Vector2.one * 20f, pickColor);
        card.Edge = TempUi.CreateImage(card.Root, "Edge", Vector2.zero, CardSize, lineColor);
        card.Paper = Box(card.Edge, cardColor, 5f, 0f).GetComponent<Image>();
        card.Pin = TempUi.CreateImage(card.Root, "Pin", new Vector2(0f, CardSize.y / 2f), Vector2.one * 32f, lineColor);
        card.Pin.sprite = TempUi.Circle;
        TempUi.CreateImage(card.Pin.transform, "Head", Vector2.zero, Vector2.one * 22f, job == ShopJob.Cook ? cookPinColor : pickColor).sprite = TempUi.Circle;
        card.EmptyTitle = Line(card.Root, "EmptyTitle", CardSize, 20f, 70f, 556f, 38, TextAnchor.MiddleCenter, inkColor);
        card.EmptyText = Line(card.Root, "EmptyText", CardSize, 20f, 124f, 556f, 28, TextAnchor.MiddleCenter, inkColor);

        var person = (RectTransform)new GameObject("Person", typeof(RectTransform)).transform;
        person.SetParent(card.Root, false);
        person.sizeDelta = CardSize;
        card.Person = person.gameObject;
        card.Face = UiArt.NewPicture(person, "Face", Spot(CardSize, 18f, 34f, 166f, 149f), new Vector2(166f, 149f), null);
        card.Role = Line(person, "Role", CardSize, 0f, 190f, 204f, 28, TextAnchor.MiddleCenter, inkColor);
        card.Name = Line(person, "Name", CardSize, 212f, 6f, 200f, 38, TextAnchor.MiddleLeft, inkColor);
        card.Level = Line(person, "Level", CardSize, 416f, 14f, 166f, 24, TextAnchor.MiddleRight, inkColor);
        card.Values = new Text[2];
        card.Pips = new Image[2][];
        for (int row = 0; row < 2; row++)
        {
            float y = 62f + row * 40f;
            Text label = Line(person, "Stat", CardSize, 212f, y, 90f, 27, TextAnchor.MiddleLeft, inkColor);
            if (row == 0)
                label.text = GameText.Get("shop.staff.speed");
            else
                card.SkillLabel = label;
            card.Values[row] = Line(person, "Value", CardSize, 420f, y, 162f, 25, TextAnchor.MiddleRight, inkColor);
            card.Pips[row] = new Image[ShopStaffRules.MaxPoint];
            for (int i = 0; i < ShopStaffRules.MaxPoint; i++)
            {
                Image rim = TempUi.CreateImage(person, "Point", Spot(CardSize, 306f + i * 24f, y + 9f, 22f, 22f), Vector2.one * 22f, lineColor);
                rim.sprite = TempUi.Circle;
                card.Pips[row][i] = TempUi.CreateImage(rim.transform, "Fill", Vector2.zero, Vector2.one * 16f, cardColor);
                card.Pips[row][i].sprite = TempUi.Circle;
            }
        }
        card.Good = Line(person, "Good", CardSize, 212f, 144f, 184f, 24, TextAnchor.MiddleLeft, goodColor);
        card.Bad = Line(person, "Bad", CardSize, 400f, 144f, 184f, 24, TextAnchor.MiddleLeft, shortColor);
        card.Fee = Coins(person, "Fee", CardSize, 212f, 190f, 180f, 30, 0f, priceColor);
        card.Wage = Coins(person, "Wage", CardSize, 404f, 190f, 180f, 30, 0f, priceColor);
        card.When = Line(person, "When", CardSize, 392f, 192f, 190f, 28, TextAnchor.MiddleRight, inkColor);
        return card;
    }

    // 테두리 안에 색을 채운다. 채운 것을 돌려준다
    private static RectTransform Box(Image edge, Color fill, float thick, float radius)
    {
        Vector2 size = edge.rectTransform.sizeDelta - Vector2.one * thick * 2f;
        return (radius > 0f ? TempUi.CreateRounded(edge.transform, "Fill", Vector2.zero, size, radius, fill) : TempUi.CreateImage(edge.transform, "Fill", Vector2.zero, size, fill)).rectTransform;
    }

    // 왼쪽 위에서 잰 자리를 가운데에서 잰 자리로 바꾼다. within: 담는 것의 크기
    private static Vector2 Spot(Vector2 within, float left, float top, float width, float height) => new Vector2(left + (width - within.x) / 2f, (within.y - height) / 2f - top);

    private Text Line(Transform parent, string lineName, Vector2 within, float left, float top, float width, int size, TextAnchor alignment, Color color)
    {
        Text text = TempUi.CreateText(parent, lineName, Spot(within, left, top, width, size * 1.5f), new Vector2(width, size * 1.5f), size, alignment, font, color);
        text.Shrink(14);   // 영어처럼 긴 글도 칸 안에
        return text;
    }

    private CoinText Coins(Transform parent, string coinsName, Vector2 within, float left, float top, float width, int size, float align, Color color) =>
        CoinText.Create(parent, coinsName, Spot(within, left, top, width, size * 1.6f), new Vector2(width, size * 1.6f), size, align, font, color, art);
}
