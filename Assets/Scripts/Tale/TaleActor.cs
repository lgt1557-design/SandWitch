using System.Collections.Generic;
using UnityEngine;

// 이야기 장면에 나온 사람 하나의 몸: 길을 따라 걷고, 서서 한쪽을 보고, 표정을 짓는다. 언제 어디로 갈지는 TaleStage가 정한다.
// 손님 모형(GuestFigure)은 표정이 있고 문에서 스르르 나타난다. 직원 모형은 표정 없이 걷고 서기만 한다.
public class TaleActor
{
    private const string Run = "Run", Stand = "StandIdle";   // 직원 모형의 동작 이름 (StaffServer와 같다)
    private const float GestureSeconds = 0.15f;

    private readonly TaleCast cast;
    private readonly GameObject body;
    private readonly GuestFigure figure;   // 없으면 직원 모형
    private readonly Animator moves;
    private readonly Queue<Vector3> path = new Queue<Vector3>();
    private Quaternion facing;   // 다 걸은 뒤에 보는 쪽
    private Vector3 end;
    private bool walking;
    private string gesture;      // 지금 하는 몸짓. 없으면 null
    private float shown;         // 문에서 나타난 만큼(0~1)

    public string Who => cast.who;
    public int Place { get; }    // 바 앞의 몇 번째 자리에 서나
    public bool IsLeaving { get; private set; }
    public bool IsWalking => path.Count > 0;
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

    // 이 길을 걸어가 마지막 점에 서서 facing 쪽을 본다
    public void Walk(IEnumerable<Vector3> way, Quaternion facing, bool leaving)
    {
        path.Clear();
        foreach (Vector3 point in way)
            path.Enqueue(end = point);
        this.facing = facing;
        IsLeaving = leaving;
    }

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
