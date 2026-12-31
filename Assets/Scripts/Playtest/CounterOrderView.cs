using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 조리대가 주문서: 종이를 걸지 않고, 칠 통에 불을 켜서 주문을 알려 준다. (구현 중 결정 2026-12-28, 시안 Docs/UI/조리대주문서_시안.html)
//  - 순서가 있는 주문: 지금 칠 통은 빛, 다음 통은 색만, 그 뒤는 회색. 순서가 자유인 주문: 칠 통이 모두 빛난다.
//  - 넣을 때마다 초록불, 잘못 넣으면 그 통이 붉어지고 빨간불. 방패가 막으면 그 통 위에 파란 방패.
// 2026-12-28 종이 주문서로 되돌림: 끝과 순서가 한눈에 안 들어왔다 (Docs/플레이테스트/2026-12-28_5.md). useCounter를 켜면 끝없는 배고픔에서 다시 볼 수 있다.
// 꺼 두어도 남는 것: 방패가 막으면 주문서에서 튀어나오는 파란 방패, 틀린 재료만 빼는 Backspace (둘 다 끝없는 배고픔에서만).
// 보여 주기만 한다. 주문과 진행은 조리하는 손(MakingController)의 작업 자리에서 읽고, 통을 칠하는 일은 조리대(CounterKeyGrid)가 한다.
public class CounterOrderView : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;
    [SerializeField] private MakingController controller;
    [SerializeField] private TicketView ticket;
    [SerializeField] private CounterKeyGrid[] counters = Array.Empty<CounterKeyGrid>();
    [SerializeField] private UiArt art;
    [SerializeField] private Font font;
    [Tooltip("켜면 종이 대신 조리대의 통에 불을 켜서 주문을 알려 준다 (끝없는 배고픔에서만)")]
    [SerializeField] private bool useCounter;

    [Header("도마 위의 쪽지 (화면 가운데가 0)")]
    [SerializeField] private Vector2 menuPosition = new Vector2(690f, -122f);     // TODO(임시)
    [SerializeField] private Vector2 erasePosition = new Vector2(355f, -48f);     // TODO(임시)
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color eraseColor = new Color(0.76f, 0.16f, 0.1f);

    [Header("방패가 막음: 주문서에서 튀어나오는 파란 방패")]
    [SerializeField] private Sprite shield;
    [SerializeField, Min(1f)] private float ticketShieldSize = 230f;              // TODO(임시)
    [Tooltip("주문서 오른쪽 끝에서 방패 한가운데까지. 키와 재료 이름을 가리지 않게 오른쪽에 둔다")]
    [SerializeField] private float ticketShieldInset = 60f;                       // TODO(임시)
    [SerializeField, Min(0.1f)] private float ticketShieldSeconds = 0.52f;        // TODO(임시)

    private const float NoteHeight = 56f;
    private const int NoteText = 30;

    private readonly Dictionary<Key, int> wrongs = new Dictionary<Key, int>();
    private readonly List<ScriptableObject> steps = new List<ScriptableObject>();   // 순서가 있는 주문을 한 번씩 펼친 것
    private RectTransform menuNote;
    private RectTransform eraseNote;
    private Text menuText;
    private Text eraseText;
    private CounterKeyGrid lit;      // 지금 불을 켜 둔 조리대
    private WorkSession shown;
    private int shownVersion = -1;

    private void Awake()
    {
        (menuNote, menuText) = NewNote("Menu", menuPosition, inkColor);
        (eraseNote, eraseText) = NewNote("Erase", erasePosition, eraseColor);
    }

    private void Start()
    {
        controller.KeyJudged += OnKey;
        GameText.Changed += Redraw;
    }

    private void OnDestroy()
    {
        GameText.Changed -= Redraw;
        if (controller != null)
            controller.KeyJudged -= OnKey;
    }

    private void Redraw() => shownVersion = -1;

    private (RectTransform, Text) NewNote(string noteName, Vector2 position, Color color)
    {
        Image paper = TempUi.CreateImage(transform, noteName, position, new Vector2(100f, NoteHeight), Color.white);
        UiArt.Slice(paper, art.Tag);
        Text text = TempUi.CreateText(paper.transform, "Text", Vector2.zero, new Vector2(100f, NoteHeight), NoteText, TextAnchor.MiddleCenter);
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.color = color;
        if (font != null)
            text.font = font;
        paper.gameObject.SetActive(false);
        return (paper.rectTransform, text);
    }

    private static void Write(RectTransform note, Text text, string words)
    {
        text.text = words;
        note.sizeDelta = new Vector2(text.preferredWidth + 44f, NoteHeight);
    }

    private void LateUpdate()
    {
        controller.EraseWrongOnly = run.Endless != null || run.InCastle;
        bool on = run.Endless != null && useCounter;
        ticket.Hidden = on;

        WorkSession session = on && controller.IsInZone && run.State == PlaytestState.Playing ? controller.CurrentStation.Session : null;
        if (session == null)
        {
            TurnOff();
            return;
        }
        if (session == shown && session.Version == shownVersion)
            return;

        // 앞 조리대는 그대로 두고 간다: 다 쳐서 어두운 채로 뒤집혀 사라진다
        lit = Array.Find(counters, counter => counter.Zone == controller.CurrentZone);
        shown = session;
        shownVersion = session.Version;
        if (lit != null)
            LightUp(session);
    }

    private void TurnOff()
    {
        if (shown == null)
            return;
        shown = null;
        shownVersion = -1;
        foreach (CounterKeyGrid counter in counters)
            counter.ClearLights();
        menuNote.gameObject.SetActive(false);
        eraseNote.gameObject.SetActive(false);
    }

    private void LightUp(WorkSession session)
    {
        wrongs.Clear();
        int wrongCount = 0;
        for (int i = 0; i < session.Entries.Count; i++)
        {
            if (!session.IsWrong(i))
                continue;
            Key key = session.Entries[i].Key;
            wrongs.TryGetValue(key, out int count);
            wrongs[key] = count + 1;
            wrongCount++;
        }

        bool inOrder = session.Order.InOrder;
        if (inOrder)
            Spread(session.Order);
        foreach (IngredientBin bin in controller.CurrentStation.Zone.Bins)
        {
            BinSign sign = inOrder ? InOrderSign(session, bin.Ingredient, wrongCount > 0) : FreeSign(session, bin.Ingredient, wrongCount > 0);
            if (wrongs.TryGetValue(bin.Key, out int wrong))
                sign = new BinSign(BinLight.Wrong, 0, inOrder ? 0 : sign.Right, wrong);
            lit.Light(bin.Key, sign);
        }

        Sandwich sandwich = controller.CurrentStation.Current;
        menuNote.gameObject.SetActive(sandwich != null);
        if (sandwich != null)
            Write(menuNote, menuText, GameText.Name(sandwich.MenuName));
        eraseNote.gameObject.SetActive(wrongCount > 0);
        if (wrongCount > 0)
            Write(eraseNote, eraseText, wrongCount > 1 ? $"Backspace x{wrongCount}" : "Backspace");
    }

    private void Spread(WorkOrder order)
    {
        steps.Clear();
        foreach (WorkOrderLine line in order.Lines)
            for (int i = 0; i < line.Required; i++)
                steps.Add(line.Item);
    }

    // 순서가 자유인 주문: 덜 넣은 통이 모두 빛난다.
    private static BinSign FreeSign(WorkSession session, IngredientData item, bool stopped)
    {
        int needed = item != null ? session.Order.RequiredOf(item) : 0;
        int right = needed > 0 ? Mathf.Min(needed, session.CountOf(item)) : 0;
        BinLight light = right >= needed ? BinLight.Off : stopped ? BinLight.Hold : BinLight.Now;
        return new BinSign(light, needed, right);
    }

    // 순서가 있는 주문: 지금 칠 통에만, 이어서 여러 번 칠 때의 수를 불로 단다.
    private BinSign InOrderSign(WorkSession session, IngredientData item, bool stopped)
    {
        int now = session.MatchedCount;
        if (item == null || now >= steps.Count)
            return new BinSign(BinLight.Off);
        ScriptableObject current = steps[now];
        if (item == current)
        {
            int from = now, to = now;
            while (from > 0 && steps[from - 1] == current)
                from--;
            while (to < steps.Count && steps[to] == current)
                to++;
            return new BinSign(stopped ? BinLight.Hold : BinLight.Now, to - from > 1 ? to - from : 0, now - from);
        }
        int next = steps.FindIndex(now, step => step != current);
        if (next >= 0 && steps[next] == item)
            return new BinSign(BinLight.Next);
        return new BinSign(steps.IndexOf(item, now) >= 0 ? BinLight.Later : BinLight.Off);
    }

    // 방패가 막으면 눈이 머무는 주문서에서 파란 방패가 튀어나왔다가 사라진다. (사용자 결정 2026-12-29: 통 위에서 주문서로 옮김)
    private void OnKey(Key key, KeyResult result)
    {
        if (result != KeyResult.Blocked || run.Endless == null || shield == null)
            return;
        Image picture = UiArt.NewPicture(transform, "Shield", Vector2.zero, Vector2.one * ticketShieldSize, shield);
        picture.preserveAspect = true;
        Rect paper = ticket.Paper.rect;
        picture.transform.position = ticket.Paper.TransformPoint(new Vector3(paper.xMax - ticketShieldInset, paper.center.y));
        Transform move = picture.transform;
        move.localScale = Vector3.one * 0.3f;
        DOTween.Sequence().SetLink(picture.gameObject)
            .Append(move.DOScale(1.15f, ticketShieldSeconds * 0.22f).SetEase(Ease.OutQuad))
            .Append(move.DOScale(1f, ticketShieldSeconds * 0.18f))
            .Append(move.DOScale(1.25f, ticketShieldSeconds * 0.6f).SetEase(Ease.InQuad))
            .Join(picture.DOFade(0f, ticketShieldSeconds * 0.6f).SetEase(Ease.InQuad))
            .OnComplete(() => Destroy(picture.gameObject));
    }
}
