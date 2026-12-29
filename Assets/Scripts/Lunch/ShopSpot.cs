using UnityEngine;
using UnityEngine.InputSystem;

// 다가가서 E를 누르는 자리(가게 문, 잠자리)의 공통 부분. 무엇을 하는지는 ShopDoor와 ShopBed가 정하고, 안내는 StockDeskView가 보여 준다.
public abstract class ShopSpot : MonoBehaviour
{
    [SerializeField] protected LunchRun run;
    [SerializeField] private PlayerMover player;
    [Tooltip("이만큼 다가오면 쓸 수 있다(m)")]
    [SerializeField, Min(0.1f)] private float radius = 1.5f;   // TODO(임시)

    public bool IsHere { get; private set; }   // 주인공이 가까이 있고 지금 쓸 수 있다
    public abstract string Hint { get; }       // 안내 글의 번역표 이름
    protected abstract bool CanUse { get; }
    protected abstract void Use();

    private void Update()
    {
        IsHere = CanUse && !run.HandsBusy
              && Vector3.ProjectOnPlane(transform.position - player.transform.position, Vector3.up).magnitude <= radius;
        if (IsHere && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            Use();
    }
}
