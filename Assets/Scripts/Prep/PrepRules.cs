using System;
using System.Collections.Generic;
using UnityEngine;

// 손질 순서의 한 단계. 예: 칼 ×3
[Serializable]
public class PrepStep
{
    public PrepTool tool;
    [Min(1)] public int count = 1;
}

// 카테고리 하나의 손질 틀. 예: 야채 = 씻기 → 칼 ×3. 포장 뜯기와 담기는 자동이다.
// 순서가 비어 있으면 손질하지 않는 재료다 (치즈, 소스).
[Serializable]
public class PrepRecipe
{
    public IngredientCategory category;
    public List<PrepStep> steps = new List<PrepStep>();
}

// 재료 손질의 도구, 순서, 수치. 플레이 테스트로 조정한다. (기획서 4.5)
[CreateAssetMenu(fileName = "PrepRules", menuName = "Sandwich/Prep Rules")]
public class PrepRules : ScriptableObject
{
    private const string StepGroup = "손질";

    [SerializeField] private List<PrepTool> tools = new List<PrepTool>();
    [Tooltip("재료마다 따로 정하지 않고 카테고리 틀을 쓴다")]
    [SerializeField] private List<PrepRecipe> recipes = new List<PrepRecipe>();

    [Header("가져오기")]
    [Tooltip("냉장고에서 한 번에 가져오는 재료 수")]
    [SerializeField, Min(1)] private int carryLimit = 9;

    [Header("틀린 키 (구현 중 결정 2026-12-15)")]
    [Tooltip("틀린 키 한 번에 줄어드는 장 수")]
    [SerializeField, Min(0)] private int unitsLostPerWrongKey = 1;
    [Tooltip("아무리 틀려도 이보다 많이 줄지 않는다")]
    [SerializeField, Min(0)] private int maxUnitsLost = 6;

    [Header("창고 (TODO(임시): 발주가 생기면 손질 전 재고는 발주한 만큼이 된다)")]
    [Tooltip("창고에 두는 재료. 백업 수가 같으면 위에 있는 것부터 가져온다")]
    [SerializeField] private List<IngredientData> ingredients = new List<IngredientData>();
    [Tooltip("첫날 재고 (재료마다). 손질하지 않는 재료는 백업 냉장고에 바로 들어간다")]
    [SerializeField, Min(0)] private int startingStockPerIngredient = 3;
    [Tooltip("백업 냉장고에 들어가는 통의 수")]
    [SerializeField, Min(1)] private int backupLimit = 40;

    public IReadOnlyList<PrepTool> Tools => tools;
    public int CarryLimit => carryLimit;
    public IReadOnlyList<IngredientData> Ingredients => ingredients;
    public int StartingStockPerIngredient => startingStockPerIngredient;
    public int BackupLimit => backupLimit;

    // 손질을 마친 통에 담기는 양.
    public int UnitsAfter(IngredientData ingredient, int wrongKeys) =>
        Mathf.Max(0, ingredient.UnitsPerBin - Mathf.Min(wrongKeys * unitsLostPerWrongKey, maxUnitsLost));

    public bool HasRecipeFor(IngredientData ingredient) => RecipeOf(ingredient) != null;

    // 손질해야 쓸 수 있는가. 아니면 처음부터 백업 냉장고에 들어간다.
    public bool NeedsPrep(IngredientData ingredient) => RecipeOf(ingredient).steps.Count > 0;

    private PrepRecipe RecipeOf(IngredientData ingredient) => recipes.Find(r => r.category == ingredient.Category);

    // 재료 하나의 손질 작업서. 공통 틀 2층을 "순서대로" 모드로 쓴다.
    public WorkOrder BuildWorkOrder(IngredientData ingredient)
    {
        var lines = new List<WorkOrderLine>();
        foreach (PrepStep step in RecipeOf(ingredient).steps)
            lines.Add(new WorkOrderLine(StepGroup, step.tool, step.tool.DisplayName, step.count));

        return new WorkOrder(ingredient.DisplayName, new[] { StepGroup }, lines, inOrder: true);
    }

    public WorkEntry EntryFor(PrepTool tool) => new WorkEntry(tool.Key, tool, StepGroup, tool.DisplayName);
}
