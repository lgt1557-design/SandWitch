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

    //TryTask함수가 언제 호출되는건지 의문. 내가 생각한건 한장씩 가져가는건데 여기서는 입력한 양만큼 가져가고있음.
    //기획단계에서 문제가 있음.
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
