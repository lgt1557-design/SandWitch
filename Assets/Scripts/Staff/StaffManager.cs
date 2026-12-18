using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 직원을 관리하는 매니저: 직원마다 할 일을 골라 주고 시간을 흘린다. 누가 무엇을 가지러 갔는지도 안다. (기획서 4.3, 4.8)
// 일을 실제로 하는 방법은 StaffJob(제조, 통 나르기, 손질)이 안다.
// 재고와 라인의 규칙은 모른다. 플레이어와 같은 MakingStation, MakingLine, BinCarrier, StockRoom을 쓴다.
public class StaffManager : MonoBehaviour
{
    // 구역마다 직원이 서는 곳.
    [Serializable]
    private class WorkSpot
    {
        public ZoneType zone;
        [Tooltip("서는 자리. 파란 축이 보는 쪽")]
        public Transform spot;
    }

    [SerializeField] private StaffRules rules;
    [SerializeField] private StaffMember memberPrefab;
    [SerializeField] private PrepTable prepTable;
    [SerializeField] private MakingLine line;
    [SerializeField] private PrepController prep;
    [SerializeField] private BinCarrier bins;
    [SerializeField] private ShopController shop;
    [SerializeField] private Transform viewCamera;

    [Header("자리")]
    [Tooltip("출근하면 서 있는 곳")]
    [SerializeField] private Transform home;
    [SerializeField] private List<WorkSpot> workSpots = new List<WorkSpot>();
    [Tooltip("백업 냉장고 앞. 통을 꺼내고 재료를 손질하는 곳")]
    [SerializeField] private Transform fridgeSpot;
    [Tooltip("조리대 쪽과 백업 냉장고 쪽은 벽으로 나뉘어 있다. 건너갈 때 거치는 벽 끝의 두 지점")]
    [SerializeField] private Transform tableSideCorner;
    [SerializeField] private Transform fridgeSideCorner;

    [Header("TODO(임시): 직원 뽑기 앱이 생기기 전까지 1일차부터 일하는 직원")]
    [SerializeField] private List<StaffData> hired = new List<StaffData>();

    private readonly List<StaffMember> members = new List<StaffMember>();

    public IReadOnlyList<StaffMember> Members => members;
    public int HourlyWages => hired.Sum(data => data.HourlyWage);
    public bool IsOpen { get; set; }   // 영업 중인가. 준비량을 고르는 데 쓴다. DayController가 알려 준다

    private void Start()
    {
        foreach (StaffData data in hired)
        {
            StaffMember member = Instantiate(memberPrefab, home.position, home.rotation, transform);
            member.Hire(data, prepTable, line);
            members.Add(member);
        }
    }

    private void Update()
    {
        foreach (StaffMember member in members)
            Tick(member, Time.deltaTime);
    }

    private void LateUpdate()
    {
        foreach (StaffMember member in members)
            member.ShowLabel(shop.CurrentZone == null, viewCamera.rotation);
    }

    // 새 날: 만들던 것, 들고 있던 통, 손질하던 재료를 제자리에 돌려준다. 줄을 비우기 전에 부른다.
    public void StartNewDay()
    {
        foreach (StaffMember member in members)
        {
            member.Job?.Cancel();
            member.EndJob();
            foreach (MakingStation station in member.Stations)
                station.Abandon();   // 다 만들어 두고 못 보낸 것
        }
    }

    // ---------- 다른 곳에서 읽는 것 ----------

    // 이 재료의 통을 가지러 갔거나 가져오는 중인가.
    public bool IsFetching(IngredientData ingredient) =>
        members.Exists(member => member.Job is CarryJob job && job.Ingredient == ingredient);

    // 직원이 들고 있는 통에 담긴 장 수.
    public int CarriedUnitsOf(IngredientData ingredient) =>
        members.Sum(member => member.Carrying != null && member.Carrying.Ingredient == ingredient ? member.Carrying.Units : 0);

    // 직원이 창고에서 꺼내 손질하는 중인 재료의 수.
    public int PreppingCountOf(IngredientData ingredient) =>
        members.Count(member => member.Job is PrepJob job && job.HasRaw && job.Ingredient == ingredient);

    // ---------- 움직이기 ----------

    private void Tick(StaffMember member, float seconds)
    {
        if (member.Job == null)
        {
            StaffJob next = FindJob(member);
            if (next == null)
            {
                member.Show("");
                return;
            }
            member.StartJob(next);
        }

        StaffJob job = member.Job;
        member.Show(job.Label);
        if (member.Goal != job.Destination)
            member.SetPath(BuildPath(member.transform.position, job.Destination));
        if (!member.HasArrived)
        {
            member.Walk(rules.WalkSpeed * seconds);
            return;
        }

        member.Face(job.Facing);
        if (job.Work(seconds))
            member.EndJob();
    }

    // 벽 너머로 갈 때는 벽 끝의 두 지점을 거친다.
    private IEnumerable<Vector3> BuildPath(Vector3 from, Vector3 to)
    {
        bool fromTable = IsTableSide(from);
        if (fromTable != IsTableSide(to))
        {
            yield return (fromTable ? tableSideCorner : fridgeSideCorner).position;
            yield return (fromTable ? fridgeSideCorner : tableSideCorner).position;
        }
        yield return to;
    }

    private bool IsTableSide(Vector3 position) =>
        Mathf.Abs(position.z - tableSideCorner.position.z) < Mathf.Abs(position.z - fridgeSideCorner.position.z);

    // ---------- 할 일 고르기 ----------

