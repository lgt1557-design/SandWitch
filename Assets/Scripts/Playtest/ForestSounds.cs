using UnityEngine;

// 1스테이지(숲)의 소리. 듣게만 하고 입력을 막지 않는다. 정보는 PlaytestRun에서 읽는다. (스테이지 기획서 8장 "장소의 흐름")
//  - 바람: 1라운드를 시작하자마자 한 번, 그 뒤로 가끔
//  - 조리대: 숲이 되면(StagePlace) 타이핑 소리가 숲으로 바뀐다
//  - 1라운드: 널빤지가 바닥에 닿을 때, 방이 무너질 때 (RoomBoards가 알려 준다)
//  - 새로 열린 칸의 뚜껑이 덜컹거릴 때, 튀어 오를 때 (CounterLidOpener가 알려 준다)
//  - 마녀가 샌드위치를 한 입 베어 물 때 (WitchMeal이 알려 준다)
//  - 마녀가 잘못 만든 샌드위치에 질색할 때 (WitchView가 알려 준다)
//  - 벌레를 내쫓으면 "후", 이어서 그 벌레가 날아가는 소리. 무시해서 저절로 날아갈 때는 날아가는 소리만
//  - 먹히는 장면: 토끼의 놀람, 빵이 닫힐 때, 소스를 뿌릴 때, 꿀꺽 (EatenScene이 알려 준다)
//  - 3라운드 뒤의 대화: 토끼와 거북이가 일어설 때, 충격받아 떨 때 (TalkGuests가 알려 준다)
//  - 별장과 축제의 대화: 뛰어오른 영주가 쿵 떨어질 때
//  - 4라운드: 돌진을 시작할 때, 바퀴 수가 오를 때, 마녀와 동물이 깨기 전에 초를 셀 때, 다 자고 방울이 터질 때
//  - 제한 시간이 얼마 안 남으면 1초에 한 번 똑딱, 라운드를 깨는 순간 (4라운드는 거북이가 이긴 순간)
public class ForestSounds : MonoBehaviour
{
    private const float SleptOut = 0.2f;   // 깨기 바로 앞 프레임에 이보다 적게 남았으면 끝까지 잔 것이다(초)

    [SerializeField] private PlaytestRun run;
    [SerializeField] private TicketBugView bugs;
    [SerializeField] private TalkBugs talkBugs;
    [SerializeField] private TalkGuests guests;
    [SerializeField] private WitchView witchView;
    [SerializeField] private WitchMeal meal;
    [Tooltip("조리대가 숲이 됐는지 알려 준다")]
    [SerializeField] private StagePlace place;
    [SerializeField] private RoomBoards room;
    [SerializeField] private CounterLidOpener lids;
    [SerializeField] private EatenScene eaten;

    [Header("조리대")]
    [SerializeField] private CounterSkin forestSkin;

    [Header("바람")]
    [SerializeField] private AudioClip wind;
    [SerializeField, Range(0f, 1f)] private float windVolume = 0.5f;          // TODO(임시)
    [Tooltip("바람이 부는 간격(초): 이 둘 사이에서 무작위")]
    [SerializeField] private Vector2 windEvery = new Vector2(9f, 18f);        // TODO(임시)

    [Header("목조 방")]
    [SerializeField] private AudioClip boardLand;
    [Tooltip("타이핑하는 동안 여러 번 나므로 작게")]
    [SerializeField, Range(0f, 1f)] private float boardVolume = 0.35f;        // TODO(임시)
    [Tooltip("널빤지마다 높낮이를 이만큼 흔든다")]
    [SerializeField, Range(0f, 0.5f)] private float boardPitch = 0.12f;       // TODO(임시)
    [SerializeField] private AudioClip roomCollapse;

    [Header("칸의 뚜껑")]
    [SerializeField] private AudioClip lidRattle;
    [SerializeField] private AudioClip lidPop;
    [SerializeField, Range(0f, 1f)] private float lidVolume = 1f;             // TODO(임시)
    [Tooltip("뚜껑마다 높낮이를 이만큼 흔든다")]
    [SerializeField, Range(0f, 0.5f)] private float lidPitch = 0.06f;         // TODO(임시)

    [Header("마녀")]
    [Tooltip("잘못 만든 샌드위치에 질색할 때")]
    [SerializeField] private AudioClip yuck;
    [Tooltip("한 입 베어 물 때. 번갈아 낸다")]
    [SerializeField] private AudioClip[] bites = new AudioClip[0];
    [SerializeField, Range(0f, 1f)] private float biteVolume = 0.8f;         // TODO(임시)
    [Tooltip("한 입마다 높낮이를 이만큼 흔든다")]
    [SerializeField, Range(0f, 0.5f)] private float bitePitch = 0.06f;        // TODO(임시)

