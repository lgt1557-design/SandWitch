using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// 가게에서 나오는 이야기 장면의 진행: 때가 되면 화면을 덮고 모래를 조리대에 세운 뒤, 대본(TaleLine)을 한 줄씩 보여 준다. 시작, 경비대, 초대장, 강도단, 끝이 모두 이것을 쓴다. (Docs/공모전_스토리.md)
// 어느 장면의 차례인지와 끝난 뒤의 일은 ShopDay가, 손님에게 만들어 주는 일은 LunchRun이, 그리는 일은 TaleView가 맡는다.
// 장면이 나오는 동안 가게는 일하지 않는 때(LunchRun.IsWorking이 거짓)라서 시계, 걷기, 문, 안내가 함께 멈춘다. Esc로 멈추면 장면도 멈춘다.
// 이어지는 장면이 있으면(Tale.Scenes) 쉬지 않고 보여 준다. 게임의 끝(TaleGift.End)이면 저장하지 않고 감사 화면을 거쳐 시작 화면으로 간다.
// Enter: 걸어오는 사람을 바로 세우기, 줄 전체 보기, 다음 줄. Tab: 만들어 줄 때나 그 장면의 끝까지 건너뛰기. 건너뛰어도 끝난 뒤는 같다.
[DefaultExecutionOrder(35)]   // ShopDay와 VillageTrip이 시작한 뒤에 본다. 새 가게의 첫 화면부터 장면이 덮는다
public class TaleStage : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private ShopDay day;
    [SerializeField] private ShopPause pause;
    [SerializeField] private PlayerMover player;
    [SerializeField] private ShopBed bed;
    [SerializeField] private VillageTrip trip;
    [SerializeField] private GuestSeats seats;
    [Tooltip("들어오는 길의 문밖과 통로(In_Door, In_Aisle). 통로부터는 포장 손님의 줄과 같은 길로 가서 같은 자리에 선다")]
    [SerializeField] private Transform door, aisle;
    [Tooltip("장면 동안 모래가 서는 자리 (조리대 앞)")]
    [SerializeField] private Transform witchSpot;
    [Tooltip("만들어 준 샌드위치. 바 위에 놓였다가 먹는 줄(꼬리표 eat)이 지나면 사라진다")]
    [SerializeField] private GameObject sandwich;
    [Tooltip("강도단 먹이기 (꼬리표 feast). 비어 있으면 먹이지 않고 지나간다 (메뉴 Sandwich > 강도단을 씬에 넣기)")]
    [SerializeField] private BanditRun bandits;

    [Header("모래의 힘과 끝")]
    [Tooltip("재만 남은 가게 (꼬리표 ash). 프리팹에 적힌 자리가 그대로 가게(월드)의 자리다. 비어 있으면 가게를 그대로 두고 잿빛으로 덮는다")]
    [SerializeField] private GameObject ashShop;
    [Tooltip("재만 남으면 그리지 않을 것들의 부모 (가게 전체)")]
    [SerializeField] private Transform shop;
    [Tooltip("그 안에 있지만 재 속에도 그대로 보일 것 (모래, 발밑의 자국)")]
    [SerializeField] private Transform[] staysInAsh = System.Array.Empty<Transform>();
    [Tooltip("물건이 부서질 때(꼬리표 crash) 흔들리는 카메라. 비어 있으면 흔들리지 않는다")]
    [SerializeField] private TaleShake shake;
    [Tooltip("화염이 일어난 줄을 읽는 동안 차오르는 만큼. 1이면 화면을 다 덮는다. 줄을 넘기면 끝까지 찬다")]
    [SerializeField, Range(0f, 1f)] private float flamesWhileReading = 0.45f;   // TODO(임시)
    [Tooltip("화염이 화면을 다 채우는 데 걸리는 시간(초)")]
    [SerializeField, Min(0.01f)] private float flameSeconds = 1.6f;             // TODO(임시)
    [Tooltip("먹이기가 끝난 뒤 검은 화면에서 카메라가 돌아오기를 기다리는 시간(초)")]
    [SerializeField, Min(0f)] private float cameraSeconds = 0.7f;               // TODO(임시)
    [Tooltip("음악이 멎을 때 줄어드는 시간(초)")]
    [SerializeField, Min(0f)] private float hushSeconds = 0.5f;                 // TODO(임시)
    [Tooltip("감사 화면이 나온 뒤 이만큼(초)은 Enter를 듣지 않는다")]
    [SerializeField, Min(0f)] private float thanksSeconds = 1f;                 // TODO(임시)

    [Header("발밑의 자국 (FootShadowsView와 같은 것)")]
    [SerializeField] private Sprite shadowShape;
    [SerializeField] private Color shadowColor = new Color(0.1f, 0.05f, 0.03f, 0.75f);
    [SerializeField, Min(0f)] private float shadowSize = 1.3f;       // TODO(임시)
    [SerializeField, Min(0f)] private float shadowLift = 0.05f;

    [Header("빠르기")]
    [SerializeField, Min(1f)] private float lettersPerSecond = 40f;  // TODO(임시): 마을의 대화와 같다
    [SerializeField, Min(0.1f)] private float walkSpeed = 3.6f;      // TODO(임시): 손님의 걸음과 같다
    [SerializeField, Min(1f)] private float turnSpeed = 600f;        // TODO(임시)
    [Tooltip("문에서 스르르 나타나고 사라지는 시간(초)")]
    [SerializeField, Min(0.01f)] private float appearSeconds = 0.25f;   // TODO(임시)
    [Tooltip("함께 들어올 때 뒷사람이 늦게 나타나는 시간(초)")]
    [SerializeField, Min(0f)] private float followSeconds = 0.6f;    // TODO(임시)
    [Tooltip("화면이 검어지거나 밝아지는 시간(초)")]
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.4f;   // TODO(임시)
    [Tooltip("문 자리에서 가게 쪽으로 이만큼(m) 들어온 곳에서 나타난다. 손님(LunchGuestsView)과 같은 값")]
    [SerializeField, Min(0f)] private float rugInside = 1.8f;
    [Tooltip("나갈 때 줄에서 물러나 옆 사람을 지나가는 만큼(m)")]
    [SerializeField, Min(0f)] private float stepBack = 0.65f;        // TODO(임시)

    private readonly List<TaleActor> actors = new List<TaleActor>();
    private AudioSource voice;
    private GameObject served;
    private float letters;
    private bool skipping;      // Tab을 눌렀다. 만들어 줄 때나 장면의 끝까지 기다리지 않는다
    private int heardFrame;     // 이 프레임의 키는 이미 썼다
    private float flameGoal;
    private const string LoseScene = "gang_lose";   // 강도단을 먹이다 졌을 때의 대사

    public bool IsPlaying { get; private set; }
    public TaleLine Line { get; private set; }   // 지금 나오는 줄. 대화창이 없는 동안에는 null
    public int Letters => Line == null ? 0 : Mathf.Min((int)letters, Line.Text.Length);   // 나온 글자 수
    public float Darkness { get; private set; }  // 화면이 검은 정도(0~1)
    public float LineSeconds { get; private set; }   // 지금 줄이 나온 지 몇 초
    public float Flames { get; private set; }    // 화염이 화면을 채운 정도(0~1)
    public bool IsAsh { get; private set; }      // 재만 남았다. 게임이 끝날 때까지 돌아오지 않는다
    public bool HasAshShop => ashShop != null;
    public bool IsThanking { get; private set; } // 감사 화면
    public TaleCast CastOf(string who) => day.Tales.CastOf(who);

    private bool LineShown => Letters >= Line.Text.Length;

    private void Awake()
    {
        voice = gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
    }

    // 새 가게는 가게가 보이기 전에 장면부터 시작한다
    private void Start()
    {
        if (!CanBegin || day.DueTale == null)
            return;
        Darkness = 1f;
        Begin(day.DueTale);
    }

    private void Update()
    {
        Flames = Mathf.MoveTowards(Flames, flameGoal, Time.deltaTime / flameSeconds);
        for (int i = actors.Count - 1; i >= 0; i--)
        {
            if (actors[i].Tick(walkSpeed, turnSpeed, appearSeconds))
                continue;
            actors[i].Remove();
            actors.RemoveAt(i);
        }
        if (!IsPlaying && Time.timeScale > 0f && CanBegin && day.DueTale != null)
            Begin(day.DueTale);
    }

    // 마을에 있거나, 재료를 썰거나, 창을 열었거나, 막 깨는 중이면 끝난 뒤에 시작한다
    private bool CanBegin => (run.IsPreparing || run.IsEvening) && !run.HandsBusy && !player.Held && !bed.IsUsed && !trip.IsOut && trip.Darkness <= 0f && !pause.HasOpenWindow;

    private void Begin(Tale tale, string from = null)
    {
        IsPlaying = true;
        StartCoroutine(Play(tale, tale.Scenes.SkipWhile(scene => from != null && scene != from).ToList()));
    }

