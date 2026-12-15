using UnityEngine;

public enum ShopZoneKind
{
    Meat,
    Vegetable,
    Packaging,   // TODO(포장 단계)
    Prep         // TODO(손질 단계): 주방 안 백업 냉장고 위가 작업대다
}

// 매장에서 E로 들어가는 자리 하나. 이 오브젝트의 위치가 서는 곳이다. (기획서 4.1)
public class ShopZone : MonoBehaviour
{
    [SerializeField] private ShopZoneKind kind;
    [SerializeField] private string displayName;
    [Tooltip("이 거리 안에 서면 E로 들어갈 수 있다")]
    [SerializeField, Min(0.1f)] private float radius = 2f;
    [Tooltip("들어갔을 때 카메라가 갈 위치와 방향")]
    [SerializeField] private Transform viewPoint;

    public ShopZoneKind Kind => kind;
    public string DisplayName => displayName;
    public float Radius => radius;
    public Transform ViewPoint => viewPoint;
}
