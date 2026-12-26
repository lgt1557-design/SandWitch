using System;
using UnityEngine;

// 마녀가 두 손에 든 샌드위치. 받을 준비 → 잡기 → 한 입씩 베어 먹기(최대 네 입) → 남은 것 놓기의 시간표를 맡는다. 마녀 모델에 붙는다.
// 보여 주기만 한다. 몇 입 먹고 어떻게 놓을지는 TurtleRaceView가 정하고, 얼굴은 WitchView가 Face를 읽어 바꿔 끼운다.
// 동작은 받은 때부터 끝까지 한 번에 이어진다(Meal4, Toss0~3, Drop0~3, Quiet0~3: 숫자는 먹는 횟수).
// 샌드위치 자리는 뼈(Food)를 따라간다. 아래 시간은 그 동작(Docs/Art/모델/만들기/마녀3/meal.py)과 같은 값이다.
[RequireComponent(typeof(Animator))]
public class WitchMeal : MonoBehaviour
{
    public enum Leaving { Toss, Drop, Quiet }                               // 남은 것을: 동물에게 던지기, 진저리치며 버리기, 조용히 버리기
    public enum Look { None, Open, Chew, ChewOther, Swallow, Plain, Yuck }   // 먹는 동안의 얼굴

    public class Plan
    {
        public int Bites;                       // 별 개수만큼 (0~4)
        public Leaving Leaving;
        public bool Dislikes;                   // 먹고 나서 질색하는 얼굴을 한다
        public Action LastBite;                 // 마지막 한 입을 베어 문 때. 한 입도 안 먹으면 놓을 때
        public Action<SandwichModel> LetGo;     // 남은 것을 놓았다. 다 먹었으면 안 부른다. 받은 쪽이 없앤다
        public Action Done;                     // 삼키거나 놓고 난 뒤
    }

    private const int MaxBites = PlaytestRules.MaxStars;
    private const float ReachMouthOpens = 0.12f;
    private const float LiftSeconds = 0.3f;
    private const float HesitateSeconds = 0.25f;   // 안 먹을 샌드위치는 들고 잠깐 본다
    private const float BiteSeconds = 0.45f;
    private const float CutAt = 0.15f;             // 한 입에서 베어 무는 순간
    private const float ChewsPerSecond = 4.4f;
    private const float YuckBefore = 0.12f;
    private const float YuckSeconds = 1.4f;
    private const float TossAt = 0.3f;
    private const float DropAt = 0.22f;
    private const float SwallowSeconds = 0.35f;
    private const float RestSeconds = 0.45f;       // 놓고 나서 끝난 것으로 치기까지
    private const float GrabSeconds = 0.25f;       // 날아온 방향에서 손에 든 방향으로 맞추는 시간
    private const float ReachLimit = 1.5f;         // 샌드위치가 안 오면 손을 내린다
    private static readonly int Reaching = Animator.StringToHash("Reach");
    private static readonly int Sit = Animator.StringToHash("Sit");
    private static readonly int SpeedId = Animator.StringToHash("MealSpeed");

    [Tooltip("모델의 뼈: 샌드위치 바닥 가운데의 자리와 방향")]
    [SerializeField] private Transform food;
    [Tooltip("먹는 빠르기. 1이면 한 입에 0.45초, 네 입에 약 2.5초")]
    [SerializeField, Range(0.7f, 2f)] private float speed = 1f;   // TODO(임시). 더 느리면 이긴 판에서 남은 것을 던지기 전에 라운드가 끝난다 (PlaytestRules의 lastChewSeconds)

    public bool Busy => reaching || plan != null;   // 받으려고 손을 내민 때부터 다 먹고 놓을 때까지
    public event Action Bitten;   // 한 입 베어 물었다 (소리)

    private Animator animator;
    private Plan plan;             // 먹는 중이 아니면 null
    private SandwichModel held;    // 손에 든 것. 다 먹었거나 놓았으면 null
    private float clock;           // 잡은 뒤의 시간. 손을 내미는 중이면 내민 뒤의 시간
    private bool reaching;
    private int cut;               // 지금까지 베어 문 횟수
    private bool lastBitten;
    private float outward;         // 모형의 어느 쪽 끝이 입에서 먼가 (+1이면 x가 큰 쪽)
    private Vector3 caughtAt;
    private Quaternion caughtTurn;

    private float BitesFrom => LiftSeconds + (plan.Bites == 0 ? HesitateSeconds : 0f);
    private float BitesTo => BitesFrom + plan.Bites * BiteSeconds;
    private bool EatsAll => plan.Bites >= MaxBites;
    private float LetGoTime => BitesTo + (plan.Leaving == Leaving.Toss ? TossAt : DropAt);