    [Header("벌레 내쫓기")]
    [SerializeField] private AudioClip blow;
    [Tooltip("BugKind 순서: 무당벌레, 나비, 장수풍뎅이")]
    [SerializeField] private AudioClip[] flies = new AudioClip[0];
    [Tooltip("후 하고 분 뒤 날아가기까지(초)")]
    [SerializeField, Min(0f)] private float flyDelay = 0.11f;                 // TODO(임시)
    [Tooltip("두 마리면 둘째가 이만큼 늦다(초)")]
    [SerializeField, Min(0f)] private float secondDelay = 0.07f;              // TODO(임시)

    [Header("3라운드 뒤의 대화")]
    [SerializeField] private AudioClip guestStand;
    [Tooltip("일어서는 차례마다의 높낮이: 토끼, 거북이")]
    [SerializeField] private float[] guestPitches = { 1f, 0.8f };
    [SerializeField] private AudioClip guestShock;

    [Header("별장과 축제의 대화")]
    [Tooltip("영주가 쿵 떨어질 때 (대사의 꼬리표 quake)")]
    [SerializeField] private AudioClip lordLand;

    [Header("4라운드 경주")]
    [SerializeField] private AudioClip hareDash;
    [SerializeField] private AudioClip turtleDash;
    [Tooltip("바퀴 수가 오를 때")]
    [SerializeField] private AudioClip score;
    [Tooltip("다 자고 깨며 방울이 터질 때: 마녀, 동물")]
    [SerializeField] private AudioClip bubblePop;
    [Tooltip("깨기 전, 잠 방울의 숫자가 바뀔 때마다: 마녀, 동물")]
    [SerializeField] private AudioClip wakeCount;

    [Header("라운드의 끝")]
    [Tooltip("라운드를 깨는 순간")]
    [SerializeField] private AudioClip clear;
    [Tooltip("시간이 얼마 안 남았을 때 1초마다. 번갈아 낸다 (똑, 딱)")]
    [SerializeField] private AudioClip[] clockTicks = new AudioClip[0];
    [Tooltip("제한 시간이 이만큼 남으면 시계 소리가 난다(초)")]
    [SerializeField, Min(0f)] private float clockSeconds = 10f;               // TODO(임시)

    [Header("먹히는 장면")]
    [SerializeField] private AudioClip hareGasp;
    [SerializeField] private AudioClip breadClose;
    [Tooltip("마요에 한 번, 칠리에 조금 높게 한 번")]
    [SerializeField] private AudioClip sauceSquirt;
    [SerializeField, Range(1f, 1.5f)] private float chiliPitch = 1.12f;
    [SerializeField] private AudioClip gulp;

    [Header("크기")]
    [SerializeField, Range(0f, 1f)] private float volume = 0.8f;              // TODO(임시): 조리대 소리와 같게
    [Tooltip("동시에 낼 수 있는 소리 수")]
    [SerializeField, Min(1)] private int voices = 6;

    // 경주하는 동물 하나에서 마지막으로 본 것. 달라지는 순간에 소리를 낸다
    private class Heard
    {
        public bool Dashing;
        public int Laps;
        public float SleepLeft;
    }

    private readonly Heard hare = new Heard();
    private readonly Heard turtle = new Heard();
    private AudioSource[] sources;
    private AudioSource windSource;   // 바람은 길어서 따로. 다시 시작을 연달아 해도 겹치지 않게
    private int nextSource;
    private int nextBite;
    private WitchHunger heardWitch;   // 라운드마다 새로 생긴다: 바뀌면 새 라운드
    private bool lordDown;            // 영주가 떨어진 소리를 이미 냈다
    private FairDuel heardDuel;       // 축제: 판마다 새로 생긴다
    private float witchSleepLeft;     // 앞 프레임에 마녀가 깰 때까지 남았던 시간
    private int clockSecond;          // 마지막으로 똑딱인 초
    private bool clearHeard;          // 이 라운드를 깬 소리를 이미 냈다
    private TicketBug chased;         // 이미 소리를 낸 벌레
    private float windIn;             // 다음 바람까지 남은 시간(초)

    private void Awake()
    {
        sources = new AudioSource[voices];
        for (int i = 0; i < voices; i++)
            sources[i] = NewSource();
        windSource = NewSource();
    }

