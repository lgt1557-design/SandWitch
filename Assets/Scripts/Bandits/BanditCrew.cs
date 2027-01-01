using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 한 줄 상에 앉은 강도단의 몸: 대장과 앉은 부하, 뒤에 선 부하. 먹으면 먹는 얼굴, 배부르면 웃는 얼굴이 되고, 배부른 부하는 일어나 뒤의 부하와 자리를 바꾼다.
// 상과 방은 BanditRoom이 놓는다.
// 보여 주기만 한다. 규칙은 이미 바뀌어 있으므로(BanditFeast), 걷는 동안에도 샌드위치를 만들고 먹일 수 있다.
public class BanditCrew : MonoBehaviour
{
    [SerializeField] private BanditRun run;
    [Tooltip("왼쪽부터 대장과 부하의 자리. 이 자리의 앞쪽을 본다")]
    [SerializeField] private Transform[] seats = Array.Empty<Transform>();
    [Tooltip("뒤에 서는 자리. 왼쪽부터")]
    [SerializeField] private Transform[] back = Array.Empty<Transform>();
    [SerializeField] private TaleCast boss = new TaleCast();
    [Tooltip("상 앞에서 대장의 크기. 부하보다 머리가 작은 모형이라, 시안처럼 커 보이게 키운다")]
    [SerializeField, Min(0.1f)] private float bossScale = 1.3f;      // TODO(임시)
    [Tooltip("키운 대장이 의자에서 뜨지 않게 내리는 만큼(m)")]
    [SerializeField, Min(0f)] private float bossSink = 0.22f;        // TODO(임시)
    [Tooltip("부하의 모형. 모자라면 처음부터 다시 쓴다")]
    [SerializeField] private TaleCast[] minions = Array.Empty<TaleCast>();

    [Header("빠르기")]
    [Tooltip("배불러진 뒤 웃으며 앉아 있다가 일어날 때까지(초)")]
    [SerializeField, Min(0f)] private float restSeconds = 0.7f;      // TODO(임시): 시안의 값
    [SerializeField, Min(0.1f)] private float walkSpeed = 2.4f;      // TODO(임시)
    [SerializeField, Min(1f)] private float turnSpeed = 600f;        // TODO(임시)
    [Tooltip("먹는 얼굴을 하는 시간(초)")]
    [SerializeField, Min(0f)] private float eatSeconds = 0.7f;       // TODO(임시)
    [Tooltip("자리를 바꿀 때 서로 비켜 가는 만큼(m)")]
    [SerializeField, Min(0f)] private float aside = 0.5f;            // TODO(임시)
    [Tooltip("의자 뒤로 이만큼(m) 떨어진 곳에서 앉고 일어선다")]
    [SerializeField, Min(0f)] private float behindSeat = 0.8f;       // TODO(임시)

    private const float AppearSeconds = 0.25f;

    private TaleActor bossBody;
    private TaleActor[] bodies = Array.Empty<TaleActor>();   // 부하의 번호마다
    private float bossAteUntil;
    private float[] ateUntil = Array.Empty<float>();
    private readonly List<(float at, BanditFeast.Swap swap)> waiting = new List<(float, BanditFeast.Swap)>();   // 아직 일어나지 않은 교대
    private readonly List<BanditFeast.Swap> rising = new List<BanditFeast.Swap>();   // 앉았던 부하가 일어서는 중인 교대. 다 일어서면 다음 부하가 온다
    private BanditFeast feast;

    public Transform SeatAt(int seat) => seats[seat];   // 게이지와 화살표가 이 자리에 붙는다 (BanditView)

    private void Awake() => run.Started += Sit;

    private void OnDestroy()
    {
        if (run != null)
            run.Started -= Sit;
    }

