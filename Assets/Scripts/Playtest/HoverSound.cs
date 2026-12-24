using UnityEngine;
using UnityEngine.EventSystems;

// 마우스가 버튼에 올라가면 지금 조리대 스킨의 키 소리를 한 번 낸다. 버튼에 붙인다.
public class HoverSound : MonoBehaviour, IPointerEnterHandler
{
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (CounterSkins.Active != null)
            CounterSkins.Active.PlayKey();
    }
}