    // 일의 순서 (구현 중 결정 2026-12-16): 손님 음식이 먼저이고, 준비는 한가할 때 한다.
    private StaffJob FindJob(StaffMember member) =>
        FindJobForStuckLine(member)
        ?? FindMaking(member)
        ?? FindRestock(member)
        ?? FindTidying(member)
        ?? FindPrep(member);

    // ① 재료가 없어 멈춘 줄: 그 재료의 통을 가져온다. 백업도 없으면 그 재료부터 손질한다.
    private StaffJob FindJobForStuckLine(StaffMember member)
    {
        foreach (WorkSpot place in workSpots)
        {
            Sandwich next = line.QueueOf(place.zone).FirstUnclaimed();
            if (next == null)
                continue;
            foreach (IngredientData missing in next.MissingIn(prepTable.GetZone(place.zone)))
            {
                if (IsOnTheWay(missing))
                    continue;
                StaffJob job = TryCarry(member, missing);
                if (job == null && PrepJobsOf(missing) == 0 && CanPrep(missing))
                    job = NewPrepJob(member, missing);
                if (job != null)
                    return job;
            }
        }
        return null;
    }

    // ② 제조와 포장. 다 만들어 두고 못 보낸 것이 있으면 그것부터 보낸다.
    // 아니면 아무도 안 맡은 샌드위치가 가장 많은 구역. 같으면 가까운 구역.
    private StaffJob FindMaking(StaffMember member)
    {
        WorkSpot best = null;
        int most = 0;
        float nearest = float.MaxValue;
        foreach (WorkSpot place in workSpots)
        {
            MakingStation station = member.StationOf(place.zone);
            if (station.Current != null)
            {
                if (!line.CanSendOn(place.zone, station.Current, out _))
                    continue;
                best = place;
                break;
            }

            if (!MakeJob.CanStart(station, line))
                continue;
            int waiting = station.Queue.UnclaimedCount;
            float distance = Vector3.Distance(member.transform.position, place.spot.position);
            if (waiting < most || (waiting == most && distance >= nearest))
                continue;
            best = place;
            most = waiting;
            nearest = distance;
        }
        return best != null ? new MakeJob(member, member.StationOf(best.zone), line, rules, best.spot) : null;
    }

    // ③ 얼마 안 남은 통을 채운다. 적게 남은 것부터.
    private StaffJob FindRestock(StaffMember member)
    {
        foreach (IngredientBin low in bins.FindLowBins())
        {
            StaffJob job = IsOnTheWay(low.Ingredient) ? null : TryCarry(member, low.Ingredient);
            if (job != null)
                return job;
        }
        return null;
    }

    // ④ 오래 떠 있는 통을 치운다. (기획서 4.3)
    private StaffJob FindTidying(StaffMember member)
    {
        foreach (CarryBin bin in bins.Floating)
            if (Time.time - bin.DroppedAt >= rules.TidyAfterSeconds && !IsFetching(bin.Ingredient))
                return NewCarryJob(member, bin.Ingredient, bin);
        return null;
    }

    // ⑤ 준비량보다 백업이 적은 재료를 손질한다. 가장 적은 것부터, 같으면 더 많이 모자란 것부터.
    private StaffJob FindPrep(StaffMember member)
    {
        IngredientData best = null;
        int fewest = int.MaxValue;
        int mostShort = 0;
        foreach (PrepTarget target in rules.PrepTargets)
        {
            if (target.ingredient == null || !CanPrep(target.ingredient))
                continue;
            int ready = prep.Stock.BackupOf(target.ingredient) + prep.CountInTray(target.ingredient) + PrepJobsOf(target.ingredient);
            int missing = (IsOpen ? target.business : target.opening) - ready;
            if (missing <= 0 || ready > fewest || (ready == fewest && missing <= mostShort))
                continue;
            best = target.ingredient;
            fewest = ready;
            mostShort = missing;
        }
        return best != null ? NewPrepJob(member, best) : null;
    }

    // ---------- 고를 때 쓰는 것 ----------

    // 조리대에 넣을 수 있고 가져올 통이 있으면 나른다. 떠 있는 통이 있으면 그것을 먼저 쓴다.
    private StaffJob TryCarry(StaffMember member, IngredientData ingredient)
    {
        if (!bins.IsLowOnTable(ingredient))
            return null;
        CarryBin floating = bins.FindFloating(ingredient);
        return floating != null || prep.Stock.BackupOf(ingredient) > 0 ? NewCarryJob(member, ingredient, floating) : null;
    }

    // 누가 이미 가져오고 있는가. 플레이어가 들고 있는 통도 눈에 보이므로 기다린다.
    private bool IsOnTheWay(IngredientData ingredient) =>
        IsFetching(ingredient) || (bins.Held != null && bins.Held.Ingredient == ingredient);

    private int PrepJobsOf(IngredientData ingredient) =>
        members.Count(member => member.Job is PrepJob job && job.Ingredient == ingredient);

    private bool CanPrep(IngredientData ingredient) =>
        prep.Stock.RawOf(ingredient) > 0 && prep.FreeBackupSpace > 0 && prep.Rules.NeedsPrep(ingredient)
        && prep.CanSupply(ingredient);

    private CarryJob NewCarryJob(StaffMember member, IngredientData ingredient, CarryBin floating) =>
        new CarryJob(member, bins, ingredient, floating, fridgeSpot, SpotOf(ingredient.Zone));

    private PrepJob NewPrepJob(StaffMember member, IngredientData ingredient) =>
        new PrepJob(member, prep, rules, ingredient, fridgeSpot);

    private Transform SpotOf(ZoneType zone) => workSpots.Find(place => place.zone == zone).spot;
}
