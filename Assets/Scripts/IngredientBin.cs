using UnityEngine.InputSystem;

public class IngredientBin
{
    public Key Key { get; }

    public IngredientData Ingredient { get; private set; }
    public int Remaining { get; private set; }


    public bool HasIngredient => Ingredient != null;
    public bool Has(int amount) => HasIngredient && (Ingredient.IsUnlimited || Remaining >= amount);
    // 보충 기준(10장 미만, 기획서 4.3)은 MakingRules 데이터에서 받는다.
    public bool CanRestock(int threshold) => HasIngredient && Remaining < threshold;

    public IngredientBin(Key key)
    {
        Key = key;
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

        if(!Ingredient.IsUnlimited)
            Remaining -= amount;
        return true;
    }

    public void Return(int amount)
    {
        if(amount >0 && !Ingredient.IsUnlimited)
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
