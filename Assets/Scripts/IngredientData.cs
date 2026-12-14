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

[CreateAssetMenu(fileName = "NewIngredient", menuName = "Sandwich/Ingredient")]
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


    public ZoneType Zone => ZoneOf(category);

    // 종류 → 구역. 고기·치즈는 고기 구역(오븐 전), 야채·소스는 야채 구역(오븐 후). (기획서 4.3 구역과 키)
    public static ZoneType ZoneOf(IngredientCategory category) => category switch
    {
        IngredientCategory.Meat => ZoneType.Meat,
        IngredientCategory.Cheese => ZoneType.Meat,
        _ => ZoneType.Vegetable
    };
}
