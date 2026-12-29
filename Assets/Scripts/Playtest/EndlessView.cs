using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 끝없는 배고픔의 화면: 경험치 막대, 가진 선물과 방패, 선물 고르기, 새 라운드 알림. 스토리 모드에서는 꺼져 있다.
// TODO(임시): 시험용이라 있는 그림(UiArt)으로만 그린다. 모드를 만들기로 하면 HTML 시안부터 다시 정한다.
// 보여 주기만 한다. 규칙은 EndlessRun이, 고른 뒤의 일은 PlaytestRun이 맡는다.
public class EndlessView : MonoBehaviour
{
    private static readonly Color Ink = new Color(0.24f, 0.16f, 0.08f);
    private static readonly Color Faint = new Color(0.45f, 0.34f, 0.2f);
    private static readonly Color ExperienceColor = new Color(0.42f, 0.72f, 0.95f);
    private static readonly Color WarmColor = new Color(0.98f, 0.62f, 0.25f);
    private static readonly Color ShieldColor = new Color(0.55f, 0.85f, 1f);
    private static readonly Color EmptyColor = new Color(0.12f, 0.08f, 0.04f, 0.75f);
    private const float PaperWidth = 440f;
    private const float Margin = 28f;
    private const float StatusHeight = 106f;
    private static readonly Vector2 GiftsAt = new Vector2(-20f, -86f);   // 조리대 오른쪽의 빈자리 (화면 오른쪽 가운데가 0). 오른쪽 위는 손님의 말풍선이 쓴다
    private const float GiftsPadding = 18f;
    private const int GiftColumns = 2;
    private static readonly Vector2 CardSize = new Vector2(430f, 400f);
    private const float CardStep = 460f;
    private const int MostShields = 3;
    private const float NoticeSeconds = 1.6f;
    private const float CapSize = 128f;      // 손을 올리는 키 하나. Enter는 넓다
    private const float EnterWidth = 210f;
    private const float CapGap = 26f;
    private const float QuoteDrop = -46f;    // 줄의 맨 위에 붙는 글자라 키캡 가운데로 내린다
    private static readonly Color ReadyColor = new Color(0.56f, 0.82f, 0.42f);

    private PlaytestRun run;
    private Font font;
    private UiArt art;

    private GameObject status;
    private RectTransform experience;
    private RectTransform warmth;
    private GameObject warmthBar;
    private Text levelText;
    private RectTransform giftsPaper;
    private readonly Text[] giftTexts = new Text[GiftColumns];
    private RectTransform paper;
    private readonly List<Image> shields = new List<Image>();
    private Text noticeText;
    private float noticeUntil;
    private int shownSandwiches;
    private int shownBroken;
    private EndlessRun shown;

    private GameObject announce;
    private Text roundName;
    private Text roundText;
    private RectTransform hand;
    private EndlessRound handRound;   // 지금 놓아 둔 키들이 어느 라운드의 것인가
    private readonly List<(Key key, Image cap, Text finger)> caps = new List<(Key, Image, Text)>();
    private GameObject chooser;
    private Text title;
    private Text note;
    private readonly List<(GameObject root, Text name, Text level, Text text)> cards = new List<(GameObject, Text, Text, Text)>();

