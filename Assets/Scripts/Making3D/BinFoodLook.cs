using System;
using System.Collections.Generic;
using UnityEngine;

// 재료마다 조리대 통 속 모습 (구현 중 결정 2026-12-21). 게임 중에 안 변하는 아트 데이터.
// 모형은 Docs/Art/모델/만들기/binfoods.py로 만든 Prop_BinFoods.fbx의 Food_food_<재료> 조각이다.
// 조각의 원점은 통의 원점이라 통 아래에 그대로 놓으면 된다. 주문서 아이콘도 이 모습으로 찍는다.
[CreateAssetMenu(menuName = "Making/Bin Food Look", fileName = "BinFoodLook")]
public class BinFoodLook : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public IngredientData ingredient;
        public Mesh mesh;
        public Sprite icon;   // 주문서 아이콘. 이 모양을 위에서 찍은 그림 (Art/UI/Icons/Ingredients)
    }

    [SerializeField] private Material material;
    [SerializeField] private List<Entry> entries = new List<Entry>();

    public Material Material => material;
    public IReadOnlyList<Entry> Entries => entries;

    public Mesh Find(IngredientData ingredient) => entries.Find(entry => entry.ingredient == ingredient)?.mesh;
    public Sprite IconOf(IngredientData ingredient) => entries.Find(entry => entry.ingredient == ingredient)?.icon;
}
