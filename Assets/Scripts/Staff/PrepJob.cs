using UnityEngine;

// 직원의 재료 손질: 손질 전 재료 하나를 손질해 백업 냉장고에 넣는다. (기획서 4.5)
// 제조처럼 시간과 확률로 계산한다. 실수하면 통에 담기는 양이 조금 줄어든다.
public class PrepJob : StaffJob
{
    private readonly StaffMember member;
    private readonly PrepController prep;
    private readonly StaffRules rules;
    private float workLeft;

    public IngredientData Ingredient { get; }
    public bool HasRaw { get; private set; }   // 창고에서 재료를 꺼내 손질하는 중

    public PrepJob(StaffMember member, PrepController prep, StaffRules rules, IngredientData ingredient, Transform spot)
    {
        this.member = member;
        this.prep = prep;
        this.rules = rules;
        Ingredient = ingredient;
        GoTo(spot);
        Label = $"{ingredient.DisplayName} 손질하러 가는 중";
    }

    public override bool Work(float seconds)
    {
        if (!HasRaw)
        {
            // 걸어오는 사이 플레이어가 가져갔거나 백업 냉장고가 찼거나 보조 재료(마요 등)가 모자라면 다른 일을 찾는다.
            if (prep.FreeBackupSpace <= 0 || !prep.CanSupply(Ingredient) || !prep.Stock.TryTakeRaw(Ingredient))
                return true;
            prep.TakeSupplies(Ingredient);
            prep.Stock.HoldSpace();
            HasRaw = true;
            workLeft = rules.PrepSeconds / member.Data.Speed;
            Label = $"{Ingredient.DisplayName} 손질하는 중";
        }

        workLeft -= seconds;
        if (workLeft > 0f)
            return false;

        int lost = Random.value < member.Data.Accuracy ? 0 : rules.PickPrepLoss();
        prep.Stock.ReturnBackup(Ingredient, Mathf.Max(0, Ingredient.UnitsPerBin - lost));
        HasRaw = false;
        return true;
    }

    public override void Cancel()
    {
        if (!HasRaw)
            return;
        prep.Stock.ReleaseTaken();
        prep.Stock.AddRaw(Ingredient, 1);   // 이미 쓴 보조 재료(마요 등)는 돌아오지 않는다
        HasRaw = false;
    }
}
