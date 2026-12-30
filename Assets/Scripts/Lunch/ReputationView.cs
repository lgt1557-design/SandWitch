using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 평판 게이지(시계 왼쪽)와, 단계가 오를 때 위에서 잠깐 내려오는 쪽지. 보여 주기만 하고 입력을 막지 않는다. (시안 Docs/UI/평판_시안.html 1번)
// 평판은 ShopProgress, 무엇이 언제 열리는지는 LunchRules에서 읽는다.
public class ReputationView : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private ShopDay day;
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;
    [SerializeField] private BinFoodLook foodLook;   // 재료의 그림

    [Header("게이지 (화면 가운데가 0)")]
    [SerializeField] private Vector2 position = new Vector2(400f, 455f);       // TODO(임시)
    [SerializeField] private Vector2 barSize = new Vector2(236f, 34f);         // TODO(임시)
    [SerializeField, Min(1f)] private float roundSize = 66f;                   // TODO(임시): 별과, 다음에 나올 것의 동그라미
    [SerializeField, Min(0f)] private float edge = 5f;                         // TODO(임시)
    [SerializeField] private Color paperColor = new Color(1f, 0.945f, 0.81f);
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color dimColor = new Color(0.5f, 0.4f, 0.27f);
    [SerializeField, Min(0.01f)] private float fillSeconds = 0.35f;            // TODO(임시)

    [Header("쪽지")]
    [SerializeField] private Vector2 notePosition = new Vector2(40f, 458f);    // TODO(임시)
    [Tooltip("조리대에 서 있을 때의 자리. 가운데의 주문서와 왼쪽 위의 마감 버튼 사이다")]
    [SerializeField] private Vector2 noteAtCounter = new Vector2(-442f, 458f); // TODO(임시)
    [SerializeField] private Vector2 noteSize = new Vector2(384f, 96f);        // TODO(임시)
    [SerializeField, Min(0.01f)] private float comeSeconds = 0.35f;            // TODO(임시)
    [Tooltip("쪽지가 내려와 머무는 시간(초)")]
    [SerializeField, Min(0f)] private float staySeconds = 3f;                  // TODO(임시)

    private readonly Queue<ShopStep> waiting = new Queue<ShopStep>();   // 아직 알리지 않은, 새로 열린 것
    private RectTransform gauge;
    private RectTransform star;
    private RoundBar bar;
    private Image nextRound;
    private Image nextIcon;
    private Text nextMark;
    private RectTransform note;
    private Image noteIcon;
    private Text noteTitle;
    private Text noteText;
    private Sequence filling;
    private Sequence telling;
    private float noteDown;    // 쪽지가 내려온 만큼. 0 화면 위, 1 제자리
    private float noteAside;   // 0 원래 자리, 1 조리대에 서 있을 때의 자리
    private int shown;

    private void Awake()
    {
        gauge = (RectTransform)new GameObject("Gauge", typeof(RectTransform)).transform;
        gauge.SetParent(transform, false);
        gauge.anchoredPosition = position;
        float side = barSize.x / 2f + 9f;
        bar = RoundBar.Create(gauge, "Bar", Vector2.zero, barSize, edge, inkColor);
        star = UiArt.NewPicture(gauge, "Star", new Vector2(-side, 0f), Vector2.one * roundSize, art.Star).rectTransform;
        nextRound = TempUi.CreateRounded(gauge, "Next", new Vector2(side, 0f), Vector2.one * roundSize, roundSize / 2f, inkColor);
        Vector2 inside = Vector2.one * (roundSize - edge * 2f);
        TempUi.CreateRounded(nextRound.transform, "Paper", Vector2.zero, inside, inside.y / 2f, paperColor);
        nextIcon = NewIcon(nextRound.transform, Vector2.zero, inside.x * 0.86f);
        nextMark = TempUi.CreateText(nextRound.transform, "Mark", Vector2.zero, inside, 42, TextAnchor.MiddleCenter, font, inkColor);
        nextMark.text = "?";

        note = TempUi.CreateRounded(transform, "Note", notePosition, noteSize, 14f, inkColor).rectTransform;
        TempUi.CreateRounded(note, "Paper", Vector2.zero, noteSize - Vector2.one * 12f, 9f, paperColor);
        noteIcon = NewIcon(note, new Vector2(-noteSize.x / 2f + 49f, 0f), 62f);
        noteTitle = NewNoteText("Title", 17f, 27, inkColor);
        noteText = NewNoteText("Text", -19f, 21, dimColor);
        note.gameObject.SetActive(false);
    }

    private void Start()
    {
        shown = day.Progress.Reputation;
        bar.Value = PartOf(shown);
        ShowNext();
    }

    private void OnDestroy()
    {
        filling?.Kill();
        telling?.Kill();
        star.DOKill();
    }

    private void LateUpdate()
    {
        gauge.gameObject.SetActive(run.IsWorking);
        if (day.Progress.Reputation != shown)
            Gain(day.Progress.Reputation);
        if (waiting.Count > 0 && (telling == null || !telling.IsActive()))
            Tell(waiting.Dequeue());
        noteAside = Mathf.MoveTowards(noteAside, run.AtCounter ? 1f : 0f, Time.deltaTime / comeSeconds);
        note.anchoredPosition = Vector2.Lerp(notePosition, noteAtCounter, noteAside) + Vector2.up * ((1f - noteDown) * (noteSize.y + 100f));
    }

    private void Gain(int now)
    {
        List<ShopStep> opened = run.Rules.StepsBetween(shown, now).ToList();
        opened.ForEach(waiting.Enqueue);
        shown = now;

        star.DOKill(true);
        star.DOPunchScale(Vector3.one * 0.22f, 0.3f, 1, 0f);
        filling?.Complete(true);   // 앞의 것이 덜 찼으면 마저 채우고 잇는다
        filling = DOTween.Sequence();
        if (opened.Count > 0)   // 끝까지 찼다가 다음 것을 향해 다시 찬다
            filling.Append(FillTo(1f)).AppendCallback(() =>
            {
                bar.Value = run.Rules.NextStep(shown) != null ? 0f : 1f;
                ShowNext();
            });
        filling.Append(FillTo(PartOf(now)));
    }

    private Tween FillTo(float part) => DOTween.To(() => bar.Value, value => bar.Value = value, part, fillSeconds).SetEase(Ease.OutCubic);

    private float PartOf(int reputation) => run.Rules.StepPart(reputation);

    // 막대 끝의 그림: 다음이 메뉴면 그 재료, 새 주문이면 물음표. 다 열렸으면 없다.
    private void ShowNext()
    {
        ShopStep next = run.Rules.NextStep(shown);
        nextRound.gameObject.SetActive(next != null);
        if (next == null)
            return;
        nextIcon.gameObject.SetActive(!next.IsOrder);
        nextMark.gameObject.SetActive(next.IsOrder);
        nextIcon.sprite = IconOf(next);
    }

    private void Tell(ShopStep step)
    {
        noteIcon.sprite = IconOf(step);
        noteTitle.text = GameText.Get(step.IsOrder ? "shop.step.order" : "shop.step.menu", step.Title);
        noteText.text = step.IsOrder ? GameText.Get("shop.step.tomorrow") : NewItemsOf(step);

        note.gameObject.SetActive(true);
        noteDown = 0f;
        telling = DOTween.Sequence()
                         .Append(MoveNote(1f).SetEase(Ease.OutBack, 1.1f))
                         .AppendInterval(staySeconds)
                         .Append(MoveNote(0f).SetEase(Ease.InCubic))
                         .OnComplete(() => note.gameObject.SetActive(false));
    }

    private Tween MoveNote(float down) => DOTween.To(() => noteDown, value => noteDown = value, down, comeSeconds);

    // "고기 상점에 새 재료: 참치". 새 재료가 없는 메뉴면 바로 팔 수 있다고 알린다.
    private string NewItemsOf(ShopStep step)
    {
        List<IngredientData> items = run.Rules.GoodsAt(step.Reputation).Items.Except(run.Rules.GoodsAt(step.Reputation - 1).Items).ToList();
        if (items.Count == 0)
            return GameText.Get("shop.step.now");
        bool meat = items.Any(item => item.Zone == ZoneType.Meat);
        bool vegetable = items.Any(item => item.Zone != ZoneType.Meat);
        string market = GameText.Get(meat && vegetable ? "prep.market" : meat ? "prep.market_meat" : "prep.market_vegetable");
        return GameText.Get("shop.step.items", market, string.Join(", ", items.Select(item => GameText.Name(item.DisplayName))));
    }

    private Sprite IconOf(ShopStep step) => step.IsOrder ? art.Star : foodLook.Find(step.Menus[0].MainIngredient)?.icon;

    private static Image NewIcon(Transform parent, Vector2 at, float size)
    {
        Image icon = UiArt.NewPicture(parent, "Icon", at, Vector2.one * size, null);
        icon.preserveAspect = true;
        return icon;
    }

    private Text NewNoteText(string textName, float y, int fontSize, Color color)
    {
        float width = noteSize.x - 104f;
        Text text = TempUi.CreateText(note, textName, new Vector2(noteSize.x / 2f - 18f - width / 2f, y), new Vector2(width, 40f), fontSize, TextAnchor.MiddleLeft, font, color);
        text.Shrink(fontSize / 2);
        return text;
    }
}
