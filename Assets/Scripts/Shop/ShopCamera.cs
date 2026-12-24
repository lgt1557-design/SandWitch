using DG.Tweening;
using UnityEngine;

// 낮의 카메라. 매장을 걸을 때는 플레이어를 따라다니는 쿼터뷰, 구역에 들어가면 그 앞으로 다가간다.
// 보는 방향은 씬에 놓은 카메라 방향 그대로 쓰고, 거리만 정한다. 방향이 그대로라 PlayerMover의 "↑ = 화면 위쪽"도 그대로다.
// (구현 중 결정 2026-12-18: 매장 전체 고정 → 따라다니는 쿼터뷰. 기획서 4.1)
public class ShopCamera : MonoBehaviour
{
    [SerializeField] private Transform player;
    [Tooltip("플레이어에서 카메라까지 거리(m). 20으로 정함 (구현 중 결정 2026-12-18)")]
    [SerializeField, Min(1f)] private float followDistance = 20f;
    [Tooltip("따라가는 늦음(초). 0이면 딱 붙어 다닌다. 0.2로 정함 (구현 중 결정 2026-12-18)")]
    [SerializeField, Min(0f)] private float followSmoothTime = 0.2f;

    [Header("이동 중에도 입력은 받는다")]
    [Tooltip("구역에 다가가는 시간")]
    [SerializeField, Min(0f)] private float enterSeconds = 0.8f;
    [Tooltip("다가가는 모양. OutQuart = 처음에 확 가고 가까워지면 천천히")]
    [SerializeField] private Ease enterEase = Ease.OutQuart;
    [Tooltip("매장 화면으로 돌아오는 시간")]
    [SerializeField, Min(0f)] private float leaveSeconds = 0.3f;

    [Tooltip("작업 화면에서만 안 그리는 물체. 조리대 뒤 가운데 벽처럼 작업 카메라 바로 앞을 가리는 벽 (구현 중 결정 2026-12-21)")]
    [SerializeField] private Renderer[] hiddenInZone;

    private Quaternion followRotation;
    private Vector3 velocity;
    private bool following = true;

    private Vector3 FollowPosition => player.position - followRotation * Vector3.forward * followDistance;

    private void Awake()
    {
        followRotation = transform.rotation;
        transform.position = FollowPosition;
    }

    private void LateUpdate()
    {
        if (following)
            transform.position = Vector3.SmoothDamp(transform.position, FollowPosition, ref velocity, followSmoothTime);
    }

    public void ShowZone(ShopZone zone)
    {
        following = false;
        SetHidden(true);
        MoveTo(zone.ViewPoint.position, zone.ViewPoint.rotation, enterSeconds, enterEase);
    }

    // 다가가지 않고 바로 그 구역 앞에 선다. 플레이테스트는 매장을 걷지 않으므로 처음부터 여기서 시작한다.
    public void StandAt(ShopZone zone)
    {
        following = false;
        SetHidden(true);
        transform.DOKill();
        transform.SetPositionAndRotation(zone.ViewPoint.position, zone.ViewPoint.rotation);
    }

    public void ShowShop()
    {
        SetHidden(false);
        MoveTo(FollowPosition, followRotation, leaveSeconds, Ease.OutQuad).OnComplete(() =>
        {
            velocity = Vector3.zero;
            following = true;
        });
    }

    private void SetHidden(bool hidden)
    {
        foreach (Renderer target in hiddenInZone)
            if (target != null)
                target.enabled = !hidden;
    }

    private Tween MoveTo(Vector3 position, Quaternion rotation, float seconds, Ease ease)
    {
        transform.DOKill();
        transform.DORotateQuaternion(rotation, seconds).SetEase(ease);
        return transform.DOMove(position, seconds).SetEase(ease);
    }
}
