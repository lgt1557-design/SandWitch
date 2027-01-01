using System;
using System.Collections.Generic;
using UnityEngine;

// 길을 오가는 사람들의 걸음 계산: 누가 언제 어느 줄에 들어서고, 얼마나 걷고, 언제 서서 기다리는지. 화면과 모델은 모른다(RoadWalkers가 맡는다).
// 두 줄은 한 방향으로만 걷고 앞지르지 않는다. 그래서 마주 오는 사람과는 옆으로 비껴가고, 같은 줄에서는 앞사람을 따라간다.
public class RoadTraffic
{
    [Serializable]
    public class Rules
    {
        [Tooltip("길에 함께 있는 사람 수. 모델의 수보다 많이 나오지는 않는다")]
        [Min(0)] public int count = 4;                                 // TODO(임시)
        [Tooltip("1초에 걷는 거리(m). 사람마다 이 사이에서 고른다. 2면 발이 미끄러지지 않는다")]
        public Vector2 speed = new Vector2(1.6f, 2.1f);                // TODO(임시)
        [Tooltip("한 사람이 들어서고 다음 사람이 들어서기까지(초). 이 사이에서 고른다")]
        public Vector2 interval = new Vector2(2f, 5f);                 // TODO(임시)
        [Tooltip("같은 줄의 앞사람과 두는 거리(m)")]
        [Min(0.5f)] public float gap = 1.6f;                           // TODO(임시)
        [Tooltip("주인공이나 이웃과 이보다 가까워지면 서서 기다린다(m). 0.95를 넘기면 길가에 선 이웃 앞에서 멈춰 버린다")]
        [Range(0.5f, 0.95f)] public float clear = 0.9f;                // TODO(임시)
        [Tooltip("몇 초 앞까지 내다보고 설지 정할지")]
        [Min(0.1f)] public float lookAhead = 1.2f;                     // TODO(임시)
        [Tooltip("한 번 서면 적어도 이만큼은 서 있는다(초). 걷다 서다를 되풀이하지 않게")]
        [Min(0f)] public float restSeconds = 0.3f;                     // TODO(임시)
    }

    // 피해야 하는 사람 (주인공, 이웃)
    public readonly struct Other
    {
        public readonly Vector2 At, Velocity;
        public Other(Vector2 at, Vector2 velocity) { At = at; Velocity = velocity; }
    }

    public class Walker
    {
        public int Who;            // 몇 번째 모델인지
        public float Distance;     // 줄의 처음에서 걸어온 거리(m)
        public float Speed;        // 막히지 않았을 때의 빠르기
        public float Pace;         // 지금의 빠르기. 0이면 서 있다
        public float Rest;         // 더 서 있을 시간(초)
        public Vector2 At, Forward;
    }

    // 걷는 줄 하나. 앞에 있는 사람이 먼저 들어 있다
    private class Lane
    {
        public readonly List<Walker> Walkers = new List<Walker>();
        public float Length { get; }
        private readonly Vector2[] points;

        public Lane(Vector2[] points)
        {
            this.points = points;
            for (int i = 1; i < points.Length; i++)
                Length += Vector2.Distance(points[i - 1], points[i]);
        }

        public void Place(Walker walker)
        {
            float left = walker.Distance;
            for (int i = 1; i < points.Length; i++)
            {
                Vector2 way = points[i] - points[i - 1];
                float length = way.magnitude;
                if (left <= length || i == points.Length - 1)
                {
                    walker.Forward = way / length;
                    walker.At = points[i - 1] + walker.Forward * left;
                    return;
                }
                left -= length;
            }
        }
    }

    private const int Samples = 6;       // 내다보는 시간을 이만큼 나눠 본다
    private const float Ease = 0.05f;    // 서 있다가 다시 걸으려면 이만큼 더 비어야 한다(m)

    private readonly Rules rules;
    private readonly Lane[] lanes;
    private readonly System.Random random;
    private readonly List<int> free = new List<int>();   // 길에 나오지 않은 모델
    private readonly int people;
    private float untilNext;

    public bool IsClosed { get; set; }   // 새로 나오지 않는다. 이미 걷던 사람은 끝까지 걸어 나간다

    public event Action<Walker> Entered;
    public event Action<Walker> Left;

    public RoadTraffic(Rules rules, int people, int seed, params Vector2[][] lanes)
    {
        this.rules = rules;
        this.people = people;
        random = new System.Random(seed);
        this.lanes = Array.ConvertAll(lanes, points => new Lane(points));
    }

