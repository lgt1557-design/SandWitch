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

    private CharacterController body;
    private InputAction moveAction;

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
    private void OnDisable() => moveAction.Disable();
    private void OnDestroy() => moveAction.Dispose();

    private void Update() => Move(moveAction.ReadValue<Vector2>());

    public void Move(Vector2 input)
    {
        Vector3 direction = Quaternion.Euler(0f, viewCamera.eulerAngles.y, 0f) * new Vector3(input.x, 0f, input.y);
        body.SimpleMove(direction * speed);
        if (direction != Vector3.zero)
            transform.forward = direction;
    }
}
