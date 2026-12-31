using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 조리 직원의 몸: 바 안쪽의 발판에 서서, 아무도 안 맡은 가장 오래된 주문을 맡고, 점수로 정한 초가 지나면 바에 올린다. 누가 일하는지는 ShopDay가 알려 준다.
// 하나하나 치지 않고 시간과 확률만 잰다. 제조 라인(MakingLine)과 조리대의 타이핑은 건드리지 않는다. 충돌체가 없어서 주인공을 막지 않는다. (Docs/직원_계획.md 3장)
// 만드는 동안에는 바 위에서 섞고 톡톡 놓고(Cook), 일이 없으면 두 손을 바에 얹고 쉰다(CookRest). (Docs/이어하기/거북이동작_넘겨주기.md)
[DefaultExecutionOrder(15)]   // LunchRun(10)의 뒤: 같은 순간에 손이 비면 주인공이 먼저 맡는다
public class StaffCook : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private ShopStaffRules rules;
    [Tooltip("움직이는 모형. Animator에 Cook과 CookRest가 있다")]
    [SerializeField] private Animator body;
    [Tooltip("앞에 놓인 도마의 윗면. 만드는 샌드위치가 여기에 놓인다")]
    [SerializeField] private Transform board;
    [Tooltip("일하는 직원이 있을 때만 보이는 것 (발판, 도마)")]
    [SerializeField] private GameObject[] gear = Array.Empty<GameObject>();
    [Tooltip("일하는 직원이 있으면 치우는 것 (도마가 덮는 빵 칸의 빵)")]
    [SerializeField] private GameObject[] putAway = Array.Empty<GameObject>();
    [Tooltip("동작을 이만큼 지난 데서 시작한다(초). 둘이 똑같이 움직이지 않게 직원마다 다르게 둔다")]
    [SerializeField, Min(0f)] private float startSeconds;
    [Tooltip("쉬는 동작과 만드는 동작이 섞이는 시간(초)")]
    [SerializeField, Min(0f)] private float blendSeconds = 0.15f;   // TODO(임시)
    [SerializeField] private StaffColors colors = new StaffColors();

    private LunchGuest making;   // 맡은 주문의 손님
    private float whole;         // 이번 주문을 만드는 데 걸리는 시간(초)
    private float left;          // 다 만들 때까지 남은 시간(초)
    private bool cooking;        // 만드는 동작을 하고 있나

    public ShopWorker Worker { get; private set; }     // 없으면 null이고 보이지 않는다
    public Vector3 Feet => body.transform.position;
    public LunchGuest Making => making;                // 지금 누구의 것을 만드나. 없으면 null
    public LunchGuest LastMade { get; private set; }   // 마지막으로 다 만든 것의 손님. 만들다 놓은 것은 아니다
    public Transform Board => board;
    public float MakingFor => whole - left;            // 만들기 시작한 지 몇 초
    public float Left => left;                         // 다 만들 때까지 몇 초
    public float Progress => whole > 0f ? Mathf.Clamp01(MakingFor / whole) : 0f;   // 만든 만큼(0~1)

    public void Assign(ShopWorker worker)
    {
        PutDown();
        Worker = worker;
        body.gameObject.SetActive(worker != null);
        foreach (GameObject thing in gear)
            thing.SetActive(worker != null);
        foreach (GameObject thing in putAway)
            thing.SetActive(worker == null);
        cooking = false;
        if (worker == null)
            return;
        colors.Wear(body, worker.Color);
        body.PlayInFixedTime("CookRest", 0, startSeconds);   // 모형을 켜면 앉은 동작부터 시작한다
    }

    private void OnDisable() => PutDown();

    // 만들던 주문을 놓는다. 놓지 않으면 그 손님은 받지도 떠나지도 않아 영업이 끝나지 않는다. 어제의 손님이면 아무 일도 없다
    private void PutDown()
    {
        if (making != null)
            run.Guests.PutDown(making);
        making = null;
    }

    private void Update()
    {
        if (Worker == null)
            return;
        if (making == null && run.IsOpen)
            TakeNext();
        ShowCooking(making != null);   // 다음 주문을 맡아 본 뒤에 정한다: 이어서 만들면 동작이 끊기지 않는다
        if (making == null || !run.IsOpen)
            return;
        left -= Time.deltaTime;
        if (left > 0f)
            return;
        run.Finish(making, RightOf(making.Order.Amounts, rules.HitRateOf(Worker.Accuracy)));
        LastMade = making;
        making = null;
    }

    private void TakeNext()
    {
        making = run.Guests.NextForCook(run.AtCounter);
        if (making == null)
            return;
        run.Guests.Claim(making, OrderMaker.Staff);
        left = whole = rules.CookSecondsOf(Worker.Speed);
    }

    private void ShowCooking(bool now)
    {
        if (now == cooking)
            return;
        cooking = now;
        body.CrossFadeInFixedTime(now ? "Cook" : "CookRest", blendSeconds, 0, startSeconds);
    }

    // 주문대로 만든 비율(0~1). 재료의 종류마다 이 확률로 맞히고, 틀리면 재료 하나가 다르다
    public static float RightOf(IReadOnlyDictionary<IngredientData, int> amounts, float hitRate)
    {
        int wrong = amounts.Keys.Select(item => item.Category).Distinct().Count(_ => UnityEngine.Random.value >= hitRate);
        int total = amounts.Values.Sum();
        return total > 0 ? (float)Math.Max(0, total - wrong) / total : 1f;
    }
}
