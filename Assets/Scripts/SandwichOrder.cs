// 주문 하나. 주문 번호는 모든 단계의 영수증에 보인다. (기획서 4.3 손님과 주문)
// 사이드는 포장 구역을 만들 때 추가한다.
public class SandwichOrder
{
    public int Number { get; }
    public SandwichRecipe Recipe { get; }
    public float OrderTime { get; }   // 키오스크에서 주문한 시각. 속도 별·팁 기준

    public SandwichOrder(int number, SandwichRecipe recipe, float orderTime)
    {
        Number = number;
        Recipe = recipe;
        OrderTime = orderTime;
    }
}
