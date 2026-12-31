using System;
using UnityEngine;

// 직원이 지금 어디 있나: 아직 안 왔거나 돌아갔다, 들어오는 중, 자리에서 일하는 중, 나가는 중
public enum StaffPlace { Away, Coming, AtWork, Leaving }

// 직원의 출퇴근 길: 문을 열면 문에서 자리까지 걸어 들어오고, 영업이 끝나면 온 길을 거꾸로 걸어 나간다. 서빙 직원과 조리 직원이 하나씩 가진다. 언제 오고 가는지는 ShopDay가 정한다. (Docs/제출전_작업.md 1장 2)
// 길을 잇지 않았으면 걷지 않고 자리에 바로 나타나고 바로 사라진다. (메뉴 Sandwich > 직원의 새 일을 씬에 넣기)
[Serializable]
public class StaffCommute
{
    [Tooltip("문에서 자리 앞까지 차례로 지나는 곳. 문과 통로는 손님의 길과 같은 것을 쓴다: 가게의 크기에 따라 함께 옮겨진다")]
    [SerializeField] private Transform[] way = Array.Empty<Transform>();
    [Tooltip("길의 문 자리에서 가게 쪽으로 이만큼(m) 들어온 곳에서 나타나고 사라진다. 손님(LunchGuestsView)과 같은 값")]
    [SerializeField, Min(0f)] private float rugInside = 1.8f;
    [Tooltip("문을 연 뒤 이만큼(초) 지나 나타난다. 같은 문으로 오는 직원이 겹치지 않게 저마다 다르게 둔다")]
    [SerializeField, Min(0f)] private float startAfter;
    [SerializeField, Min(0.1f)] private float speed = 4.5f;       // TODO(임시): 손님의 걸음과 같다
    [SerializeField, Min(1f)] private float turnSpeed = 600f;     // TODO(임시)
    [Tooltip("걷는 동작의 빠르기 배율. 발이 미끄러져 보이면 고친다")]
    [SerializeField, Min(0.1f)] private float moveRate = 2f;      // TODO(임시)

    private int next;       // 지금 향하는 곳. way의 길이면 자리
    private float wait;

    public StaffPlace Place { get; private set; } = StaffPlace.Away;
    public bool IsSeen => Place != StaffPlace.Away && wait <= 0f;   // 가게에 몸이 보인다
    public float MoveRate => moveRate;

    // 오늘은 아직 오지 않았다
    public void Reset() => Place = StaffPlace.Away;

    // 문 앞에 세운다
    public void Come(Transform body, Transform home)
    {
        next = Mathf.Min(1, way.Length);
        wait = way.Length > 0 ? startAfter : 0f;
        Place = way.Length > 0 ? StaffPlace.Coming : StaffPlace.AtWork;
        body.SetPositionAndRotation(way.Length > 0 ? At(0) : home.position, home.rotation);
        if (way.Length > 0)
            body.rotation = Facing(At(0), next < way.Length ? At(next) : home.position, home.rotation);
    }

    // 자리에서 일하던 직원은 자리에 선 뒤에, 들어오던 직원은 그 자리에서 돌아 나간다
    public void Leave() => Place = way.Length > 0 && IsSeen ? StaffPlace.Leaving : StaffPlace.Away;

    // 들어오거나 나가는 길을 이 프레임만큼 걷는다. 자리에 닿으면 AtWork, 문을 나서면 Away가 된다
    public void Walk(Transform body, Vector3 home)
    {
        if (wait > 0f)
        {
            wait -= Time.deltaTime;
            return;
        }
        bool leaving = Place == StaffPlace.Leaving;
        Vector3 goal = leaving ? At(next - 1) : next < way.Length ? At(next) : home;
        body.rotation = Quaternion.RotateTowards(body.rotation, Facing(body.position, goal, body.rotation), turnSpeed * Time.deltaTime);
        body.position = Vector3.MoveTowards(body.position, goal, speed * Time.deltaTime);
        if (body.position != goal)
            return;
        body.position = goal;
        if (leaving && --next == 0)
            Place = StaffPlace.Away;
        else if (!leaving && next++ == way.Length)
        {
            next = way.Length;
            Place = StaffPlace.AtWork;
        }
    }

    // 자리에 다 온 뒤에 손님 쪽으로 돌아선다
    public void Turn(Transform body, Quaternion facing) => body.rotation = Quaternion.RotateTowards(body.rotation, facing, turnSpeed * Time.deltaTime);

    private Vector3 At(int number) => number == 0 ? way[0].position + Vector3.forward * rugInside : way[number].position;

    private static Quaternion Facing(Vector3 from, Vector3 to, Quaternion otherwise)
    {
        Vector3 ahead = Vector3.ProjectOnPlane(to - from, Vector3.up);
        return ahead != Vector3.zero ? Quaternion.LookRotation(ahead) : otherwise;
    }
}
