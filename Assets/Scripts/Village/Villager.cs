using System.Collections.Generic;
using UnityEngine;

// 마을 사람 한 명: 시키는 장소까지 곧게 걸어가고, 도착하면 정해진 쪽을 본다.
// 언제 어디로 갈지는 Village가 시간표를 보고 정한다.
public class Villager : MonoBehaviour
{
    [SerializeField] private VillagerData data;
    [Tooltip("1초에 걷는 거리(m). 2면 30m 광장을 15초(게임 속 15분)에 건너, 다음 줄 전에 넉넉히 도착하면서 서두르지 않아 보인다")]
    [SerializeField, Min(0.1f)] private float walkSpeed = 2f;

    private readonly Queue<Vector3> path = new Queue<Vector3>();
    private VillagePlace target;
    private VillagePlace inside;   // 입구 안쪽에 있는 장소. 나갈 때 그 입구를 거친다
    private Facing facing;
    public bool IsListening { get; private set; }   // 말을 듣는 동안은 걷지 않고, 시간표가 불러도 몸을 돌리지 않는다

    public VillagerData Data => data;
    public bool IsWalking => path.Count > 0;   // 말을 듣느라 멈춰 있어도 갈 길이 남았으면 true
    public float WalkSpeed => walkSpeed;

    // 걷지 않고 그 자리에 바로 선다.
    public void StandAt(VillagePlace place, Facing facing)
    {
        target = place;
        inside = place.HasEntrance ? place : null;
        this.facing = facing;
        path.Clear();
        transform.position = place.Position;
        Settle();
    }

    // 같은 곳을 다시 시켜도 괜찮다. 걷는 중에 다른 곳을 시키면 거기서 바로 방향을 바꾼다.
    public void WalkTo(VillagePlace place, Facing facing)
    {
        this.facing = facing;
        if (place != target)
        {
            target = place;
            gameObject.SetActive(true);   // 마을 밖에 있었으면 나타난다
            PlanPath();
        }
        if (!IsWalking)
            Face();
    }

    // 멈춰서 말을 건 사람을 본다. 걷는 중이었으면 다 들은 뒤에 가던 길을 이어 간다.
    public void Listen(Vector3 speaker)
    {
        IsListening = true;
        Vector3 way = Vector3.ProjectOnPlane(speaker - transform.position, Vector3.up);
        if (way != Vector3.zero)
            transform.forward = way;
    }

    public void StopListening()
    {
        IsListening = false;
        if (!IsWalking)
            Face();
    }

    private void PlanPath()
    {
        path.Clear();
        if (inside != target)
        {
            if (inside != null)
                path.Enqueue(inside.Entrance);
            if (target.HasEntrance)
                path.Enqueue(target.Entrance);
        }
        path.Enqueue(target.Position);
    }

    private void Update()
    {
        if (!IsWalking || IsListening)
            return;

        Vector3 next = path.Peek();
        Vector3 toNext = next - transform.position;
        toNext.y = 0f;   // 높이가 달라도 몸이 기울지 않게
        if (toNext != Vector3.zero)
            transform.forward = toNext;
        transform.position = Vector3.MoveTowards(transform.position, next, walkSpeed * Time.deltaTime);
        if (transform.position == next)
            Arrive();
    }

    private void Arrive()
    {
        path.Dequeue();
        // 남은 점이 하나면 이제 도착지의 입구 안이고, 그보다 많으면 앞 장소에서 막 나온 것이다.
        inside = path.Count <= 1 && target.HasEntrance ? target : null;
        if (!IsWalking)
            Settle();
    }

    // 자리에 섰다. 마을 밖이면 보이지 않는다.
    private void Settle()
    {
        Face();
        gameObject.SetActive(!target.IsOutside);
    }

    private void Face()
    {
        if (!IsListening)
            transform.rotation = Quaternion.Euler(0f, (int)facing * 45f, 0f);
    }
}
