using UnityEngine;

// TODO(임시): 시험용 시계. 하루의 주인이 생기면 그쪽이 IVillageClock을 구현하고 이 파일은 지운다.
// Play 중에 Inspector에서 요일과 시각을 바꾸면 건너뛴 것과 같다.
public class VillageTestClock : MonoBehaviour, IVillageClock
{
    [SerializeField] private Village village;
    [Tooltip("하나만 고른다")]
    [SerializeField] private Weekday today = Weekday.Monday;
    [Tooltip("0시부터 지난 분 (9:30 = 570, 새벽 1시 = 1500)")]
    [SerializeField, Range(VillageDay.Start, VillageDay.End)] private float minuteOfDay = VillageDay.Start;
    [Tooltip("1초에 흐르는 게임 속 분. 1이면 하루가 21분이다 (Travellers Rest와 같음)")]
    [SerializeField, Min(0f)] private float minutesPerSecond = 1f;

    public Weekday Today => today;
    public int MinuteOfDay => (int)minuteOfDay;

    private void Start() => village.UseClock(this);

    // 하루의 끝에서 멈춘다. 다음 날로 넘기는 것은 하루의 주인이 할 일이다.
    private void Update() => minuteOfDay = Mathf.Min(VillageDay.End, minuteOfDay + minutesPerSecond * Time.deltaTime);
}
