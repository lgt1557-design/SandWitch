using System;
using System.Collections.Generic;
using System.Linq;
using Random = UnityEngine.Random;

// 고용한 직원과 오늘의 지원자. ShopProgress가 가지고 함께 저장한다. 계약금과 일당을 내는 것은 ShopProgress가 한다.
// 영업 중인지는 모른다: 문을 닫은 동안에만 고용하고 내보내는 것은 ShopDay가 지킨다. (Docs/직원_계획.md)
public class ShopStaff
{
    private readonly List<ShopWorker> workers = new List<ShopWorker>();
    private readonly List<ShopWorker> applicants = new List<ShopWorker>();

    public IReadOnlyList<ShopWorker> Workers => workers;         // 고용한 순서대로
    public IReadOnlyList<ShopWorker> Applicants => applicants;   // 오늘 아직 고용하지 않은 지원자
    public int ApplicantDay { get; private set; }                // 지원자를 뽑은 날. 0이면 뽑은 적이 없다

    public ShopStaff() { }

    public ShopStaff(ShopSaveData data)
    {
        workers.AddRange(data.staff);
        applicants.AddRange(data.applicants);
        ApplicantDay = data.applicantDay;
    }

    // 오늘의 지원자를 새로 뽑는다. 오늘 이미 뽑았으면 그대로 둔다: 껐다 켜서 다시 뽑을 수 없다.
    // size: 가게의 크기 (ShopLayout.Now)
    public void DrawApplicants(int day, int size, ShopStaffRules rules)
    {
        if (ApplicantDay == day)
            return;
        ApplicantDay = day;
        applicants.Clear();
        foreach (ShopJob job in rules.OpenJobs)
            for (int i = 0; i < rules.ApplicantsPerJob; i++)
                applicants.Add(Draw(job, rules.PointsAt(size), rules));
    }

    // 같은 일을 하는 직원, 지원자와 이름과 색이 겹치지 않게 뽑는다
    private ShopWorker Draw(ShopJob job, ShopStaffRules.PointRange points, ShopStaffRules rules)
    {
        List<ShopWorker> others = workers.Concat(applicants).Where(other => other.Job == job).ToList();
        return new ShopWorker(job,
                              PickFree(rules.NamesPerJob, others.Select(other => other.NameNumber)),
                              PickFree(rules.ColorsPerJob, others.Select(other => other.Color)),
                              Random.Range(points.min, points.max + 1),
                              Random.Range(points.min, points.max + 1));
    }

    // 0부터 count - 1까지에서 아직 안 쓴 번호 하나. 다 썼으면 아무 번호나
    private static int PickFree(int count, IEnumerable<int> used)
    {
        List<int> free = Enumerable.Range(0, count).Except(used).ToList();
        return free.Count > 0 ? free[Random.Range(0, free.Count)] : Random.Range(0, count);
    }

    // 이 일을 할 사람을 몇 명 더 뽑을 수 있나
    public int FreeSlots(ShopJob job, int size, ShopStaffRules rules) => Math.Max(0, rules.SlotsAt(size) - workers.Count(worker => worker.Job == job));

    // 지원자를 직원으로 옮긴다. 자리와 돈은 ShopProgress.TryHire가 먼저 본다
    public void Hire(ShopWorker applicant)
    {
        if (!applicants.Remove(applicant))
            throw new ArgumentException("오늘의 지원자가 아니다", nameof(applicant));
        workers.Add(applicant);
    }

    // 내보낸다. 계약금은 돌려받지 못한다. 일하는 직원이 아니면 false
    public bool Fire(ShopWorker worker) => workers.Remove(worker);

    // 문을 연 날에 줄 일당의 합
    public int WagesDue(ShopStaffRules rules) => workers.Sum(rules.WageOf);
}
