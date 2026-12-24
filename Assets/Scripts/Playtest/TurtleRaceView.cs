using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 숲의 토끼와 거북이. 보여 주기만 하고 입력을 막지 않는다. 정보는 PlaytestRun에서 읽는다. (스테이지 기획서 3장)
//  - 1~3라운드: 조리대 위 마녀 앞에 앉아 있다가 마녀가 남긴 샌드위치를 얻어먹는다. 남은 것이 없으면 군침만 흘린다
//  - 4라운드: 3D 토끼와 거북이(RaceRunner)가 배경의 연못 둘레로 뛰어가 경주한다. 주문서 오른쪽에 약초 쪽지(HerbCard)를 띄우고, 마녀가 남긴 것은 화면 밖으로 던져진다
//  - 장면(입장, 경주가 끝난 뒤)에서는 경주장 말고는 어두워진다
//  - 동물이 자는 동안 코 고는 소리가 나서, 주문서를 보면서도 알 수 있다
// 샌드위치가 어디로 날아갈지와, 닿은 뒤에 누가 얼마나 먹는지도 여기서 이어 준다(도마 → 마녀 → 동물). 글자는 영어(itch.io).
// TODO(임시): 조리대 위의 그림은 동그라미를 겹친 것, 코 고는 소리는 코드로 만든 것. 재미를 확인한 뒤에 제대로 만든다.
[RequireComponent(typeof(RectTransform), typeof(AudioSource))]
public class TurtleRaceView : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;
    [SerializeField] private Font font;
    [Tooltip("완성한 샌드위치가 날아가는 도마 (야채 조리대)")]
    [SerializeField] private SandwichBoard board;
    [SerializeField] private WitchView witch;
    [Tooltip("약초 쪽지가 오른쪽에 붙는 주문서")]
    [SerializeField] private TicketView ticket;
    [Tooltip("약초 쪽지가 피할 설정 버튼이 있는 화면")]
    [SerializeField] private PlaytestView hud;

    [Header("조리대 위, 마녀 앞 (화면 가운데가 0)")]
    [SerializeField] private Vector2 hareHome = new Vector2(-640f, -168f);
    [SerializeField] private Vector2 turtleHome = new Vector2(-815f, -168f);
    [SerializeField, Min(0.1f)] private float homeScale = 1.35f;
    [Tooltip("마녀의 입. 남긴 샌드위치가 여기서 날아온다")]
    [SerializeField] private Vector2 mouthPosition = new Vector2(-742f, 140f);
    [Tooltip("4라운드: 남긴 샌드위치를 던지는 곳 (화면 밖)")]
    [SerializeField] private Vector2 throwPosition = new Vector2(-1150f, 330f);
    [SerializeField, Min(0.01f)] private float tossSeconds = 0.45f;   // TODO(임시)

    [Header("경주장: 숲 배경의 연못 둘레. 배경을 바꾸면 같이 맞춘다 (월드 위치, 화면 오른쪽이 -x)")]
    [Tooltip("출발선과 두 동물을 담은 묶음. 경주하는 라운드에만 켠다")]
    [SerializeField] private GameObject raceScene;
    [SerializeField] private RaceRunner hareRunner;
    [SerializeField] private RaceRunner turtleRunner;
    [SerializeField] private Vector3 trackCenter = new Vector3(-19.9f, 0f, -21.77f);
    [Tooltip("연못을 도는 흙길 한가운데 줄의 반지름 (가로, 앞뒤)")]
    [SerializeField] private Vector2 trackRadius = new Vector2(2.31f, 1.83f);
    [Tooltip("거북이는 바깥, 토끼는 안쪽 줄로 이만큼 벗어나 달린다(m)")]
    [SerializeField, Min(0f)] private float laneOffset = 0.1f;
    [Tooltip("입장할 때 뛰어오르는 자리 (조리대 끝)")]
    [SerializeField] private Vector3 entranceFrom = new Vector3(-19f, 1.25f, -16.8f);
    [Tooltip("입장할 때 땅에 내려서는 자리. 조리대에 가리지 않는 연못 왼쪽 앞")]
    [SerializeField] private Vector3 entranceLanding = new Vector3(-18f, 0f, -20.3f);
    [Tooltip("연못 가운데의 화면 자리: 바퀴 수 글자와 장면의 밝은 자리 (화면 가운데가 0)")]
    [SerializeField] private Vector2 pondOnScreen = new Vector2(0f, 52f);
    [Tooltip("장면에서 어두워지지 않는 자리의 반지름")]
    [SerializeField] private Vector2 litRadius = new Vector2(600f, 270f);
    [Tooltip("주문서와 약초 쪽지 사이")]
    [SerializeField, Min(0f)] private float herbGap = 16f;
    [SerializeField, Range(0f, 1f)] private float sceneDim = 0.6f;
    [Tooltip("입장: 마녀 앞에서 출발선까지 뛰어가는 시간(초)")]
    [SerializeField, Min(0.01f)] private float walkInSeconds = 2.5f;

    [Header("모양 (임시)")]
    [SerializeField] private Color hareColor = new Color(0.93f, 0.89f, 0.84f);
    [SerializeField] private Color turtleColor = new Color(0.55f, 0.76f, 0.36f);
    [SerializeField] private Color shellColor = new Color(0.27f, 0.47f, 0.2f);
    [SerializeField] private Color darkColor = new Color(0.13f, 0.1f, 0.08f);
    [SerializeField] private Color breadColor = new Color(0.87f, 0.62f, 0.32f);
    [SerializeField] private Color fillingColor = new Color(0.5f, 0.75f, 0.3f);
    [SerializeField, Range(0f, 1f)] private float snoreVolume = 0.35f;   // TODO(임시)

    private const float LessonSpread = 0.06f;       // 안내가 나올 라운드: 출발선에 겹치지 않게 거북이가 이만큼 뒤에 선다 (바퀴)
    private const float CatchUpSeconds = 2.5f;      // 경주가 시작되면 이 동안 제자리를 따라잡는다. 아무도 뒤로 미끄러지지 않게
    private const float LessonHerbSeconds = 2.5f;   // 약초 안내: 진정제와 각성제의 시범을 이만큼씩 번갈아
    private const float LitShare = 0.25f;   // 어둠 그림의 너비에서 밝은 자리가 차지하는 비율

    private Image dim;
    private Sprite spotlight;
    private RectTransform tosses;   // 날아가는 조각들
    private RaceAnimal hare;
    private RaceAnimal turtle;
    private Text hareWord;
    private Text turtleWord;
    private Text lapText;
    private Text caption;
    private HerbCard herbs;
    private AudioSource snore;
    private AudioClip snoreClip;
    private WitchHunger shownWitch;   // 라운드마다 새로 생긴다: 바뀌면 새 라운드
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
        lapText = NewText("Laps", transform, pondOnScreen, 26);
        hareWord = NewWord(transform, Vector2.zero);
        turtleWord = NewWord(transform, Vector2.zero);

        hare = new RaceAnimal(transform, "Hare", new Vector2(42f, 28f), 98f, NewWord, body =>
        {
            Oval(body, "Tail", new Vector2(-30f, 18f), new Vector2(16f, 16f), Color.white);
            Oval(body, "EarBack", new Vector2(18f, 60f), new Vector2(13f, 40f), Shade(hareColor));
            Oval(body, "Body", new Vector2(0f, 20f), new Vector2(60f, 40f), hareColor);
            Oval(body, "EarFront", new Vector2(29f, 60f), new Vector2(13f, 40f), hareColor);
            Oval(body, "Head", new Vector2(26f, 36f), new Vector2(34f, 32f), hareColor);
            Oval(body, "Eye", new Vector2(33f, 40f), new Vector2(7f, 9f), darkColor);
        });
        turtle = new RaceAnimal(transform, "Turtle", new Vector2(48f, 14f), 66f, NewWord, body =>
        {
            Oval(body, "LegBack", new Vector2(-18f, 4f), new Vector2(18f, 16f), Shade(turtleColor));
            Oval(body, "LegFront", new Vector2(18f, 4f), new Vector2(18f, 16f), Shade(turtleColor));
            Oval(body, "Head", new Vector2(37f, 22f), new Vector2(28f, 25f), turtleColor);
            Oval(body, "Shell", new Vector2(0f, 22f), new Vector2(64f, 46f), shellColor);
            Oval(body, "ShellSpot", new Vector2(-2f, 27f), new Vector2(28f, 20f), Color.Lerp(shellColor, turtleColor, 0.4f));
            Oval(body, "Eye", new Vector2(43f, 25f), new Vector2(6f, 8f), darkColor);
        });

        tosses = NewGroup("Tosses");
        caption = NewText("Caption", transform, new Vector2(0f, -350f), 44);
        herbs = new HerbCard(transform, font);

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
        hare.Reset(shown: false);
        turtle.Reset(shown: false);
        ShowRace(false);
    }

    // 라운드가 끝나거나 그만두면 이 화면은 꺼져서 Update가 돌지 않는다. 3D 동물은 이 화면 밖에 있어 여기서 따로 끈다.
    private void HideRunners()
    {
        if (run.Race == null)
            raceScene.SetActive(false);
    }

    // 주문서가 그 프레임의 배치를 마친 뒤에 자리를 읽는다 (TicketBugView와 같다)
    private void OnEnable() => Canvas.willRenderCanvases += PlaceHerbs;
    private void OnDisable() => Canvas.willRenderCanvases -= PlaceHerbs;

    private void PlaceHerbs() => herbs.PlaceBeside(ticket.Paper, hud.SettingsButton, run.OrderNumber, herbGap);

    private void OnDestroy()
    {
        run.Changed -= AimBoard;
        run.Changed -= HideRunners;
        ClearTosses();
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
            return;   // 튜토리얼: 먹을 이가 없어 도마가 정한 곳으로 날아간다
        if (run.LastToRace)
        {
            board.SendTo = BesideBoard(Camera.main.WorldToScreenPoint((run.Race.Leader == run.Race.Hare ? hareRunner : turtleRunner).WordPosition));
            return;
        }
        WitchHunger eater = run.Witch;
        int stars = run.LastStars;
        board.Delivered = () =>
        {
            if (run.Witch == eater && isActiveAndEnabled)   // 날아오는 동안 라운드가 끝나지 않았으면
                Share((float)stars / PlaytestRules.MaxStars);
        };
    }

    // 화면의 이 자리에 보이는, 도마만큼 떨어진 월드 위치
    private Vector3 BesideBoard(Vector3 screen)
    {
        Transform cam = Camera.main.transform;
        screen.z = Vector3.Dot(board.transform.position - cam.position, cam.forward);
        return Camera.main.ScreenToWorldPoint(screen);
    }

    // 마녀가 별의 비율만큼 먹고, 나머지는 토끼와 거북이가 반씩 먹는다. 경주 중이면 화면 밖으로 던진다.
    // 보여 주기만 한다: 마녀의 배는 이미 같은 비율의 점수로 찼고, 동물이 먹은 양은 아무것도 바꾸지 않는다. (구현 중 결정 2026-12-23)
    private void Share(float eaten)
    {
        witch.Bite(eaten > 0f);
        float left = 1f - eaten;
        bool racing = run.Race != null;
        if (left > 0f && racing)
            Toss(throwPosition, left, null);
        else if (left > 0f)
        {
            Toss(hareHome + Vector2.up * 40f, left / 2f, () => hare.Eat(left));
            Toss(turtleHome + Vector2.up * 40f, left / 2f, () => turtle.Eat(left));
        }
        else if (!racing)
        {
            hare.Drool();
            turtle.Drool();
        }
    }

    private void Toss(Vector2 to, float amount, Action arrived)
    {
        RectTransform piece = NewGroup("Leftover");
        piece.SetParent(tosses, false);
        piece.anchoredPosition = mouthPosition;
        piece.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.4f, amount);
        Oval(piece, "Bottom", new Vector2(0f, -9f), new Vector2(64f, 20f), Shade(breadColor));
        Oval(piece, "Filling", Vector2.zero, new Vector2(70f, 14f), fillingColor);
        Oval(piece, "Top", new Vector2(0f, 11f), new Vector2(62f, 26f), breadColor);
        piece.DORotate(new Vector3(0f, 0f, 360f), tossSeconds, RotateMode.FastBeyond360);
        piece.DOJumpAnchorPos(to, 120f, 1, tossSeconds).SetEase(Ease.Linear).OnComplete(() =>
        {
            arrived?.Invoke();
            piece.DOKill();
            Destroy(piece.gameObject);
        });
    }

    private void ClearTosses()
    {
        foreach (Transform piece in tosses)
        {
            piece.DOKill();
            Destroy(piece.gameObject);
        }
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
            hare.Reset(shown: race == null);
            turtle.Reset(shown: race == null);
            ClearTosses();
            ShowRace(race != null);
            if (race != null)
            {
                hareRunner.ResetAt(entranceFrom, trackCenter - entranceFrom);
                turtleRunner.ResetAt(entranceFrom, trackCenter - entranceFrom);
            }
        }
        Snore(race);
        if (race == null)
        {
            Rest(hare, hareHome, 3.1f);
            Rest(turtle, turtleHome, 2.2f);
            return;
        }

        dimmed = Mathf.MoveTowards(dimmed, race.Spotlit ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, race.CloseSeconds));
        dim.color = new Color(0f, 0f, 0f, sceneDim * Mathf.SmoothStep(0f, 1f, dimmed));

        bool lesson = run.Guide != PlaytestGuide.None;
        if (race.Phase != RacePhase.Entrance && !lesson)
            behind = Mathf.MoveTowards(behind, 0f, Time.deltaTime * LessonSpread / CatchUpSeconds);
        Run(hareRunner, hareWord, race, race.Hare, ref hareEaten, lane: -laneOffset, behind: 0f, won: race.Phase == RacePhase.HareWon);
        Run(turtleRunner, turtleWord, race, race.Turtle, ref turtleEaten, lane: laneOffset, behind, won: race.Phase == RacePhase.TurtleWon);

        bool running = race.Phase == RacePhase.Running;
        lapText.text = $"Hare {Lap(race.Hare, race)}/{race.Laps}     Turtle {Lap(race.Turtle, race)}/{race.Laps}";
        lapText.gameObject.SetActive(running && !lesson);
        caption.text = race.Spotlit ? CaptionOf(race) : "";
        if (LessonHerb != Herb.None)
            herbs.Show(LessonHerb, LessonHerb == Herb.Sleepy ? "Hare" : "Turtle");
        else if (running && !lesson)
            herbs.Show(run.Herb, !run.Witch.Asleep ? "Witch" : race.Leader == race.Hare ? "Hare" : "Turtle");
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

    // 1~3라운드: 조리대 위에 앉아 숨을 쉰다.
    private void Rest(RaceAnimal animal, Vector2 home, float breath) =>
        animal.Draw(home, homeScale, height: 1f + Mathf.Sin(Time.time * breath) * 0.025f);

    // 4라운드: 연못 둘레의 자리. 화면 앞쪽 가운데가 출발선이고, 앞쪽을 오른쪽으로 달려 한 바퀴를 돈다.
    private void Run(RaceRunner runner, Text word, TurtleRace race, Racer racer, ref int shownEaten, float lane, float behind, bool won)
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
        word.text = won ? "Yay!" : stirring ? "Hm?" : asleep ? "Zzz" : !running ? "" : dashing ? "Zoom!" : runner.Chewing ? "Yum!" : "";
        word.rectTransform.position = Camera.main.WorldToScreenPoint(runner.WordPosition);   // 덮어 그리는 캔버스라 화면 픽셀과 같다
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
        RacePhase.Entrance => "<b>The Hare and the Turtle</b>",
        RacePhase.TurtleWon => "<b>The turtle wins!</b>",
        RacePhase.HareWon => "<b>The hare wins...</b>",
        _ => ""
    }) + (race.CanSkip ? "\n<size=30>Press Enter</size>" : "");

    private void ShowRace(bool on)
    {
        dim.gameObject.SetActive(on);
        raceScene.SetActive(on);
        lapText.gameObject.SetActive(false);
        hareWord.gameObject.SetActive(on);
        turtleWord.gameObject.SetActive(on);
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

    private static Color Shade(Color color) => Color.Lerp(color, Color.black, 0.18f);

    private static void Oval(Transform parent, string ovalName, Vector2 position, Vector2 size, Color color) =>
        TempUi.CreateImage(parent, ovalName, position, size, color).sprite = TempUi.Circle;

    private RectTransform NewGroup(string groupName)
    {
        var group = (RectTransform)new GameObject(groupName, typeof(RectTransform)).transform;
        group.SetParent(transform, false);
        return group;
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
