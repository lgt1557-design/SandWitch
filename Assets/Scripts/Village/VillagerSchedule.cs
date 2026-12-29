using System;
using System.Collections.Generic;

// 요일. 시간표의 조건으로 쓸 때는 여러 개를 함께 고를 수 있다.
[Flags]
public enum Weekday
{
    None = 0,
    Monday = 1,
    Tuesday = 2,
    Wednesday = 4,
    Thursday = 8,
    Friday = 16,
    Saturday = 32,
    Sunday = 64
}

// 바라보는 방향. 북쪽은 장면의 +Z(파란 축)이고 시계 방향으로 45도씩 돈다.
public enum Facing
{
    North,
    NorthEast,
    East,
    SouthEast,
    South,
    SouthWest,
    West,
    NorthWest
}

// 마을의 하루: 06:00에 시작해 다음 날 새벽 03:00에 끝난다. 자정이 지나도 잠들기 전까지는 같은 날이라
// 새벽 1시는 25시로 센다. (Travellers Rest와 같은 길이)
public static class VillageDay
{
    public const int Start = 6 * 60;
    public const int End = 27 * 60;
}

// 시간표의 한 줄: 이 시각에 이 장소로 떠나고, 도착하면 이쪽을 본다.
[Serializable]
public class ScheduleStop
{
    public int hour;   // 6~27. 새벽 1시는 25
    public int minute;
    public string place;   // VillagePlace의 이름과 똑같이 적는다
    public Facing facing;

    public int MinuteOfDay => hour * 60 + minute;
}

// 하루치 시간표 하나. 요일을 고르지 않으면(None) 늘 쓸 수 있다.
[Serializable]
public class DaySchedule
{
    public string name;   // 알아보기 위한 이름 ("쉬는 날"). 규칙에는 쓰지 않는다
    public Weekday days;
    public List<ScheduleStop> stops = new List<ScheduleStop>();

    public bool Fits(Weekday today) => days == Weekday.None || (days & today) != 0;
}

// "이 요일, 이 시각이면 어디에 있어야 하나"를 답하는 계산. Unity 화면도, 지난 시각도 모른다.
// 그래서 시각을 건너뛰거나 하루 중간에 불러와도 답이 같다.
public static class VillagerSchedule
{
    // 맞는 시간표가 여럿이면 위에 있는 것을 쓴다. 첫 줄보다 이른 시각에는 첫 줄의 장소에 있다.
    // 맞는 시간표가 없으면 null.
    public static ScheduleStop StopAt(IReadOnlyList<DaySchedule> schedules, Weekday today, int minuteOfDay)
    {
        DaySchedule schedule = Of(schedules, today);
        return schedule == null ? null : StopAt(schedule.stops, minuteOfDay);
    }

    // 이 요일에 이 장소에 한 번이라도 들르나
    public static bool Visits(IReadOnlyList<DaySchedule> schedules, Weekday today, string place)
    {
        DaySchedule schedule = Of(schedules, today);
        return schedule != null && schedule.stops.Exists(stop => stop.place == place);
    }

    private static DaySchedule Of(IReadOnlyList<DaySchedule> schedules, Weekday today)
    {
        foreach (DaySchedule schedule in schedules)
            if (schedule.Fits(today))
                return schedule;
        return null;
    }

    // 시계가 흐른 것이 아니라 건너뛰었나: 날이 바뀌었거나, 뒤로 갔거나, 한 번에 limit분보다 많이 갔다.
    public static bool Skipped(Weekday lastDay, int lastMinute, Weekday today, int minuteOfDay, int limit) =>
        lastDay != today || minuteOfDay < lastMinute || minuteOfDay - lastMinute > limit;

    private static ScheduleStop StopAt(List<ScheduleStop> stops, int minuteOfDay)
    {
        if (stops.Count == 0)
            return null;

        ScheduleStop current = stops[0];
        foreach (ScheduleStop stop in stops)
        {
            if (stop.MinuteOfDay > minuteOfDay)
                break;
            current = stop;
        }
        return current;
    }
}
