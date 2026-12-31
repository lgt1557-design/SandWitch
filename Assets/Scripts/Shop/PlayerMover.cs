using UnityEngine;
using UnityEngine.InputSystem;

// 매장을 걷는 발. 방향키로 움직인다. 매장을 돌아다닐 때만 켠다(enabled). (기획서 4.1)
// 화면 기준으로 움직인다: 카메라가 어느 쪽을 보든 ↑는 화면 위쪽이다.
[RequireComponent(typeof(CharacterController))]
public class PlayerMover : MonoBehaviour
{
    [Tooltip("1초에 가는 거리(m). 임시값")]
    [SerializeField, Min(0f)] private float speed = 9f;
    [SerializeField] private Transform viewCamera;
    [Tooltip("걷기(Walk)·대기(Idle) 동작을 틀 주인공 모형. 비워 두면 건너뛴다")]
    [SerializeField] private Animator model;
    [Tooltip("TODO(임시): 걷는 동작의 빠르기 배율. 걷는 속도(임시 9m/s)가 동작보다 훨씬 빨라 발이 미끄러져 보여서 올려 둠")]
    [SerializeField, Min(0.1f)] private float walkAnimRate = 2f;

    private CharacterController body;
    private InputAction moveAction;
    private bool walking;

    public bool IsWalking => walking;
    public bool Held { get; set; }   // 이웃과 말하거나 문을 나서는 동안. 선 채로 방향키를 듣지 않는다

    public float SpeedRate { get; set; } = 1f;   // 걷는 빠르기에 곱하는 비율. 가게의 스킬이 정한다

    private void Awake()
    {
        body = GetComponent<CharacterController>();
        moveAction = new InputAction("ShopMove", InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/rightArrow");
    }

    private void OnEnable() => moveAction.Enable();
    private void OnDisable()
    {
        moveAction.Disable();
        SetWalking(false);   // 구역에 들어가 걷기가 꺼지면 선다
    }
    private void OnDestroy() => moveAction.Dispose();

    // 여기까지 몇 m인가. 높이는 빼고 잰다
    public float DistanceTo(Vector3 spot) => Vector3.ProjectOnPlane(spot - transform.position, Vector3.up).magnitude;

    // 걷지 않고 그 자리에 바로 선다
    public void StandAt(Transform spot)
    {
        body.enabled = false;   // 켜 둔 채로는 자리를 바로 옮길 수 없다
        transform.SetPositionAndRotation(spot.position, spot.rotation);
        body.enabled = true;
    }

    private void Update() => Move(Held ? Vector2.zero : moveAction.ReadValue<Vector2>());

    public void Move(Vector2 input)
    {
        Vector3 direction = Quaternion.Euler(0f, viewCamera.eulerAngles.y, 0f) * new Vector3(input.x, 0f, input.y);
        // SimpleMove는 가구에 비스듬히 닿아 떠 있다고 판정되면 앞의 속도를 이어 가서, 키를 놓아도 계속 미끄러졌다
        body.Move((direction * (speed * SpeedRate) + Physics.gravity) * Time.deltaTime);
        if (direction != Vector3.zero)
            transform.forward = direction;
        SetWalking(direction != Vector3.zero);
    }

    private void SetWalking(bool on)
    {
        if (model == null || on == walking)
            return;
        walking = on;
        model.speed = on ? walkAnimRate * SpeedRate : 1f;
        model.CrossFadeInFixedTime(on ? "Walk" : "Idle", 0.15f);
    }
}
