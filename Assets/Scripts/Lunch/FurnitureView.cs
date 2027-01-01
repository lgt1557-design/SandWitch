using System;
using System.Linq;
using UnityEngine;

// 목수에게 산 가구와 장식을 보여 준다: 탁자마다 까는 천, 바 뒤 칸막이 위의 황금 샌드위치, 마녀의 방의 달 깔개. 산 다음 날부터 보인다. 보여 주기만 한다. (Docs/가구와장식_제안.md)
// 천은 탁자마다 하나이고, 꽃무늬를 사면 무늬(재질)만 바뀐다. 아직 안 산 탁자의 천은 GuestSeats가 탁자와 함께 숨긴다.
public class FurnitureView : MonoBehaviour
{
    [Serializable]
    public class Cloth
    {
        public ShopItem item;
        public Material pattern;
    }

    [Serializable]
    public class Ornament
    {
        public ShopItem item;
        [Tooltip("이 물체와 달라야 한다(꺼지면 다시 켤 수 없다)")]
        public GameObject shape;
    }

    [SerializeField] private ShopDay day;
    [Tooltip("탁자마다 깐 천")]
    [SerializeField] private Renderer[] covers = Array.Empty<Renderer>();
    [Tooltip("천의 무늬. 산 것 가운데 맨 뒤의 것이 보인다")]
    [SerializeField] private Cloth[] cloths = Array.Empty<Cloth>();
    [SerializeField] private Ornament[] ornaments = Array.Empty<Ornament>();

    private void LateUpdate()
    {
        Cloth now = cloths.LastOrDefault(cloth => day.IsInUse(cloth.item));
        foreach (Renderer cover in covers)
        {
            cover.enabled = now != null;
            if (now != null)
                cover.sharedMaterial = now.pattern;
        }
        foreach (Ornament ornament in ornaments)
            ornament.shape.SetActive(day.IsInUse(ornament.item));
    }
}
