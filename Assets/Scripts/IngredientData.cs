using UnityEngine;

public enum IngredientCategory
{
    Meat,
    Cheese,
    Vegetable,
    Sauce,
    Wrap,   // 포장: 종이로 싸기 (맨 처음)
    Side,
    Bag     // 포장: 봉투에 담기 (맨 마지막)
}

public enum ZoneType
{
    Meat,
    Vegetable,
    Packaging
}

[CreateAssetMenu(fileName = "NewIngredient", menuName = "Sandwich/Ingredient")]
public class IngredientData : ScriptableObject
{
    [SerializeField] private string displayName;
    [SerializeField] private IngredientCategory category; 
    [SerializeField] private Sprite icon;
    [SerializeField] private int price;
    [SerializeField] private int unitsPerbin = 30;
    [Tooltip("줄지 않는다 (포장지, 봉투)")]
    [SerializeField] private bool unlimited;

    public string DisplayName => displayName;
    public IngredientCategory Category => category;
    public Sprite Icon => icon;
    public int Price => price;
    public int UnitsPerBin => unitsPerbin;
    public bool IsUnlimited => unlimited;


    public ZoneType Zone => ZoneOf(category);

    // 종류 → 구역. 고기·치즈는 고기 구역(오븐 전), 야채·소스는 야채 구역(오븐 후), 사이드와 포장 재료는 포장 구역. (기획서 4.3 구역과 키)
    public static ZoneType ZoneOf(IngredientCategory category) => category switch
    {
        IngredientCategory.Meat => ZoneType.Meat,
        IngredientCategory.Cheese => ZoneType.Meat,
        IngredientCategory.Vegetable => ZoneType.Vegetable,
        IngredientCategory.Sauce => ZoneType.Vegetable,
        _ => ZoneType.Packaging
    };
}
