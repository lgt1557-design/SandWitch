using System;
using UnityEngine;

// 직원의 특성이 무엇을 바꾸나. 저장 파일에 숫자로 적히므로 차례를 바꾸지 않고, 새것은 맨 뒤에 더한다. (Docs/제출전_작업.md 1장 5)
public enum ShopTrait { None, Tip, Walk, Clean, Cook, Prep, Accuracy, Wage, Learn }

// 특성 한 종류: 긍정이면 얼마, 부정이면 얼마 바뀌고, 누구에게 나오나. ShopStaffRules의 표에 있다
[Serializable]
public class ShopTraitRule
{
    public ShopTrait kind;
    [Tooltip("긍정일 때 더하는 비율. 시급은 적을수록 좋아서 음수다")]
    public float good;
    [Tooltip("부정일 때 더하는 비율. 긍정보다 작게 둔다")]
    public float bad;
    public bool server;
    public bool cook;

    public ShopTraitRule(ShopTrait kind, float good, float bad, bool server, bool cook)
    {
        this.kind = kind;
        this.good = good;
        this.bad = bad;
        this.server = server;
        this.cook = cook;
    }

    public bool Suits(ShopJob job) => job == ShopJob.Server ? server : cook;
}
