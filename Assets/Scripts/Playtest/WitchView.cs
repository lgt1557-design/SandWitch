using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 화면 왼쪽의 마녀와, 마녀 바로 옆의 만족 게이지(물약병)·남은 시간·얻은 점수 (스테이지 기획서 3장, 6장). 보여 주기만 하고 입력을 막지 않는다.
// 정보는 PlaytestRun(마녀의 배부름, 마지막 샌드위치 점수)에서 읽는다. 글은 번역표(GameText)에서 읽는다.
// 마녀 모델이 있으면 모델의 얼굴 그림을 바꿔 끼우고, 없으면 임시 그림 세 장을 쓴다.
[RequireComponent(typeof(RectTransform))]
public class WitchView : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;

    [Header("얼굴 (임시 그림)")]
    [SerializeField] private Sprite hungryFace;
    [SerializeField] private Sprite normalFace;
    [SerializeField] private Sprite happyFace;
    [Tooltip("게이지가 이보다 낮으면 배고픈 얼굴 (0~1)")]
    [SerializeField, Range(0f, 1f)] private float hungryBelow = 0.3f;    // TODO(임시)
    [Tooltip("게이지가 이만큼 차면 만족한 얼굴 (0~1)")]
    [SerializeField, Range(0f, 1f)] private float happyFrom = 0.75f;     // TODO(임시)

    [Header("마녀 모델 (조리대 건너편에 앉은 마녀)")]
    [SerializeField] private Renderer model;
    [Tooltip("모델에서 얼굴 재질이 있는 칸")]
    [SerializeField, Min(0)] private int faceSlot = 1;
    [Tooltip("모델이 두 손에 든 샌드위치. 먹는 동안의 얼굴을 여기서 읽는다")]
    [SerializeField] private WitchMeal meal;
    [SerializeField] private Texture2D hungryTexture;
    [SerializeField] private Texture2D normalTexture;
    [SerializeField] private Texture2D happyTexture;
    [Tooltip("4라운드: 자는 동안")]
    [SerializeField] private Texture2D sleepTexture;
    [Tooltip("4라운드: 잠에서 깨는 순간의 놀란 얼굴")]
    [SerializeField] private Texture2D wakeTexture;
    [Tooltip("잘못 만든 샌드위치를 먹고 질색하는, 그늘진 얼굴")]
    [SerializeField] private Texture2D yuckTexture;
    [Tooltip("눈을 깜빡이는 얼굴. 삼킬 때도 쓴다")]
    [SerializeField] private Texture2D blinkTexture;
    [Tooltip("샌드위치를 받아먹으려고 입을 벌린 얼굴")]
    [SerializeField] private Texture2D biteTexture;
    [Tooltip("오물오물 씹는 두 얼굴. 번갈아 보인다")]
    [SerializeField] private Texture2D chewTexture;
    [SerializeField] private Texture2D chewOtherTexture;
    [Tooltip("라운드를 깼을 때의 신난 얼굴")]
    [SerializeField] private Texture2D joyTexture;
    [Tooltip("성에서 마녀 대신 앉는 영주. 비우면 성에서도 마녀다")]
    [SerializeField] private LordBody lord;
    [Tooltip("눈을 깜빡이는 사이(초): 가장 짧을 때, 가장 길 때")]
    [SerializeField] private Vector2 blinkEvery = new Vector2(2.5f, 5f); // TODO(임시)
    [Tooltip("재촉하거나 만족하는 모습은 게이지가 경계를 이만큼 더 넘어와야 풀린다. 경계에서 팔이 오르락내리락하지 않게 (0~1)")]
    [SerializeField, Range(0f, 0.2f)] private float moodMargin = 0.05f;  // TODO(임시)
    [Tooltip("깨기 시작하고 콧물 방울이 터지기까지(초). 모델의 깨는 동작(Wake)과 맞춘다")]
    [SerializeField, Min(0f)] private float popSeconds = 0.12f;
    [Tooltip("깨기 시작하고 놀란 얼굴이 풀리기까지(초)")]
    [SerializeField, Min(0f)] private float surprisedSeconds = 0.8f;     // TODO(임시)

    [Header("모양 (시안 C: Docs/UI/UI통일_게이지_시안.html)")]
    [SerializeField] private Color hungryColor = new Color(0.85f, 0.28f, 0.23f);
    [SerializeField] private Color normalColor = new Color(0.91f, 0.66f, 0.23f);
    [SerializeField] private Color happyColor = new Color(0.35f, 0.7f, 0.41f);
    [Tooltip("4라운드: 자는 동안의 게이지와 글자")]
    [SerializeField] private Color sleepColor = new Color(0.66f, 0.6f, 0.95f);
    [Tooltip("쪽지의 글자와 병의 눈금")]
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color markColor = new Color(1f, 0.95f, 0.82f);
    [Tooltip("소화 속도 화살표: 보통, 가장 빠를 때")]
    [SerializeField] private Color slowColor = new Color(1f, 0.88f, 0.54f);
    [SerializeField] private Color fastColor = new Color(1f, 0.54f, 0.29f);
    [Tooltip("종이 쪽지 위의 Zzz와 Sleepy")]
    [SerializeField] private Color sleepTextColor = new Color(0.35f, 0.3f, 0.69f);
    [SerializeField] private Vector2 faceSize = new Vector2(320f, 380f);
    [Tooltip("남은 시간 쪽지와 얻은 점수의 자리 (병의 가운데가 0)")]
    [Header("주문서 옆의 병 (x는 화면 가운데, y는 화면 맨 위에서부터)")]
    [SerializeField] private Vector2 bottlePosition = new Vector2(-479f, -145f);   // TODO(임시)
    [SerializeField, Range(0.3f, 1f)] private float bottleScale = 0.7f;            // TODO(임시)
    [SerializeField] private Vector2 clockPosition = new Vector2(-477f, -296f);    // TODO(임시)
    [Tooltip("얻은 점수. 마녀 옆의 빈자리 (이 화면의 가운데에서)")]
    [SerializeField] private Vector2 scorePosition = new Vector2(220f, -62f);      // TODO(임시)
    [Tooltip("남은 시간이 이보다 적으면 빨갛게 (초)")]
    [SerializeField, Min(0f)] private float hurrySeconds = 15f;          // TODO(임시)

    // 병 그림(UI_Bottle*) 안의 자리. 그림을 다시 뽑으면 같이 맞춘다
    private static readonly Vector2 BottleSize = new Vector2(100f, 340f);
    private const float BottleCenterY = 25f;     // 그림 한가운데의 높이
    private const float LiquidBottom = -124f;    // 게이지 0%의 높이
    private const float LiquidHeight = 226f;     // 0%에서 100%까지
    private const float LiquidWidth = 70f;
    private const float SideX = 54f;             // 병 오른쪽의 얼굴과 화살표
    private const float SideWidth = 38f;
    private const float WaveLength = 60f;
    private const float WaveHeight = 16f;
    private const int MaxChevrons = 3;
    private const float FlashSeconds = 0.4f;
    private const int TimeTextSize = 36;

    private static readonly int FaceId = Shader.PropertyToID("_BaseMap");
    private static readonly int AsleepId = Animator.StringToHash("Asleep");
    private static readonly int SitId = Animator.StringToHash("Sit");
    private static readonly int MoodId = Animator.StringToHash("Mood");
    private static readonly int CheeringId = Animator.StringToHash("Cheering");

    private static readonly int JumpId = Animator.StringToHash("Jump");   // 구스토의 점프. 끝나면 저절로 다시 앉는다
    private const float JumpSeconds = 2.4f, JumpLands = 1.433f;           // 동작의 길이와, 바닥에 닿는 때
    private static readonly int GazeId = Animator.StringToHash("Gaze");
    private static readonly int WhisperId = Animator.StringToHash("Whisper");

    private const float BlinkSeconds = 0.12f;
    private const float LeanSeconds = 0.45f;   // 토끼와 거북이 쪽으로 몸을 숙이는 시간

    // 1라운드 앞의 게이지 안내: 샌드위치를 먹으면 오르고 그사이 내려가는 모습을 6초마다 되풀이한다 (시안 1-A)
    private static readonly (float time, float fullness)[] Lesson =
    {
        (0f, 0.5f), (0.72f, 0.45f), (0.9f, 0.58f), (1.8f, 0.52f), (1.98f, 0.66f), (2.82f, 0.6f), (3f, 0.76f),
        (3.84f, 0.69f), (4.02f, 0.87f), (4.68f, 0.8f), (4.92f, 1f), (6f, 1f)
    };

    // 4라운드 앞의 재우기 안내: 세 번 먹여 가득 채우면 잠들고, 자는 동안 시작할 때의 양(start)까지 내려가는 모습을 되풀이한다
    private static (float time, float fullness)[] NapLessonFrom(float start) => new[]
    {
        (0f, start), (0.6f, start - 0.03f), (0.7f, 0.65f), (1.3f, 0.61f), (1.4f, 0.8f), (2f, 0.76f), (2.1f, 1f), (3f, 1f), (6.5f, start), (7f, start)
    };
    private const float NapStarts = 2.3f;
    private const float NapEnds = 6.5f;

    // 2라운드 앞의 Backspace 안내: 세 번 지우는 모습을 4초마다 되풀이한다. 실제 벌칙(약 1.3%)은 너무 작아 안 보이므로 크게 보여 준다
    private static readonly float[] PenaltyPresses = { 0.8f, 1.5f, 2.2f };
    private const float PenaltySeconds = 4f;
    private const float PenaltyStart = 0.7f;
    private const float PenaltyDrop = 0.1f;

    public float LessonPressTime { get; private set; } = float.MinValue;   // Backspace 안내에서 마지막으로 누른 시각. 안내 화면의 키가 같이 눌린다
    public event System.Action Disliked;         // 잘못 만든 샌드위치에 질색했다. 소리는 ForestSounds가 낸다
    public event System.Action BubblePopped;     // 잠에서 깨며 콧물 방울이 터졌다. 소리는 ForestSounds가 낸다
    public RectTransform Gauge => frame;        // 안내 화면이 이 자리를 가리킨다
    public RectTransform TimeLabel => timeTag.rectTransform;

    private Image face;
    private Transform body;        // 모델, 없으면 임시 얼굴
    private Animator animator;     // 모델의 동작: 앉기, 잠들기, 자기, 깨기
    private bool napping;          // 지금 자는 모습인가 (안내에서 보여 주는 잠도 친다)
    private bool popped = true;
    private int leaning;           // 대화에서 토끼와 거북이 쪽으로 숙인 동작. 0이면 앉아 있다
    private float wokeAt = float.MinValue;
    private float napHeldUntil = float.MinValue;   // 잠들게 한 샌드위치를 삼킬 때까지 자는 모습을 미룬다
    private bool disliking;                    // 질색하는 얼굴을 하고 있나
    private float blinkAt;
    private int mood;                          // -1 배고파 재촉한다, 0 보통, 1 만족한다
    private PlaytestGuide shownGuide;
    private MaterialPropertyBlock faceBlock;
    private Texture2D shownTexture;
    private RectTransform frame;    // 안내 화면이 가리키는 자리
    private Vector2 gaugeCenter;    // 병 그림에서 게이지의 한가운데
    private RectTransform bottle;   // 병 그림들. 벌칙을 받으면 흔들린다
    private Image wave;
    private Image foam;
    private readonly Image[] bubbles = new Image[4];
    private readonly Image[] chevrons = new Image[MaxChevrons];
    private Image timeTag;
    private float flash;   // 벌칙을 받은 직후 1에서 0으로
    private Image fill;
    private Text timeText;
    private Text gainText;
    private Vector2 gainHome;
    private WitchHunger shownWitch;
    private int shownSandwiches;
    private int shownPenalties;
    private float shownFullness;
    private bool shownAsleep;
    private (float time, float fullness)[] napLesson;
    private int lessonPresses;

    private float LessonFullness((float time, float fullness)[] lesson)
    {
        float now = Mathf.Repeat(run.LessonSeconds, lesson[^1].time);
        int next = 1;
        while (lesson[next].time < now)
            next++;
        (float time, float fullness) from = lesson[next - 1], to = lesson[next];
        return Mathf.Lerp(from.fullness, to.fullness, Mathf.InverseLerp(from.time, to.time, now));
    }

    private float PenaltyLessonFullness()
    {
        float now = Mathf.Repeat(run.LessonSeconds, PenaltySeconds);
        int presses = 0;
        while (presses < PenaltyPresses.Length && PenaltyPresses[presses] <= now)
            presses++;
        if (presses > lessonPresses)
        {
            LessonPressTime = Time.time;
            ShowPenalty();
        }
        lessonPresses = presses;
        return PenaltyStart - presses * PenaltyDrop;
    }

    private void Awake()
    {
        if (lord != null && VillaVisit.IsUnderway)
            SeatLord();
        face = TempUi.CreateImage(transform, "Face", new Vector2(0f, 210f), faceSize, Color.white);
        face.preserveAspect = true;
        face.enabled = model == null;
        animator = model != null ? model.GetComponentInParent<Animator>() : null;
        body = animator != null ? animator.transform : face.transform;
        faceBlock = new MaterialPropertyBlock();
        napLesson = NapLessonFrom(run.Rules.Witch.StartFullness);

        BuildGauge();
        timeTag = UiArt.NewPicture(transform, "TimeTag", Vector2.zero, new Vector2(132f, 66f), art.Tag);
        timeTag.type = Image.Type.Sliced;
        timeTag.gameObject.SetActive(false);
        timeText = TempUi.CreateText(timeTag.transform, "Time", new Vector2(-3f, 4f), timeTag.rectTransform.sizeDelta, TimeTextSize, TextAnchor.MiddleCenter);
        if (font != null)
            timeText.font = font;
        gainHome = scorePosition;
        gainText = NewText("Gain", gainHome, 36);
        gainText.alignment = TextAnchor.MiddleLeft;   // 짧은 글도 마녀 바로 옆에서 시작한다
        gainText.color = Color.clear;

        PlaceGauge();
        // 라운드가 끝나면 이 화면은 꺼져서 Update가 돌지 않는다. 3D 마녀는 이 화면 밖에 있어 알림을 받아 켜고 끈다.
        run.Changed += ShowWitch;
        ShowWitch();
    }

    // 별장이나 축제다: 몸과 얼굴 그림을 영주의 것으로 바꾼다. 뼈와 동작은 마녀의 것을 함께 쓴다
    private void SeatLord()
    {
        model = lord.TakeSeat();
        hungryTexture = lord.Hungry;
        normalTexture = lord.Normal;
        happyTexture = lord.Happy;
        sleepTexture = lord.Sleep;
        wakeTexture = lord.Wake;
        yuckTexture = lord.Yuck;
        blinkTexture = lord.Blink;
        biteTexture = lord.Bite;
        chewTexture = lord.Chew;
        chewOtherTexture = lord.ChewOther;
        joyTexture = lord.Joy;
    }

    // 물약병: 뒤 유리 → 병 모양으로 잘린 물약(물결, 거품, 그늘) → 눈금 → 앞 유리. 오른쪽에 두 얼굴과 소화 속도 화살표
    private void BuildGauge()
    {
        // 안내 화면이 가리키는 자리: 아래 끝이 0%, 위 끝이 100%, 오른쪽 끝은 얼굴까지
        float left = -LiquidWidth / 2f, right = SideX + SideWidth / 2f;
        gaugeCenter = new Vector2((left + right) / 2f, LiquidBottom + LiquidHeight / 2f);
        frame = NewGroup(transform, "Gauge", gaugeCenter, new Vector2(right - left, LiquidHeight));
        bottle = NewGroup(frame, "Bottle", -gaugeCenter, Vector2.zero);

        var middle = new Vector2(0f, BottleCenterY);
        UiArt.NewPicture(bottle, "Back", middle, BottleSize, art.BottleBack);
        Image mask = UiArt.NewPicture(bottle, "Inside", middle, BottleSize, art.BottleMask);
        mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        fill = TempUi.CreateImage(mask.transform, "Fill", new Vector2(0f, LiquidBottom - BottleCenterY), new Vector2(LiquidWidth, 0f), normalColor);
        fill.rectTransform.pivot = new Vector2(0.5f, 0f);
        wave = NewWave("Wave", art.Wave);
        Image shade = TempUi.CreateImage(fill.transform, "Shade", new Vector2(-4f, 0f), new Vector2(18f, 0f), new Color(0f, 0f, 0f, 0.2f));
        shade.rectTransform.anchorMin = new Vector2(1f, 0f);
        shade.rectTransform.anchorMax = Vector2.one;
        shade.rectTransform.pivot = new Vector2(1f, 0.5f);
        for (int i = 0; i < bubbles.Length; i++)
        {
            bubbles[i] = TempUi.CreateImage(fill.transform, "Bubble", Vector2.zero, Vector2.one * (6f + i % 3 * 3f), new Color(1f, 1f, 1f, 0.45f));
            bubbles[i].sprite = TempUi.Circle;
            bubbles[i].rectTransform.anchorMin = bubbles[i].rectTransform.anchorMax = new Vector2(0.5f, 0f);
        }
        foam = NewWave("Foam", art.WaveFoam);
        foam.color = new Color(1f, 1f, 1f, 0.75f);

        // 소화가 빨라지는 자리의 눈금
        for (int i = 0; i < run.Rules.Witch.DigestSteps.Length; i++)
        {
            Image mark = TempUi.CreateImage(bottle, "Step", Vector2.zero, new Vector2(20f, 6f), inkColor);
            TempUi.CreateImage(mark.transform, "Face", Vector2.zero, new Vector2(16f, 2.5f), markColor);
            stepMarks.Add(mark.rectTransform);
        }
        UiArt.NewPicture(bottle, "Front", middle, BottleSize, art.BottleFront);
        UiArt.NewPicture(bottle, "Full", new Vector2(SideX, LiquidBottom + LiquidHeight), Vector2.one * SideWidth, art.FaceHappy);
        UiArt.NewPicture(bottle, "Hungry", new Vector2(SideX, LiquidBottom + 12f), Vector2.one * SideWidth, art.FaceHungry);
        for (int i = 0; i < chevrons.Length; i++)
            chevrons[i] = UiArt.NewPicture(bottle, "Digest", new Vector2(SideX, 0f), new Vector2(32f, 24f), art.Chevron);
    }

    private readonly List<RectTransform> stepMarks = new List<RectTransform>();

    // 주문서만 보고 있어도 게이지가 보이게 병과 시간을 주문서 왼쪽에 둔다. 주문서처럼 화면 맨 위에 맞춘다. (구현 중 결정 2026-12-28)
    private void PlaceGauge()
    {
        var screen = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
        Vector2 Here(Vector2 at) => transform.InverseTransformPoint(screen.TransformPoint(at.x, screen.rect.yMax + at.y, 0f));

        frame.localScale = timeTag.transform.localScale = Vector3.one * bottleScale;
        frame.localPosition = Here(bottlePosition) + (gaugeCenter - new Vector2(0f, BottleCenterY)) * bottleScale;
        timeTag.transform.localPosition = Here(clockPosition);
    }

    // 물약 윗면의 물결. 좌우로 흘러도 비지 않게 한 물결만큼 넓다
    private Image NewWave(string waveName, Sprite sprite)
    {
        Image image = UiArt.NewPicture(fill.transform, waveName, Vector2.zero, new Vector2(WaveLength * 4f, WaveHeight), sprite);
        image.type = Image.Type.Tiled;
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        image.rectTransform.pivot = new Vector2(0.5f, 0f);
        return image;
    }

    private static RectTransform NewGroup(Transform parent, string groupName, Vector2 position, Vector2 size)
    {
        var group = (RectTransform)new GameObject(groupName, typeof(RectTransform)).transform;
        group.SetParent(parent, false);
        group.anchoredPosition = position;
        group.sizeDelta = size;
        return group;
    }

    // 물약의 높이와 색, 물결. 화살표는 지금 얼마나 빨리 소화하는지(1~3개, 약초도 친다)이고 그만큼 빨리 흔들린다.
    private void DrawGauge(float fullness, Color color, bool asleep, Herb effect)
    {
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime / FlashSeconds);
        color = Color.Lerp(color, hungryColor, flash);
        float height = Mathf.Max(0f, LiquidHeight * fullness - WaveHeight / 2f);
        fill.rectTransform.sizeDelta = new Vector2(LiquidWidth, height);
        fill.color = wave.color = color;
        float drift = Mathf.Repeat(Time.time * 22f, WaveLength);
        wave.rectTransform.anchoredPosition = foam.rectTransform.anchoredPosition = new Vector2(drift, 0f);

        WitchHungerNumbers numbers = run.WitchNumbers;
        for (int i = 0; i < stepMarks.Count && i < numbers.DigestSteps.Length; i++)
            stepMarks[i].anchoredPosition = new Vector2(24f, LiquidBottom + LiquidHeight * numbers.DigestSteps[i]);   // 모드마다 다르다
        int speed = asleep || effect == Herb.Sleepy ? 1 : numbers.StepOf(fullness) + (effect == Herb.Zippy ? 2 : 1);
        speed = Mathf.Min(speed, MaxChevrons);
        for (int i = 0; i < bubbles.Length; i++)
        {
            float rise = Mathf.Repeat(Time.time * (0.12f + 0.08f * speed) + i * 0.37f, 1f);
            bubbles[i].rectTransform.anchoredPosition = new Vector2(-16f + i * 11f, rise * height);
            bubbles[i].enabled = height > 30f;
        }
        float bob = Mathf.Repeat(Time.time * (0.5f + 0.5f * speed), 1f) * 6f;
        for (int i = 0; i < chevrons.Length; i++)
        {
            chevrons[i].enabled = i < speed;
            chevrons[i].color = speed == MaxChevrons ? fastColor : slowColor;
            chevrons[i].rectTransform.anchoredPosition = new Vector2(SideX, 24f - i * 15f - bob);
        }
    }

    // 1라운드에서 처음 만난다: 튜토리얼에는 마녀도 게이지도 없다. 제목 화면에는 마녀만 있다.
    private void ShowWitch()
    {
        bool here = run.Witch != null;
        if (meal != null && run.State != PlaytestState.Playing)
            meal.Stop();
        face.gameObject.SetActive(here);
        body.gameObject.SetActive(here || run.AtTitle && model != null || run.InFair && lord != null);   // 축제의 영주는 대화할 때만 보인다 (FairStage)
        if (here && run.Cleared && run.State is PlaytestState.RoundResult or PlaytestState.Finished && run.Eaten == EatenVictim.None)
            Cheer();
        frame.gameObject.SetActive(here);
        PlaceGauge();   // 창 크기가 바뀌었을 수 있다
        if (!here)
            timeTag.gameObject.SetActive(false);   // 켜는 것은 Update: 쓸 글이 있을 때만
    }

    private Text NewText(string textName, Vector2 position, int size)
    {
        Text text = TempUi.CreateText(transform, textName, position, new Vector2(500f, 60f), size, TextAnchor.MiddleCenter);
        if (font != null)
            text.font = font;
        var outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = inkColor;
        outline.effectDistance = new Vector2(2f, -2f);
        return text;
    }

    private void OnDestroy()
    {
        run.Changed -= ShowWitch;
        gainText.DOKill();
        gainText.rectTransform.DOKill();
        bottle.DOKill();
    }

    private void Update()
    {
        WitchHunger witch = run.Witch;
        if (witch == null)
            return;

        if (witch != shownWitch)
        {
            // 새 라운드: 앞 라운드의 모습이 남지 않게
            shownWitch = witch;
            shownSandwiches = run.SandwichesFed;
            shownPenalties = run.BackspacePenalties;
            shownFullness = witch.Fullness;
            gainText.DOKill();
            gainText.color = Color.clear;
            shownAsleep = false;
            SitUp();
        }
        if (run.Guide != shownGuide)
        {
            shownGuide = run.Guide;
            SitUp();   // 재우기 안내가 자는 중에 끝나도 깨는 동작 없이 바로 시작한다
        }
        if (run.SandwichesFed > shownSandwiches)
        {
            shownSandwiches = run.SandwichesFed;
            ShowScore();
        }
        if (run.BackspacePenalties > shownPenalties)
        {
            shownPenalties = run.BackspacePenalties;
            ShowPenalty();
        }

        if (shownAsleep && !witch.Asleep)
            ShowGain(GameText.Get("witch.woke"), hungryColor, 1.5f);
        shownAsleep = witch.Asleep;

        float fullness = run.Guide switch
        {
            PlaytestGuide.Gauge => LessonFullness(Lesson),
            PlaytestGuide.Nap => LessonFullness(napLesson),
            PlaytestGuide.Penalty => PenaltyLessonFullness(),
            _ => witch.Fullness
        };
        float sleepLeft = witch.SleepLeft;
        if (run.Guide == PlaytestGuide.Nap)
        {
            float now = Mathf.Repeat(run.LessonSeconds, napLesson[^1].time);
            sleepLeft = now < NapStarts ? 0f : Mathf.InverseLerp(NapEnds, NapStarts, now) * run.Rules.Witch.SleepSeconds;
        }
        bool asleep = sleepLeft > 0f;
        shownFullness = Mathf.Lerp(shownFullness, fullness, 1f - Mathf.Exp(-12f * Time.deltaTime));
        bool hungry = fullness < hungryBelow;
        bool happy = fullness >= happyFrom;
        happy |= asleep;   // 임시 그림에는 자는 얼굴이 없어 만족한 얼굴로 대신한다. 모델은 자는 얼굴을 쓴다
        DrawGauge(shownFullness, asleep ? sleepColor : hungry ? hungryColor : happy ? happyColor : normalColor, asleep, witch.Effect);
        face.sprite = hungry ? hungryFace : happy ? happyFace : normalFace;
        if (model != null)
        {
            bool naps = asleep && Time.time >= napHeldUntil;
            ShowSleep(naps);
            float awake = Time.time - wokeAt;
            ShowMood(fullness);
            ShowDislike();
            ShowModelFace(naps || awake < popSeconds ? sleepTexture : awake < surprisedSeconds ? wakeTexture
                          : EatingFace() ?? (mood < 0 ? hungryTexture : mood > 0 ? happyTexture : Blinks() ? blinkTexture : normalTexture));
        }

        if (witch.Endless && run.Endless == null)
        {
            // 4라운드: 남은 시간 대신, 얼마나 더 자는지나 지금 듣는 약초
            timeText.text = asleep ? $"Zzz {Mathf.CeilToInt(sleepLeft)}" : witch.Effect == Herb.None ? "" : witch.Effect.ToString();
            timeText.color = asleep || witch.Effect == Herb.Sleepy ? sleepTextColor : hungryColor;
            timeText.fontSize = TimeTextSize - 6;
            timeTag.gameObject.SetActive(timeText.text != "");
            return;
        }
        bool lasts = run.Endless != null;   // 끝없는 배고픔: 남은 시간 대신 버틴 시간
        int seconds = lasts ? Mathf.FloorToInt(witch.Elapsed) : Mathf.CeilToInt(witch.TimeLeft);
        timeText.text = $"{seconds / 60}:{seconds % 60:00}";
        timeText.color = !lasts && seconds <= hurrySeconds ? hungryColor : inkColor;
        timeText.fontSize = TimeTextSize;
        timeTag.gameObject.SetActive(true);
    }

    // 잠들면 꾸벅 졸다 자고, 깨면 콧물 방울이 터지며 놀란다. 동작의 이음은 AC_Witch가 맡는다.
    private void ShowSleep(bool asleep)
    {
        if (napping && !asleep)
        {
            wokeAt = Time.time;
            popped = false;
        }
        napping = asleep;
        animator.SetBool(AsleepId, asleep);
        if (!popped && Time.time - wokeAt >= popSeconds)
        {
            popped = true;
            BubblePopped?.Invoke();
        }
    }

    // 배고프면 조리대를 톡톡 두드리며 재촉하고, 많이 찼으면 볼을 감싸고 살랑거린다.
    private void ShowMood(float fullness)
    {
        if (fullness < hungryBelow + (mood < 0 ? moodMargin : 0f))
            mood = -1;
        else if (fullness >= happyFrom - (mood > 0 ? moodMargin : 0f))
            mood = 1;
        else
            mood = 0;
        animator.SetInteger(MoodId, mood);
    }

    // 먹는 중이 아니면 null
    private Texture2D EatingFace() => (meal != null ? meal.Face : WitchMeal.Look.None) switch
    {
        WitchMeal.Look.Open => biteTexture,
        WitchMeal.Look.Chew => chewTexture,
        WitchMeal.Look.ChewOther => chewOtherTexture,
        WitchMeal.Look.Swallow => blinkTexture,
        WitchMeal.Look.Plain => normalTexture,
        WitchMeal.Look.Yuck => yuckTexture,
        _ => null
    };

    // 잘못 만든 샌드위치에 질색하기 시작하는 순간을 한 번 알린다
    private void ShowDislike()
    {
        bool now = meal != null && meal.Face == WitchMeal.Look.Yuck;
        if (now && !disliking)
            Disliked?.Invoke();
        disliking = now;
    }

    private bool Blinks()
    {
        if (Time.time >= blinkAt + BlinkSeconds)
            blinkAt = Time.time + Random.Range(blinkEvery.x, blinkEvery.y);
        return Time.time >= blinkAt;
    }

    // 라운드를 깼다: 다음 라운드가 시작할 때까지 두 주먹을 쥐고 들썩인다. 이때 이 화면은 꺼져 있어 Update가 돌지 않는다.
    private void Cheer()
    {
        if (animator == null || animator.GetBool(CheeringId))
            return;
        SitUp();
        animator.SetBool(CheeringId, true);
        ShowModelFace(joyTexture);
    }

    // 동작 없이 바로 깨어 앉은 모습으로
    private void SitUp()
    {
        napping = false;
        popped = true;
        wokeAt = napHeldUntil = float.MinValue;
        mood = leaning = 0;
        if (meal != null)
            meal.Stop();
        if (animator == null)
            return;
        animator.SetBool(AsleepId, false);
        animator.SetBool(CheeringId, false);
        animator.SetInteger(MoodId, 0);
        animator.Play(SitId, 0, 0f);
    }

    // 먹히는 장면(EatenScene): 깨어 앉은 모습으로 멈추고, 얼굴은 장면이 정한다. 끝나면 다시 움직인다: 이겼으면(토끼가 먹혔으면) 신나 하고, 졌으면 아직 배고픈 얼굴이다.
    public void HoldStill(bool still)
    {
        if (still)
            SitUp();
        ShowModelFace(still || run.Cleared ? normalTexture : hungryTexture);
        animator.speed = still ? 0f : 1f;
        if (!still && run.Cleared && run.State != PlaytestState.Playing)
            Cheer();
    }

    // 대화하는 동안(WitchTalkView): 환호를 멈추고 가만히 앉아 이쪽을 본다. 이때 이 화면은 꺼져 있어 얼굴은 대화가 정한다.
    public void SitForTalk()
    {
        SitUp();
        ShowTalkFace(null);
    }

    // 제목 화면(TitleView): 앉아서 웃으며 눈을 깜빡인다
    public void SitForTitle() => SitUp();
    public void ShowTitleFace() => ShowModelFace(Blinks() ? blinkTexture : happyTexture);

    // mood: 대사의 꼬리표(happy, angry, sad, surprised). 보통 얼굴이면 null. 화난 얼굴은 아직 따로 없어서 못마땅한 얼굴을 쓴다
    public void ShowTalkFace(string mood) => ShowModelFace(mood switch
    {
        "happy" => happyTexture,
        "angry" => yuckTexture,
        "sad" => hungryTexture,
        "surprised" => wakeTexture,
        _ => normalTexture
    });

    // 별장의 대화: 뛰어올랐다가 쿵 떨어진다. sinceLanding: 바닥에 닿은 뒤 지난 시간(초). 아직이면 음수. 말을 빨리 넘겨도 닿는 때가 화면의 흔들림과 맞는다
    public void JumpForTalk(float sinceLanding)
    {
        float at = Mathf.Max(0f, JumpLands + sinceLanding);
        if (at < JumpSeconds)
            animator.Play(JumpId, 0, at / JumpSeconds);
    }

    // 3라운드 뒤의 대화: 조리대 위의 둘에게 눈높이를 맞추고, 속삭인다. 다시 앉는 것은 SitUp
    public void LeanToGuests(GuestCue cue)
    {
        int state = cue >= GuestCue.Whispering ? WhisperId : cue == GuestCue.None ? 0 : GazeId;
        if (state == leaning || state == 0)
            return;
        leaning = state;
        animator.CrossFadeInFixedTime(state, LeanSeconds);
    }

    public void ShowFace(Texture2D texture) => ShowModelFace(texture);

    private void ShowModelFace(Texture2D texture)
    {
        if (texture == shownTexture)
            return;
        shownTexture = texture;
        faceBlock.SetTexture(FaceId, texture);
        model.SetPropertyBlock(faceBlock, faceSlot);
    }

    // 지금 날아오는 샌드위치를 먹으면 잠든다 (TurtleRaceView가 알려 준다). 규칙으로는 이미 잠들었고, 자는 모습만 다 먹은 뒤에 보인다.
    public void HoldNap() => napHeldUntil = Time.time + PlaytestRules.DeliveryLimitSeconds;
    public void NapNow() => napHeldUntil = float.MinValue;   // 다 먹었다

    // 샌드위치를 완성했다: 얻은 점수와 별이 바로 뜬다.
    private void ShowScore()
    {
        int stars = run.LastStars;
        string rate = run.Endless != null && run.Endless.LastBonuses.Count > 0 ? $" <size=30>x{run.Endless.LastRate:0.0#}</size>" : "";
        ShowGain($"+{run.LastScore}{rate}  {new string('★', stars)}{new string('☆', PlaytestRules.MaxStars - stars)}",
                 stars == PlaytestRules.MaxStars ? Color.white : stars > 1 ? normalColor : hungryColor, 1f);
    }

    // Backspace 벌칙: 깎인 점수가 뜨고, 병이 흔들리며 물약이 잠깐 빨개진다.
    private void ShowPenalty()
    {
        ShowGain($"-{run.Round.BackspacePenalty}", hungryColor, 0.4f);
        flash = 1f;
        bottle.DOKill();
        bottle.localRotation = Quaternion.identity;
        bottle.DOPunchRotation(new Vector3(0f, 0f, 6f), FlashSeconds, 8);
    }

    private void ShowGain(string text, Color color, float holdSeconds)
    {
        gainText.DOKill();
        gainText.rectTransform.DOKill();
        gainText.text = text;
        gainText.color = color;
        gainText.rectTransform.anchoredPosition = gainHome + Vector2.down * 16f;
        gainText.rectTransform.DOAnchorPosY(gainHome.y, 0.25f).SetEase(Ease.OutQuad);
        gainText.DOFade(0f, 0.4f).SetDelay(holdSeconds);
    }
}