    // 마을에 막 나왔다. 전부터 걷고 있던 것처럼 길 위에 고르게 세운다. 닫혀 있으면 길이 비어 있다
    public void Fill()
    {
        free.Clear();
        for (int i = 0; i < people; i++)
            free.Add(i);
        foreach (Lane lane in lanes)
            lane.Walkers.Clear();

        int all = IsClosed ? 0 : Mathf.Min(rules.count, people), first = random.Next(lanes.Length);
        for (int l = 0; l < lanes.Length; l++)
        {
            Lane lane = lanes[(first + l) % lanes.Length];
            int here = Mathf.Min((all + lanes.Length - 1 - l) / lanes.Length, Mathf.FloorToInt(lane.Length / rules.gap));
            float slot = here > 0 ? lane.Length / here : 0f;
            for (int i = here - 1; i >= 0; i--)
                Enter(lane, slot * i + Between(0f, slot - rules.gap));
        }
        untilNext = Between(rules.interval.x, rules.interval.y);
    }

    public void Step(float seconds, IReadOnlyList<Other> others)
    {
        foreach (Lane lane in lanes)
        {
            Walker ahead = null;
            foreach (Walker walker in lane.Walkers)
            {
                Walk(lane, walker, ahead, seconds, others);
                ahead = walker;
            }
            while (lane.Walkers.Count > 0 && lane.Walkers[0].Distance >= lane.Length)
            {
                Walker gone = lane.Walkers[0];
                lane.Walkers.RemoveAt(0);
                free.Add(gone.Who);
                Left?.Invoke(gone);
            }
        }

        untilNext -= seconds;
        if (IsClosed || untilNext > 0f || free.Count == 0 || people - free.Count >= rules.count)
            return;
        Lane open = OpenLane();
        if (open == null)
            return;
        Enter(open, 0f);
        untilNext = Between(rules.interval.x, rules.interval.y);
    }

    private void Walk(Lane lane, Walker walker, Walker ahead, float seconds, IReadOnlyList<Other> others)
    {
        float pace = walker.Speed;
        if (ahead != null && ahead.Distance - walker.Distance < rules.gap)
            pace = Mathf.Min(pace, ahead.Pace);
        if (pace > 0f && ShouldWait(walker, pace, others))
            pace = 0f;
        walker.Rest = pace > 0f ? walker.Rest - seconds : rules.restSeconds;
        walker.Pace = walker.Rest > 0f ? 0f : pace;
        walker.Distance += walker.Pace * seconds;
        lane.Place(walker);
    }

    // 걸으면 가까워지고, 서 있는 편이 더 멀면 기다린다. 마침 누가 이쪽으로 지나가는 중이면 서 있지 않고 먼저 지나간다
    private bool ShouldWait(Walker walker, float pace, IReadOnlyList<Other> others)
    {
        float need = walker.Pace > 0f ? rules.clear : rules.clear + Ease;
        foreach (Other other in others)
        {
            float walk = Closest(walker.At, walker.Forward * pace, other);
            if (walk < need && walk < Closest(walker.At, Vector2.zero, other))
                return true;
        }
        return false;
    }

    private float Closest(Vector2 at, Vector2 velocity, Other other)
    {
        Vector2 from = other.At - at, change = other.Velocity - velocity;
        float closest = float.MaxValue;
        for (int i = 1; i <= Samples; i++)
            closest = Mathf.Min(closest, (from + change * (rules.lookAhead * i / Samples)).magnitude);
        return closest;
    }

    // 들어설 자리가 빈 줄 가운데 사람이 적은 쪽
    private Lane OpenLane()
    {
        Lane best = null;
        int first = random.Next(lanes.Length);
        for (int i = 0; i < lanes.Length; i++)
        {
            Lane lane = lanes[(first + i) % lanes.Length];
            int n = lane.Walkers.Count;
            if ((n == 0 || lane.Walkers[n - 1].Distance >= rules.gap) && (best == null || n < best.Walkers.Count))
                best = lane;
        }
        return best;
    }

    private void Enter(Lane lane, float distance)
    {
        int pick = random.Next(free.Count);
        var walker = new Walker { Who = free[pick], Distance = distance, Speed = Between(rules.speed.x, rules.speed.y) };
        walker.Pace = walker.Speed;
        free.RemoveAt(pick);
        lane.Place(walker);
        lane.Walkers.Add(walker);
        Entered?.Invoke(walker);
    }

    private float Between(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
}
