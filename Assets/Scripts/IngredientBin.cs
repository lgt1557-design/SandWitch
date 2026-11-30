using UnityEngine.InputSystem;

public class IngredientBin
{
    public const int RestockThreshold = 10;

    public Key Key { get; }

    public IngredientData Ingredient { get; private set; }
    public int Remaining { get; private set; }


    public bool HasIngredient => Ingredient != null;
    public bool CanRestock => HasIngredient && Remaining < RestockThreshold;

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

    public bool TryRestock()
    {
        if(!CanRestock)
            return false;

        Remaining += Ingredient.UnitsPerBin;
        return true;
    }


}
