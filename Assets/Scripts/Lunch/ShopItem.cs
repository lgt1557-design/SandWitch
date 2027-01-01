using System;
using UnityEngine;

// 목수가 고치는 곳. 고치기 전에는 낡은 모습이다 (ShopLayout)
[Flags]
public enum ShopPart { None = 0, Floor = 1, Walls = 2 }

// 꾸미는 곳. 산 물건은 FurnitureView가 보여 준다. Room은 마녀의 방
public enum ShopDecor { None, Tables, Wall, Room }

// 마을에서 파는 물건 하나(ItemShop). 게임 중에 안 바뀐다. 이름과 설명은 번역표의 shop.item.{id}.name / .text 에 있다.
[CreateAssetMenu(menuName = "SandWitch/Shop Item")]
public class ShopItem : ScriptableObject
{
    [Tooltip("저장 파일에 적히는 이름. 한번 정하면 바꾸지 않는다")]
    [SerializeField] private string id;
    [SerializeField, Min(0)] private int price;
    [SerializeField] private Sprite picture;

    [Header("가지고 있으면")]
    [Tooltip("팁의 최대 비율에 더한다 (LunchRules의 maxTip이 0.5일 때 0.2를 더하면 값의 70%까지 받는다)")]
    [SerializeField, Range(0f, 1f)] private float extraTip;
    [Tooltip("쌓이는 평판에 더하는 비율. 0.2면 20% 더 쌓인다")]
    [SerializeField, Range(0f, 1f)] private float extraReputation;
    [Tooltip("늘어나는 탁자. 자리(GuestSeats)의 앞에서부터 차례로 놓인다")]
    [SerializeField, Min(0)] private int tables;
    [Tooltip("가게가 커지는 단계 수 (ShopLayout의 크기)")]
    [SerializeField, Min(0)] private int wider;
    [Tooltip("고쳐지는 곳. 고치기 전에는 낡은 모습으로 보인다")]
    [SerializeField] private ShopPart repairs;
    [Tooltip("가구와 장식. 탁자마다 까는 천이면 Tables, 벽 위에 놓는 것이면 Wall, 마녀의 방에 놓는 것이면 Room")]
    [SerializeField] private ShopDecor decor;

    public string Id => id;
    public int Price => price;
    public Sprite Picture => picture;
    public float ExtraTip => extraTip;
    public float ExtraReputation => extraReputation;
    public int Tables => tables;
    public int Wider => wider;
    public ShopPart Repairs => repairs;
    public ShopDecor Decor => decor;
    public bool ImprovesShop => wider > 0 || repairs != ShopPart.None || decor != ShopDecor.None;   // 가게 자체를 고치거나 넓히거나 꾸미는 것. 영수증이 그 몫을 "가게 덕분"으로 적는다
    public string Name => GameText.Get($"shop.item.{id}.name");
    public string Description => GameText.Get($"shop.item.{id}.text");
}
