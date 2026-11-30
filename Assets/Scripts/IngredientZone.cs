using UnityEngine.InputSystem;
using System.Collections.Generic; //Key

//구역 하나 와 그 안의 통들
//키를 누르면 "지금 구역"에서 TryGetBin(키)로 통을 찾는다.
//재료 배치와 재료로 통 찾기 추가
public class IngredientZone 
{
    public ZoneType Type { get; }
    private readonly Dictionary<Key,IngredientBin> bins = new Dictionary<Key,IngredientBin>();
}
