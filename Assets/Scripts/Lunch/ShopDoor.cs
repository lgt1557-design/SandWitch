// 가게 문: 하루에 한 번 열고, 영업 중이면 닫는다. 닫으면 새 손님만 안 오고, 앉은 손님은 마저 받는다. (Docs/가게_초안.md 8장)
public class ShopDoor : ShopSpot
{
    public override string Hint => run.IsPreparing ? "prep.open" : "prep.close";
    protected override bool CanUse => run.IsPreparing || run.IsDoorOpen;

    protected override void Use()
    {
        if (run.IsPreparing)
            run.OpenShop();
        else
            run.CloseDoor();
    }
}