    public Look Face
    {
        get
        {
            if (reaching)
                return clock < ReachMouthOpens ? Look.None : Look.Open;
            if (plan == null)
                return Look.None;
            float after = clock - BitesTo;
            if (plan.Dislikes && (after >= 0f || plan.Bites == 0 && after >= -YuckBefore))
                return after < YuckSeconds ? Look.Yuck : Look.Plain;
            if (clock < BitesFrom)
                return Look.Plain;
            if (after >= 0f)
                return EatsAll && after < SwallowSeconds ? Look.Swallow : Look.Plain;
            float bite = Mathf.Repeat(clock - BitesFrom, BiteSeconds);
            return bite < CutAt ? Look.Open : Mathf.Repeat(bite * ChewsPerSecond, 1f) < 0.5f ? Look.Chew : Look.ChewOther;
        }
    }

    private void Awake() => animator = GetComponent<Animator>();

    // 샌드위치가 날아오기 시작했다. 아직 먹는 중이면 남은 입을 건너뛰고 바로 손을 비운다.
    public void Reach()
    {
        Hurry();
        reaching = true;
        clock = 0f;
        Play(Reaching, 0.08f);
    }

    // 샌드위치가 손에 닿았다. 이제부터 이 모형은 여기서 맡는다.
    public void Eat(SandwichModel sandwich, Plan next)
    {
        Hurry();
        reaching = false;
        plan = next;
        held = sandwich;
        held.Holder = this;
        clock = 0f;
        cut = 0;
        lastBitten = false;
        held.transform.GetPositionAndRotation(out caughtAt, out caughtTurn);
        outward = Vector3.Dot(held.transform.right, transform.forward) >= 0f ? 1f : -1f;
        string kind = EatsAll ? "Meal" : plan.Leaving.ToString();
        Play(Animator.StringToHash(kind + plan.Bites), 0.05f);
    }

    // 먹던 것을 없애고 가만히 앉는다 (라운드가 끝나거나 그만둘 때). 아무것도 알리지 않는다.
    public void Stop()
    {
        if (held != null)
            Destroy(held.gameObject);
        held = null;
        if (!reaching && plan == null)
            return;
        reaching = false;
        plan = null;
        animator.CrossFadeInFixedTime(Sit, 0.15f, 0);
    }

    private void Play(int state, float blend)
    {
        animator.SetFloat(SpeedId, speed);
        animator.CrossFadeInFixedTime(state, blend, 0, 0f);
    }

    // 남은 일을 한꺼번에 끝낸다
    private void Hurry()
    {
        if (plan == null)
            return;
        clock = BitesTo + 10f;
        Follow();
    }

    // 손은 Animator가 움직인 뒤에 읽는다
    private void LateUpdate()
    {
        if (!reaching && plan == null)
            return;
        clock += Time.deltaTime * speed;
        if (!reaching)
            Follow();
        else if (clock > ReachLimit)
            Stop();
    }

    private void Follow()
    {
        Plan now = plan;   // 알림을 받은 쪽이 멈추거나 새로 시작할 수도 있다
        int bitten = Mathf.Clamp(Mathf.FloorToInt((clock - BitesFrom - CutAt) / BiteSeconds) + 1, 0, plan.Bites);
        if (bitten > cut && held != null)
        {
            cut = bitten;
            held.SetBites((float)cut / MaxBites, outward);
            Bitten?.Invoke();
        }
        if (held != null)
            Hold();
        if (!lastBitten && (plan.Bites > 0 ? cut == plan.Bites : clock >= LetGoTime))
        {
            lastBitten = true;
            if (EatsAll)
            {
                Destroy(held.gameObject);
                held = null;
            }
            now.LastBite?.Invoke();
        }
        if (plan == now && held != null && clock >= LetGoTime)
        {
            SandwichModel rest = held;
            held = null;
            now.LetGo(rest);
        }
        if (plan == now && clock >= (EatsAll ? BitesTo : LetGoTime) + RestSeconds && (!now.Dislikes || clock >= BitesTo + YuckSeconds))
        {
            plan = null;
            now.Done?.Invoke();
        }
    }

    // 뼈의 오른쪽(x)은 입 쪽, 앞(z)은 빵 윗면 쪽이다. 베어 문 만큼 입 쪽으로 당겨 든다.
    private void Hold()
    {
        Vector3 away = -food.right;
        Quaternion turn = Quaternion.LookRotation(Vector3.Cross(away * outward, food.forward), food.forward);
        Vector3 at = food.position - away * (SandwichModel.Length * cut / MaxBites * held.transform.lossyScale.x);
        float grabbed = Mathf.SmoothStep(0f, 1f, clock / GrabSeconds);
        held.transform.SetPositionAndRotation(Vector3.Lerp(caughtAt, at, grabbed), Quaternion.Slerp(caughtTurn, turn, grabbed));
    }
}
