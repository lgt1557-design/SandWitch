using UnityEngine;

// 가게에서 장사하는 동안 조리대 하나를 끝낼 때마다 점수와 걸린 시간을 적는다. 모인 평균 초당 점수로 축제의 상대가 빠르기를 정한다. (Docs/공모전_스토리.md)
// 적기만 한다. 기록의 주인은 ShopProgress이고, 영업이 끝날 때 ShopDay가 함께 저장한다. 씬 Lunch에 둔다.
public class FairPaceRecorder : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private ShopDay day;
    [SerializeField] private MakingController controller;
    [Tooltip("이 시간만큼의 요즘 기록으로 평균을 낸다(초)")]
    [SerializeField, Min(1f)] private float keepSeconds = 600f;        // TODO(임시)
    [Tooltip("키 하나에 이보다 오래 걸린 조리대는 세지 않는다(초). 만들다 말고 조리대를 떠났거나 잠깐 쉰 것이다")]
    [SerializeField, Min(0.1f)] private float longestKeySeconds = 2f;   // TODO(임시)

    private void Start() => controller.ZoneSubmitted += Count;

    private void OnDestroy()
    {
        if (controller != null)
            controller.ZoneSubmitted -= Count;
    }

    private void Count(ZoneWork work)
    {
        // 이야기에서 만들어 주는 것과 강도단을 먹이는 것은 장사가 아니다
        if (!run.IsOpen || run.IsTreating || work.Seconds > work.RequiredKeys * longestKeySeconds)
            return;
        day.Progress.Pace.Add(run.Rules.Kitchen.ZonePointsOf(work), work.Seconds, keepSeconds);
    }
}
