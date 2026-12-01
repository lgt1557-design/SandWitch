using UnityEngine;

public enum IngredientCategory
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
    [SerializeField] private IngredientCategory category; 
    [SerializeField] private Sprite icon;
    [SerializeField] private int price;
    [SerializeField] private int unitsPerbin = 30;

    public string DisplayName => displayName;
    public IngredientCategory Category => category;
    public Sprite Icon => icon;
    public int Price => price;
    public int UnitsPerBin => unitsPerbin;


    public ZoneType Zone => category switch
    { 
        IngredientCategory.Meat => ZoneType.Meat,
        IngredientCategory.Cheese => ZoneType.Meat,
        _=> ZoneType.Vegetable
    }; 
}
