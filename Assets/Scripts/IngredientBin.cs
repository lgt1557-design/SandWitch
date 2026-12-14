using UnityEngine.InputSystem;

public class IngredientBin
{
    public Key Key { get; }

    public IngredientData Ingredient { get; private set; }
    public int Remaining { get; private set; }


    public bool HasIngredient => Ingredient != null;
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
        if(!HasIngredient || amount <= 0 || Remaining < amount)
            return false;

        Remaining -= amount;
        return true;
    }

    public void Return(int amount)
    {
        if(amount >0)
            Remaining+= amount; 
    }

    public bool TryRestock(int threshold)
    {
        if(!CanRestock(threshold))
            return false;

        Remaining += Ingredient.UnitsPerBin;
        return true;
    }


}
