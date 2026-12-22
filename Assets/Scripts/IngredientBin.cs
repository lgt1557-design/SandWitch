using System;
using UnityEngine.InputSystem;

public class IngredientBin
{
    public Key Key { get; }

    public IngredientData Ingredient { get; private set; }
    public int Remaining
    {
        get => remaining;
        private set
        {
            remaining = value;
            Changed?.Invoke();
        }
    }
    private int remaining;

    // 남은 양이 바뀌었다. 직원도 같은 통을 쓰므로, 화면은 이것을 듣고 숫자를 고친다.
    public event Action Changed;


    // 무한 통 (플레이테스트 3.3): 꺼내도 줄지 않고 늘 가득하다.
    public bool IsInfinite { get; }

    public bool HasIngredient => Ingredient != null;
    public bool Has(int amount) => HasIngredient && (IsInfinite || Remaining >= amount);
    // 보충 기준(10장 미만, 기획서 4.3)은 MakingRules 데이터에서 받는다.
    public bool CanRestock(int threshold) => HasIngredient && Remaining < threshold;

    public IngredientBin(Key key, bool isInfinite = false)
    {
        Key = key;
        IsInfinite = isInfinite;
    }

    public void Assign(IngredientData ingredient)
    {
        Ingredient = ingredient;
        Remaining = ingredient != null?ingredient.UnitsPerBin : 0;
    }

    public bool TryTake(int amount)
    {
        if(amount <= 0 || !Has(amount))
            return false;

        if (!IsInfinite)
            Remaining -= amount;
        return true;
    }

    public void Return(int amount)
    {
        if(amount >0 && !IsInfinite)
            Remaining+= amount; 
    }

    // 새 통을 합친다. 손질하다 틀린 만큼 새 통의 양이 적을 수 있다.
    public bool TryRestock(int units, int threshold)
    {
        if(!CanRestock(threshold))
            return false;

        Remaining += units;
        return true;
    }


}
