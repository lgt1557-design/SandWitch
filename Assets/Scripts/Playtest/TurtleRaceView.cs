using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 숲의 토끼와 거북이. 보여 주기만 하고 입력을 막지 않는다. 정보는 PlaytestRun에서 읽는다. (스테이지 기획서 3장)
//  - 1라운드: 둘은 아직 없다. 마녀가 남긴 샌드위치는 조리대 아래로 떨어진다(4라운드도 같다)
//  - 2~3라운드: 3D 토끼와 거북이(CounterAnimal)가 조리대 위로 걸어와 마녀 앞에 앉아 있다가 마녀가 남긴 샌드위치를 얻어먹는다. 남은 것이 없으면 군침만 흘린다
//  - 4라운드: 3D 토끼와 거북이(RaceRunner)가 배경의 연못 둘레로 뛰어가 경주한다. 주문서 오른쪽에 약초 쪽지(HerbCard)를 띄운다
//  - 장면(입장, 경주가 끝난 뒤)에서는 경주장 말고는 어두워진다
//  - 자는 마녀와 동물이 곧 깨면 머리 위 잠 방울(WakeBubble)이 남은 초를 센다. 마녀는 약초 쪽지에도 뜬다
//  - 동물이 자는 동안 코 고는 소리가 나서, 주문서를 보면서도 알 수 있다
// 샌드위치가 어디로 날아갈지와, 닿은 뒤에 누가 얼마나 먹는지도 여기서 이어 준다(도마 → 마녀의 손 WitchMeal → 동물). 글은 번역표(GameText)에서 읽는다.
// TODO(임시): 코 고는 소리는 코드로 만든 것. 재미를 확인한 뒤에 제대로 만든다.
[RequireComponent(typeof(RectTransform), typeof(AudioSource))]
public class TurtleRaceView : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;
    [SerializeField] private Font font;
    [Tooltip("완성한 샌드위치가 날아가는 도마 (야채 조리대)")]
    [SerializeField] private SandwichBoard board;
    [SerializeField] private WitchView witch;
    [Tooltip("마녀가 두 손에 든 샌드위치 (마녀 모델)")]
    [SerializeField] private WitchMeal meal;
    [Tooltip("약초 쪽지가 오른쪽에 붙는 주문서")]
    [SerializeField] private TicketView ticket;
    [SerializeField] private UiArt art;

    [Header("조리대 위, 마녀 앞 (화면 가운데가 0)")]
    [SerializeField] private CounterAnimal hare;
    [SerializeField] private CounterAnimal turtle;
    [Tooltip("받아먹을 동물이 없는 라운드: 남긴 샌드위치가 떨어져 사라지는 자리. 조리대 건너편 끝의 뒤쪽 아래")]
    [SerializeField] private Transform dropPoint;
    [SerializeField, Min(0.01f)] private float dropSeconds = 0.6f;    // TODO(임시)
    [SerializeField, Min(0.01f)] private float tossSeconds = 0.45f;   // TODO(임시)
    [Tooltip("던진 조각이 그리는 포물선의 높이(m)")]
    [SerializeField, Min(0f)] private float tossHeight = 0.35f;       // TODO(임시)
    [Tooltip("둘로 나눈 조각 하나의 크기 (남은 것 = 1)")]
    [SerializeField, Range(0.1f, 1f)] private float halfSize = 0.72f; // TODO(임시)

    [Header("경주장: 숲 배경의 연못 둘레. 배경을 바꾸면 같이 맞춘다 (월드 위치, 화면 오른쪽이 -x)")]
    [Tooltip("출발선과 두 동물을 담은 묶음. 경주하는 라운드에만 켠다")]
    [SerializeField] private GameObject raceScene;
    [SerializeField] private RaceRunner hareRunner;
    [SerializeField] private RaceRunner turtleRunner;
    [Tooltip("연못에 세운 점수 팻말. 경주장 묶음 안에 있다")]
    [SerializeField] private PondSign hareSign;
    [SerializeField] private PondSign turtleSign;
    [SerializeField] private Vector3 trackCenter = new Vector3(-19.9f, 0f, -21.77f);
    [Tooltip("연못을 도는 흙길 한가운데 줄의 반지름 (가로, 앞뒤)")]
    [SerializeField] private Vector2 trackRadius = new Vector2(2.31f, 1.83f);
    [Tooltip("거북이는 바깥, 토끼는 안쪽 줄로 이만큼 벗어나 달린다(m)")]
    [SerializeField, Min(0f)] private float laneOffset = 0.1f;
    [Tooltip("입장할 때 뛰어오르는 자리 (조리대 끝)")]
    [SerializeField] private Vector3 entranceFrom = new Vector3(-19f, 1.25f, -16.8f);
    [Tooltip("입장할 때 땅에 내려서는 자리. 조리대에 가리지 않는 연못 왼쪽 앞")]
    [SerializeField] private Vector3 entranceLanding = new Vector3(-18f, 0f, -20.3f);
    [Tooltip("연못 가운데의 화면 자리: 장면의 밝은 자리 (화면 가운데가 0)")]
    [SerializeField] private Vector2 pondOnScreen = new Vector2(0f, 52f);
    [Tooltip("장면에서 어두워지지 않는 자리의 반지름")]
    [SerializeField] private Vector2 litRadius = new Vector2(600f, 270f);
    [Tooltip("주문서와 약초 쪽지 사이")]
    [SerializeField, Min(0f)] private float herbGap = 16f;
    [Tooltip("약초 쪽지의 소스와 얼굴 그림")]
    [SerializeField] private HerbCardArt herbPictures;
    [SerializeField, Range(0f, 1f)] private float sceneDim = 0.6f;
    [Tooltip("입장: 마녀 앞에서 출발선까지 뛰어가는 시간(초)")]
    [SerializeField, Min(0.01f)] private float walkInSeconds = 2.5f;

    [Header("깨기 전 카운트다운: 머리 위 잠 방울")]
    [Tooltip("마녀의 머리뼈")]
    [SerializeField] private Transform witchHead;
    [Tooltip("머리뼈에서 방울 가운데까지 (화면)")]
    [SerializeField] private Vector2 witchBubbleOffset = new Vector2(117f, 278f);   // TODO(임시)
    [SerializeField, Min(1f)] private float witchBubbleRadius = 54f;                // TODO(임시)
    [SerializeField, Min(1f)] private float animalBubbleRadius = 36f;               // TODO(임시)

    [Header("모양 (임시)")]
    [SerializeField] private Color droolColor = new Color(0.62f, 0.86f, 1f);
    [SerializeField] private Color darkColor = new Color(0.13f, 0.1f, 0.08f);
    [SerializeField, Range(0f, 1f)] private float snoreVolume = 0.35f;   // TODO(임시)

    private const float LessonSpread = 0.06f;       // 안내가 나올 라운드: 출발선에 겹치지 않게 거북이가 이만큼 뒤에 선다 (바퀴)
    private const float CatchUpSeconds = 2.5f;      // 경주가 시작되면 이 동안 제자리를 따라잡는다. 아무도 뒤로 미끄러지지 않게
    private const float LessonHerbSeconds = 2.5f;   // 약초 안내: 진정제와 각성제의 시범을 이만큼씩 번갈아
    private const float SignFromMiddle = 92f;       // 연못 한가운데에서 팻말 한가운데까지 (화면)
    private const float TicketBlank = 26f;          // 주문서 아래쪽의 빈 종이: 방울이 이만큼은 덮어도 레시피를 가리지 않는다
    private const float SleepWordHeight = 18f;      // 자는 동물의 머리에서 Zzz 가운데까지 (화면)
    private const float LitShare = 0.25f;   // 어둠 그림의 너비에서 밝은 자리가 차지하는 비율
    private const float SlideOutMargin = 0.12f;     // 튜토리얼: 샌드위치가 화면 왼쪽 끝에서 이만큼 더 나가야 다 가려진다 (화면 너비의 비율)

    private Image dim;
    private Sprite spotlight;
    private readonly List<Transform> leftovers = new List<Transform>();   // 날아가거나 떨어지는 남은 것들
    private Image hareDrool;
    private Image turtleDrool;
    private Text hareWord;
    private Text turtleWord;
    private Text caption;
    private HerbCard herbs;
    private WakeBubble witchBubble;
    private WakeBubble hareBubble;
    private WakeBubble turtleBubble;
    private AudioSource snore;
    private AudioClip snoreClip;
    private WitchHunger shownWitch;   // 라운드마다 새로 생긴다: 바뀌면 새 라운드
    private readonly Vector3[] ticketCorners = new Vector3[4];
    private float dimmed;
    private float behind;   // 거북이를 지금 얼마나 뒤에 그리나 (바퀴)
    private int served;
    private int hareEaten;
    private int turtleEaten;

    public RectTransform HerbPaper => herbs.CardRect;   // 안내 화면이 이 자리를 비추고 가리킨다
    public RectTransform HerbRow(Herb herb) => herbs.RowOf(herb);
    public Vector2 PondOnScreen => pondOnScreen;

    // 약초 안내에서 지금 시범을 보이는 약초: 진정제에는 토끼가 자고, 각성제에는 거북이가 달린다
    private Herb LessonHerb => run.Guide != PlaytestGuide.Herbs ? Herb.None
                             : Mathf.Repeat(run.LessonSeconds, LessonHerbSeconds * 2f) < LessonHerbSeconds ? Herb.Sleepy : Herb.Zippy;

    private void Awake()
    {
        var rect = (RectTransform)transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        dim = TempUi.CreateImage(transform, "Dim", pondOnScreen, litRadius * 2f / LitShare, Color.clear);
        dim.sprite = spotlight = MakeSpotlight();
        hareWord = NewWord(transform, Vector2.zero);
        turtleWord = NewWord(transform, Vector2.zero);

        hareDrool = NewDrool();
        turtleDrool = NewDrool();

        caption = NewText("Caption", transform, new Vector2(0f, -350f), 44);
        herbs = new HerbCard(transform, font, art, herbPictures);
        witchBubble = new WakeBubble(transform, "WitchBubble", font, witchBubbleRadius);
        hareBubble = new WakeBubble(transform, "HareBubble", font, animalBubbleRadius);
        turtleBubble = new WakeBubble(transform, "TurtleBubble", font, animalBubbleRadius);

        snore = GetComponent<AudioSource>();
        snore.playOnAwake = false;
        snore.loop = true;
        snore.clip = snoreClip = MakeSnore();
        HideAll();
    }

    private void Start()
    {
        run.Changed += AimBoard;
        run.Changed += HideRunners;
    }

    // 마녀가 없는 때(첫 화면, 튜토리얼)에는 동물도 없다.
    private void HideAll()
    {
        HideCounter();
        ShowRace(false);
    }

    private void HideCounter()
    {
        hare.Hide();
        turtle.Hide();
        hareDrool.enabled = turtleDrool.enabled = false;
    }

    // 라운드가 끝나거나 그만두면 이 화면은 꺼져서 Update가 돌지 않는다. 3D 동물은 이 화면 밖에 있어 여기서 따로 끈다.
    private void HideRunners()
    {
        if (run.Race == null)
            raceScene.SetActive(false);
        if (run.Witch == null)
            HideCounter();
    }

    // 주문서가 그 프레임의 배치를 마친 뒤에 자리를 읽는다 (TicketBugView와 같다)
    private void OnEnable() => Canvas.willRenderCanvases += PlaceHerbs;
    private void OnDisable() => Canvas.willRenderCanvases -= PlaceHerbs;

    private void PlaceHerbs() => herbs.PlaceBeside(ticket.Paper, run.OrderNumber, herbGap);

    private void OnDestroy()
    {
        run.Changed -= AimBoard;
        run.Changed -= HideRunners;
        ClearLeftovers();
        Destroy(snoreClip);
        Destroy(spotlight.texture);
        Destroy(spotlight);
    }

    // ---------- 샌드위치: 도마 → 마녀나 동물 → 남은 것 ----------

    // 완성한 바로 그 순간에 정해야 맞다: 먹고 막 잠든 마녀의 샌드위치가 경주장으로 가지 않게.
    private void AimBoard()
    {
        if (run.Served == served)
            return;
        served = run.Served;
        if (served == 0)
            return;   // 새 라운드
        if (run.Witch == null)
        {
            // 튜토리얼: 먹을 이가 없다. 조리대 위를 미끄러져 화면 왼쪽 밖으로 나간다
            Vector3 edge = Camera.main.WorldToScreenPoint(board.transform.position);
            edge.x = -Screen.width * SlideOutMargin;
            board.SendTo = BesideBoard(edge);
            board.SlideOut = true;
            return;
        }
        if (run.LastToRace)
        {
            board.SendTo = BesideBoard(Camera.main.WorldToScreenPoint((run.Race.Leader == run.Race.Hare ? hareRunner : turtleRunner).WordPosition));
            return;
        }
        WitchHunger eater = run.Witch;
        int stars = run.LastStars;
        // 이 샌드위치로 이기거나 잠들면 질색하지 않는다: 바로 환호하거나 잠들어야 하므로 (사용자, 2026-12-26)
        bool wins = run.LastBite, naps = eater.Asleep;
        if (naps)
            witch.HoldNap();
        bool Here() => run.Witch == eater && isActiveAndEnabled;   // 날아오는 동안 라운드가 끝나지 않았으면
        board.TookOff = () =>
        {
            if (Here())
                meal.Reach();
        };
        board.Delivered = sandwich =>
        {
            if (!Here())
                return;
            float left = 1f - (float)stars / PlaytestRules.MaxStars;
            bool guests = run.Round.Guests, dislikes = stars < PlaytestRules.MaxStars && !wins && !naps;
            meal.Eat(sandwich, new WitchMeal.Plan
            {
                Bites = stars,
                Leaving = guests ? WitchMeal.Leaving.Toss : dislikes ? WitchMeal.Leaving.Drop : WitchMeal.Leaving.Quiet,
                Dislikes = dislikes,
                LastBite = () =>
                {
                    if (guests && left <= 0f)
                    {
                        hare.Drool();
                        turtle.Drool();
                    }
                    if (wins)
                        run.EatLastBite();
                },
                LetGo = rest =>
                {
                    if (guests)
                        TossHalves(rest, left);
                    else
                        Drop(rest.transform);
                },
                Done = () =>
                {
                    if (naps)
                        witch.NapNow();
                }
            });
        };
    }

    // 화면의 이 자리에 보이는, 도마만큼 떨어진 월드 위치
    private Vector3 BesideBoard(Vector3 screen)
    {
        Transform cam = Camera.main.transform;
        screen.z = Vector3.Dot(board.transform.position - cam.position, cam.forward);
        return Camera.main.ScreenToWorldPoint(screen);
    }

    // 마녀가 별의 비율만큼 먹고, 나머지는 토끼와 거북이가 반씩 먹는다. 둘이 없는 라운드에는 조리대 아래로 떨어뜨린다. 별이 모자라면 어느 라운드든 질색한다.
    // 보여 주기만 한다: 마녀의 배는 이미 같은 비율의 점수로 찼고, 동물이 먹은 양은 아무것도 바꾸지 않는다. (구현 중 결정 2026-12-23)
    private void TossHalves(SandwichModel rest, float left)
    {
        Toss(rest.CopyLook(), hare.HandsPosition, () => hare.Eat(left));
        Toss(rest.transform, turtle.HandsPosition, () => turtle.Eat(left));
    }

    private void Toss(Transform piece, Vector3 to, Action arrived)
    {
        leftovers.Add(piece);
        piece.DOScale(piece.localScale * halfSize, tossSeconds * 0.3f);
        piece.DORotate(new Vector3(0f, 360f, 0f), tossSeconds, RotateMode.WorldAxisAdd).SetEase(Ease.Linear);
        piece.DOJump(to, tossHeight, 1, tossSeconds).SetEase(Ease.Linear).OnComplete(() =>
        {
            arrived();
            Remove(piece);
        });
    }

    // 손에서 옆으로 툭 떨어져 조리대 건너편 아래로 사라진다
    private void Drop(Transform piece)
    {
        leftovers.Add(piece);
        piece.DORotate(new Vector3(0f, 0f, 120f), dropSeconds, RotateMode.WorldAxisAdd).SetEase(Ease.InQuad);
        piece.DOMoveX(dropPoint.position.x, dropSeconds).SetEase(Ease.OutQuad);
        piece.DOMoveZ(dropPoint.position.z, dropSeconds).SetEase(Ease.OutQuad);
        piece.DOMoveY(dropPoint.position.y, dropSeconds).SetEase(Ease.InBack).OnComplete(() => Remove(piece));
    }

    private void Remove(Transform piece)
    {
        leftovers.Remove(piece);
        Clear(piece);
    }

    private static void Clear(Transform piece)
    {
        if (piece == null)
            return;
        piece.DOKill();
        Destroy(piece.gameObject);
    }

    private void ClearLeftovers()
    {
        foreach (Transform piece in leftovers)
            Clear(piece);
        leftovers.Clear();
    }

    // ---------- 그리기 ----------

    private void Update()
    {
        if (run.Witch == null)
        {
            if (shownWitch != null)
                HideAll();
            shownWitch = null;
            return;
        }
        TurtleRace race = run.Race;
        if (run.Witch != shownWitch)
        {
            shownWitch = run.Witch;
            behind = run.WillTeach(PlaytestGuide.Race) ? LessonSpread : 0f;
            dimmed = race != null ? 1f : 0f;   // 4라운드는 어두운 입장 장면부터
            hareEaten = turtleEaten = 0;
            ClearLeftovers();
            ShowRace(race != null);
            if (!run.Round.Guests)
                HideCounter();
            else
            {
                // 앞 라운드(나 앞 도전)부터 앉아 있었으면 다시 걸어오지 않는다
                bool comes = !hare.gameObject.activeSelf;
                hare.Show(comes);
                turtle.Show(comes);
            }
            if (race != null)
            {
                hareRunner.ResetAt(entranceFrom, trackCenter - entranceFrom);
                turtleRunner.ResetAt(entranceFrom, trackCenter - entranceFrom);
            }
        }
        Snore(race);
        if (race == null && !run.Round.Guests)
            return;
        if (race == null)
        {
            Rest(hare, hareWord, hareDrool);
            Rest(turtle, turtleWord, turtleDrool);
            return;
        }

        dimmed = Mathf.MoveTowards(dimmed, race.Spotlit ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, race.CloseSeconds));
        dim.color = new Color(0f, 0f, 0f, sceneDim * Mathf.SmoothStep(0f, 1f, dimmed));

        bool lesson = run.Guide != PlaytestGuide.None;
        if (race.Phase != RacePhase.Entrance && !lesson)
            behind = Mathf.MoveTowards(behind, 0f, Time.deltaTime * LessonSpread / CatchUpSeconds);
        Run(hareRunner, hareWord, hareBubble, race, race.Hare, ref hareEaten, lane: -laneOffset, behind: 0f, won: race.Phase == RacePhase.HareWon);
        Run(turtleRunner, turtleWord, turtleBubble, race, race.Turtle, ref turtleEaten, lane: laneOffset, behind, won: race.Phase == RacePhase.TurtleWon);

        bool running = race.Phase == RacePhase.Running;
        hareSign.Show(Lap(race.Hare, race), race.Laps);
        turtleSign.Show(Lap(race.Turtle, race), race.Laps);
        bool witchWakes = running && !lesson && run.Witch.AboutToWake;
        Vector2 witchAt = OnCanvas(witchHead.position);
        witchBubble.Show(witchAt + witchBubbleOffset, witchAt, run.Witch.SleepLeft, witchWakes);
        caption.text = race.Spotlit ? CaptionOf(race) : "";
        if (LessonHerb != Herb.None)
            herbs.Show(LessonHerb, LessonHerb == Herb.Sleepy ? HerbEater.Hare : HerbEater.Turtle);
        else if (running && !lesson)
            herbs.Show(run.Herb, !run.Witch.Asleep ? HerbEater.Witch : race.Leader == race.Hare ? HerbEater.Hare : HerbEater.Turtle,
                       witchWakes ? Mathf.CeilToInt(run.Witch.SleepLeft) : 0);
        else
            herbs.Hide();
    }

    private void Snore(TurtleRace race)
    {
        bool snoring = race != null && race.Phase == RacePhase.Running && (race.Hare.Asleep || race.Turtle.Asleep) && !run.IsPaused;
        snore.volume = snoreVolume;
        if (snoring == snore.isPlaying)
            return;
        if (snoring)
            snore.Play();
        else
            snore.Stop();
    }

    // 2~3라운드: 조리대 위에 앉아 기다리거나 먹는다. 글자와 군침은 3D 동물의 자리를 따라간다.
    private void Rest(CounterAnimal animal, Text word, Image drool)
    {
        animal.Draw(ready: run.Guide == PlaytestGuide.None);
        word.text = animal.Word;
        word.rectTransform.position = Camera.main.WorldToScreenPoint(animal.WordPosition);
        drool.enabled = animal.Drooling;
        float fall = Mathf.Repeat(animal.DroolShare * 2f, 1f);
        drool.rectTransform.anchoredPosition = OnCanvas(animal.HandsPosition) + animal.DroolOffset + Vector2.down * (fall * 26f);
        drool.rectTransform.localScale = new Vector3(1f, 1f + fall, 1f);
    }

    // 월드의 자리가 이 화면에서 보이는 자리 (화면 가운데가 0)
    private Vector2 OnCanvas(Vector3 world)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, Camera.main.WorldToScreenPoint(world), null, out Vector2 at);
        return at;
    }

    private Image NewDrool()
    {
        Image drop = TempUi.CreateImage(transform, "Drool", Vector2.zero, new Vector2(9f, 13f), droolColor);
        drop.sprite = TempUi.Circle;
        drop.enabled = false;
        return drop;
    }

    // 4라운드: 연못 둘레의 자리. 화면 앞쪽 가운데가 출발선이고, 앞쪽을 오른쪽으로 달려 한 바퀴를 돈다.
    private void Run(RaceRunner runner, Text word, WakeBubble bubble, TurtleRace race, Racer racer, ref int shownEaten, float lane, float behind, bool won)
    {
        float shownAt = racer.Progress - behind;
        Vector3 at = OnTrack(shownAt, lane);
        Vector3 forward = OnTrack(shownAt + 0.005f, lane) - at;
        bool running = race.Phase == RacePhase.Running;
        bool asleep = (racer.Asleep || LessonHerb == Herb.Sleepy && racer == race.Hare) && running;
        bool stirring = asleep && racer.AboutToWake;
        bool lost = race.Phase is RacePhase.HareWon or RacePhase.TurtleWon && !won;
        bool dashing = running && (racer.Boosting || LessonHerb == Herb.Zippy && racer == race.Turtle);
        if (race.Phase == RacePhase.Entrance && race.PhaseSeconds < walkInSeconds)
            (at, forward) = Entrance(at, race.PhaseSeconds / walkInSeconds, Mathf.Sign(lane));
        else if (won)
            forward = Vector3.ProjectOnPlane(Camera.main.transform.position - at, Vector3.up);   // 이기면 플레이어를 본다

        if (racer.Eaten > shownEaten)
        {
            shownEaten = racer.Eaten;
            runner.Eat();
        }
        runner.Draw(at, forward, dash: dashing, down: asleep || lost, stirring, cheering: won);
        string say = won ? "word.cheer" : stirring ? "" : asleep ? "word.sleep" : !running ? "" : dashing ? "word.dash" : runner.Chewing ? "word.eat" : "";
        word.text = say != "" ? GameText.Get(say) : "";
        Vector2 head = OnCanvas(asleep ? runner.SleepingHeadTop : runner.WordPosition);
        word.rectTransform.anchoredPosition = asleep ? head + Vector2.up * SleepWordHeight : head;
        bubble.Show(BubbleOver(bubble, head), head, racer.SleepLeft, stirring);
    }

    // 꼬리가 자는 동물의 머리에 닿는 자리. 방울은 팻말을 덜 가리는 쪽으로 기운다: 두 팻말 사이에서는 안쪽, 그 밖에서는 바깥쪽. 주문서의 레시피에 닿으면 그만큼만 내려온다
    private Vector2 BubbleOver(WakeBubble bubble, Vector2 head)
    {
        float side = Mathf.Sign(head.x - pondOnScreen.x) * (Mathf.Abs(head.x - pondOnScreen.x) < SignFromMiddle ? -1f : 1f);
        Vector2 at = bubble.Above(head, side);
        if (!ticket.Paper.gameObject.activeInHierarchy)
            return at;
        ticket.Paper.GetWorldCorners(ticketCorners);
        Vector2 low = transform.InverseTransformPoint(ticketCorners[0]), high = transform.InverseTransformPoint(ticketCorners[2]);
        if (at.x > low.x - animalBubbleRadius && at.x < high.x + animalBubbleRadius)
            at.y = Mathf.Min(at.y, low.y + TicketBlank - animalBubbleRadius);
        return at;
    }

    private Vector3 OnTrack(float laps, float lane)
    {
        float angle = laps * Mathf.PI * 2f;
        return trackCenter + new Vector3(-Mathf.Sin(angle) * (trackRadius.x + lane), 0f, Mathf.Cos(angle) * (trackRadius.y + lane));
    }

    // 조리대에서 연못 앞으로 뛰어내려(앞의 35%) 출발선까지 달려간다. side: 둘이 겹치지 않게 벌리는 쪽
    private (Vector3 at, Vector3 forward) Entrance(Vector3 start, float share, float side)
    {
        const float landed = 0.35f;
        Vector3 apart = Vector3.right * (side * 0.3f);
        Vector3 from = entranceFrom + apart;
        Vector3 landing = entranceLanding + apart;
        if (share >= landed)
            return (Vector3.Lerp(landing, start, (share - landed) / (1f - landed)), start - landing);
        float jump = share / landed;
        Vector3 at = Vector3.Lerp(from, landing, jump);
        at.y = Mathf.Lerp(from.y, landing.y, jump * jump) + 0.35f * Mathf.Sin(jump * Mathf.PI);
        return (at, Vector3.ProjectOnPlane(landing - from, Vector3.up));
    }

    private static int Lap(Racer racer, TurtleRace race) => Mathf.Min(race.Laps, Mathf.FloorToInt(racer.Progress) + (racer.Progress >= race.Laps ? 0 : 1));

    private static string CaptionOf(TurtleRace race) => (race.Phase switch
    {
        RacePhase.Entrance => GameText.Get("race.title"),
        RacePhase.TurtleWon => GameText.Get("race.turtle"),
        RacePhase.HareWon => GameText.Get("race.hare"),
        _ => ""
    }) + (race.CanSkip ? $"\n<size=30>{GameText.Get("race.skip")}</size>" : "");

    private void ShowRace(bool on)
    {
        dim.gameObject.SetActive(on);
        raceScene.SetActive(on);
        hareWord.text = turtleWord.text = "";
        witchBubble.Hide();
        hareBubble.Hide();
        turtleBubble.Hide();
        caption.gameObject.SetActive(on);
        herbs.Hide();
    }

    // 가운데(연못)만 뚫린 어둠. 3D 동물은 이 어둠 뒤에 있어서, 뚫지 않으면 같이 어두워진다.
    private static Sprite MakeSpotlight()
    {
        const int size = 256;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float away = new Vector2(x + 0.5f - size / 2f, y + 0.5f - size / 2f).magnitude / (size / 2f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LitShare * 0.85f, LitShare * 1.15f, away)));
            }
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private Text NewWord(Transform parent, Vector2 position) => NewText("Word", parent, position, 26);

    private Text NewText(string textName, Transform parent, Vector2 position, int size)
    {
        Text text = TempUi.CreateText(parent, textName, position, new Vector2(1500f, 60f), size, TextAnchor.MiddleCenter);
        if (font != null)
            text.font = font;
        text.supportRichText = true;
        text.lineSpacing = 1.1f;
        var outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = darkColor;
        outline.effectDistance = new Vector2(2f, -2f);
        return text;
    }

    // 드르렁(들이쉼) - 푸우(내쉼) 한 번을 되풀이한다.
    private static AudioClip MakeSnore()
    {
        const int rate = 22050;
        const float seconds = 2.6f;
        var samples = new float[Mathf.RoundToInt(rate * seconds)];
        var random = new System.Random(1);
        float low = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / rate;
            low += ((float)random.NextDouble() * 2f - 1f - low) * 0.12f;
            float inhale = t < 1.1f ? Mathf.Sin(t / 1.1f * Mathf.PI) : 0f;
            float exhale = t > 1.4f && t < 2.4f ? Mathf.Sin((t - 1.4f) * Mathf.PI) : 0f;
            float rattle = Mathf.Repeat(t * 38f, 1f);   // 목이 떨리는 드르렁
            samples[i] = Mathf.Clamp(inhale * (low * 1.6f + 0.15f) * (1f - rattle) * 1.4f + exhale * low * 0.5f, -1f, 1f);
        }
        AudioClip clip = AudioClip.Create("Snore", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
