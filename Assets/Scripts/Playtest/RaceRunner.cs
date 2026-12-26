using UnityEngine;

// 4라운드 경주장을 달리는 3D 동물 하나 (프리팹 Characters/Hare/Hare, Turtle/Turtle).
// 어디서 무엇을 할지는 TurtleRaceView가 매 프레임 정하고, 여기서는 동작과 돌진 효과(흙먼지·속도선·회오리 선)만 맡는다.
// 동작은 Animator의 두 스위치로 바꾼다. Dash: 토끼는 쭉 뻗는 점프, 거북이는 등딱지 회전. Down: 거북이가 등딱지에 들어가 있는다.
// TODO(임시): 자는 동작과 표정이 아직 없어 토끼는 앞으로 엎어지고(flops) 거북이는 등딱지에 들어간다.
public class RaceRunner : MonoBehaviour
{
    private const float ChewSeconds = 1f;
    private static readonly int DashSwitch = Animator.StringToHash("Dash");
    private static readonly int DownSwitch = Animator.StringToHash("Down");

    [SerializeField] private Animator animator;
    [Tooltip("모형을 담은 묶음. 엎어지고, 통통해지고, 폴짝이는 것은 여기에")]
    [SerializeField] private Transform body;
    [Tooltip("켜면 잘 때 앞으로 엎어진다 (토끼)")]
    [SerializeField] private bool flops;
    [SerializeField, Min(0f)] private float height = 0.6f;
    [SerializeField, Min(1f)] private float turnSpeed = 720f;   // 1초에 도는 각도
    [Tooltip("자는 동안 머리로 보이는 뼈: 토끼는 머리, 거북이는 머리를 넣은 등딱지. 잠 방울의 꼬리가 여기에 닿는다")]
    [SerializeField] private Transform sleepingHead;
    [Tooltip("그 뼈에서 머리 한가운데까지, 몸의 위쪽으로(m). 머리뼈는 목 이음매에 있다")]
    [SerializeField, Min(0f)] private float sleepingHeadReach;
    [Tooltip("머리 한가운데에서 보이는 꼭대기까지의 높이(m)")]
    [SerializeField, Min(0f)] private float sleepingHeadTop = 0.06f;

    [Header("돌진 효과")]
    [SerializeField] private ParticleSystem dust;
    [Tooltip("돌진을 시작하고 이만큼 뒤에 먼지가 난다")]
    [SerializeField, Min(0f)] private float dustDelay;
    [SerializeField] private TrailRenderer[] streaks;
    [Tooltip("속도선이 따라 오르내릴 뼈. 비우면 바닥에 붙어 간다")]
    [SerializeField] private Transform streakBone;
    [SerializeField] private Transform streakRoot;
    [Tooltip("등딱지를 감고 도는 흰 선 (거북이만)")]
    [SerializeField] private Transform swirl;
    [Tooltip("1초에 도는 바퀴 수. 음수면 반대쪽")]
    [SerializeField] private float swirlSpeed = -2.6f;
    [Tooltip("돌진을 시작하고 이만큼 뒤에 회오리 선이 나온다 (등딱지에 들어가는 시간)")]
    [SerializeField, Min(0f)] private float swirlDelay = 0.2f;

    private float ateAgo = 99f;
    private float dashed;   // 돌진한 시간(초)
    private float lying;    // 엎어진 정도 (0~1)
    private float swirling; // 회오리 선이 나온 정도 (0~1)

    public bool Chewing => ateAgo < ChewSeconds;
    public Vector3 WordPosition => transform.position + Vector3.up * (Mathf.Lerp(height, height * 0.45f, flops ? lying : animator.GetBool(DownSwitch) ? 1f : 0f) + 0.06f);

    public Vector3 SleepingHeadTop => sleepingHead.position + body.up * sleepingHeadReach + Vector3.up * sleepingHeadTop;

    public void Eat() => ateAgo = 0f;

    // 새 라운드: 지난 판의 자세와 선을 지우고 이 자리에 선다.
    public void ResetAt(Vector3 at, Vector3 forward)
    {
        ateAgo = 99f;
        dashed = lying = swirling = 0f;
        transform.SetPositionAndRotation(at, Quaternion.LookRotation(forward));
        animator.Rebind();
        dust.Clear();
        dust.Stop();
        foreach (TrailRenderer streak in streaks)
        {
            streak.emitting = false;
            streak.Clear();
        }
        if (swirl != null)
            swirl.gameObject.SetActive(false);
    }

    // dash: 약초를 먹고 돌진한다. down: 자거나 지쳐 누웠다. stirring: 깨기 직전에 뒤척인다. cheering: 이겨서 폴짝인다.
    public void Draw(Vector3 at, Vector3 forward, bool dash, bool down, bool stirring, bool cheering)
    {
        float delta = Time.deltaTime;
        ateAgo += delta;
        dashed = dash ? dashed + delta : 0f;
        lying = Mathf.MoveTowards(lying, flops && down ? 1f : 0f, delta / 0.25f);

        transform.SetPositionAndRotation(at, Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(forward), turnSpeed * delta));
        float plump = 1f + Mathf.Max(0f, 1f - ateAgo / 0.5f) * 0.4f;
        float breath = down ? Mathf.Sin(Time.time * 2.4f) * 0.04f : 0f;
        body.localScale = new Vector3(plump, plump * (1f + (flops ? 0f : breath)), plump * (1f + (flops ? breath : 0f)));
        body.localRotation = Quaternion.Euler(lying * lying * 84f, 0f, stirring ? Mathf.Sin(Time.time * 30f) * 6f : 0f);
        // 엎어지면 배가 땅에 닿게 조금 올리고 뒤로 당겨 몸 가운데를 제자리에 둔다
        body.localPosition = new Vector3(0f, lying * height * 0.17f + (cheering ? Mathf.Abs(Mathf.Sin(Time.time * 8f)) * 0.16f : 0f), -lying * height * 0.4f);

        animator.SetBool(DashSwitch, dash);
        animator.SetBool(DownSwitch, down);
        ShowDash(dash, delta);
    }

    private void ShowDash(bool dash, float delta)
    {
        bool dusty = dashed > dustDelay;
        if (dusty && !dust.isEmitting)
            dust.Play();
        else if (!dusty && dust.isEmitting)
            dust.Stop();
        if (streakBone != null)   // 천천히 따라가야 선이 꺾이지 않는다
            streakRoot.position = new Vector3(streakRoot.position.x, Mathf.Lerp(streakRoot.position.y, streakBone.position.y, 1f - Mathf.Exp(-10f * delta)), streakRoot.position.z);
        foreach (TrailRenderer streak in streaks)
            streak.emitting = dash;

        if (swirl == null)
            return;
        swirling = Mathf.MoveTowards(swirling, dashed > swirlDelay ? 1f : 0f, delta / 0.12f);
        swirl.gameObject.SetActive(swirling > 0f);
        swirl.localScale = Vector3.one * swirling;
        swirl.Rotate(0f, swirlSpeed * 360f * delta, 0f, Space.Self);
    }
}
