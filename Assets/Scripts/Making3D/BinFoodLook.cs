using System;
using System.Collections.Generic;
using UnityEngine;

// 재료마다 조리대 통 속 모습 (구현 중 결정 2026-12-21). 게임 중에 안 변하는 아트 데이터.
// 모형은 Docs/Art/모델/만들기/binfoods.py로 만든 Prop_BinFoods.fbx의 Food_food_<재료> 조각이고,
// 1스테이지 재료 24개는 basicfoods_export.py로 만든 Food_Basic.fbx의 Bin_<재료> 조각이다 (2026-12-24).
// 조각의 원점은 통의 원점이라 통 아래에 그대로 놓으면 된다. 주문서 아이콘도 이 모습으로 찍는다.
[CreateAssetMenu(menuName = "Making/Bin Food Look", fileName = "BinFoodLook")]
public class BinFoodLook : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public IngredientData ingredient;
        public Mesh mesh;
        [Tooltip("비우면 공용 재질. 1스테이지 재료 24개는 새 그림체 재질을 쓴다")]
        public Material material;
        public Sprite icon;   // 주문서 아이콘. 이 모양을 위에서 찍은 그림 (Art/UI/Icons/Ingredients)
        [Tooltip("TODO(임시): 모형이 없는 재료는 비슷한 모형·아이콘에 색만 입힌다. 흰색이면 원래 색")]
        public Color tint = Color.white;
        [Tooltip("손질할 때 도마에 놓이는 덩어리와 따르는 소스의 색")]
        public Color chunkColor = Color.white;
        [Tooltip("손질할 때 도마에 놓이는 덩어리. 비우면 둥근 덩어리에 위의 색을 입힌다. 칼이 닿는 면이 원점이고 -x로 뻗는다. 길이와 두께는 1 (Prop_PrepChunks.fbx의 Chunk_<재료>)")]
        public Mesh chunkMesh;
    }

    [SerializeField] private Material material;
    [Tooltip("덩어리 모형이 함께 쓰는 재질. 비우면 모두 둥근 덩어리로 보인다")]
    [SerializeField] private Material chunkMaterial;
    [SerializeField] private List<Entry> entries = new List<Entry>();

    public Material Material => material;
    public Material ChunkMaterial => chunkMaterial;
    public IReadOnlyList<Entry> Entries => entries;

    public Material MaterialOf(Entry entry) => entry.material != null ? entry.material : material;

    public Entry Find(IngredientData ingredient) => entries.Find(entry => entry.ingredient == ingredient);
}
