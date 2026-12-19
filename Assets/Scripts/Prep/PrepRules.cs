using System;
using System.Collections.Generic;
using UnityEngine;

// 손질 화면 오른쪽에 보이는 재료의 모습 하나. 그림이 없으면 글자를 보여 준다.
[Serializable]
public class PrepLook
{
    public string text;
    public Sprite sprite;   // TODO(임시): 그림은 아트 단계에서 넣는다
}

// 손질 순서의 한 단계. 예: 칼 ×3
[Serializable]
public class PrepStep
{
    public PrepTool tool;
    [Min(1)] public int count = 1;
    [Tooltip("누를 때마다 바뀌는 모습. 칸이 횟수보다 적으면 마지막 모습이 남는다")]
    public List<PrepLook> looks = new List<PrepLook>();
}

// 재료 하나의 손질 레시피. 예: 에그마요 = 삶기 → 벗기기 → 칼 ×2 → 마요 → 젓기 ×2. 포장 뜯기와 담기는 자동이다.
// 순서가 비어 있으면 손질하지 않는 재료다 (치즈, 소스).
[Serializable]
public class PrepRecipe
{
    public IngredientData ingredient;
    [Tooltip("손질을 시작하기 전 모습")]
    public PrepLook startLook = new PrepLook();
    public List<PrepStep> steps = new List<PrepStep>();
}

// 재료 손질의 도구, 레시피, 수치. 플레이 테스트로 조정한다. (기획서 4.5, 게임데이터 2.9)
[CreateAssetMenu(fileName = "PrepRules", menuName = "Sandwich/Prep Rules")]
public class PrepRules : ScriptableObject
{
    private const string StepGroup = "손질";

    [SerializeField] private List<PrepTool> tools = new List<PrepTool>();
    [Tooltip("재료마다 하나. 한 레시피 안에서 같은 도구는 한 단계로만 쓴다 (게임데이터 2.9)")]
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

    private static readonly PrepLook NoLook = new PrepLook();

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
    // 레시피가 없는 재료(빠뜨림)도 손질 없음으로 본다. 빠뜨린 것은 OnValidate와 PrepController가 알려 준다.
    public bool NeedsPrep(IngredientData ingredient)
    {
        PrepRecipe recipe = RecipeOf(ingredient);
        return recipe != null && recipe.steps.Count > 0;
    }

    // 이 재료를 손질할 때 보조 재료를 쓰는 도구들 (예: 에그마요의 마요).
    public IEnumerable<PrepTool> SupplyToolsOf(IngredientData ingredient)
    {
        PrepRecipe recipe = RecipeOf(ingredient);
        if (recipe == null)
            yield break;
        foreach (PrepStep step in recipe.steps)
            if (step.tool != null && step.tool.UsesSupply)
                yield return step.tool;
    }

    // 맞는 키를 pressed번 누른 뒤의 모습. 0이면 시작 모습.
    public PrepLook LookAfter(IngredientData ingredient, int pressed)
    {
        PrepRecipe recipe = RecipeOf(ingredient);
        if (recipe == null)
            return NoLook;

        PrepLook look = recipe.startLook;
        foreach (PrepStep step in recipe.steps)
        {
            if (pressed <= 0)
                break;
            int inStep = Mathf.Min(pressed, step.count);
            if (step.looks.Count > 0)
                look = step.looks[Mathf.Min(inStep, step.looks.Count) - 1];
            pressed -= inStep;
        }
        return look;
    }

    private PrepRecipe RecipeOf(IngredientData ingredient) => recipes.Find(r => r.ingredient == ingredient);

    // 재료 하나의 손질 작업서. 공통 틀 2층을 "순서대로" 모드로 쓴다.
    public WorkOrder BuildWorkOrder(IngredientData ingredient)
    {
        var lines = new List<WorkOrderLine>();
        foreach (PrepStep step in RecipeOf(ingredient).steps)
            lines.Add(new WorkOrderLine(StepGroup, step.tool, step.tool.DisplayName, step.count));

        return new WorkOrder(ingredient.DisplayName, new[] { StepGroup }, lines, inOrder: true);
    }

    public WorkEntry EntryFor(PrepTool tool) => new WorkEntry(tool.Key, tool, StepGroup, tool.DisplayName);

    // 한 레시피에 같은 도구가 두 단계로 있으면 작업서 줄이 겹친다 (게임데이터 2.9).
    // 재료 목록에 있는데 레시피가 없으면 알려 준다 (손질 없음으로 처리됨).
    private void OnValidate()
    {
        foreach (IngredientData ingredient in ingredients)
            if (ingredient != null && RecipeOf(ingredient) == null)
                Debug.LogWarning($"[손질] {ingredient.DisplayName}의 레시피가 없습니다. 손질 없이 백업 냉장고로 들어갑니다.", this);

        foreach (PrepRecipe recipe in recipes)
        {
            var seen = new HashSet<PrepTool>();
            foreach (PrepStep step in recipe.steps)
                if (step.tool != null && !seen.Add(step.tool))
                    Debug.LogWarning($"[손질] {(recipe.ingredient != null ? recipe.ingredient.DisplayName : "?")} 레시피에 {step.tool.DisplayName}이(가) 두 단계에 있습니다. 한 단계로 합쳐 주세요.", this);
        }
    }
}
