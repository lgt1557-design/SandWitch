using UnityEngine;

// 냉장고 밖에 나와 있는 통 하나. 플레이어나 직원이 들고 있거나 매장에 떠 있다. (기획서 4.3 통을 들고 있는 플레이어)
// 무엇이 몇 장 들었는지만 안다. 들고 놓는 일은 BinCarrier가 한다.
// TODO(임시): 회색 상자와 글자. 실제 모델이 생기면 프리팹만 바꾼다.
public class CarryBin : MonoBehaviour
{
    [SerializeField] private TextMesh label;

    private Transform viewCamera;

    public IngredientData Ingredient { get; private set; }
    public int Units { get; private set; }
    public float DroppedAt { get; set; }   // 매장에 떨어뜨린 시각. 직원이 오래된 통을 치울 때 본다

    public void Fill(IngredientData ingredient, int units, Transform viewCamera)
    {
        Ingredient = ingredient;
        Units = units;
        this.viewCamera = viewCamera;
        label.text = $"{ingredient.DisplayName}\n{units}";
    }

    // 작업 화면에서는 카메라가 가까워 글자가 화면을 가리므로 숨긴다.
    public void ShowLabel(bool visible) => label.gameObject.SetActive(visible);

    // 글자가 늘 화면을 바라보게 한다.
    private void LateUpdate()
    {
        if (viewCamera != null)
            label.transform.rotation = viewCamera.rotation;
    }
}
