using UnityEngine;

public enum IngredientCategory
{
    Meat,
    Cheese,
    Vegetable,
    Sauce,
    Side = 5   // 에셋에 저장된 번호라 바꾸지 않는다. 4와 6은 없앤 포장지·봉투가 쓰던 번호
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
    [Tooltip("저장에 적는 이름. 한번 정하면 바꾸지 않는다. 비우면 에셋 이름")]
    [SerializeField] private string id = "";
    [SerializeField] private string displayName;
    [SerializeField] private IngredientCategory category; 
    [SerializeField] private Sprite icon;
    [SerializeField] private int price;
    [SerializeField] private int unitsPerbin = 30;

    public string Id => string.IsNullOrEmpty(id) ? name : id;
    public string DisplayName => displayName;
    public IngredientCategory Category => category;
    public Sprite Icon => icon;
    public int Price => price;
    public int UnitsPerBin => unitsPerbin;

    public ZoneType Zone => ZoneOf(category);

    // 종류 → 구역. 고기·치즈는 고기 구역(오븐 전), 야채·소스는 야채 구역(오븐 후), 사이드는 포장 구역. (기획서 4.3 구역과 키)
    public static ZoneType ZoneOf(IngredientCategory category) => category switch
    {
        IngredientCategory.Meat => ZoneType.Meat,
        IngredientCategory.Cheese => ZoneType.Meat,
        IngredientCategory.Vegetable => ZoneType.Vegetable,
        IngredientCategory.Sauce => ZoneType.Vegetable,
        _ => ZoneType.Packaging
    };
}