    public static EndlessView Create(Transform parent, Font font, PlaytestRun run, UiArt art)
    {
        var go = new GameObject("Endless", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Stretch((RectTransform)go.transform);
        var view = go.AddComponent<EndlessView>();
        view.run = run;
        view.font = font;
        view.art = art;
        view.BuildStatus();
        view.BuildAnnounce();
        view.BuildChooser();
        return view;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private void Start()
    {
        run.Changed += Refresh;
        GameText.Changed += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        GameText.Changed -= Refresh;
        if (run != null)
            run.Changed -= Refresh;
    }

    // ---------- 만들기 ----------

    private void BuildStatus()
    {
        status = new GameObject("Status", typeof(RectTransform));
        status.transform.SetParent(transform, false);
        Stretch((RectTransform)status.transform);

        // 오른쪽 위의 종이 한 장: 주문서와 마녀를 가리지 않는 빈자리다
        Image paper = UiArt.NewPicture(status.transform, "Paper", Vector2.zero, new Vector2(PaperWidth, 100f), art.Tag);
        paper.type = Image.Type.Sliced;
        this.paper = paper.rectTransform;
        Pin(this.paper, Vector2.one, Vector2.one, new Vector2(-20f, -26f));

        levelText = NewText(paper.transform, "Level", Vector2.zero, new Vector2(200f, 40f), 34, Ink, TextAnchor.MiddleLeft);
        levelText.fontStyle = FontStyle.Bold;
        Pin(levelText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(Margin, -36f));
        for (int i = 0; i < MostShields; i++)
        {
            Image shield = UiArt.NewPicture(paper.transform, "Shield", Vector2.zero, Vector2.one * 32f, TempUi.Circle);
            Pin(shield.rectTransform, Vector2.one, new Vector2(1f, 0.5f), new Vector2(-Margin - i * 38f, -36f));
            shields.Add(shield);
        }
        experience = NewBar("Experience", -62f, 24f, ExperienceColor, out _);
        warmth = NewBar("Warmth", -92f, 14f, WarmColor, out warmthBar);

        this.paper.sizeDelta = new Vector2(PaperWidth, StatusHeight);

        Image gifts = UiArt.NewPicture(status.transform, "Gifts", Vector2.zero, new Vector2(PaperWidth, 100f), art.Tag);
        gifts.type = Image.Type.Sliced;
        giftsPaper = gifts.rectTransform;
        Pin(giftsPaper, new Vector2(1f, 0.5f), Vector2.one, GiftsAt);
        float column = (PaperWidth - Margin * 2f) / GiftColumns;
        for (int i = 0; i < GiftColumns; i++)
        {
            giftTexts[i] = NewText(gifts.transform, "Column", Vector2.zero, new Vector2(column, 40f), 27, Ink, TextAnchor.UpperLeft);
            Pin(giftTexts[i].rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(Margin + column * i, -GiftsPadding));
        }

        noticeText = NewText(status.transform, "Notice", Vector2.zero, new Vector2(PaperWidth, 120f), 29, Color.white, TextAnchor.LowerCenter);
        noticeText.horizontalOverflow = HorizontalWrapMode.Wrap;
        Pin(noticeText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0f), GiftsAt + Vector2.up * 12f);
        Outline(noticeText);
    }

    private RectTransform NewBar(string barName, float top, float height, Color color, out GameObject bar)
    {
        Image back = TempUi.CreateImage(paper, barName, Vector2.zero, new Vector2(PaperWidth - Margin * 2f, height), EmptyColor);
        Pin(back.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, top));
        bar = back.gameObject;
        Image fill = TempUi.CreateImage(back.transform, "Fill", Vector2.zero, Vector2.zero, color);
        Stretch(fill.rectTransform);
        fill.rectTransform.offsetMin = Vector2.one * 3f;
        fill.rectTransform.offsetMax = Vector2.one * -3f;
        return fill.rectTransform;
    }

