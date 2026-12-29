using System.Collections.Generic;

// 시간표를 잘못 적은 곳을 찾아 무엇이 틀렸는지 문장으로 알려 준다. 고치지는 않는다.
public static class ScheduleCheck
{
    private static readonly Weekday[] Week =
    {
        Weekday.Monday, Weekday.Tuesday, Weekday.Wednesday, Weekday.Thursday,
        Weekday.Friday, Weekday.Saturday, Weekday.Sunday
    };

    public static List<string> Problems(string villager, IReadOnlyList<DaySchedule> schedules, ICollection<string> places)
    {
        var problems = new List<string>();
        var covered = Weekday.None;   // 위에 있는 시간표들이 이미 맡은 요일
        for (int i = 0; i < schedules.Count; i++)
        {
            DaySchedule schedule = schedules[i];
            string where = $"{villager}의 {i + 1}번째 시간표({schedule.name})";

            Weekday mine = DaysOf(schedule);
            if ((mine & ~covered) == 0)
                problems.Add($"{where}: 쓰일 날이 없습니다. 같은 요일을 맡은 시간표가 위에 있습니다. 순서를 바꿔 주세요.");
            covered |= mine;

            CheckStops(where, schedule.stops, places, problems);
        }

        foreach (Weekday day in Week)
            if ((covered & day) == 0)
                problems.Add($"{villager}: {day}에 쓸 시간표가 없습니다. 요일을 고르지 않은 시간표를 맨 아래에 하나 두세요.");
        return problems;
    }

    private static Weekday DaysOf(DaySchedule schedule)
    {
        var days = Weekday.None;
        foreach (Weekday day in Week)
            if (schedule.Fits(day))
                days |= day;
        return days;
    }

    private static void CheckStops(string where, List<ScheduleStop> stops, ICollection<string> places, List<string> problems)
    {
        if (stops.Count == 0)
            problems.Add($"{where}: 줄이 하나도 없습니다.");

        for (int i = 0; i < stops.Count; i++)
        {
            ScheduleStop stop = stops[i];
            string line = $"{where} {i + 1}번째 줄({stop.hour:00}:{stop.minute:00} {stop.place})";
            if (stop.minute < 0 || stop.minute > 59 || stop.MinuteOfDay < VillageDay.Start || stop.MinuteOfDay > VillageDay.End)
                problems.Add($"{line}: 하루에 없는 시각입니다. 06:00~27:00으로 적어 주세요 (새벽 1시는 25:00).");
            if (i > 0 && stop.MinuteOfDay <= stops[i - 1].MinuteOfDay)
                problems.Add($"{line}: 바로 윗줄보다 늦은 시각이어야 합니다. 이른 시각부터 차례로 적어 주세요.");
            if (!places.Contains(stop.place ?? ""))
                problems.Add($"{line}: '{stop.place}' 장소가 없습니다. 있는 장소: {string.Join(", ", places)}");
        }
    }
}
