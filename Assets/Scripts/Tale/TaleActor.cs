using System.Collections.Generic;
using UnityEngine;

// 이야기 장면에 나온 사람 하나의 몸: 길을 따라 걷고, 서서 한쪽을 보고, 표정을 짓는다. 언제 어디로 갈지는 TaleStage가 정한다.
// 손님 모형(GuestFigure)은 표정이 있고 문에서 스르르 나타나며, 의자에 앉아 먹을 수 있다. 직원 모형은 표정 없이 걷고 서기만 한다.
public class TaleActor
{
    private const string Run = "Run", Stand = "StandIdle";   // 직원 모형의 동작 이름 (StaffServer와 같다)
    private const float GestureSeconds = 0.15f;
    private const float HopFrom = 0.3f, HopTo = 0.68f;       // 앉고 일어나는 동작에서 몸이 떠 있는 동안 (LunchGuestsView의 hopTime과 같다)

    private readonly TaleCast cast;
    private readonly GameObject body;
    private readonly GuestFigure figure;   // 없으면 직원 모형
    private readonly Animator moves;
    private readonly Queue<Vector3> path = new Queue<Vector3>();
    private Quaternion facing;   // 다 걸은 뒤에 보는 쪽
    private Vector3 end;
    private bool walking;
    private string gesture;      // 지금 하는 몸짓. 없으면 null
    private Vector3? seat;       // 다 걸은 뒤에 앉을 곳
    private bool seated, eating;
    private Vector3 hopStart, hopEnd;
    private float actFrom, actUntil;   // 앉거나 일어나는 동작의 시작과 끝
    private float shown;         // 문에서 나타난 만큼(0~1)

    public string Who => cast.who;
    public int Place { get; }    // 바 앞의 몇 번째 자리에 서나
    public bool IsLeaving { get; private set; }
    public bool IsWalking => path.Count > 0;
    public bool IsOnSeat => seated || Time.time < actUntil;   // 앉아 있거나, 앉고 일어나는 중이다
    public Vector3 Feet => body.transform.position;

    public TaleActor(TaleCast cast, GameObject body, int place)
    {
        this.cast = cast;
        this.body = body;
        Place = place;
        end = Feet;
        facing = body.transform.rotation;
        figure = body.GetComponentInChildren<GuestFigure>();
        moves = body.GetComponentInChildren<Animator>();
        if (figure != null)
        {
            figure.Play(GuestFigure.Idle);
            figure.Reveal(0f, cast.height);   // 첫 화면에 온몸이 번쩍 보이지 않게
        }
        else if (moves != null)
            moves.Play(Stand);   // 켜면 앉은 동작부터 시작한다
    }

    // 이 길을 걸어가 마지막 점에 서서 facing 쪽을 본다. 앉아 있었으면 길의 첫 점으로 일어선 다음에 걷는다
    public void Walk(IEnumerable<Vector3> way, Quaternion facing, bool leaving)
    {
        path.Clear();
        foreach (Vector3 point in way)
            path.Enqueue(end = point);
        this.facing = facing;
        IsLeaving = leaving;
        seat = null;
    }

    // 길을 다 걸으면 그 옆의 spot에 앉는다. 손님 모형만 앉을 수 있다
    public void WalkToSeat(IEnumerable<Vector3> way, Transform spot)
    {
        Walk(way, spot.rotation, false);
        seat = OnSeat(spot);
    }

    // 걷지 않고 처음부터 앉아 있는다. sink: 키운 몸의 엉덩이가 의자에서 뜨지 않게 내리는 만큼(m)
    public void SitAt(Transform spot, float sink = 0f)
    {
        body.transform.SetPositionAndRotation(end = OnSeat(spot) + Vector3.down * sink, facing = spot.rotation);
        shown = 1f;
        figure.Reveal(1f, cast.height);   // 앉아 있는 동안에는 걸으며 드러내는 일을 하지 않는다
        seated = true;
        figure.Play(GuestFigure.SitIdle);
    }

    // 앉은 채로 먹거나 멈춘다. 서 있으면 하지 않는다
    public void Eat(bool on)
    {
        if (!seated || Time.time < actUntil || eating == on)
            return;
        eating = on;
        figure.Play(on ? GuestFigure.SitEat : GuestFigure.SitIdle);
    }

    private Vector3 OnSeat(Transform spot) => spot.TransformPoint(figure.SitFrom);

