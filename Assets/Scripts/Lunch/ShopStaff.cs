using System;
using System.Collections.Generic;
using System.Linq;
using Random = UnityEngine.Random;

// 고용한 직원과 오늘의 지원자. ShopProgress가 가지고 함께 저장한다. (Docs/직원_계획.md)
// 돈과 자리, 영업 중인지는 모른다: 고용하고 내보내도 되는지는 부르는 쪽(ShopDay)이 먼저 본다.
public class ShopStaff
{
    private static readonly ShopWorker Nobody = new ShopWorker(StaffRole.Server, 0, 0, 0, 0);   // 저장 파일의 빈자리. JsonUtility가 null을 적지 못해서 점수 0으로 적는다

    private readonly List<ShopWorker> workers = new List<ShopWorker>();
    private readonly List<ShopWorker> applicants = new List<ShopWorker>();

    public IReadOnlyList<ShopWorker> Workers => workers;         // 고용한 순서대로
    public IReadOnlyList<ShopWorker> Applicants => applicants;   // 오늘의 지원자. 자리는 그대로이고, 고용한 자리는 null
    public int ApplicantDay { get; private set; }                // 지원자를 뽑은 날. 0이면 뽑은 적이 없다

    public ShopStaff() { }

    public ShopStaff(ShopSaveData data)
    {
        workers.AddRange(data.staff);
        applicants.AddRange(data.applicants.Select(who => who.Speed == 0 ? null : who));
        ApplicantDay = data.applicantDay;
    }

    public void WriteTo(ShopSaveData data)
    {
        data.staff = new List<ShopWorker>(workers);
        data.applicants = applicants.Select(who => who ?? Nobody).ToList();
        data.applicantDay = ApplicantDay;
    }

    // 오늘의 지원자를 새로 뽑는다. 오늘 이미 뽑았으면 그대로 둔다: 껐다 켜서 다시 뽑을 수 없다.
    // shopSize: 가게의 크기 (ShopLayout.Now)
    public void Renew(int day, int shopSize, ShopStaffRules rules)
    {
        if (ApplicantDay == day)
            return;
        ApplicantDay = day;
        applicants.Clear();
        foreach (StaffRole role in rules.OpenRoles)
            for (int i = 0; i < rules.ApplicantsPerRole; i++)
                applicants.Add(Draw(role, rules.PointsAt(shopSize), rules));
    }

    // 같은 일을 하는 직원, 지원자와 이름과 색이 겹치지 않게 뽑는다
    private ShopWorker Draw(StaffRole role, ShopStaffRules.PointRange points, ShopStaffRules rules)
    {
        List<ShopWorker> others = workers.Concat(applicants).Where(other => other.Role == role).ToList();
        return new ShopWorker(role,
                              PickFree(rules.NamesPerRole, others.Select(other => other.NameId)),
                              PickFree(rules.HuesPerRole, others.Select(other => other.Hue)),
                              Random.Range(points.min, points.max + 1),
                              Random.Range(points.min, points.max + 1));
    }

    // 0부터 count - 1까지에서 아직 안 쓴 번호 하나. 다 썼으면 아무 번호나
    private static int PickFree(int count, IEnumerable<int> used)
    {
        List<int> free = Enumerable.Range(0, count).Except(used).ToList();
        return free.Count > 0 ? free[Random.Range(0, free.Count)] : Random.Range(0, count);
    }

    // 오늘의 지원자를 직원으로 옮긴다. 그 자리는 내일까지 빈다
    public void Hire(ShopWorker applicant)
    {
        int at = applicant != null ? applicants.IndexOf(applicant) : -1;
        if (at < 0)
            throw new ArgumentException("오늘의 지원자가 아니다", nameof(applicant));
        applicants[at] = null;
        workers.Add(applicant);
    }

    // 내보낸다. 계약금은 돌려받지 못한다
    public void Fire(ShopWorker worker) => workers.Remove(worker);

    // 문을 연 날에 줄 일당의 합
    public int Wages(ShopStaffRules rules) => workers.Sum(rules.WageOf);
}
