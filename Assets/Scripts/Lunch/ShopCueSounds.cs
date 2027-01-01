using System;
using UnityEngine;
using Random = UnityEngine.Random;

// 가게와 마을의 짧은 알림 소리: 재료 담기와 사기, 돈이나 덩어리가 모자람, 샌드위치 집기, 새 단계, 치우기, 시급, 아침, 왼쪽 판, 이웃의 말,
// 가게 열기와 마감, 팁 항아리, 급해진 손님, 여닫는 창.
// 거의 이미 있던 소리를 높낮이만 바꿔 쓴다. 고른 것은 사용자(Docs/Sound/가게/듣기_다시쓰기.html, 듣기_새소리.html, 듣기_빈곳.html). 듣게만 하고 아무것도 바꾸지 않는다.
// 돈, 영수증, 문 종, 웅성거림은 LunchSounds가 맡는다.
public class ShopCueSounds : MonoBehaviour
{
    // 소리 하나와 그 높낮이, 크기. 높낮이가 서로 달라서 내는 곳(AudioSource)을 따로 가진다
    [Serializable]
    public class Cue
    {
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
        [Range(0.5f, 2f)] public float pitch = 1f;

        private AudioSource[] sources;
        private int next;

        internal void Prepare(GameObject owner, int overlaps)
        {
            sources = new AudioSource[overlaps];
            for (int i = 0; i < overlaps; i++)
            {
                sources[i] = owner.AddComponent<AudioSource>();
                sources[i].playOnAwake = false;
            }
        }

        internal void Play(float delay = 0f, float rate = 1f)
        {
            AudioSource source = sources[next];
            next = (next + 1) % sources.Length;
            source.clip = clip;
            source.volume = volume;
            source.pitch = pitch * rate;
            source.PlayDelayed(delay);
        }
    }

    // 이웃마다 목소리의 높낮이
    [Serializable]
    public class Voice
    {
        [Tooltip("VillagerData의 id")]
        public string id = "";
        [Range(0.5f, 2f)] public float pitch = 1f;
    }

    [SerializeField] private ShopDay day;
    [SerializeField] private CuttingBoard board;
    [SerializeField] private IngredientMarket market;
    [SerializeField] private Waiter waiter;
    [SerializeField] private ShopChores chores;
    [SerializeField] private ShopBed bed;
    [SerializeField] private ReputationView reputation;
    [SerializeField] private VillageTalk talk;
    [SerializeField] private VillageTrip trip;
    [SerializeField] private LunchRun run;
    [SerializeField] private ShopDoorButton doorButton;
    [SerializeField] private TipJarView jar;
    [SerializeField] private HiringBoard hiringBoard;
    [SerializeField] private ShopSkillBook skillBook;
    [SerializeField] private ItemShop[] itemShops = Array.Empty<ItemShop>();

    [Header("재료 상점과 도마")]
    [SerializeField] private Cue pick = new Cue();      // 장바구니에 담고 뺀다
    [SerializeField] private Cue bought = new Cue();
    [SerializeField] private Cue refused = new Cue();   // 돈이 모자라거나 썰 덩어리가 없다
    [SerializeField] private Cue panelOpen = new Cue();
    [SerializeField] private Cue panelClose = new Cue();

    [Header("가게")]
    [SerializeField] private Cue grab = new Cue();
    [Tooltip("여러 개를 한 번에 집으면 이만큼(초) 사이를 두고 개수만큼 난다")]
    [SerializeField, Min(0f)] private float grabGap = 0.09f;       // TODO(임시)
    [SerializeField] private Cue newStep = new Cue();   // 평판의 새 단계가 열렸다는 쪽지
    [SerializeField] private Cue cleaned = new Cue();   // 내가 치웠을 때만. 직원이 치울 때는 조용하다
    [SerializeField] private Cue wage = new Cue();
    [SerializeField] private Cue morning = new Cue();
    [SerializeField] private Cue lieDown = new Cue();
    [Tooltip("눕기 시작하고 몸이 침대에 닿을 때까지(초)")]
    [SerializeField, Min(0f)] private float lieDelay = 0.3f;       // TODO(임시)
    [SerializeField] private Cue door = new Cue();      // 가게와 마을을 드나든다
    [SerializeField] private Cue openShop = new Cue();
    [SerializeField] private Cue closeShop = new Cue();
    [SerializeField] private Cue jarCoin = new Cue();
    [Tooltip("돈 받는 소리가 난 뒤 항아리에 떨어질 때까지(초)")]
    [SerializeField, Min(0f)] private float jarDelay = 0.12f;      // 사용자가 들은 페이지와 같다
    [SerializeField] private Cue urgent = new Cue();    // 내가 맡은 손님의 얼굴이 빨개지는 순간. 이미 빨간 손님을 맡을 때는 조용하다

    [Header("이웃의 말: 글자가 나오는 동안 옹알거린다")]
    [SerializeField] private Cue[] letters = Array.Empty<Cue>();
    [SerializeField] private Voice[] voices = Array.Empty<Voice>();
    [Tooltip("이 글자 수마다 한 번")]
    [SerializeField, Min(1)] private int lettersEach = 2;          // TODO(임시)
    [SerializeField, Range(0f, 0.5f)] private float shake = 0.06f; // TODO(임시)