#if UNITY_EDITOR
    // 때가 되지 않았어도 바로 시작한다. from: 이어지는 장면 가운데 여기부터 (시험 메뉴)
    public bool TryBegin(Tale tale, string from = null)
    {
        if (IsPlaying || !CanBegin)
            return false;
        Begin(tale, from);
        return true;
    }
#endif

    private IEnumerator Play(Tale tale, List<string> scenes)
    {
        run.StartTale();
        yield return Fade(1f);
        player.StandAt(witchSpot);
        foreach (string scene in scenes)
        {
            skipping = false;
            foreach (TaleLine line in TaleLine.Of(scene))
            {
                yield return Say(line);
                if (line.Makes)
                    yield return Make();
                if (line.Feasts && bandits != null)
                    yield return Feast();
                if (line.Burns)
                    yield return BurnOut();
            }
        }

        // 나가는 사람이 문을 나설 때까지 본다. 건너뛰었거나 아직 서 있는 사람이 있으면 화면을 덮고 치운다
        while (!skipping && actors.Count > 0 && actors.All(actor => actor.IsLeaving) && !HeardEnter())
        {
            HearSkip();
            yield return null;
        }
        if (actors.Count > 0)
            yield return Fade(1f);
        Clear();
        if (tale.Gift == TaleGift.End)
        {
            yield return Thank();
            yield break;
        }
        if (tale.Gift is TaleGift.Villa or TaleGift.Fair)   // 까만 채로 떠난다
        {
            yield return Fade(1f);
            if (day.TryLeaveFor(tale))
                yield break;
        }
        yield return Fade(0f);
        day.FinishTale(tale);
        IsPlaying = false;
    }

    private IEnumerator Say(TaleLine line)
    {
        if (line.IsAsh && !IsAsh)
        {
            yield return Fade(1f);
            TurnToAsh();
        }
        foreach (string who in line.Here)
            Enter(who)?.Arrive();
        if (!skipping)
            yield return Fade(line.IsDark ? 1f : 0f);
        List<TaleSound> sounds = line.Heard.Select(day.Tales.SoundOf).Where(sound => sound != null && sound.clip != null).ToList();   // 아직 나지 않은 것
        TaleSound knock = sounds.Find(sound => sound.name == TaleLine.KnockTag);
        if (knock != null && !skipping)   // 문이 쾅 열리고 들어온다
            voice.PlayOneShot(knock.clip, knock.volume);
        sounds.Remove(knock);
        bool isFirst = true;
        foreach (string who in line.Enters)
        {
            if (!isFirst)
                yield return Wait(followSeconds);
            isFirst = false;
            Enter(who);
        }
        while (!skipping && actors.Any(actor => actor.IsWalking && !actor.IsLeaving) && !HeardEnter())
        {
            HearSkip();
            yield return null;
        }
        foreach (TaleActor actor in actors.Where(actor => actor.IsWalking && !actor.IsLeaving))
            actor.Arrive();

        TaleActor speaker = actors.Find(actor => actor.Who == line.Who);
        speaker?.Show(line.Mood);
        speaker?.Do(line.Gesture);
        if (line.Hushes && TypingMusic.Active != null)
            TypingMusic.Active.SetPlaying(false, hushSeconds);
        if (line.Burns)
            flameGoal = flamesWhileReading;
        if (line.Crashes && shake != null && !skipping)
            shake.Hit();
        if (!skipping)
        {
            Line = line;
            letters = LineSeconds = 0f;
        }
        while (!skipping)
        {
            letters += Time.deltaTime * lettersPerSecond;
            LineSeconds += Time.deltaTime;
            if (HeardEnter())
            {
                if (LineShown)
                    break;
                letters = line.Text.Length;
            }
            foreach (TaleSound sound in sounds.Where(each => !each.afterText || LineShown).ToList())
            {
                voice.PlayOneShot(sound.clip, sound.volume);
                sounds.Remove(sound);
            }
            HearSkip();
            yield return null;
        }
        Line = null;
        if (line.Eats)
            Destroy(served);   // 다 먹었다
        foreach (string who in line.Leaves)
            Leave(who);
    }

    // 플레이어가 하나를 만들어 줄 때까지 기다린다. 이것은 건너뛰지 않는다. 그동안 마을로 나가지 못한다
    private IEnumerator Make()
    {
        skipping = false;
        yield return Fade(0f);
        trip.enabled = false;
        day.StartTreat();
        while (day.Guiding != null || run.IsTreating)
            yield return null;
        trip.enabled = true;
        skipping = false;   // 만들기 직전에 한 번 더 누른 Tab이 뒤의 이야기까지 넘기지 않게
        heardFrame = Time.frameCount;   // 샌드위치를 내보낸 Enter로 다음 줄까지 넘기지 않게
        GuestSeats.Seat first = seats.TakeoutAt(0);
        served = Instantiate(sandwich, first.dish.position, first.dish.rotation, transform);
    }

    // 화면을 덮고 서 있던 사람을 치운 뒤 강도단을 먹인다. 이길 때까지 다시 하고, 건너뛰지 않는다. 다음 줄은 까만 화면에서 시작하므로, 서 있을 사람은 대본에 here로 적는다
    private IEnumerator Feast()
    {
        yield return Fade(1f);
        Clear();
        trip.enabled = false;
        bandits.Begin(inTale: true);
        yield return Fade(0f);
        while (true)
        {
            while (!bandits.IsWaitingForTale)
                yield return null;
            heardFrame = Time.frameCount;   // 결과를 넘긴 Enter로 다음 줄까지 넘기지 않게
            skipping = false;
            if (bandits.IsWon)
                break;
            foreach (TaleLine line in TaleLine.Of(LoseScene))   // 강도단은 상에 앉은 채로 말한다
                yield return Say(line);
            bandits.Retry();
        }
        yield return Fade(1f);
        bandits.Finish();
        skipping = false;
        yield return Wait(cameraSeconds);
        trip.enabled = true;
    }

    // ---------- 모래의 힘과 끝 ----------

    // 화염이 화면을 다 덮고 검어진다. 그 뒤에 서 있던 사람은 없다
    private IEnumerator BurnOut()
    {
        flameGoal = 1f;
        while (!skipping && Flames < 1f)
        {
            HearSkip();
            yield return null;
        }
        yield return Fade(1f);
        voice.Stop();   // 다 타고 나면 아무 소리도 나지 않는다
        Flames = flameGoal = 0f;
        Clear();
    }

    // 가게를 그리지 않고 재만 남은 가게를 놓는다. 물건을 끄지 않고 그리기만 멈춰서, 가게의 일을 맡은 부품은 그대로 돈다. 씬을 다시 열 때까지 돌아오지 않는다
    private void TurnToAsh()
    {
        IsAsh = true;
        if (!HasAshShop)
            return;
        foreach (Renderer part in shop.GetComponentsInChildren<Renderer>(true))
            if (!part.transform.IsChildOf(transform) && !staysInAsh.Any(part.transform.IsChildOf))
                part.forceRenderingOff = true;
        Instantiate(ashShop, transform);
    }

    // 감사 화면. Enter를 누르면 시작 화면으로 간다. 이야기 중(LunchRun.InTale)에 씬을 떠나므로 아무것도 저장되지 않고, 강도단이 오기 전 저녁의 저장이 그대로 남는다
    private IEnumerator Thank()
    {
        yield return Fade(1f);
        IsThanking = true;
        for (float passed = 0f; passed < thanksSeconds; passed += Time.deltaTime)
            yield return null;
        while (!HeardEnter())
            yield return null;
        pause.GoToTitle();
    }

    private IEnumerator Fade(float to)
    {
        while (Darkness != to)
        {
            Darkness = Mathf.MoveTowards(Darkness, to, Time.deltaTime / fadeSeconds);
            HearSkip();
            yield return null;
        }
    }

    private IEnumerator Wait(float seconds)
    {
        for (float passed = 0f; passed < seconds && !skipping; passed += Time.deltaTime)
        {
            HearSkip();
            yield return null;
        }
    }

    // ---------- 키 ----------

    private bool HeardEnter() => Hears(Keyboard.current) && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame) && Use();

    private void HearSkip()
    {
        if (Hears(Keyboard.current) && Keyboard.current.tabKey.wasPressedThisFrame && !Keyboard.current.altKey.isPressed && Use())   // Alt+Tab은 창을 바꾸는 키다
            skipping = true;
    }

    private bool Hears(Keyboard keyboard) => keyboard != null && Time.timeScale > 0f && Time.frameCount != heardFrame;

    private bool Use()
    {
        heardFrame = Time.frameCount;
        return true;
    }

    // ---------- 사람 ----------

    // 문에서 걸어 들어오기 시작한다. 모형이 없거나 이미 있으면 null
    private TaleActor Enter(string who)
    {
        TaleCast cast = CastOf(who);
        if (cast == null || cast.prefab == null)
        {
            Debug.LogWarning($"[이야기] {who}의 모형이 없어서 들어오지 못했습니다 (TaleRules의 Cast).");
            return null;
        }
        if (actors.Any(actor => actor.Who == who && !actor.IsLeaving))
            return null;
        int place = cast.place > 0 ? Mathf.Min(cast.place, seats.LineLength) - 1 : Enumerable.Range(0, seats.LineLength).Where(number => actors.All(actor => actor.Place != number)).DefaultIfEmpty(seats.LineLength - 1).First();
        GuestSeats.Seat spot = seats.TakeoutAt(place);
        GameObject body = Instantiate(cast.prefab, Doorstep, door.rotation, transform);
        AddShadow(body.transform);
        var actor = new TaleActor(cast, body, place);
        actor.Walk(spot.way.Select(point => point.position).Prepend(aisle.position).Append(spot.sit.position), spot.sit.rotation, false);
        actors.Add(actor);
        return actor;
    }

    // 들어온 길로 나간다. 줄에서 한 걸음 물러나 옆에 선 사람을 지나간다
    private void Leave(string who)
    {
        TaleActor actor = actors.Find(each => each.Who == who && !each.IsLeaving);
        if (actor == null)
            return;
        Transform[] way = seats.TakeoutAt(actor.Place).way;
        Vector3 corner = way[way.Length - 1].position, back = (way[0].position - corner).normalized * stepBack;
        actor.Walk(new[] { actor.Feet + back, corner + back, way[0].position, aisle.position, Doorstep }, door.rotation, true);
    }

    // 그 문의 깔개 바깥 끝. 문은 가게 크기마다 옮겨진다
    private Vector3 Doorstep => door.position + Vector3.forward * rugInside;

    private void AddShadow(Transform body)
    {
        var mark = new GameObject("FootShadow").AddComponent<SpriteRenderer>();
        mark.transform.SetParent(body, false);
        mark.sprite = shadowShape;
        mark.color = shadowColor;
        mark.transform.localPosition = Vector3.up * shadowLift;
        mark.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);   // 바닥에 눕힌다
        mark.transform.localScale = new Vector3(shadowSize, shadowSize, 1f) / body.localScale.x;
    }

    private void Clear()
    {
        foreach (TaleActor actor in actors)
            actor.Remove();
        actors.Clear();
        Destroy(served);
    }
}
