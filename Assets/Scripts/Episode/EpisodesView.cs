using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 에피소드 고르기 화면: 어두워진 시작 화면 위의 사진 카드들. (시안 A, Docs/UI/에피소드고르기_시안.html)
// ← →나 숫자나 마우스로 고르고, Enter나 클릭으로 시작하고, Esc로 돌아간다. 고른 것과 시작하는 일은 PlaytestRun이 맡는다 (Enter와 Esc도 거기서 듣는다).
public class EpisodesView : MonoBehaviour
{
    private static readonly Vector2 CardSize = new Vector2(500f, 560f), PictureSize = new Vector2(456f, 285f);
    private static readonly Color DimColor = new Color(0.1f, 0.055f, 0.024f, 0.66f), InkColor = new Color(0.25f, 0.16f, 0.08f), SmallColor = new Color(0.5f, 0.33f, 0.13f),
        LightColor = new Color(1f, 0.96f, 0.87f), PaperColor = new Color(0.93f, 0.9f, 0.84f), PickColor = new Color(0.97f, 0.72f, 0.16f);
    private const float Gap = 44f, Rim = 9f, CardY = -10f;
    private const float PickScale = 1.04f, GrowSpeed = 0.5f;   // TODO(임시)

    private class Card
    {
        public Episode Episode;
        public RectTransform Root;
        public Image Frame, Paper;
        public Text Name, About, Length;
    }

    private readonly List<Card> cards = new List<Card>();
    private PlaytestRun run;
    private Font font;
    private GameObject screen;
    private Text title, hint;
    private int pointed = -1;   // 마우스가 올라가 있는 카드. 없으면 -1

    public static EpisodesView Create(Transform parent, Font font, PlaytestRun run, UiArt art)
    {
        var go = new GameObject("Episodes", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Stretch((RectTransform)go.transform);
        var view = go.AddComponent<EpisodesView>();
        view.run = run;
        view.font = font;
        view.Build(art);
        return view;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private void Build(UiArt art)
    {
        Image dim = TempUi.CreateImage(transform, "Dim", Vector2.zero, Vector2.zero, DimColor);
        Stretch(dim.rectTransform);
        screen = dim.gameObject;
        title = NewText(screen.transform, "Title", new Vector2(0f, 385f), new Vector2(1200f, 110f), 72, LightColor);
        hint = NewText(screen.transform, "Hint", new Vector2(0f, -405f), new Vector2(1200f, 60f), 36, LightColor);

        IReadOnlyList<Episode> episodes = run.Episodes;
        for (int i = 0; i < episodes.Count; i++)
            cards.Add(NewCard(art, episodes[i], i, (i - (episodes.Count - 1) / 2f) * (CardSize.x + Gap)));
        screen.SetActive(false);
    }

    private Card NewCard(UiArt art, Episode episode, int index, float x)
    {
        var root = (RectTransform)new GameObject($"Card{index + 1}", typeof(RectTransform)).transform;
        root.SetParent(screen.transform, false);
        root.anchoredPosition = new Vector2(x, CardY);
        root.sizeDelta = CardSize;

        var card = new Card { Episode = episode, Root = root };
        card.Frame = art.NewCard(root, "Frame", Vector2.zero, CardSize + Vector2.one * Rim * 2f, PickColor);
        card.Paper = art.NewCard(root, "Paper", Vector2.zero, CardSize, Color.white);
        card.Paper.raycastTarget = true;
        TempUi.CreateImage(root, "PictureRim", new Vector2(-2f, 108f), PictureSize + Vector2.one * 8f, InkColor);
        UiArt.NewPicture(root, "Picture", new Vector2(-2f, 108f), PictureSize, episode.Picture);
        card.Name = NewText(root, "Name", new Vector2(0f, -84f), new Vector2(460f, 64f), 48, InkColor);
        card.Name.Shrink(30);
        card.About = NewText(root, "About", new Vector2(0f, -157f), new Vector2(440f, 76f), 29, InkColor);
        card.Length = NewText(root, "Length", new Vector2(0f, -224f), new Vector2(440f, 40f), 27, SmallColor);

        card.Paper.gameObject.AddComponent<HoverSound>();
        var trigger = card.Paper.gameObject.AddComponent<EventTrigger>();
        Listen(trigger, EventTriggerType.PointerEnter, () => pointed = index);
        Listen(trigger, EventTriggerType.PointerExit, () => pointed = -1);
        Listen(trigger, EventTriggerType.PointerClick, () =>
        {
            run.PickEpisode(index);
            run.Continue();
        });
        return card;
    }

    private static void Listen(EventTrigger trigger, EventTriggerType type, System.Action action)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(_ => action());
        trigger.triggers.Add(entry);
    }

    private Text NewText(Transform parent, string textName, Vector2 position, Vector2 size, int fontSize, Color color)
    {
        Text text = TempUi.CreateText(parent, textName, position, size, fontSize, TextAnchor.MiddleCenter);
        text.color = color;
        text.supportRichText = true;
        if (font != null)
            text.font = font;
        return text;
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

    private void Refresh()
    {
        bool open = run.State == PlaytestState.Episodes;
        screen.SetActive(open);
        if (!open)
        {
            pointed = -1;
            return;
        }
        title.text = $"<b>{GameText.Get("button.episodes")}</b>";
        hint.text = GameText.Get("hint.episodes");
        for (int i = 0; i < cards.Count; i++)
        {
            Card card = cards[i];
            bool picked = i == run.EpisodeIndex;
            card.Frame.enabled = picked;
            card.Paper.color = picked ? Color.white : PaperColor;
            card.Name.text = $"<b>{i + 1}. {card.Episode.Name}</b>";
            card.About.text = card.Episode.About;
            card.Length.text = card.Episode.Length;
        }
    }

    private void Update()
    {
        if (run.State != PlaytestState.Episodes)
            return;
        for (int i = 0; i < cards.Count; i++)
            cards[i].Root.localScale = Vector3.MoveTowards(cards[i].Root.localScale, Vector3.one * (i == run.EpisodeIndex ? PickScale : 1f), GrowSpeed * Time.unscaledDeltaTime);

        // 마우스를 움직일 때만 고른다. 가만히 놓인 마우스가 키보드로 고른 것을 바꾸지 않게
        if (pointed >= 0 && Mouse.current != null && Mouse.current.delta.ReadValue() != Vector2.zero)
            run.PickEpisode(pointed);

        Keyboard keys = Keyboard.current;
        if (keys == null || cards.Count == 0)
            return;
        if (keys.leftArrowKey.wasPressedThisFrame)
            run.PickEpisode((run.EpisodeIndex + cards.Count - 1) % cards.Count);
        if (keys.rightArrowKey.wasPressedThisFrame)
            run.PickEpisode((run.EpisodeIndex + 1) % cards.Count);
        for (int i = 0; i < cards.Count; i++)
            if (keys[Key.Digit1 + i].wasPressedThisFrame)
                run.PickEpisode(i);
    }
}
