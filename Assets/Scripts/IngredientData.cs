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
    [Tooltip("소스처럼 썰지 않고 담는 재료. 소스는 켜지 않아도 담는다. 종류를 소스로 바꾸면 구역과 채점이 달라져서 따로 적는다")]
    [SerializeField] private bool poured;
    [Tooltip("손질할 때 섞는 재료(에그마요의 마요네즈). 이미 조리대에 있는 것을 쓴다. 비우면 섞지 않는다. 담는 재료면 썰지 않고 바로 섞는다")]
    [SerializeField] private IngredientData mixWith;
    [Tooltip("덩어리 하나에 섞는 양(장)")]
    [SerializeField, Min(0)] private int mixAmount;
    [SerializeField] private Sprite icon;
    [SerializeField] private int price;
    [SerializeField] private int unitsPerbin = 30;

    public string Id => string.IsNullOrEmpty(id) ? name : id;
    public string DisplayName => displayName;
    public IngredientCategory Category => category;
    public bool IsPoured => poured || category == IngredientCategory.Sauce;   // 손질할 때 썰지 않고 담는다
    public IngredientData MixWith => mixWith;
    public int MixAmount => mixAmount;
    public bool NeedsMix => mixWith != null && mixAmount > 0;   // 손질의 끝에 다른 재료와 섞는다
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
