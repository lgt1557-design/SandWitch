using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 조리 직원의 몸: 바 안쪽에 서서, 아무도 안 맡은 가장 오래된 주문을 맡고, 점수로 정한 초가 지나면 바에 올린다. 누가 일하는지는 ShopDay가 알려 준다.
// 하나하나 치지 않고 시간과 확률만 잰다. 제조 라인(MakingLine)과 조리대의 타이핑은 건드리지 않는다. 충돌체가 없어서 주인공을 막지 않는다. (Docs/직원_계획.md 3장)
[DefaultExecutionOrder(15)]   // LunchRun(10)의 뒤: 같은 순간에 손이 비면 주인공이 먼저 맡는다
public class StaffCook : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private ShopStaffRules rules;
    [Tooltip("움직이는 모형. Animator에 StandIdle이 있다")]
    [SerializeField] private Animator body;
    [SerializeField] private StaffColors colors = new StaffColors();

    private LunchGuest making;   // 맡은 주문의 손님
    private float whole;         // 이번 주문을 만드는 데 걸리는 시간(초)
    private float left;          // 다 만들 때까지 남은 시간(초)

    public ShopWorker Worker { get; private set; }     // 없으면 null이고 보이지 않는다
    public Vector3 Feet => body.transform.position;
    public LunchGuest Making => making;                // 지금 누구의 것을 만드나. 없으면 null
    public float MakingFor => whole - left;            // 만들기 시작한 지 몇 초
    public float Progress => whole > 0f ? Mathf.Clamp01(MakingFor / whole) : 0f;   // 만든 만큼(0~1)

    public void Assign(ShopWorker worker)
    {
        PutDown();
        Worker = worker;
        body.gameObject.SetActive(worker != null);
        if (worker == null)
            return;
        colors.Wear(body, worker.Color);
        body.Play("StandIdle");   // 모형을 켜면 앉은 동작부터 시작한다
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
        if (Worker == null || !run.IsOpen)
            return;
        if (making == null)
        {
            making = run.Guests.NextForCook(run.AtCounter);
            if (making == null)
                return;
            run.Guests.Claim(making, OrderMaker.Staff);
            left = whole = rules.CookSecondsOf(Worker.Speed);
        }
        left -= Time.deltaTime;
        if (left > 0f)
            return;
        run.Finish(making, RightOf(making.Order.Amounts, rules.HitRateOf(Worker.Accuracy)));
        making = null;
    }

    // 주문대로 만든 비율(0~1). 재료의 종류마다 이 확률로 맞히고, 틀리면 재료 하나가 다르다
    public static float RightOf(IReadOnlyDictionary<IngredientData, int> amounts, float hitRate)
    {
        int wrong = amounts.Keys.Select(item => item.Category).Distinct().Count(_ => UnityEngine.Random.value >= hitRate);
        int total = amounts.Values.Sum();
        return total > 0 ? (float)Math.Max(0, total - wrong) / total : 1f;
    }
}
