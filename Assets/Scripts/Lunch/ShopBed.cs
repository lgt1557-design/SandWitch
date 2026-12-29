using UnityEngine;

// 잠자리: 자면 다음 날 아침이 된다. 오늘 문을 열지 않았어도 잘 수 있다. 영업 중에는 못 잔다. (Docs/가게_초안.md 8장)
public class ShopBed : ShopSpot
{
    [SerializeField] private ShopDay day;

    public override string Hint => run.IsPreparing ? "shop.sleep.skip" : "shop.sleep";
    protected override bool CanUse => run.IsPreparing || run.IsEvening;
    protected override void Use() => day.Sleep();
}
