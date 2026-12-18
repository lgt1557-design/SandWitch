using UnityEngine;
using UnityEngine.InputSystem;

// 손질 도구(행동) 하나: 씻기, 칼, 마요 넣기 등. 키 하나에 도구 하나. (기획서 4.5 손질 도구 기본 배치, 게임데이터 2.9)
// 보조 재료 칸(마요 등)은 누를 때 백업 냉장고의 그 재료를 쓴다.
[CreateAssetMenu(fileName = "NewPrepTool", menuName = "Sandwich/Prep Tool")]
public class PrepTool : ScriptableObject
{
    [SerializeField] private string displayName;
    [Tooltip("키보드의 물리적 위치 기준")]
    [SerializeField] private Key key;

    [Header("보조 재료 (비우면 그냥 도구)")]
    [Tooltip("손질 중에 넣는 재료. 예: 마요")]
    [SerializeField] private IngredientData supply;
    [Tooltip("재료 1통을 손질할 때 백업 냉장고에서 빼는 양")]
    [SerializeField, Min(0)] private int supplyUnits = 5;   // TODO(임시): 5회 (게임데이터 2.9)

    public string DisplayName => displayName;
    public Key Key => key;
    public IngredientData Supply => supply;
    public int SupplyUnits => supplyUnits;
    public bool UsesSupply => supply != null && supplyUnits > 0;
}
