// 마을이 읽는 시계. 하루의 주인(가게나 날짜를 맡은 쪽)이 구현해서 Village.UseClock으로 건넨다.
public interface IVillageClock
{
    Weekday Today { get; }     // 요일 하나. 자정이 아니라 새 하루가 시작될 때 바뀐다
    int MinuteOfDay { get; }   // 0시부터 지난 분 (9:30 = 570). 자정 뒤에도 이어서 센다 (새벽 1시 = 1500)
}
