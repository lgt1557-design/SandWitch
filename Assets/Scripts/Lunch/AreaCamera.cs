using System;
using System.Collections.Generic;
using UnityEngine;

// 가게 카메라를 주인공이 있는 구역으로 옮긴다: 뒤쪽으로 가면 뒤쪽을, 앞으로 나오면 앞쪽을 비춘다. 기울기와 화각은 바꾸지 않는다. 강도단을 먹일 때만 상 앞으로 바로 건너간다. (Docs/가게_초안.md 8장)
// 조리대에 서 있는 동안에는 뒤로 물러나 가게가 조금 작게 보인다. 가운데에 나온 조리대가 손님을 덜 가린다. (Docs/가게_초안.md 7장)
// 보여 주기만 한다. 걷기와 키는 카메라를 기다리지 않는다.
[DefaultExecutionOrder(-10)]   // 카메라에게 자리를 묻는 화면들(LateUpdate)보다 먼저 움직인다
public class AreaCamera : MonoBehaviour
{
    [Serializable]
    public class Area
    {
        public string name = "";
        [Tooltip("주인공이 이 선(월드 z)을 넘어 들어오면 이 구역이다. 맨 앞 구역에서는 쓰지 않는다")]
        public float fromZ;
        [Tooltip("이 구역을 비추는 카메라의 자리")]
        public Vector3 cameraAt;
        [Tooltip("손님이 보이지 않는 구역. 기다리는 손님 수를 화면에 띄운다")]
        public bool hidesGuests;
    }

    [SerializeField] private Transform player;
    [SerializeField] private LunchRun run;
    [SerializeField] private VillageTrip trip;
    [Tooltip("앞에서 뒤로 차례로. 맨 앞은 조리대와 손님이 있는 구역이다")]
    [SerializeField] private List<Area> areas = new List<Area>
    {
        new Area { name = "앞", cameraAt = new Vector3(-14f, 15f, -30.2f) },                                             // 사용자가 정함(2026-12-30)
        new Area { name = "뒤", fromZ = -14f, cameraAt = new Vector3(-14f, 16.23f, -20.7f), hidesGuests = true }          // TODO(임시)
    };
    [Tooltip("조리대에 서 있는 동안의 자리. 기울기와 화각은 그대로 두고 뒤로 물러난다")]
    [SerializeField] private Vector3 counterAt = new Vector3(-14f, 16.92f, -32.69f);   // TODO(임시): 가게가 15% 작게 보이고(사용자가 정함 2026-12-30) 위쪽 끝이 거의 그대로인 자리를 계산한 값
    [Tooltip("앞으로 돌아올 때는 선을 이만큼 더 지나야 한다(m). 선 위에서 오가도 화면이 떨리지 않게")]
    [SerializeField, Min(0f)] private float returnBand = 0.5f;        // TODO(임시)
    [Tooltip("옮겨 가는 부드러움(초). 천천히 출발해 천천히 멈추고, 이 시간의 두 배 반쯤 지나면 거의 다 옮겨 간다")]
    [SerializeField, Min(0.01f)] private float smoothSeconds = 0.26f;   // TODO(임시): 0.4초에 딱 멈추던 것이 급해 보여 바꿈(사용자의 요청 2026-12-31)
    [Tooltip("갈 자리가 이만큼(초) 그대로일 때 옮기기 시작한다. 조리대나 구역의 선을 스쳐 지나가면 화면이 움직이지 않는다")]
    [SerializeField, Min(0f)] private float holdSeconds = 0.08f;        // TODO(임시)

    private int here;
    private Vector3 to;      // 가고 있는 자리
    private int snapUntil;   // 이 프레임까지는 자리가 바뀌어도 바로 맞춘다
    private Vector3 next;    // 새로 갈 자리와, 그 자리가 그대로인 시간(초)
    private float held;
    private Vector3 speed;
    private Pose? stayAt;
    private Quaternion shopTurn;   // 가게를 비출 때의 기울기

    private const float CloseEnough = 0.002f;   // 이만큼(m) 남으면 다 온 것으로 본다

    public bool HidesGuests => areas[here].hidesGuests;

    // 값이 있으면 주인공이 어디에 있든 이 자리에서 이쪽을 본다 (강도단 먹이기). null이면 구역을 따른다. 오갈 때 화면이 검으므로 바로 옮긴다
    public Pose? StayAt
    {
        get => stayAt;
        set
        {
            stayAt = value;
            transform.rotation = value?.rotation ?? shopTurn;
            Settle();
        }
    }

    public Vector3 Destination => to;   // 다 옮겨 갔을 때의 자리

    private void Awake()
    {
        shopTurn = transform.rotation;
        trip.Moved += Snap;
    }

    private void Start() => Snap();

    private void OnDestroy()
    {
        if (trip != null)
            trip.Moved -= Snap;
    }

    private void LateUpdate()
    {
        here = Find();
        Vector3 goal = Goal();
        if (goal != to)
        {
            if (Time.frameCount <= snapUntil)
            {
                Settle();
                return;
            }
            held = goal == next ? held + Time.deltaTime : 0f;
            next = goal;
            if (held >= holdSeconds)
                to = goal;
        }
        else
        {
            next = to;
            held = 0f;
        }
        if (transform.position == to || Time.deltaTime <= 0f)
            return;
        // 움직이던 빠르기를 이어받고 지나치지 않는다. 그래서 도중에 되돌아가도 튀거나 흔들리지 않는다
        transform.position = Vector3.SmoothDamp(transform.position, to, ref speed, smoothSeconds);
        if ((transform.position - to).sqrMagnitude < CloseEnough * CloseEnough && speed.sqrMagnitude < 0.01f)
        {
            transform.position = to;
            speed = Vector3.zero;
        }
    }

    // 조리대가 나와 있는 때(CounterPanel)와 같다
    private Vector3 Goal() => stayAt?.position ?? (run.IsWorking && run.AtCounter ? counterAt : areas[here].cameraAt);

    private int Find()
    {
        if (run.AtCounter)   // 조리대에 선 채로 선을 스쳐도 화면은 그대로다
            return 0;
        float z = player.position.z;
        int at = here;
        while (at + 1 < areas.Count && z > areas[at + 1].fromZ)
            at++;
        while (at > 0 && z < areas[at].fromZ - returnBand)
            at--;
        return at;
    }

    // 주인공이 걷지 않고 옮겨 섰다. 화면이 검은 동안이라 바로 맞춘다
    private void Snap()
    {
        here = 0;
        here = Find();
        snapUntil = Time.frameCount + 1;   // 조리대 앞에서 깨면 다음 프레임에야 조리대에 선 것을 안다(CounterSpot)
        Settle();
    }

    private void Settle()
    {
        transform.position = to = next = Goal();
        speed = Vector3.zero;
        held = 0f;
    }
}
