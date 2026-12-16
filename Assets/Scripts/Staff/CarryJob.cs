using UnityEngine;

// 직원의 통 나르기: 백업 냉장고(또는 매장에 떠 있는 통)에서 통을 들고 조리대에 합친다. (기획서 4.3 재고와 보충)
// 조리대에 아직 많이 남아 합칠 수 없으면 백업 냉장고에 되돌려 놓는다.
public class CarryJob : StaffJob
{
    private readonly StaffMember member;
    private readonly BinCarrier bins;
    private readonly CarryBin floating;   // 주우러 가는 떠 있는 통
    private readonly bool fromFloor;      // 떠 있는 통을 주우러 가는가. 아니면 냉장고에서 꺼낸다
    private readonly Transform fridge;
    private readonly Transform table;
    private bool returning;

    public IngredientData Ingredient { get; }

    public CarryJob(StaffMember member, BinCarrier bins, IngredientData ingredient, CarryBin floating,
                    Transform fridge, Transform table)
    {
        this.member = member;
        this.bins = bins;
        this.floating = floating;
        this.fridge = fridge;
        this.table = table;
        fromFloor = floating != null;
        Ingredient = ingredient;
        Label = $"{ingredient.DisplayName} 가지러 가는 중";

        if (!fromFloor)
        {
            GoTo(fridge);
            return;
        }
        Vector3 ground = floating.transform.position;
        ground.y = 0f;
        GoTo(ground, Vector3.zero);
    }

    public override bool Work(float seconds)
    {
        if (member.Carrying == null)
            return !TryPickUp();

        if (returning)
        {
            bins.PutBack(member.Release());
            return true;
        }

        if (bins.TryPutOnTable(member.Carrying))
        {
            member.Release();
            return true;
        }
        GoBack();
        return false;
    }

    public override void Cancel()
    {
        if (member.Carrying != null)
            bins.PutBack(member.Release());
    }

    // 걸어오는 사이 플레이어가 먼저 가져갔으면 false.
    private bool TryPickUp()
    {
        CarryBin bin = fromFloor ? floating : bins.TakeFromFridge(Ingredient);
        if (bin == null || (fromFloor && !bins.TryPickUp(bin)))
            return false;

        member.Hold(bin);
        if (bins.IsLowOnTable(Ingredient))
        {
            Label = $"{Ingredient.DisplayName} 가져가는 중";
            GoTo(table);
        }
        else
        {
            GoBack();
        }
        return true;
    }

    private void GoBack()
    {
        returning = true;
        Label = $"{Ingredient.DisplayName} 되돌려 놓는 중";
        GoTo(fridge);
    }
}
