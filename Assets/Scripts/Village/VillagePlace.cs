using UnityEngine;

// 이름이 붙은 장소. 이 오브젝트의 위치에 사람이 선다. 시간표가 이 이름으로 장소를 찾는다.
// 두 사람이 한곳에 겹쳐 서지 않게 하려면 장소를 나눈다 ("벤치 왼쪽", "벤치 오른쪽").
public class VillagePlace : MonoBehaviour
{
    [SerializeField] private string placeName;
    [Tooltip("드나들 때 거치는 곳 (건물을 뚫고 가지 않게). 비워 두면 곧장 간다")]
    [SerializeField] private Transform entrance;

    [Tooltip("마을을 떠나는 곳. 여기 도착하면 사라지고, 여기서 나올 때 나타난다")]
    [SerializeField] private bool outside;

    public string PlaceName => placeName;
    public bool IsOutside => outside;
    public Vector3 Position => transform.position;
    public bool HasEntrance => entrance != null;
    public Vector3 Entrance => entrance.position;

    // 장면을 꾸밀 때만 보인다.
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(Position, 0.3f);
        if (HasEntrance)
            Gizmos.DrawLine(Position, Entrance);
    }
}
