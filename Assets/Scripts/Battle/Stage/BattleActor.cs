using UnityEngine;

// 3D 무대의 인물 한 명 (불량배, 밤의 주인공). 동작을 틀기만 하고 전투 규칙은 모른다.
// 무엇을 언제 틀지는 BattleStage가 정한다. 인물마다 없는 동작(주인공의 공격 등)은 건너뛴다.
public class BattleActor : MonoBehaviour
{
    public const string Idle = "Idle", Walk = "Walk", Attack = "Attack", Release = "Release", Hit = "Hit",
                        Death = "Death", StepLeft = "StepLeft", StepRight = "StepRight", Block = "Block";
    private static readonly int AttackSpeedId = Animator.StringToHash("AttackSpeed");

    [SerializeField] private Animator animator;
    [Tooltip("공격 상태에 들어간 동작. 공격 모션 시간에 맞춰 빠르기를 바꿀 때 길이를 읽는다")]
    [SerializeField] private AnimationClip attackClip;
    [SerializeField, Min(0f)] private float fadeSeconds = 0.12f;

    public Animator Animator => animator;

    private void Reset() => animator = GetComponentInChildren<Animator>();

    public bool Has(string state) => animator != null && animator.HasState(0, Animator.StringToHash(state));

    public void Play(string state)
    {
        if (Has(state))
            animator.CrossFadeInFixedTime(state, fadeSeconds, 0);
    }

    // 공격 동작 전체가 공격 모션(피할 수 있는 시간) 안에 끝나게 빠르기를 맞춘다. (밤전투 5.3)
    public void PlayAttack(float motionSeconds)
    {
        if (attackClip != null && motionSeconds > 0f)
            animator.SetFloat(AttackSpeedId, attackClip.length / motionSeconds);
        Play(Attack);
    }

    // 설정창이 열리면 0, 디버그 속도 배율이면 그 배율로 (전투가 멈추면 동작도 멈춘다)
    public void SetSpeed(float speed)
    {
        if (animator != null)
            animator.speed = speed;
    }
}
