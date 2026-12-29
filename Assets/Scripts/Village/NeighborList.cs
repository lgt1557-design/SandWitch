using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 가게에 올 수 있는 이웃의 명단과 방문 규칙의 수치. 게임 중에 변하지 않는다.
[CreateAssetMenu(fileName = "NeighborList", menuName = "Sandwich/Neighbor List")]
public class NeighborList : ScriptableObject
{
    [Tooltip("하루에 올 수 있는 이웃. 이만큼 약속이 차면 더 말을 걸어도 다음 날 오지 않는다")]
    [SerializeField, Min(0)] private int maxPerDay = 3;   // TODO(임시)
    [SerializeField] private List<VillagerData> villagers = new List<VillagerData>();

    public int MaxPerDay => maxPerDay;
    public IReadOnlyList<VillagerData> Villagers => villagers;

    // 오늘 올 이웃. 말을 건 순서대로. 저장에는 있는데 명단에서 빠진 사람은 건너뛴다.
    public List<VillagerData> VisitorsOf(NeighborVisits visits) =>
        visits.Visitors.Select(id => villagers.Find(villager => villager != null && villager.id == id))
                       .Where(villager => villager != null).ToList();
}
