using UnityEngine;

public enum IngredientCaterory
{
    Meat,
    Cheese,
    Vegetable,
    Sauce
}

public enum ZoneType
{
    Meat,
    Vegetable
}

[CreateAssetMenu(fileName = "NewIngredient", menuName = "SandWich/Ingredient")]
public class IngredientData : ScriptableObject
{
    [SerializeField] private string displayName;
    [SerializeField] private IngredientCaterory category;
    [SerializeField] private Sprite icon;
    [SerializeField] private int price;
    [SerializeField] private int unitsPerbin = 30;

    public string DisplayName => displayName;
    public IngredientCaterory Category => category;
    public Sprite Icon => icon;
    public int Price => price;
    public int UnitsPerBin => unitsPerbin;


    public ZoneType Zone => category switch
    { 
        IngredientCaterory.Meat => ZoneType.Meat,
        IngredientCaterory.Cheese => ZoneType.Meat,
        _=> ZoneType.Vegetable
    }; 
}
