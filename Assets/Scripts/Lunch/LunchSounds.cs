using System.Collections.Generic;
using UnityEngine;

// 가게의 소리: 돈을 받음, 영수증, 상점, 손님이 들어올 때의 문 종. 읽고 들려주기만 한다. (듣고 고른 후보 Docs/Sound/가게/듣기_가게.html)
public class LunchSounds : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private ShopDay day;
    [SerializeField] private ReceiptView receipt;

    [Header("돈을 받음: 팁이 클수록 동전이 겹친다 (최대 3번, 사용자가 정함 2026-12-29)")]
    [SerializeField] private AudioClip coin;
    [SerializeField, Range(0f, 1f)] private float coinVolume = 0.75f;           // TODO(임시)
    [Tooltip("받은 값에 대한 팁의 비율이 이만큼을 넘을 때마다 한 번씩 더 겹친다")]
    [SerializeField] private float[] moreCoinsFrom = { 0.15f, 0.35f };          // TODO(임시)
    [SerializeField, Min(0.01f)] private float coinGap = 0.07f;                 // TODO(임시)
    [Tooltip("겹칠 때마다 이만큼씩 높아진다")]
    [SerializeField, Range(0f, 0.5f)] private float coinRise = 0.035f;          // TODO(임시)

    [Header("영수증")]
    [SerializeField] private AudioClip receiptLine;
    [SerializeField] private AudioClip register;
    [Tooltip("금전등록기 소리에서 '철컥'이 지나고 종이 울릴 때까지(초). 돈이 다 차오르는 순간에 종을 맞춘다")]
    [SerializeField, Min(0f)] private float registerLead = 0.25f;
    [SerializeField, Range(0f, 1f)] private float receiptVolume = 1f;           // TODO(임시)

    [Header("상점")]
    [SerializeField] private AudioClip bought;
    [SerializeField] private AudioClip refused;
    [SerializeField, Range(0f, 1f)] private float shopVolume = 1f;              // TODO(임시)

    [Header("문 종")]
    [SerializeField] private AudioClip doorBell;
    [SerializeField, Range(0f, 1f)] private float bellVolume = 1f;              // TODO(임시)
    [Tooltip("이 시간에 한 번까지만 울린다(초)")]
    [SerializeField, Min(0f)] private float bellGap = 3f;                       // 사용자가 정함(2026-12-29)

    private AudioSource source;
    private AudioSource registerSource;
    private AudioSource[] coinSources;   // 높이가 서로 달라서 하나씩 따로 낸다
    private LunchLedger ledger;          // 날마다 새것이다
    private int heardTips;
    private LunchGuest newest;
    private float bellAt = float.NegativeInfinity;

    private void Awake()
    {
        source = NewSource();
        registerSource = NewSource();
        coinSources = new AudioSource[moreCoinsFrom.Length + 1];
        for (int i = 0; i < coinSources.Length; i++)
            coinSources[i] = NewSource();
    }

    private void Start()
    {
        run.Paid += OnPaid;
        receipt.LinePrinted += OnLine;
        receipt.CountStarted += OnCount;
        day.Bought += OnBought;
        day.BuyRefused += OnRefused;
    }

    private void OnDestroy()
    {
        if (run != null)
            run.Paid -= OnPaid;
        if (receipt != null)
        {
            receipt.LinePrinted -= OnLine;
            receipt.CountStarted -= OnCount;
        }
        if (day != null)
        {
            day.Bought -= OnBought;
            day.BuyRefused -= OnRefused;
        }
    }

    // 줄의 맨 끝은 새 손님이 와야만 바뀐다
    private void Update()
    {
        IReadOnlyList<LunchGuest> waiting = run.Guests.Waiting;
        if (waiting.Count == 0 || waiting[waiting.Count - 1] == newest)
            return;
        newest = waiting[waiting.Count - 1];
        if (Time.time < bellAt + bellGap)
            return;
        bellAt = Time.time;
        source.PlayOneShot(doorBell, bellVolume);
    }

    // paid: 팁까지 받은 돈. 장부에는 이미 적혀 있다.
    private void OnPaid(LunchGuest guest, int paid)
    {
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

    private void OnBought(ShopItem item) => source.PlayOneShot(bought, shopVolume);
    private void OnRefused(ShopItem item) => source.PlayOneShot(refused, shopVolume);

    private AudioSource NewSource()
    {
        var added = gameObject.AddComponent<AudioSource>();
        added.playOnAwake = false;
        return added;
    }
}
