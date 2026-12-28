// 조리대가 주문서일 때 통 하나가 보여 줄 것. (기획서 8장 "조리대가 주문서")
public enum BinLight
{
    None,    // 주문서 노릇을 하지 않는다: 늘 보던 통
    Off,     // 치면 안 되는 통: 어둡게
    Later,   // 칠 통이지만 아직 차례가 아니다: 회색
    Next,    // 바로 다음 차례: 빛 없이 색만
    Now,     // 지금 칠 통: 색과 빛
    Hold,    // 칠 통이지만 틀린 것부터 지워야 한다: 빛 없이 색만
    Wrong    // 잘못 넣은 통: 붉게
}

public readonly struct BinSign
{
    public BinLight Light { get; }
    public int Needed { get; }   // 넣어야 할 수. 0이면 불을 달지 않는다
    public int Right { get; }    // 맞게 넣은 수 (초록불)
    public int Wrong { get; }    // 잘못 넣은 수 (빨간불)

    public BinSign(BinLight light, int needed = 0, int right = 0, int wrong = 0)
    {
        Light = light;
        Needed = needed;
        Right = right;
        Wrong = wrong;
    }
}