    // 남은 길을 건너뛰고 바로 가서 선다
    public void Arrive()
    {
        path.Clear();
        body.transform.SetPositionAndRotation(end, facing);
        shown = 1f;
    }

    public void Show(GuestFigure.Mood mood)
    {
        if (figure != null)
            figure.Show(mood);
    }

    // 몸짓을 하고 그대로 있는다. null이면 그냥 선다. 모형에 그 동작이 없으면 하던 대로 둔다
    public void Do(string gesture)
    {
        if (moves == null || walking || gesture == this.gesture || (gesture != null && !moves.HasState(0, Animator.StringToHash(StateOf(gesture)))))
            return;
        this.gesture = gesture;
        if (figure != null)
            figure.Play(gesture == null ? GuestFigure.Idle : StateOf(gesture));
        else
            Gesture(moves, gesture);
    }

    // 동작의 이름은 꼬리표의 앞 글자를 크게 한 것이다 (Guard.controller). 별장의 경비대장도 이것으로 움직인다
    public static void Gesture(Animator moves, string gesture) =>
        moves.CrossFadeInFixedTime(gesture == null ? Stand : StateOf(gesture), GestureSeconds);

    private static string StateOf(string gesture) => char.ToUpperInvariant(gesture[0]) + gesture.Substring(1);

    // 이 프레임만큼 움직인다. 나가는 길을 다 걸었으면 거짓
    public bool Tick(float speed, float turnSpeed, float appearSeconds)
    {
        Transform at = body.transform;
        if (UseSeat(at, turnSpeed))
            return true;
        Quaternion look = facing;
        float left = speed * Time.deltaTime;
        while (left > 0f && path.Count > 0)
        {
            Vector3 way = path.Peek() - at.position, ahead = Vector3.ProjectOnPlane(way, Vector3.up);
            if (ahead != Vector3.zero)
                look = Quaternion.LookRotation(ahead);
            float step = Mathf.Min(left, way.magnitude);
            at.position = Vector3.MoveTowards(at.position, path.Peek(), step);
            left -= step;
            if (way.magnitude <= step)
                path.Dequeue();
        }
        SetWalking(IsWalking, speed);
        at.rotation = Quaternion.RotateTowards(at.rotation, look, turnSpeed * Time.deltaTime);
        if (figure != null)
        {
            shown = Mathf.MoveTowards(shown, 1f, Time.deltaTime / appearSeconds);
            float toDoor = IsLeaving && path.Count <= 1 ? Vector3.Distance(at.position, end) / (speed * appearSeconds) : 1f;
            figure.Reveal(Mathf.Clamp01(Mathf.Min(shown, toDoor)), cast.height);
        }
        return !IsLeaving || IsWalking;
    }

    // 앉고, 앉아 있고, 일어선다. 그동안은 참이고 걷지 않는다
    private bool UseSeat(Transform at, float turnSpeed)
    {
        if (actUntil > 0f)
        {
            at.position = Vector3.Lerp(hopStart, hopEnd, Mathf.InverseLerp(Mathf.Lerp(actFrom, actUntil, HopFrom), Mathf.Lerp(actFrom, actUntil, HopTo), Time.time));
            at.rotation = Quaternion.RotateTowards(at.rotation, facing, turnSpeed * Time.deltaTime);
            if (Time.time < actUntil)
                return true;
            actUntil = 0f;
        }
        if (seated && path.Count > 0)
        {
            seated = eating = false;
            Hop(GuestFigure.StandUp, path.Dequeue());
            return true;
        }
        if (seat != null && path.Count == 0 && !walking && Quaternion.Angle(at.rotation, facing) < 1f)
        {
            seated = true;
            Hop(GuestFigure.SitDown, seat.Value);   // 끝나면 저절로 앉아 있는 동작이 된다
            seat = null;
            return true;
        }
        return seated;
    }

    private void Hop(string act, Vector3 to)
    {
        hopStart = Feet;
        hopEnd = to;
        actFrom = Time.time;
        actUntil = actFrom + figure.Play(act);
    }

    private void SetWalking(bool on, float speed)
    {
        if (on == walking)
            return;
        walking = on;
        gesture = null;
        if (figure != null)
        {
            if (on)
                figure.PlayWalk(speed);
            else
                figure.Play(GuestFigure.Idle);
        }
        else if (moves != null)
        {
            moves.speed = on ? cast.moveRate : 1f;
            moves.CrossFadeInFixedTime(on ? Run : Stand, 0.1f);
        }
    }

    public void Remove() => Object.Destroy(body);
}
