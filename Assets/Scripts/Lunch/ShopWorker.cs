using System;
using UnityEngine;

// 가게에서 일하는 직원 한 사람. 저장되는 값만 가진다. 점수가 무엇을 바꾸는지는 ShopStaffRules에 있다. (Docs/직원_계획.md)
[Serializable]
public class ShopWorker
{
    [SerializeField] private string name = "";
    [Tooltip("빠르기 점수. 한 번 나르는 데 걸리는 시간")]
    [SerializeField, Range(1, ShopStaffRules.MaxPoint)] private int speed = 1;
    [Tooltip("친절함 점수. 이 직원이 나른 손님의 팁")]
    [SerializeField, Range(1, ShopStaffRules.MaxPoint)] private int kindness = 1;

    public string Name => name;
    public int Speed => speed;
    public int Kindness => kindness;
}
