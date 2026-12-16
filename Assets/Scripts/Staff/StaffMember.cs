using System.Collections.Generic;
using UnityEngine;

// 직원 한 명의 몸과 작업 자리: 시키는 곳까지 걷고, 통을 들고, 구역마다 자기 도마를 하나씩 갖는다. (기획서 4.3 작업 자리)
// 무슨 일을 할지는 StaffManager가 정한다. 시간도 StaffManager가 흘려 준다. 그래서 매니저가 멈추면 같이 멈춘다.
// TODO(임시): 캡슐과 글자. 실제 모델이 생기면 프리팹만 바꾼다.
public class StaffMember : MonoBehaviour
{
    [SerializeField] private TextMesh label;
    [Tooltip("통을 드는 위치 (직원 기준)")]
    [SerializeField] private Vector3 holdOffset = new Vector3(0f, 1.6f, 1.1f);

    private readonly Dictionary<ZoneType, MakingStation> stations = new Dictionary<ZoneType, MakingStation>();
    private readonly Queue<Vector3> path = new Queue<Vector3>();   // 앞으로 거쳐 갈 지점들
    private string activity;

    public StaffData Data { get; private set; }
    public StaffJob Job { get; private set; }          // 지금 하는 일. 없으면 null
    public CarryBin Carrying { get; private set; }     // 들고 있는 통. 없으면 null
    public Vector3 Goal { get; private set; }          // 걸어가는 곳
    public bool HasArrived => path.Count == 0;
    public IEnumerable<MakingStation> Stations => stations.Values;
    public MakingStation StationOf(ZoneType zone) => stations[zone];

    public void Hire(StaffData data, PrepTable prepTable, MakingLine line)
    {
        Data = data;
        Goal = transform.position;
        foreach (ZoneType zone in System.Enum.GetValues(typeof(ZoneType)))
            stations[zone] = new MakingStation(prepTable.GetZone(zone), line.QueueOf(zone));
        Show("");
    }

    public void StartJob(StaffJob job) => Job = job;

    public void EndJob() => Job = null;

    // ---------- 걷기 ----------

    public void SetPath(IEnumerable<Vector3> points)
    {
        path.Clear();
        foreach (Vector3 point in points)
        {
            path.Enqueue(point);
            Goal = point;
        }
    }

    public void Walk(float distance)
    {
        while (distance > 0f && path.Count > 0)
        {
            Vector3 toNext = path.Peek() - transform.position;
            if (toNext.magnitude > distance)
            {
                transform.forward = toNext;
                transform.position += toNext.normalized * distance;
                return;
            }
            transform.position = path.Dequeue();
            distance -= toNext.magnitude;
        }
    }

    // 조리대 쪽을 본다.
    public void Face(Vector3 direction)
    {
        if (direction != Vector3.zero)
            transform.forward = direction;
    }

    // ---------- 통 들기 ----------

    public void Hold(CarryBin bin)
    {
        Carrying = bin;
        bin.ShowLabel(false);   // 무엇을 나르는지는 직원의 글자에 나온다. 둘 다 켜면 겹친다
        bin.transform.SetParent(transform, false);
        bin.transform.SetLocalPositionAndRotation(holdOffset, Quaternion.identity);
    }

    // 손에서 놓는다. 통을 어떻게 할지는 부른 쪽이 정한다.
    public CarryBin Release()
    {
        CarryBin bin = Carrying;
        Carrying = null;
        return bin;
    }

    // ---------- 글자 ----------

    // 머리 위에 이름과 하는 일을 보여 준다.
    public void Show(string newActivity)
    {
        if (activity == newActivity)
            return;
        activity = newActivity;
        label.text = activity.Length > 0 ? $"{Data.DisplayName}\n{activity}" : Data.DisplayName;
    }

    // 글자가 늘 화면을 바라보게 한다. 작업 화면에서는 카메라가 가까워 영수증을 가리므로 숨긴다.
    public void ShowLabel(bool visible, Quaternion facing)
    {
        label.gameObject.SetActive(visible);
        label.transform.rotation = facing;
    }
}
