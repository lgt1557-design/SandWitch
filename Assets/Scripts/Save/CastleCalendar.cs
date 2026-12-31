using System;
using System.Collections.Generic;
using System.Linq;

// 하인이 온 까닭. 이름이 번역표의 이름(castle.invite.ask.까닭)이다
public enum ServantReason
{
    First,     // 아직 답을 들은 적이 없다
    Refused,   // 성에 간 적은 없고, 거절했거나 떠나지 못했다
    Lost,      // 지난번에 졌다
    Weekly     // 지난번에 이겼다. 7일마다
}

// 성에 다녀오는 일의 기록: 하인이 언제 오나, 언제 떠나나, 지난번에 이겼나, 최근에 장사한 날의 벌이. ShopProgress가 가지고 함께 저장한다.
// 수치는 CastleSchedule이, 돈의 계산은 CastlePay가 맡는다.
public class CastleCalendar
{
    private const int KeptDays = 3;   // 벌이를 적어 두는 날의 수 (사용자, 2026-12-31)

    private readonly List<int> earnings = new List<int>();   // 최근에 장사한 날마다 번 돈. 오래된 것부터. 성에 다녀온 날은 없다
    private readonly HashSet<string> guides = new HashSet<string>();   // 성에서 이미 본 안내. 다음에 가면 다시 나오지 않는다
    private int servantDay;                                  // 하인이 이날 저녁부터 온다. 0이면 아직 정해지지 않았다(처음 오는 날)

    public bool HasWon { get; private set; }    // 한 번이라도 성공했다
    public bool WonLast { get; private set; }   // 지난번에 이겼다
    public int TripDay { get; private set; }    // 성에 가기로 한 날. 0이면 없다
    public int BestDay => earnings.Count > 0 ? earnings.Max() : 0;   // 최근 사흘 가운데 가장 많이 번 날에 번 돈 (브론즈)

    public IEnumerable<string> Guides => guides;
    public bool HasVisited => HasWon || guides.Count > 0;   // 안내는 성에서 돌아올 때만 적히고, 한 번 가면 적어도 하나는 적힌다 (CastleVisit)
    // 진 뒤에 거절한 것은 저장에서 가릴 수 없다. 다시 갈 때까지 진 뒤의 말을 한다
    public ServantReason Reason => HasVisited ? (WonLast ? ServantReason.Weekly : ServantReason.Lost) : servantDay > 0 ? ServantReason.Refused : ServantReason.First;

    public CastleCalendar() { }

    public CastleCalendar(ShopSaveData data)
    {
        HasWon = data.castleWon;
        WonLast = data.castleWonLast;
        TripDay = Math.Max(0, data.castleTripDay);
        servantDay = Math.Max(0, data.castleServantDay);
        if (data.recentEarnings != null)
            earnings.AddRange(data.recentEarnings.Select(earned => Math.Max(0, earned)).TakeLast(KeptDays));
        if (data.castleGuides != null)
            guides.UnionWith(data.castleGuides);
        int tradedDays = data.traded ? data.day : data.day - 1;
        if (data.version < 13 && data.totalEarned > 0 && tradedDays > 0)
            earnings.Add(data.totalEarned / tradedDays);   // 옛 저장에는 날마다의 벌이가 없어 평균으로 어림한다
    }

    public void SaveTo(ShopSaveData data)
    {
        data.castleWon = HasWon;
        data.castleWonLast = WonLast;
        data.castleTripDay = TripDay;
        data.castleServantDay = servantDay;
        data.recentEarnings = new List<int>(earnings);
        data.castleGuides = new List<string>(guides);
    }

    // 하루 장사를 마쳤다. earned: 그날 번 돈 (영수증의 합계)
    public void RecordDay(int earned)
    {
        earnings.Add(Math.Max(0, earned));
        if (earnings.Count > KeptDays)
            earnings.RemoveAt(0);
    }

    // 이날 저녁에 하인이 와 있나. 답을 듣지 못하면 다음 저녁에 또 온다
    public bool ServantComes(int day, CastleSchedule schedule) =>
        TripDay == 0 && day >= (servantDay > 0 ? servantDay : schedule.FirstDay) && !(HasWon && schedule.Avoids(ShopProgress.WeekdayOf(day)));

    // 초대를 받아들였다. 다음 날 아침에 떠난다
    public void Accept(int today) => TripDay = today + 1;

    public void Refuse(int today, CastleSchedule schedule) => servantDay = HasWon ? NextVisit(today, schedule) : today + schedule.DaysAfterRefusal;

    public void LearnGuides(IEnumerable<string> seen) => guides.UnionWith(seen);

    // 성에서 돌아왔다
    public void Return(int today, bool won, CastleSchedule schedule)
    {
        TripDay = 0;
        WonLast = won;
        HasWon |= won;
        servantDay = HasWon ? NextVisit(today - 1, schedule) : PutOff(today + schedule.DaysAfterLoss, schedule);   // 하인은 떠나기 전날 저녁에 왔다
    }

    // 가기로 한 날에 떠나지 못했다. 하인이 그날 저녁에 다시 온다
    public void Miss()
    {
        servantDay = TripDay;
        TripDay = 0;
    }

    private static int NextVisit(int lastVisit, CastleSchedule schedule) => PutOff(lastVisit + schedule.DaysBetween, schedule);

    // 피하는 요일이면 다음 날로 미룬다
    private static int PutOff(int day, CastleSchedule schedule)
    {
        for (int tries = 0; tries < 7 && schedule.Avoids(ShopProgress.WeekdayOf(day)); tries++)
            day++;
        return day;
    }
}
