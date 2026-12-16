using System;
using System.Collections.Generic;
using UnityEngine;

// 발주 화면의 탭. 고기·야채는 조리 구역과 같은 묶음이고, 빵과 사이드는 기타다. (기획서 4.13 발주 앱)
public enum SupplyTab
{
    Meat,
    Vegetable,
    Other
}

// 발주할 수 있는 품목 하나와 원가. 재료(사이드 포함)나 빵 중 하나만 적는다.
[Serializable]
public class SupplyItem
{
    public IngredientData ingredient;
    public BreadData bread;
    [Tooltip("발주 1단위의 값. 판매가가 아니다")]
    [Min(0)] public int cost;

    public string Name => bread != null ? bread.DisplayName : ingredient.DisplayName;
    public bool IsSide => ingredient != null && ingredient.Category == IngredientCategory.Side;
    public bool IsBundle => bread != null || IsSide;   // 10개 묶음으로 판다

    public SupplyTab Tab => IsBundle ? SupplyTab.Other
        : ingredient.Zone == ZoneType.Meat ? SupplyTab.Meat : SupplyTab.Vegetable;
}

// 발주의 품목과 수치. 초기값은 임시이고 플레이 테스트로 조정한다. (기획서 4.5)
[CreateAssetMenu(fileName = "SupplyRules", menuName = "Sandwich/Supply Rules")]
public class SupplyRules : ScriptableObject
{
    [Tooltip("발주 화면에 나오는 순서대로")]
    public List<SupplyItem> items = new List<SupplyItem>();
    [Tooltip("빵·사이드 1단위에 들어 있는 개수")]
    [Min(1)] public int bundleSize = 10;
    [Tooltip("창고(냉장고·냉동고) 칸 수. 손질 전 재료 1개 = 1칸, 빵·사이드 묶음 1개 = 1칸. TODO(임시)")]
    [Min(1)] public int storageLimit = 80;
    [Tooltip("1일차 아침의 빵 (종류마다). TODO(임시)")]
    [Min(0)] public int startingBread = 40;
}
