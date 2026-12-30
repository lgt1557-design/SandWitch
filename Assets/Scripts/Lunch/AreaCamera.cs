using System;
using System.Collections.Generic;
using UnityEngine;

// 가게 카메라를 주인공이 있는 구역으로 옮긴다: 뒤쪽으로 가면 뒤쪽을, 앞으로 나오면 앞쪽을 비춘다. 기울기와 화각은 바꾸지 않는다. (Docs/가게_초안.md 8장)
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
    [Tooltip("앞으로 돌아올 때는 선을 이만큼 더 지나야 한다(m). 선 위에서 오가도 화면이 떨리지 않게")]
    [SerializeField, Min(0f)] private float returnBand = 0.5f;        // TODO(임시)
    [Tooltip("옮겨 가는 시간(초)")]
    [SerializeField, Min(0.01f)] private float moveSeconds = 0.4f;    // 사용자가 정함(2026-12-30)

    private int here;
    private Vector3 from, fromSpeed;   // 옮기기 시작한 자리와 그때의 빠르기
    private Vector3 speed;
    private float passed;              // 옮기기 시작하고 지난 시간(초)

    public bool HidesGuests => areas[here].hidesGuests;

    private void Awake() => trip.Moved += Snap;

    private void Start() => Snap();

    private void OnDestroy()
    {
        if (trip != null)
            trip.Moved -= Snap;
    }

    private void LateUpdate()
    {
        int next = Find();
        if (next != here)
        {
            here = next;
            from = transform.position;
            fromSpeed = speed;
            passed = 0f;
        }
        if (passed >= moveSeconds)
            return;
        // 움직이던 빠르기를 이어받아 천천히 멈춘다. 그래서 도중에 되돌아가도 튀지 않는다
        passed = Mathf.Min(passed + Time.deltaTime, moveSeconds);
        float t = passed / moveSeconds, left = 1f - t;
        Vector3 to = areas[here].cameraAt;
        transform.position = to + (from - to) * ((1f + 2f * t) * left * left) + fromSpeed * (passed * left * left);
        speed = (from - to) * (-6f * t * left / moveSeconds) + fromSpeed * (left * (1f - 3f * t));
    }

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
        transform.position = areas[here].cameraAt;
        speed = Vector3.zero;
        passed = moveSeconds;
    }
}
