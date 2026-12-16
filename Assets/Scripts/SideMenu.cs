using System.Collections.Generic;
using UnityEngine;

// 가게에서 파는 사이드와, 손님이 몇 개를 주문할지의 확률. (기획서 4.3 손님과 주문: 0~2개, 서로 다른 종류)
[CreateAssetMenu(fileName = "SideMenu", menuName = "Sandwich/Side Menu")]
public class SideMenu : ScriptableObject
{
    [SerializeField] private List<IngredientData> sides = new List<IngredientData>();
    [Header("임시 확률 (나머지는 사이드 없음)")]
    [SerializeField, Range(0f, 1f)] private float oneSideChance = 0.4f;
    [SerializeField, Range(0f, 1f)] private float twoSidesChance = 0.2f;

    public IReadOnlyList<IngredientData> Sides => sides;

    // 손님 한 명의 사이드를 무작위로 정한다.
    public List<IngredientData> Pick()
    {
        float roll = Random.value;
        int count = roll < twoSidesChance ? 2 : roll < twoSidesChance + oneSideChance ? 1 : 0;

        var left = new List<IngredientData>(sides);
        var picked = new List<IngredientData>();
        while (picked.Count < count && left.Count > 0)
        {
            int index = Random.Range(0, left.Count);
            picked.Add(left[index]);
            left.RemoveAt(index);
        }
        return picked;
    }
}
