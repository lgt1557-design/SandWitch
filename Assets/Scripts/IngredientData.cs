using UnityEngine;

//재료의 종류. 구역은 이 값으로 자동 결정된다
public enum IngredientCaterory
{
    Meat,
    Cheese,
    Vegetable,
    Sauce
}

//조리대의 구역. 토스팅 전 = Meat,토스팅 후 = Vegetable.
public enum ZoneType
{
    Meat,
    Vegetable
}

//재료는 한 종류의 학생증. 게임중에 절대 변하지 않는 정보만 담는다.
[CreateAssetMenu(fileName = "NewIngredient", menuName = "SandWich/Ingredient")]
public class IngredientData : ScriptableObject
{
    [SerializeField] private string displayName; //주문서에서 보이는 이름
    [SerializeField] private IngredientCaterory category; //고기/치즈/야채/소스
    [SerializeField] private Sprite icon; // 통과 도마에 보일 그림
    [SerializeField] private int price; //커스텀 샌드위치 가격 계산용
    [SerializeField] private int unitsPerbin = 30; //새 통 하나에 들어 있는 양

    public string DisplayName => displayName;
    public IngredientCaterory Category => category;
    public Sprite Icon => icon;
    public int Price => price;
    public int UnitsPerBin => unitsPerbin;

    // 구역은 따로 저장하지 않고 종류에서 계산한다.
    // 저장하면 "고기인데 야채 구역' 같은 잘못된 조합이 생길 수 있기 때문이다.

    public ZoneType Zone => category switch
    { 
        IngredientCaterory.Meat => ZoneType.Meat,
        IngredientCaterory.Cheese => ZoneType.Meat,
        _=> ZoneType.Vegetable
    }; 
}
