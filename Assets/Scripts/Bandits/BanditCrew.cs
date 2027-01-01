using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 상에 둘러앉은 강도단의 몸: 대장과 앉은 부하, 뒤에 선 부하. 먹으면 먹는 얼굴, 배부르면 웃는 얼굴이 되고, 배부른 부하는 뒤의 부하와 걸어서 자리를 바꾼다.
// 보여 주기만 한다. 규칙은 이미 바뀌어 있으므로(BanditFeast), 걷는 동안에도 샌드위치를 만들고 먹일 수 있다.
// 모형이 아직 없어서 손님의 모형을 세워 둔다. 모형이 생기면 Inspector에서 바꾼다.
public class BanditCrew : MonoBehaviour
{
    [SerializeField] private BanditRun run;
    [Tooltip("왼쪽부터 대장과 부하의 자리. 이 자리의 앞쪽을 본다")]
    [SerializeField] private Transform[] seats = Array.Empty<Transform>();
    [Tooltip("뒤에 서는 자리. 왼쪽부터")]
    [SerializeField] private Transform[] back = Array.Empty<Transform>();
    [SerializeField] private TaleCast boss = new TaleCast();           // TODO(임시): 손님 모형
    [Tooltip("부하의 모형. 모자라면 처음부터 다시 쓴다")]
    [SerializeField] private TaleCast[] minions = Array.Empty<TaleCast>();   // TODO(임시): 손님 모형

    [Header("빠르기")]
    [Tooltip("배불러진 뒤 웃으며 앉아 있다가 일어날 때까지(초)")]
    [SerializeField, Min(0f)] private float restSeconds = 0.7f;      // TODO(임시): 시안의 값
    [SerializeField, Min(0.1f)] private float walkSpeed = 2.4f;      // TODO(임시)
    [SerializeField, Min(1f)] private float turnSpeed = 600f;        // TODO(임시)
    [Tooltip("먹는 얼굴을 하는 시간(초)")]
    [SerializeField, Min(0f)] private float eatSeconds = 0.7f;       // TODO(임시)
    [Tooltip("자리를 바꿀 때 서로 비켜 가는 만큼(m)")]
    [SerializeField, Min(0f)] private float aside = 0.5f;            // TODO(임시)

    private const float AppearSeconds = 0.25f;

    private TaleActor bossBody;
    private TaleActor[] bodies = Array.Empty<TaleActor>();   // 부하의 번호마다
    private float bossAteUntil;
    private float[] ateUntil = Array.Empty<float>();
    private readonly List<(float at, BanditFeast.Swap swap)> waiting = new List<(float, BanditFeast.Swap)>();   // 아직 일어나지 않은 교대
    private BanditFeast feast;

    public Vector3 SeatAt(int seat) => seats[seat].position;   // 게이지가 이 자리에 붙는다 (BanditView)

    private void Awake() => run.Started += Sit;

    private void OnDestroy()
    {
        if (run != null)
            run.Started -= Sit;
    }

    // 새 판: 모두 처음 자리에 세운다
    private void Sit()
    {
        Clear();
        feast = run.Feast;
        bossBody = Make(boss, seats[BanditFeast.Boss], 0);
        bodies = Enumerable.Range(0, run.Rules.Numbers.Minions)
                           .Select(number => Make(minions[number % minions.Length], number < run.Rules.Numbers.Seats ? seats[number + 1] : back[number - run.Rules.Numbers.Seats], number / minions.Length))
                           .ToArray();
        ateUntil = new float[bodies.Length];
        bossAteUntil = 0f;
        feast.Fed += Eat;
        feast.Swapped += Wait;
    }

    private TaleActor Make(TaleCast cast, Transform spot, int clothes)
    {
        GameObject body = Instantiate(cast.prefab, spot.position, spot.rotation, transform);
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
            Change(waiting[0].swap);
            waiting.RemoveAt(0);
        }
        bossBody.Show(Time.time < bossAteUntil ? GuestFigure.Mood.Eat : feast.Result == FeastResult.Won ? GuestFigure.Mood.Happy : feast.BossInDanger ? GuestFigure.Mood.Angry : GuestFigure.Mood.Normal);
        bossBody.Tick(walkSpeed, turnSpeed, AppearSeconds);
        for (int i = 0; i < bodies.Length; i++)
        {
            bodies[i].Show(Time.time < ateUntil[i] ? GuestFigure.Mood.Eat : feast.IsFull(i) ? GuestFigure.Mood.Happy : GuestFigure.Mood.Normal);
            bodies[i].Tick(walkSpeed, turnSpeed, AppearSeconds);
        }
    }

    // 둘이 서로 다른 쪽으로 비켜 가며 자리를 바꾼다
    private void Change(BanditFeast.Swap swap)
    {
        Transform seat = seats[swap.Seat], behind = back[swap.BackPlace];
        Vector3 middle = (seat.position + behind.position) / 2f;
        Vector3 side = Vector3.Cross(Vector3.up, (behind.position - seat.position).normalized) * aside;
        bodies[swap.Out].Walk(new[] { middle + side, behind.position }, behind.rotation, false);
        bodies[swap.In].Walk(new[] { middle - side, seat.position }, seat.rotation, false);
    }

    private void Clear()
    {
        bossBody?.Remove();
        foreach (TaleActor body in bodies)
            body.Remove();
        bossBody = null;
        bodies = Array.Empty<TaleActor>();
        waiting.Clear();
        feast = null;   // 앞 판은 버려지므로 듣던 것도 함께 사라진다
    }
}
