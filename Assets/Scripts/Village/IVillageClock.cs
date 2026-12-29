// 마을이 읽는 시계. 하루의 주인(가게나 날짜를 맡은 쪽)이 구현해서 Village.UseClock으로 건넨다.
public interface IVillageClock
{
    Weekday Today { get; }     // 요일 하나
    int MinuteOfDay { get; }   // 0시부터 지난 분 (9:30 = 570)
}