    // 새 라운드의 이름과 쓸 키 (시안 Docs/UI/라운드주문_시안.html)
    private void BuildAnnounce()
    {
        Image dim = TempUi.CreateImage(transform, "Announce", Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.6f));
        Stretch(dim.rectTransform);
        announce = dim.gameObject;
        roundName = NewText(dim.transform, "Name", new Vector2(0f, 230f), new Vector2(1500f, 110f), 88, new Color(1f, 0.86f, 0.5f), TextAnchor.MiddleCenter);
        roundText = NewText(dim.transform, "Text", new Vector2(0f, 60f), new Vector2(1600f, 200f), 46, Color.white, TextAnchor.MiddleCenter);
        roundText.lineSpacing = 1.2f;
        Outline(roundName);
        Outline(roundText);
        hand = (RectTransform)new GameObject("Hand", typeof(RectTransform)).transform;
        hand.SetParent(dim.transform, false);
        hand.anchoredPosition = new Vector2(0f, -95f);
    }

    // 손을 올리는 라운드: 누를 키를 검지부터 한 줄로 놓고, 누른 키는 초록으로 칠한다.
    private void DrawHand(EndlessRound round)
    {
        if (round != handRound)
        {
            handRound = round;
            foreach (var old in caps)
                Destroy(old.cap.gameObject);
            caps.Clear();
            float width(Key key) => key == Key.Enter ? EnterWidth : CapSize;
            float x = -(round.HandKeys.Sum(width) + CapGap * (round.HandKeys.Count - 1)) / 2f;
            foreach (Key key in round.HandKeys)
            {
                Image cap = TempUi.CreateImage(hand, "Cap", new Vector2(x + width(key) / 2f, 0f), new Vector2(width(key), CapSize), Color.white);
                UiArt.Slice(cap, art.Key);
                x += width(key) + CapGap;
                bool enter = key == Key.Enter;
                Text label = NewText(cap.transform, "Key", new Vector2(0f, key == Key.Quote ? QuoteDrop : 6f), cap.rectTransform.sizeDelta, enter ? 46 : 64, Ink, TextAnchor.MiddleCenter);
                label.text = enter ? "Enter" : TypingKeyLayout.Label(key);
                label.alignByGeometry = true;
                if (!enter)
                    label.fontSize = Mathf.RoundToInt(64 * TypingKeyLayout.LabelScale(key));
                Text finger = NewText(cap.transform, "Finger", new Vector2(0f, -CapSize / 2f - 34f), new Vector2(EnterWidth, 44f), 34, Color.white, TextAnchor.MiddleCenter);
                Outline(finger);
                caps.Add((key, cap, finger));
            }
        }
        for (int i = 0; i < caps.Count; i++)
        {
            caps[i].cap.color = run.IsReady(caps[i].key) ? ReadyColor : Color.white;
            caps[i].finger.text = GameText.Get($"finger.{i + 1}");
        }
    }

    private void BuildChooser()
    {
        Image dim = TempUi.CreateImage(transform, "Chooser", Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.6f));
        Stretch(dim.rectTransform);
        chooser = dim.gameObject;
        title = NewText(dim.transform, "Title", new Vector2(0f, 330f), new Vector2(1400f, 80f), 60, Color.white, TextAnchor.MiddleCenter);
        note = NewText(dim.transform, "Note", new Vector2(0f, 265f), new Vector2(1500f, 50f), 34, new Color(1f, 0.86f, 0.5f), TextAnchor.MiddleCenter);
        Outline(title);
        Outline(note);
        for (int i = 0; i < EndlessRun.OfferCount; i++)
        {
            int index = i;
            Button button = PlaytestSettings.CreateButton(dim.transform, "", new Vector2((i - 1) * CardStep, 0f), CardSize, Color.white, art.WidePaper, font, 30, () => run.PickGift(index));
            button.name = $"Gift{i + 1}";
            Transform card = button.transform;
            Image key = UiArt.NewPicture(card, "Key", new Vector2(0f, 128f), Vector2.one * 74f, art.Key);
            key.color = new Color(1f, 0.86f, 0.5f);
            NewText(key.transform, "Number", new Vector2(0f, 4f), Vector2.one * 74f, 40, Ink, TextAnchor.MiddleCenter).text = (i + 1).ToString();
            Text giftName = NewText(card, "Name", new Vector2(0f, 58f), new Vector2(CardSize.x - 60f, 56f), 42, Ink, TextAnchor.MiddleCenter);
            giftName.fontStyle = FontStyle.Bold;
            Text level = NewText(card, "Level", new Vector2(0f, 12f), new Vector2(CardSize.x - 60f, 40f), 27, Faint, TextAnchor.MiddleCenter);
            Text text = NewText(card, "Text", new Vector2(0f, -78f), new Vector2(CardSize.x - 84f, 130f), 29, Ink, TextAnchor.MiddleCenter);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            cards.Add((button.gameObject, giftName, level, text));
        }
    }

    private Text NewText(Transform parent, string textName, Vector2 position, Vector2 size, int fontSize, Color color, TextAnchor alignment)
    {
        Text text = TempUi.CreateText(parent, textName, position, size, fontSize, alignment);
        text.color = color;
        text.supportRichText = true;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        if (font != null)
            text.font = font;
        return text;
    }

    private static void Outline(Text text)
    {
        var outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = Ink;
        outline.effectDistance = new Vector2(2f, -2f);
    }

    private static void Pin(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
    }

    // ---------- 그리기 ----------

    private void Refresh()
    {
        EndlessRun endless = run.Endless;
        bool playing = endless != null && run.State == PlaytestState.Playing && !run.IsPaused;
        status.SetActive(playing && endless.Rules.GivesGifts);
        chooser.SetActive(playing && endless.Choosing);
        announce.SetActive(playing && run.Announcing);
        if (!playing)
            return;

        if (endless != shown)
        {
            shown = endless;
            shownSandwiches = run.Served;
            shownBroken = endless.ShieldsBroken;
            noticeUntil = 0f;
        }
        roundName.text = GameText.Get(endless.Rules.GivesGifts ? $"round.{endless.Round.Id}.name" : $"button.{endless.Rules.Id}");
        roundText.text = GameText.Get($"round.{endless.Round.Id}.text");
        DrawHand(endless.Round);
        levelText.text = GameText.Get("endless.level", endless.Level);
        DrawGifts(endless);
        if (endless.ShieldsBroken > shownBroken)
            Notice(GameText.Get("endless.shield"));
        shownBroken = endless.ShieldsBroken;
        if (run.Served > shownSandwiches && endless.LastBonuses.Count > 0)
            Notice(string.Join("\n", endless.LastBonuses.Select(b => $"{EndlessRun.NameOf(b.gift)} {b.rate * 100f:+0;-0}%")));
        shownSandwiches = run.Served;
        if (endless.Choosing)
            DrawOffer(endless);
    }

    private void DrawGifts(EndlessRun endless)
    {
        giftsPaper.gameObject.SetActive(endless.Owned.Count > 0);
        for (int i = 0; i < GiftColumns; i++)
            giftTexts[i].text = string.Join("\n", endless.Owned.Where((_, index) => index % GiftColumns == i)
                                                               .Select(kind => $"{EndlessRun.NameOf(kind)}  <b>{endless.LevelOf(kind)}</b>"));
        giftsPaper.sizeDelta = new Vector2(PaperWidth, giftTexts[0].preferredHeight + GiftsPadding * 2f);
    }

    private void DrawOffer(EndlessRun endless)
    {
        title.text = GameText.Get("endless.choose", endless.Level);
        bool newStage = endless.Stage.FromLevel == endless.Level && endless.Stage.Note != "";
        note.text = newStage ? GameText.Get(endless.Stage.Note) : "";
        for (int i = 0; i < cards.Count; i++)
        {
            bool on = i < endless.Offer.Count;
            cards[i].root.SetActive(on);
            if (!on)
                continue;
            GiftKind kind = endless.Offer[i];
            int level = endless.LevelOf(kind);
            cards[i].name.text = EndlessRun.NameOf(kind);
            cards[i].level.text = level == 0 ? GameText.Get("endless.new") : GameText.Get("endless.upgrade", level, level + 1);
            cards[i].text.text = endless.Describe(kind, level + 1);
        }
    }

    private void Notice(string text)
    {
        noticeText.text = text;
        noticeUntil = Time.time + NoticeSeconds;
    }

    private void Update()
    {
        EndlessRun endless = run.Endless;
        if (endless == null || !status.activeSelf)
            return;
        float now = experience.anchorMax.x, wanted = Mathf.Clamp01(endless.Experience / endless.Needed);
        Fill(experience, wanted < now ? wanted : Mathf.Lerp(now, wanted, 1f - Mathf.Exp(-10f * Time.deltaTime)));
        warmthBar.SetActive(endless.LevelOf(GiftKind.WhileWarm) > 0);
        Fill(warmth, endless.Warmth);
        int shieldLevel = endless.LevelOf(GiftKind.ComboShield);
        float most = shieldLevel > 0 ? endless.Rules.Gift(GiftKind.ComboShield).At(shieldLevel).power : 0f;
        for (int i = 0; i < shields.Count; i++)
        {
            shields[i].enabled = i < most;
            shields[i].color = i < endless.Shields ? ShieldColor : EmptyColor;
        }
        noticeText.enabled = Time.time < noticeUntil && !endless.Choosing && !run.Announcing;
    }

    private static void Fill(RectTransform bar, float amount) => bar.anchorMax = new Vector2(amount, 1f);
}
