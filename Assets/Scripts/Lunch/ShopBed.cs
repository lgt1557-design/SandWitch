using UnityEngine;
using UnityEngine.InputSystem;

// 잠자리: 다가가서 E를 누르면 침대에 눕고 다음 날 아침이 된다. 오늘 문을 열지 않았어도 잘 수 있다. 영업 중에는 못 잔다. (Docs/가게_초안.md 8장)
// 아침에는 침대에 누운 채 깨어(VillageTrip이 알려 준다) 옆으로 일어선다. 눕고 일어나는 것은 모형만 옮긴다. 안내는 StockDeskView가 보여 준다.
public class ShopBed : MonoBehaviour
{
    private enum Rest { Up, LyingDown, Asleep, GettingUp }

    [SerializeField] private LunchRun run;
    [SerializeField] private PlayerMover player;
    [SerializeField] private ShopDay day;
    [Tooltip("이만큼 다가오면 잘 수 있다(m)")]
    [SerializeField, Min(0.1f)] private float radius = 1.5f;       // TODO(임시)

    [Header("눕고 일어나기")]
    [Tooltip("주인공의 모형 (Player 아래의 Hero)")]
    [SerializeField] private Transform hero;
    [Tooltip("이 물체에서 누웠을 때의 발까지. 머리는 파란 축 쪽이다")]
    [SerializeField] private Vector3 lieAt = new Vector3(0.75f, 0.37f, -0.4f);   // TODO(임시)
    [Tooltip("침대에 폴짝 뛰어오르고 내려오는 높이(m)")]
    [SerializeField, Min(0f)] private float hop = 0.5f;            // TODO(임시)
    [SerializeField, Min(0.01f)] private float lieSeconds = 0.5f;  // TODO(임시)
    [Tooltip("누운 뒤 어두워지는 시간(초). 영수증을 볼 것이 있으면 어두워지지 않는다")]
    [SerializeField, Min(0.01f)] private float dozeSeconds = 0.5f; // TODO(임시)
    [Tooltip("아침에 깨어 일어나기까지 누워 있는 시간(초)")]
    [SerializeField, Min(0f)] private float wakeSeconds = 0.6f;    // TODO(임시)
    [SerializeField, Min(0.01f)] private float riseSeconds = 0.4f; // TODO(임시)

    private Rest rest;
    private float since;    // 지금 상태가 된 때
    private bool posed;     // 모형을 옮겨 두었다

    public bool IsHere { get; private set; }   // 주인공이 가까이 있고 지금 잘 수 있다
    public bool IsUsed => rest != Rest.Up;     // 눕는 때부터 다 일어설 때까지. 걷지 못한다
    public float Shade => rest == Rest.LyingDown && !day.HasReceipt ? Mathf.Clamp01((Time.time - since - lieSeconds) / dozeSeconds) : 0f;   // 잠들며 어두워진 정도(0~1)
    public bool IsDozing => rest == Rest.Asleep || rest == Rest.LyingDown && Time.time >= since + lieSeconds || rest == Rest.GettingUp && Time.time < since;   // 다 누워서 아침에 일어서기 전까지
    public Transform Sleeper => hero;   // 누운 모형. 머리는 위쪽(초록 축)이다
    public string Hint => run.IsPreparing ? "shop.sleep.skip" : "shop.sleep";   // 안내 글의 번역표 이름

    public event System.Action LaidDown;   // 침대에 눕기 시작했다
    public event System.Action Woke;   // 새 날에 침대에서 깼다

    private bool CanSleep => run.IsPreparing || run.IsEvening;

    private void Update()
    {
        if (Time.timeScale == 0f)   // 일시정지. 보여 주던 안내는 그대로 두고 키만 듣지 않는다
            return;
        IsHere = CanSleep && !IsUsed && !run.HandsBusy && !player.Held && player.DistanceTo(transform.position) <= radius;
        if (IsHere && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            IsHere = false;
            Turn(Rest.LyingDown);
            LaidDown?.Invoke();
        }
        else if (rest == Rest.LyingDown && Time.time >= since + lieSeconds + (day.HasReceipt ? 0f : dozeSeconds))
            FallAsleep();
        else if (rest == Rest.GettingUp && Time.time >= since + riseSeconds)
            Turn(Rest.Up);
    }

    private void FallAsleep()
    {
        if (run.IsOpen || day.Guiding != null)   // 눕는 사이에 문을 열었다. 새 주문의 안내를 읽는 중이면 곧 열린다
        {
            Turn(Rest.GettingUp);
            return;
        }
        Turn(Rest.Asleep);
        if (CanSleep)   // 아니면 새벽 3시가 되어 이미 정산을 보고 있다
            day.Sleep();
    }

    // 새 날이다. 어디에서 잠들었든 침대에 누운 채 깬다. 화면은 검다
    public void WakeUp()
    {
        Turn(Rest.GettingUp);
        since += wakeSeconds;
        Woke?.Invoke();
    }

    private void Turn(Rest next)
    {
        rest = next;
        since = Time.time;
        player.Held = IsUsed;
    }

    // 동작 재생기는 모형의 뼈만 움직이므로 모형을 통째로 눕힌다
    private void LateUpdate()
    {
        if (!IsUsed && !posed)
            return;
        float part = rest == Rest.LyingDown ? (Time.time - since) / lieSeconds : rest == Rest.GettingUp ? 1f - (Time.time - since) / riseSeconds : IsUsed ? 1f : 0f;
        posed = part > 0f;
        if (!posed)
        {
            hero.localPosition = Vector3.zero;
            hero.localRotation = Quaternion.identity;
            return;
        }
        float lying = Mathf.SmoothStep(0f, 1f, part);
        Vector3 at = Vector3.Lerp(player.transform.position, transform.TransformPoint(lieAt), lying) + Vector3.up * (4f * hop * lying * (1f - lying));
        hero.SetPositionAndRotation(at, Quaternion.Slerp(player.transform.rotation, Quaternion.LookRotation(transform.up, transform.forward), lying));
    }
}
