using UnityEngine;
using UnityEngine.InputSystem;

// 가게 문: 다가가서 Space를 누르면 문을 열고, 영업 중이면 닫는다. 닫으면 새 손님만 안 오고, 앉은 손님은 마저 받는다. (Docs/가게_초안.md 7장)
public class ShopDoor : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private PlayerMover player;
    [Tooltip("이만큼 다가오면 여닫을 수 있다(m)")]
    [SerializeField, Min(0.1f)] private float radius = 1.5f;   // TODO(임시)

    public bool IsHere { get; private set; }

    private void Update()
    {
        IsHere = (run.IsPreparing || run.IsDoorOpen) && !run.HandsBusy
              && Vector3.ProjectOnPlane(transform.position - player.transform.position, Vector3.up).magnitude <= radius;
        if (!IsHere || Keyboard.current == null || !Keyboard.current.spaceKey.wasPressedThisFrame)
            return;
        if (run.IsPreparing)
            run.OpenShop();
        else
            run.CloseDoor();
    }
}
