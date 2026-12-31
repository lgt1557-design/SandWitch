using UnityEngine;
using UnityEngine.InputSystem;

// 잠자리: 다가가서 E를 누르면 다음 날 아침이 된다. 오늘 문을 열지 않았어도 잘 수 있다. 영업 중에는 못 잔다. (Docs/가게_초안.md 8장)
// 안내는 StockDeskView가 보여 준다.
public class ShopBed : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private PlayerMover player;
    [SerializeField] private ShopDay day;
    [Tooltip("이만큼 다가오면 잘 수 있다(m)")]
    [SerializeField, Min(0.1f)] private float radius = 1.5f;   // TODO(임시)

    public bool IsHere { get; private set; }   // 주인공이 가까이 있고 지금 잘 수 있다
    public string Hint => run.IsPreparing ? "shop.sleep.skip" : "shop.sleep";   // 안내 글의 번역표 이름

    private void Update()
    {
        if (Time.timeScale == 0f)   // 일시정지. 보여 주던 안내는 그대로 두고 키만 듣지 않는다
            return;
        IsHere = (run.IsPreparing || run.IsEvening) && !run.HandsBusy && player.DistanceTo(transform.position) <= radius;
        if (IsHere && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            day.Sleep();
    }
}
