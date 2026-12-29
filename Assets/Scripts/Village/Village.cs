using System.Collections.Generic;
using UnityEngine;

// 마을: 아래에 놓인 장소와 사람을 모으고, 시계를 읽어 사람마다 있어야 할 장소를 알려 준다.
// 시계는 밖에서 받는다. 돈, 날짜, 이야기는 모른다.
public class Village : MonoBehaviour
{
    [Tooltip("시계가 한 번에 이보다 많이(게임 속 분) 가면 건너뛴 것으로 보고, 걷지 않고 그 자리에 바로 선다. 10이면 시계가 10분씩 넘어가도 걷고, 가게를 마치고 나온 때는 바로 선다")]
    [SerializeField, Min(1)] private int skipMinutes = 10;

    private readonly Dictionary<string, VillagePlace> places = new Dictionary<string, VillagePlace>();
    private Villager[] villagers;
    private IVillageClock clock;
    private bool placed;   // 지금 시각의 자리에 한 번 세웠는지
    private Weekday lastDay;
    private int lastMinute;

    public IReadOnlyList<Villager> Villagers => villagers;
    public Weekday Today => clock.Today;
    public int MinuteOfDay => clock.MinuteOfDay;

    public void UseClock(IVillageClock clock)
    {
        this.clock = clock;
        placed = false;
    }

    private void Awake() => CollectAndCheck();

    // 꺼져 있던 동안 시각이 흘렀을 수 있다.
    private void OnEnable() => placed = false;

    private void Update()
    {
        if (clock == null)
            return;

        Weekday today = clock.Today;
        int minute = clock.MinuteOfDay;
        if (placed && today == lastDay && minute == lastMinute)
            return;

        bool jump = !placed || VillagerSchedule.Skipped(lastDay, lastMinute, today, minute, skipMinutes);
        foreach (Villager villager in villagers)
            Send(villager, today, minute, jump);
        placed = true;
        lastDay = today;
        lastMinute = minute;
    }

    // 시간표가 잘못되어 갈 곳을 모르면 있던 자리에 그대로 둔다. 무엇이 틀렸는지는 시작할 때 이미 알렸다.
    private void Send(Villager villager, Weekday today, int minute, bool jump)
    {
        if (villager.Data == null)
            return;
        ScheduleStop stop = VillagerSchedule.StopAt(villager.Data.schedules, today, minute);
        if (stop == null || !places.TryGetValue(stop.place ?? "", out VillagePlace place))
            return;

        if (jump)
            villager.StandAt(place, stop.facing);
        else
            villager.WalkTo(place, stop.facing);
    }

    // 시작할 때 저절로 하고, Play 없이도 컴포넌트의 점 세 개 메뉴에서 할 수 있다.
    [ContextMenu("시간표 검사")]
    private void CollectAndCheck()
    {
        places.Clear();
        foreach (VillagePlace place in GetComponentsInChildren<VillagePlace>(true))
        {
            if (string.IsNullOrWhiteSpace(place.PlaceName))
                Debug.LogError($"[마을] {place.name}: 장소 이름이 비어 있습니다.", place);
            else if (!places.TryAdd(place.PlaceName, place))
                Debug.LogError($"[마을] {place.name}: '{place.PlaceName}' 장소가 이미 있습니다.", place);
        }

        villagers = GetComponentsInChildren<Villager>(true);
        foreach (Villager villager in villagers)
        {
            if (villager.Data == null)
            {
                Debug.LogError($"[마을] {villager.name}: 시간표(Data)가 비어 있습니다.", villager);
                continue;
            }
            foreach (string problem in ScheduleCheck.Problems(villager.Data.name, villager.Data.schedules, places.Keys))
                Debug.LogError($"[마을] {problem}", villager.Data);
        }
    }
}
