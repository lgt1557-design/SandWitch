using UnityEngine.InputSystem;
using System.Collections.Generic;

//구역 하나 와 그 안의 통들
//키를 누르면 "지금 구역"에서 TryGetBin(키)로 통을 찾는다.
//재료 배치와 재료로 통 찾기 추가
public class IngredientZone 
{
    public ZoneType Type { get; }
    private readonly Dictionary<Key,IngredientBin> bins = new Dictionary<Key,IngredientBin>();
    public IEnumerable<IngredientBin> Bins => bins.Values;

    public IngredientZone(ZoneType type, IEnumerable<Key> keys)
    {
        Type = type;
        foreach(Key key in keys)
            bins[key] = new IngredientBin(key);
    }

    public bool TryGetBin(Key key, out IngredientBin bin) => bins.TryGetValue(key, out bin);

    public bool TryGetBinOf(IngredientData ingredient, out IngredientBin found)
    {
        if (ingredient != null)//벨류와 일치하는 값이 있으면 그 통을 found에 넣고 true 반환, 없으면 null과 false 반환
        {
            foreach(IngredientBin bin in bins.Values)
            {
                if(bin.Ingredient == ingredient)
                {
                    found = bin;
                    return true;
                }
            }
        }
        found = null;
        return false;
    }
    public bool TryAssign(Key key, IngredientData ingredient, out string failReason)
    {
        if (!bins.TryGetValue(key, out IngredientBin bin))
        {
            failReason = $"{Type} 구역에 {key} 칸이 없습니다.";
            return false;
        }

        if (ingredient != null) 
        {
            if (ingredient.Zone != Type)
            {
                failReason = $"{ingredient.DisplayName}은(는) {ingredient.Zone} 구역 재료라 {Type} 구역에 넣을 수 없습니다.";
                return false;
            }

            if (TryGetBinOf(ingredient, out IngredientBin other) && other != bin)
            {
                failReason = $"{ingredient.DisplayName}은(는) 이미 {other.Key} 통에 있습니다.";
                return false;
            }
        }

        bin.Assign(ingredient);
        failReason = null;
        return true;
    }

    // 키 확장: 오른쪽으로 칸을 늘릴 때 호출.
    public void AddBin(Key key)
    {
        if (!bins.ContainsKey(key))
            bins[key] = new IngredientBin(key);
    }
}