    private AudioSource NewSource()
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        return source;
    }

    private void OnEnable()
    {
        bugs.FlewOff += HearLeaving;
        talkBugs.FlewOff += HearTalkBug;
        guests.StoodUp += HearGuestStand;
        guests.Shocked += HearGuestShock;
        witchView.BubblePopped += HearBubble;
        witchView.Disliked += HearYuck;
        meal.Bitten += HearBite;
        room.BoardLanded += HearBoard;
        room.Collapsed += HearCollapse;
        lids.Rattled += HearLidRattle;
        lids.Popped += HearLidPop;
        eaten.Sounded += HearEaten;
    }

    private void OnDisable()
    {
        bugs.FlewOff -= HearLeaving;
        talkBugs.FlewOff -= HearTalkBug;
        guests.StoodUp -= HearGuestStand;
        guests.Shocked -= HearGuestShock;
        witchView.BubblePopped -= HearBubble;
        witchView.Disliked -= HearYuck;
        meal.Bitten -= HearBite;
        room.BoardLanded -= HearBoard;
        room.Collapsed -= HearCollapse;
        lids.Rattled -= HearLidRattle;
        lids.Popped -= HearLidPop;
        eaten.Sounded -= HearEaten;
        if (CounterSkins.Active != null)
            CounterSkins.Active.Place = null;
    }

    private void Update()
    {
        if (run.Witch != heardWitch)
        {
            heardWitch = run.Witch;
            windIn = witchSleepLeft = 0f;
            clockSecond = 0;
            clearHeard = false;
            Forget(hare);
            Forget(turtle);
        }
        HearDuel();
        HearLord();
        if (CounterSkins.Active != null)
            CounterSkins.Active.Place = place.CounterIsForest ? forestSkin : null;
        if (run.Witch == null || run.State != PlaytestState.Playing || run.IsPaused)
            return;

        HearBug();
        if (run.Guide != PlaytestGuide.None)
            return;   // 안내를 읽는 동안은 게임이 멈춰 있다
        HearWind();
        if (!run.Witch.Endless && run.Witch.Result == FeedResult.None)   // 이기는 샌드위치를 먹는 동안에는 시간이 멈춰서 새로 똑딱이지 않는다. 4라운드에는 제한 시간이 없다
            HearClock(run.Witch.TimeLeft);
        HearClear();
        HearCount(run.Witch.SleepLeft, run.Witch.AboutToWake, ref witchSleepLeft);
        if (run.Race != null && run.Race.Phase == RacePhase.Running)
        {
            HearRacer(run.Race.Hare, hare, hareDash);
            HearRacer(run.Race.Turtle, turtle, turtleDash);
        }
    }

    // 바다 같은 다른 스킨을 골랐으면 그 풍경의 소리가 따로 있어 바람은 불지 않는다.
    private void HearWind()
    {
        windIn -= Time.deltaTime;
        if (windIn > 0f)
            return;
        windIn = Random.Range(windEvery.x, windEvery.y);
        if (windSource.isPlaying || (CounterSkins.Active != null && !CounterSkins.Active.IsDefault))
            return;
        windSource.clip = wind;
        windSource.volume = windVolume;
        windSource.Play();
    }

    private void HearBug()
    {
        TicketBug bug = run.Bug;
        if (bug == null || !bug.Chased || bug == chased)
            return;
        chased = bug;
        Play(blow);
        PlayFly(bug, flyDelay);
    }

    // 무시한 벌레가 저절로 날아간다. 라운드가 끝나거나 그만두어 주문서가 치워질 때는 조용하다
    private void HearLeaving(TicketBug bug)
    {
        if (run.State == PlaytestState.Playing && !run.IsPaused)
            PlayFly(bug, 0f);
    }

    // 대화가 끝나 모자를 떠나는 벌레
    private void HearTalkBug(BugKind kind) => Play(flies[(int)kind]);

    private void HearGuestStand(int turn) => Play(guestStand, 0f, volume, guestPitches[turn % guestPitches.Length]);
    private void HearGuestShock() => Play(guestShock);

    // 재우기 안내에서는 몇 초마다 되풀이되므로 조용하다
    private void HearBubble()
    {
        if (run.State == PlaytestState.Playing && !run.IsPaused && run.Guide == PlaytestGuide.None)
            Play(bubblePop);
    }

    private void HearYuck() => Play(yuck);
    private void HearBite()
    {
        if (bites.Length > 0)
            Play(bites[nextBite++ % bites.Length], 0f, biteVolume, Random.Range(1f - bitePitch, 1f + bitePitch));
    }

    private void HearCollapse() => Play(roomCollapse);

    private void HearEaten(EatenSound sound) => Play(sound switch
    {
        EatenSound.HareGasp => hareGasp,
        EatenSound.Bread => breadClose,
        EatenSound.Gulp => gulp,
        _ => sauceSquirt
    }, 0f, volume, sound == EatenSound.Chili ? chiliPitch : 1f);

    private void HearLidRattle() => PlayLid(lidRattle);
    private void HearLidPop() => PlayLid(lidPop);
    private void PlayLid(AudioClip clip) => Play(clip, 0f, lidVolume, Random.Range(1f - lidPitch, 1f + lidPitch));

    private void HearBoard()
    {
        if (!run.IsPaused)
            Play(boardLand, 0f, boardVolume, Random.Range(1f - boardPitch, 1f + boardPitch));
    }

    private void PlayFly(TicketBug bug, float delay)
    {
        int count = bugs.CountOf(bug);
        for (int i = 0; i < count; i++)
            Play(flies[(int)bug.Kind], delay + i * secondDelay);
    }

    // 축제: 얼마 남지 않으면 똑딱이고, 이기면 숲을 깬 소리가 난다
    private void HearDuel()
    {
        FairDuel duel = run.Duel;
        if (duel != heardDuel)
        {
            heardDuel = duel;
            clockSecond = 0;
            clearHeard = false;
        }
        if (duel == null)
            return;
        if (duel.Result == FairResult.Won && !clearHeard)
        {
            clearHeard = true;
            Play(clear);
        }
        if (duel.Result == FairResult.None && run.State == PlaytestState.Playing && !run.IsPaused && run.Guide == PlaytestGuide.None)
            HearClock(duel.TimeLeft);
    }

    // 영주가 바닥에 닿는 순간. 축제에서는 말을 시작하자마자다
    private void HearLord()
    {
        bool down = run.Talk != null && run.Talk.Now.Quake && run.Talk.SinceLanding >= 0f;
        if (down && !lordDown)
            Play(lordLand);
        lordDown = down;
    }

    private void HearClock(float timeLeft)
    {
        if (timeLeft > clockSeconds || clockTicks.Length == 0)
            return;
        int second = Mathf.CeilToInt(timeLeft);
        if (second > 0 && second != clockSecond)
            Play(clockTicks[second % clockTicks.Length]);
        clockSecond = second;
    }

    private void HearClear()
    {
        if (clearHeard || run.Witch.Result != FeedResult.Full && run.Race?.Phase != RacePhase.TurtleWon)
            return;
        clearHeard = true;
        Play(clear);
    }

    // 잠 방울의 숫자가 바뀔 때마다 (WakeBubble과 같은 초)
    private void HearCount(float sleepLeft, bool aboutToWake, ref float before)
    {
        if (aboutToWake && Mathf.CeilToInt(sleepLeft) != Mathf.CeilToInt(before))
            Play(wakeCount);
        before = sleepLeft;
    }

    private void HearRacer(Racer racer, Heard heard, AudioClip dash)
    {
        // 끝까지 자고 깼을 때만 방울이 터진다. 각성제를 먹거나 많이 뒤져서 일찍 깨면 조용히 사라진다
        if (!racer.Asleep && heard.SleepLeft > 0f && heard.SleepLeft < SleptOut)
            Play(bubblePop);
        HearCount(racer.SleepLeft, racer.AboutToWake, ref heard.SleepLeft);

        if (racer.Boosting && !heard.Dashing)
            Play(dash);
        heard.Dashing = racer.Boosting;

        int laps = Mathf.FloorToInt(racer.Progress);
        if (laps > heard.Laps)
            Play(score);
        heard.Laps = laps;
    }

    private static void Forget(Heard heard)
    {
        heard.Dashing = false;
        heard.Laps = 0;
        heard.SleepLeft = 0f;
    }

    private void Play(AudioClip clip, float delay = 0f) => Play(clip, delay, volume, 1f);

    private void Play(AudioClip clip, float delay, float loudness, float pitch)
    {
        if (clip == null)
            return;
        AudioSource source = sources[nextSource];
        nextSource = (nextSource + 1) % sources.Length;
        source.clip = clip;
        source.volume = loudness;
        source.pitch = pitch;
        source.PlayDelayed(delay);
    }
}