    // 새 판: 모두 처음 자리에 앉히거나 세운다
    private void Sit()
    {
        Clear();
        feast = run.Feast;
        bossBody = Make(boss, seats[BanditFeast.Boss], 0, bossScale);
        bossBody.SitAt(seats[BanditFeast.Boss], bossSink);
        bodies = Enumerable.Range(0, run.Rules.Numbers.Minions)
                           .Select(number => Make(minions[number % minions.Length], number < run.Rules.Numbers.Seats ? seats[number + 1] : back[number - run.Rules.Numbers.Seats], number / minions.Length))
                           .ToArray();
        for (int i = 0; i < run.Rules.Numbers.Seats; i++)
            bodies[i].SitAt(seats[i + 1]);
        ateUntil = new float[bodies.Length];
        bossAteUntil = 0f;
        feast.Fed += Eat;
        feast.Swapped += Wait;
    }

    private TaleActor Make(TaleCast cast, Transform spot, int clothes, float scale = 1f)
    {
        GameObject body = Instantiate(cast.prefab, spot.position, spot.rotation, transform);
        body.transform.localScale *= scale;
        GuestFigure figure = body.GetComponentInChildren<GuestFigure>();
        if (figure != null)
            figure.Wear(clothes);
        var actor = new TaleActor(cast, body, 0);
        actor.Arrive();
        return actor;
    }

    private void Eat(int seat)
    {
        if (seat == BanditFeast.Boss)
            bossAteUntil = Time.time + eatSeconds;
        else
            ateUntil[feast.MinionAt(seat)] = Time.time + eatSeconds;
    }

    private void Wait(BanditFeast.Swap swap) => waiting.Add((Time.time + restSeconds, swap));

    private void Update()
    {
        if (feast == null)
            return;
        if (!run.IsPlaying)
        {
            Clear();
            return;
        }
        while (waiting.Count > 0 && Time.time >= waiting[0].at)
        {
            Rise(waiting[0].swap);
            waiting.RemoveAt(0);
        }
        for (int i = rising.Count - 1; i >= 0; i--)
        {
            if (bodies[rising[i].Out].IsOnSeat)
                continue;
            Come(rising[i]);
            rising.RemoveAt(i);
        }
        bossBody.Show(Time.time < bossAteUntil ? GuestFigure.Mood.Eat : feast.Result == FeastResult.Won ? GuestFigure.Mood.Happy : feast.BossInDanger ? GuestFigure.Mood.Angry : GuestFigure.Mood.Normal);
        bossBody.Eat(Time.time < bossAteUntil);
        bossBody.Tick(walkSpeed, turnSpeed, AppearSeconds);
        for (int i = 0; i < bodies.Length; i++)
        {
            bodies[i].Show(Time.time < ateUntil[i] ? GuestFigure.Mood.Eat : feast.IsFull(i) ? GuestFigure.Mood.Happy : GuestFigure.Mood.Normal);
            bodies[i].Eat(Time.time < ateUntil[i]);
            bodies[i].Tick(walkSpeed, turnSpeed, AppearSeconds);
        }
    }

    // 둘이 서로 다른 쪽으로 비켜 가며 자리를 바꾼다. 배부른 부하가 먼저 의자 뒤로 일어서고, 그다음에 새 부하가 와서 앉는다
    private void Rise(BanditFeast.Swap swap)
    {
        Transform behind = back[swap.BackPlace];
        bodies[swap.Out].Walk(new[] { BehindSeat(swap), Middle(swap, aside), behind.position }, behind.rotation, false);
        rising.Add(swap);
    }

    private void Come(BanditFeast.Swap swap) =>
        bodies[swap.In].WalkToSeat(new[] { Middle(swap, -aside), BehindSeat(swap) }, seats[swap.Seat]);

    private Vector3 BehindSeat(BanditFeast.Swap swap) => seats[swap.Seat].position - seats[swap.Seat].forward * behindSeat;

    private Vector3 Middle(BanditFeast.Swap swap, float aside)
    {
        Vector3 from = BehindSeat(swap), to = back[swap.BackPlace].position;
        return (from + to) / 2f + Vector3.Cross(Vector3.up, (to - from).normalized) * aside;
    }

    private void Clear()
    {
        bossBody?.Remove();
        foreach (TaleActor body in bodies)
            body.Remove();
        bossBody = null;
        bodies = Array.Empty<TaleActor>();
        waiting.Clear();
        rising.Clear();
        feast = null;   // 앞 판은 버려지므로 듣던 것도 함께 사라진다
    }
}
