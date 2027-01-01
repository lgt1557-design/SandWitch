using System;
using System.Collections.Generic;
using System.Linq;
using Random = UnityEngine.Random;

// 고용한 직원과 오늘의 지원자. ShopProgress가 가지고 함께 저장한다. 계약금과 시급을 내는 것은 ShopProgress가 한다.
// 고용한 사람은 언제 뽑았든 내일부터 일하고, 영업 중에 내보낸 직원은 오늘까지 일한다. 영업 중인지는 ShopDay가 알려 준다. (Docs/직원_계획.md)
public class ShopStaff
{
    private readonly List<ShopWorker> workers = new List<ShopWorker>();
    private readonly List<ShopWorker> leaving = new List<ShopWorker>();
    private readonly List<ShopWorker> joining = new List<ShopWorker>();
    private readonly List<ShopWorker> applicants = new List<ShopWorker>();

    public IReadOnlyList<ShopWorker> Workers => workers;         // 오늘 일하는 직원. 고용한 순서대로. 오늘까지인 직원도 들어 있다
    public IReadOnlyList<ShopWorker> Joining => joining;         // 내일부터 일할 사람
    public int Count => workers.Count + joining.Count;
    public IReadOnlyList<ShopWorker> Applicants => applicants;   // 오늘 아직 고용하지 않은 지원자
    public int ApplicantDay { get; private set; }                // 지원자를 뽑은 날. 0이면 뽑은 적이 없다

    public ShopStaff() { }

    public ShopStaff(ShopSaveData data)
    {
        workers.AddRange(data.staff);
        leaving.AddRange(data.leavingStaff.Distinct().Where(i => i >= 0 && i < workers.Count).Select(i => workers[i]));
        joining.AddRange(data.joiningStaff);
        applicants.AddRange(data.applicants);
        ApplicantDay = data.applicantDay;
    }

    public void SaveTo(ShopSaveData data)
    {
        data.staff = new List<ShopWorker>(workers);
        data.leavingStaff = leaving.Select(worker => workers.IndexOf(worker)).ToList();
        data.joiningStaff = new List<ShopWorker>(joining);
        data.applicants = new List<ShopWorker>(applicants);
        data.applicantDay = ApplicantDay;
    }

    public bool IsLeaving(ShopWorker worker) => leaving.Contains(worker);   // 오늘까지만 일한다
    public bool IsJoining(ShopWorker worker) => joining.Contains(worker);   // 내일부터 일한다

    // 자고 일어났다. 오늘까지이던 직원은 없고, 어제 뽑은 사람이 일을 시작한다
    public void StartNextDay()
    {
        workers.RemoveAll(IsLeaving);
        leaving.Clear();
        workers.AddRange(joining);
        joining.Clear();
    }

    // 특성이 생기기 전의 저장에서 온 사람에게도 특성을 준다. 이미 맞는 특성이 있으면 그대로다
    public void GiveTraits(ShopStaffRules rules)
    {
        foreach (ShopWorker worker in workers.Concat(joining).Concat(applicants).Where(worker => !rules.HasTraits(worker)))
            rules.GiveTraits(worker);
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
        List<ShopWorker> others = workers.Concat(joining).Concat(applicants).Where(other => other.Job == job).ToList();
        var worker = new ShopWorker(job,
                                    PickFree(rules.NamesPerJob, others.Select(other => other.NameNumber)),
                                    PickFree(rules.ColorsPerJob, others.Select(other => other.Color)),
                                    Random.Range(points.min, points.max + 1),
                                    Random.Range(points.min, points.max + 1));
        rules.GiveTraits(worker);
        return worker;
    }

    // 0부터 count - 1까지에서 아직 안 쓴 번호 하나. 다 썼으면 아무 번호나
    private static int PickFree(int count, IEnumerable<int> used)
    {
        List<int> free = Enumerable.Range(0, count).Except(used).ToList();
        return free.Count > 0 ? free[Random.Range(0, free.Count)] : Random.Range(0, count);
    }

    // 이 일을 할 사람을 몇 명 더 뽑을 수 있나. 오늘까지인 직원의 자리는 빈 것으로 센다
    public int FreeSlots(ShopJob job, int size, ShopStaffRules rules) =>
        Math.Max(0, rules.SlotsAt(job, size) - workers.Concat(joining).Count(worker => worker.Job == job && !IsLeaving(worker)));

    // 이 일의 자리에 앉은 사람을 차례대로. 오늘까지인 직원의 자리에 새 사람을 뽑았으면 그 자리에는 새 사람이 보이고, instead가 떠나는 직원이다
    public List<(ShopWorker worker, ShopWorker instead)> Seats(ShopJob job, int slots)
    {
        List<(ShopWorker worker, ShopWorker instead)> seats = workers.Concat(joining).Where(worker => worker.Job == job).Select(worker => (worker, (ShopWorker)null)).ToList();
        while (seats.Count > slots)
        {
            int left = seats.FindIndex(seat => IsLeaving(seat.worker));
            if (left < 0)
                break;
            ShopWorker newcomer = seats[seats.Count - 1].worker;
            if (IsLeaving(newcomer))   // 새 사람이 없다
                break;
            seats[left] = (newcomer, seats[left].worker);
            seats.RemoveAt(seats.Count - 1);
        }
        return seats;
    }

    // 지원자를 뽑는다. 자고 일어난 날부터 일한다. 자리와 돈은 ShopProgress.TryHire가 먼저 본다
    public void Hire(ShopWorker applicant)
    {
        if (!applicants.Remove(applicant))
            throw new ArgumentException("오늘의 지원자가 아니다", nameof(applicant));
        joining.Add(applicant);
    }

    // 소개받은 사람. 계약금 없이 내일부터 일한다. 오늘의 지원자에 같은 이름이 있으면 뺀다
    public void Welcome(ShopWorker friend)
    {
        applicants.RemoveAll(applicant => applicant.Job == friend.Job && applicant.NameNumber == friend.NameNumber);
        joining.Add(friend);
    }

    // 내보낸다. 계약금은 돌려받지 못한다. 직원이 아니거나 이미 내보냈으면 false.
    // untilTonight: 영업 중이라 오늘까지는 일한다. 아직 일을 시작하지 않은 사람은 언제나 바로 없어진다
    public bool Fire(ShopWorker worker, bool untilTonight = false)
    {
        if (joining.Remove(worker))
            return true;
        if (!workers.Contains(worker) || IsLeaving(worker))
            return false;
        if (untilTonight)
            leaving.Add(worker);
        else
            workers.Remove(worker);
        return true;
    }

    // 한 시간마다 줄 시급의 합. 오늘 일하는 직원의 것만
    public int WagesDue(ShopStaffRules rules) => workers.Sum(rules.WageOf);
}
