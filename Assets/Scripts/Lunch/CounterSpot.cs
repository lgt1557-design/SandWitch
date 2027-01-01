using UnityEngine;

// 조리대 앞의 자리. 여기에 서면 바로 만들기 시작하고, 방향키로 걸어 나가면 손을 뗀다. 따로 누르는 키는 없다.
// 조리대는 화면 가운데에 나오고 (CounterPanel), 서 있는 동안 카메라가 뒤로 물러난다 (AreaCamera). (Docs/가게_초안.md 7장)
public class CounterSpot : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private PlayerMover player;
    [Tooltip("이만큼 다가오면 조리대에 선다(m)")]
    [SerializeField, Min(0.1f)] private float enterRadius = 0.9f;    // TODO(임시)
    [Tooltip("이만큼 멀어지면 조리대를 떠난다(m). 오른손이 방향키를 살짝 스친 정도로는 떠나지 않게 더 넓다")]
    [SerializeField, Min(0.1f)] private float leaveRadius = 1.3f;    // TODO(임시)
    [Tooltip("조리대 앞에서 손을 놓으면 한가운데로 돌아가는 빠르기(m/초)와 돌아서는 빠르기(도/초)")]
    [SerializeField, Min(0f)] private float settleSpeed = 3f;        // TODO(임시)
    [SerializeField, Min(0f)] private float turnSpeed = 720f;        // TODO(임시)

    private CharacterController body;

    private void Awake() => body = player.GetComponent<CharacterController>();

    private void Update()
    {
        player.enabled = run.IsWorking && !run.HandsBusy && !run.IsFeasting;   // 정산에서, 그리고 재료를 썰거나 강도단을 먹이는 동안에는 걷지 않는다
        if (!run.IsWorking)
            return;

        Vector3 offset = Vector3.ProjectOnPlane(transform.position - player.transform.position, Vector3.up);
        bool near = offset.magnitude <= (run.AtCounter ? leaveRadius : enterRadius);
        if (near && !run.AtCounter)
            run.StepUp();
        else if (!near && run.AtCounter)
            run.StepAway();

        if (!near || player.IsWalking)
            return;
        body.Move(Vector3.ClampMagnitude(offset, settleSpeed * Time.deltaTime));
        player.transform.rotation = Quaternion.RotateTowards(player.transform.rotation, transform.rotation, turnSpeed * Time.deltaTime);
    }
}