    private int heardCarried, heardLetters;
    private int wageFrame = -1;
    private bool heardPanel, heardWindow;
    private LunchGuest calmMine;   // 내가 맡은, 아직 급하지 않은 손님

    private void Awake()
    {
        foreach (Cue cue in new[] { bought, refused, panelOpen, panelClose, newStep, cleaned, wage, morning, lieDown, door, openShop, closeShop, jarCoin, urgent })
            cue.Prepare(gameObject, 1);
        pick.Prepare(gameObject, 2);
        grab.Prepare(gameObject, 3);
        foreach (Cue cue in letters)
            cue.Prepare(gameObject, 1);
    }

    private void Start()
    {
        foreach (IngredientMarket shop in market.Group)
        {
            shop.Accepted += OnPicked;
            shop.Removed += OnPicked;
            shop.Bought += OnBought;
            shop.Refused += OnRefused;
        }
        foreach (StockDesk desk in board.Group)
            desk.Refused += OnRefused;
        chores.Cleaned += OnCleaned;
        bed.Woke += OnWoke;
        bed.LaidDown += OnLie;
        trip.Left += OnDoor;
        reputation.StepTold += OnStep;
        day.WagePaid += OnWage;
        doorButton.Pressed += OnDoorButton;
        jar.Tipped += OnTipped;
    }

    private void OnDestroy()
    {
        if (market != null)
            foreach (IngredientMarket shop in market.Group)
            {
                shop.Accepted -= OnPicked;
                shop.Removed -= OnPicked;
                shop.Bought -= OnBought;
                shop.Refused -= OnRefused;
            }
        if (board != null)
            foreach (StockDesk desk in board.Group)
                desk.Refused -= OnRefused;
        if (chores != null)
            chores.Cleaned -= OnCleaned;
        if (bed != null)
        {
            bed.Woke -= OnWoke;
            bed.LaidDown -= OnLie;
        }
        if (trip != null)
            trip.Left -= OnDoor;
        if (reputation != null)
            reputation.StepTold -= OnStep;
        if (day != null)
            day.WagePaid -= OnWage;
        if (doorButton != null)
            doorButton.Pressed -= OnDoorButton;
        if (jar != null)
            jar.Tipped -= OnTipped;
    }

    private void Update()
    {
        HearPanel();
        HearWindow();
        HearUrgent();
        HearGrab();
        HearTalk();
    }

    private void HearPanel()
    {
        StockDesk here = board.Here != null ? board.Here : market.Here;
        bool isOut = here != null && here.IsOpen;
        if (isOut == heardPanel)
            return;
        heardPanel = isOut;
        (isOut ? panelOpen : panelClose).Play();
    }

    // 채용창, 물건 상점, 스킬 수첩. 왼쪽 판과 같은 소리를 쓴다
    private void HearWindow()
    {
        bool isOpen = hiringBoard.IsOpen || skillBook.IsOpen || Array.Exists(itemShops, shop => shop.IsOpen);
        if (isOpen == heardWindow)
            return;
        heardWindow = isOpen;
        (isOpen ? panelOpen : panelClose).Play();
    }

    private void HearUrgent()
    {
        LunchGuest mine = run.Guests.Mine;
        bool isUrgent = mine != null && mine.Patience < run.UrgentPatience;
        if (isUrgent && mine == calmMine)
            urgent.Play();
        calmMine = isUrgent ? null : mine;
    }

    private void HearGrab()
    {
        int now = waiter.Carried.Count;
        for (int i = 0; i < now - heardCarried; i++)
            grab.Play(grabGap * i);
        heardCarried = now;
    }

    private void HearTalk()
    {
        int now = talk.Now != null ? talk.Now.Letters / lettersEach : 0;
        if (now > heardLetters && letters.Length > 0)
            letters[Random.Range(0, letters.Length)].Play(0f, PitchOf(talk.Now.Villager.Data.id) * Random.Range(1f - shake, 1f + shake));
        heardLetters = now;   // 다음 줄이면 0으로 돌아간다
    }

    private float PitchOf(string id) => Array.Find(voices, voice => voice.id == id)?.pitch ?? 1f;

    private void OnPicked(IngredientData item) => pick.Play();
    private void OnBought(IngredientData[] items) => bought.Play();
    private void OnRefused(IngredientData item, string reason) => refused.Play();
    private void OnCleaned() => cleaned.Play();
    private void OnWoke() => morning.Play();
    private void OnLie() => lieDown.Play(lieDelay);
    private void OnDoor() => door.Play();
    private void OnStep() => newStep.Play();
    private void OnDoorButton(bool opening) => (opening ? openShop : closeShop).Play();
    private void OnTipped() => jarCoin.Play(jarDelay);

    // 여러 직원의 시급이 한꺼번에 나가도 한 번만 낸다
    private void OnWage(ShopWorker worker, int amount)
    {
        if (wageFrame == Time.frameCount)
            return;
        wageFrame = Time.frameCount;
        wage.Play();
    }
}
