// 시급을 셀 시계: 문을 연 때부터 꽉 찬 시간을 센다. 다 차지 않은 시간은 세지 않으므로, 그대로 문을 닫으면 그 시간의 시급은 나가지 않는다. (Docs/가게_다음작업.md 3장)
// 저장하지 않는다: 영업하다가 끄면 문을 연 때로 돌아간다.
public class WageClock
{
    private const float HourMinutes = 60f;

    private float openedAt;
    private int counted;   // 이미 센 시간

    // minute: 0시부터 지난 분 (ShopProgress.Minute)
    public void Open(float minute)
    {
        openedAt = minute;
        counted = 0;
    }

    // 지난번에 물은 뒤로 새로 찬 시간의 수
    public int HoursUntil(float minute)
    {
        int full = (int)((minute - openedAt) / HourMinutes);
        int added = full - counted;
        counted = full;
        return added;
    }
}
