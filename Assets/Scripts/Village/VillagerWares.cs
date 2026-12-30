using UnityEngine;

// 이웃이 장사하러 오는 날에만 하루 종일 펼쳐 두는 물건(마르타의 양탄자). 막는 충돌체도 함께 켜고 끈다.
// 오는 날은 따로 적지 않고 이웃의 시간표에서 읽는다: 오늘 이 장소에 들르면 오는 날이다.
public class VillagerWares : MonoBehaviour
{
    [SerializeField] private Village village;
    [SerializeField] private Villager owner;
    [SerializeField] private VillagePlace place;
    [Tooltip("켜고 끌 물건. 이 물체와 달라야 한다(꺼지면 다시 켤 수 없다)")]
    [SerializeField] private GameObject wares;

    // 주인이 지금 물건 옆에 와 있다. 오는 중이거나 저녁에 떠난 뒤에는 거짓
    public bool OwnerIsHere =>
        village.isActiveAndEnabled && owner.isActiveAndEnabled && !owner.IsWalking
        && VillagerSchedule.StopAt(owner.Data.schedules, village.Today, village.MinuteOfDay)?.place == place.PlaceName;

    private void LateUpdate() => wares.SetActive(VillagerSchedule.Visits(owner.Data.schedules, village.Today, place.PlaceName));
}
