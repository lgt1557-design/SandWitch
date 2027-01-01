using System.Linq;
using UnityEngine;

// 가게의 소리: 돈을 받음, 샌드위치를 내려놓음, 조리대 판, 영수증, 물건 사기와 고용, 스킬 올리기, 손님이 들어올 때의 문 종, 앉은 손님들의 웅성거림. 읽고 들려주기만 한다. (듣고 고른 후보 Docs/Sound/가게/듣기_가게.html)
public class LunchSounds : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private ItemShop[] itemShops = new ItemShop[0];
    [SerializeField] private HiringBoard hiringBoard;
    [SerializeField] private ReceiptView receipt;
    [SerializeField] private ShopSkillBook skillBook;

    [Header("돈을 받음: 팁이 클수록 동전이 겹친다 (최대 3번, 사용자가 정함 2026-12-29)")]
    [SerializeField] private AudioClip coin;
    [SerializeField, Range(0f, 1f)] private float coinVolume = 0.75f;           // TODO(임시)
    [Tooltip("받은 값에 대한 팁의 비율이 이만큼을 넘을 때마다 한 번씩 더 겹친다")]
    [SerializeField] private float[] moreCoinsFrom = { 0.15f, 0.35f };          // TODO(임시)
    [SerializeField, Min(0.01f)] private float coinGap = 0.07f;                 // TODO(임시)
    [Tooltip("겹칠 때마다 이만큼씩 높아진다")]
    [SerializeField, Range(0f, 0.5f)] private float coinRise = 0.035f;          // TODO(임시)

    [Header("손님 앞에 샌드위치를 내려놓음: 동전 소리와 함께 난다")]
    [SerializeField] private AudioClip putDown;
    [SerializeField, Range(0f, 1f)] private float putDownVolume = 0.8f;        // TODO(임시)

    [Header("조리대의 왼쪽 판이 나오고 들어감")]
    [SerializeField] private AudioClip panelOpen;
    [SerializeField] private AudioClip panelClose;
    [SerializeField, Range(0f, 1f)] private float panelVolume = 0.7f;          // TODO(임시)

    [Header("영수증")]
    [SerializeField] private AudioClip receiptLine;
    [SerializeField] private AudioClip register;
    [Tooltip("금전등록기 소리에서 '철컥'이 지나고 종이 울릴 때까지(초). 돈이 다 차오르는 순간에 종을 맞춘다")]
    [SerializeField, Min(0f)] private float registerLead = 0.25f;
    [SerializeField, Range(0f, 1f)] private float receiptVolume = 1f;           // TODO(임시)

    [Header("물건 사기")]
    [SerializeField] private AudioClip bought;
    [SerializeField] private AudioClip refused;
    [SerializeField, Range(0f, 1f)] private float shopVolume = 1f;              // TODO(임시)
    [Tooltip("수첩에서 스킬을 올림")]
    [SerializeField] private AudioClip skillUp;                                 // 사용자가 정함(2027-01-01)

    [Header("문 종")]
    [SerializeField] private AudioClip doorBell;
    [SerializeField, Range(0f, 1f)] private float bellVolume = 1f;              // TODO(임시)
    [Tooltip("이 시간에 한 번까지만 울린다(초)")]
    [SerializeField, Min(0f)] private float bellGap = 3f;                       // 사용자가 정함(2026-12-29)

    [Header("새 재료의 뚜껑이 덜컹거리고 튀어 오름 (숲과 같은 소리)")]
    [SerializeField] private CounterLidOpener lids;
    [SerializeField] private AudioClip lidRattle;
    [SerializeField] private AudioClip lidPop;
    [SerializeField, Range(0f, 1f)] private float lidVolume = 1f;               // TODO(임시)

    [Header("웅성웅성: 앉은 손님이 많을수록 커진다. 비어 있으면 나지 않는다")]
    [Tooltip("이어 붙여도 티가 안 나는 소리 (짧은 조각을 겹쳐 이은 32초, Docs/Sound/가게/원본/새소리/cut2.py)")]
    [SerializeField] private AudioClip murmur;
    [Tooltip("가게가 가득 찼을 때의 크기")]
    [SerializeField, Range(0f, 1f)] private float murmurVolume = 0.35f;         // TODO(임시)
    [Tooltip("앉은 손님이 이만큼이면 가장 크다. 혼자 앉아 있으면 조용하다")]
    [SerializeField, Min(2)] private int murmurFullAt = 8;                      // TODO(임시)
    [Tooltip("크기가 끝에서 끝까지 바뀌는 시간(초)")]
    [SerializeField, Min(0.01f)] private float murmurFadeSeconds = 2f;          // TODO(임시)
    [Tooltip("마을에 나가 있으면 들리지 않게 한다")]
    [SerializeField] private VillageTrip trip;

    private AudioSource source;
    private AudioSource registerSource;
    private AudioSource panelSource;     // 판이 금방 다시 들어가면 나오던 소리를 끊는다
    private AudioSource murmurSource;
    private float murmurLevel;           // 지금 나는 웅성거림(0~1)
    private AudioSource[] coinSources;   // 높이가 서로 달라서 하나씩 따로 낸다
    private LunchLedger ledger;          // 날마다 새것이다
    private int heardTips;
    private int heardGuests;
    private bool heardPanel;
    private float bellAt = float.NegativeInfinity;

    private void Awake()
    {
        source = NewSource();
        registerSource = NewSource();
        panelSource = NewSource();
        murmurSource = NewSource();
        murmurSource.loop = true;
        coinSources = new AudioSource[moreCoinsFrom.Length + 1];
        for (int i = 0; i < coinSources.Length; i++)
            coinSources[i] = NewSource();
    }

    private void Start()
    {
        run.Paid += OnPaid;
        lids.Rattled += OnLidRattle;
        lids.Popped += OnLidPop;
        receipt.LinePrinted += OnLine;
        receipt.CountStarted += OnCount;
        hiringBoard.Hired += OnBought;
        hiringBoard.Refused += OnRefused;
        if (skillBook != null)
        {
            skillBook.Raised += OnRaised;
            skillBook.Refused += OnRefused;
        }
        foreach (ItemShop shop in itemShops)
        {
            shop.Bought += OnBought;
            shop.Refused += OnRefused;
        }
    }

    private void OnDestroy()
    {
        if (run != null)
            run.Paid -= OnPaid;
        if (lids != null)
        {
            lids.Rattled -= OnLidRattle;
            lids.Popped -= OnLidPop;
        }
        if (receipt != null)
        {
            receipt.LinePrinted -= OnLine;
            receipt.CountStarted -= OnCount;
        }
        if (hiringBoard != null)
        {
            hiringBoard.Hired -= OnBought;
            hiringBoard.Refused -= OnRefused;
        }
        if (skillBook != null)
        {
            skillBook.Raised -= OnRaised;
            skillBook.Refused -= OnRefused;
        }
        foreach (ItemShop shop in itemShops)
        {
            if (shop == null)
                continue;
            shop.Bought -= OnBought;
            shop.Refused -= OnRefused;
        }
    }

    private void Update()
    {
        HearPanel();
        HearDoor();
        HearMurmur();
    }

    private void OnLidRattle() => source.PlayOneShot(lidRattle, lidVolume);
    private void OnLidPop() => source.PlayOneShot(lidPop, lidVolume);

    // 판이 나와 있는 때는 CounterPanel과 같다
    private void HearPanel()
    {
        bool isOut = run.IsWorking && run.AtCounter;
        if (isOut == heardPanel)
            return;
        heardPanel = isOut;
        panelSource.clip = isOut ? panelOpen : panelClose;
        panelSource.volume = panelVolume;
        panelSource.Play();
    }

    private void HearDoor()
    {
        int came = run.Guests.CameCount;   // 새 날에는 0으로 돌아간다
        bool isNew = came > heardGuests;
        heardGuests = came;
        if (!isNew || Time.time < bellAt + bellGap)
            return;
        bellAt = Time.time;
        source.PlayOneShot(doorBell, bellVolume);
    }

    private void HearMurmur()
    {
        if (murmur == null)
            return;
        int seated = trip != null && trip.IsOut ? 0 : run.Guests.Here.Count(guest => guest.HasArrived && !guest.IsTakeout);
        murmurLevel = Mathf.MoveTowards(murmurLevel, Mathf.InverseLerp(1f, murmurFullAt, seated), Time.deltaTime / murmurFadeSeconds);
        murmurSource.volume = murmurLevel * murmurVolume;
        if (murmurLevel > 0f == murmurSource.isPlaying)
            return;
        murmurSource.clip = murmur;
        if (murmurLevel > 0f)
            murmurSource.Play();
        else
            murmurSource.Stop();
    }

    // paid: 팁까지 받은 돈. 장부에는 이미 적혀 있다.
    private void OnPaid(LunchGuest guest, int paid)
    {
        source.PlayOneShot(putDown, putDownVolume);   // 돈은 샌드위치를 내려놓을 때 받는다
        if (ledger != run.Ledger)
        {
            ledger = run.Ledger;
            heardTips = 0;
        }
        int tip = ledger.Tips - heardTips;
        heardTips = ledger.Tips;
        if (paid <= 0)
            return;
        float rate = (float)tip / (paid - tip);   // 팁은 받은 값에 붙으므로 받은 값은 0이 아니다
        for (int i = 0; i < coinSources.Length; i++)
        {
            if (i > 0 && rate < moreCoinsFrom[i - 1])
                break;
            coinSources[i].clip = coin;
            coinSources[i].volume = coinVolume;
            coinSources[i].pitch = 1f + coinRise * i;
            coinSources[i].PlayDelayed(coinGap * i);
        }
    }

    private void OnLine() => source.PlayOneShot(receiptLine, receiptVolume);

    private void OnCount(float seconds)
    {
        registerSource.clip = register;
        registerSource.volume = receiptVolume;
        registerSource.PlayDelayed(Mathf.Max(0f, seconds - registerLead));
    }

    private void OnBought() => source.PlayOneShot(bought, shopVolume);
    private void OnRaised() => source.PlayOneShot(skillUp, shopVolume);
    private void OnRefused() => source.PlayOneShot(refused, shopVolume);

    private AudioSource NewSource()
    {
        var added = gameObject.AddComponent<AudioSource>();
        added.playOnAwake = false;
        return added;
    }
}
