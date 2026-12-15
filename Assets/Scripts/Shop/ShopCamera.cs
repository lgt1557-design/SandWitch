using DG.Tweening;
using UnityEngine;

// 낮의 카메라. 평소에는 매장 전체를 고정해서 보여 주고, 구역에 들어가면 그 앞으로 다가간다.
// (구현 중 결정 2026-12-15: 매장 전체 고정 + 짧은 이동)
public class ShopCamera : MonoBehaviour
{
    [Header("이동 중에도 입력은 받는다")]
    [Tooltip("구역에 다가가는 시간")]
    [SerializeField, Min(0f)] private float enterSeconds = 0.8f;
    [Tooltip("다가가는 모양. OutQuart = 처음에 확 가고 가까워지면 천천히")]
    [SerializeField] private Ease enterEase = Ease.OutQuart;
    [Tooltip("매장 화면으로 돌아오는 시간")]
    [SerializeField, Min(0f)] private float leaveSeconds = 0.3f;

    private Vector3 overviewPosition;
    private Quaternion overviewRotation;

    private void Awake()
    {
        overviewPosition = transform.position;
        overviewRotation = transform.rotation;
    }

    public void ShowZone(ShopZone zone) => MoveTo(zone.ViewPoint.position, zone.ViewPoint.rotation, enterSeconds, enterEase);
    public void ShowShop() => MoveTo(overviewPosition, overviewRotation, leaveSeconds, Ease.OutQuad);

    private void MoveTo(Vector3 position, Quaternion rotation, float seconds, Ease ease)
    {
        transform.DOKill();
        transform.DOMove(position, seconds).SetEase(ease);
        transform.DORotateQuaternion(rotation, seconds).SetEase(ease);
    }
}
