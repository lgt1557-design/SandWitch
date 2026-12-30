using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 평판이 얼마가 되면 무엇이 새로 열리는가. 메뉴를 열거나 주문의 종류를 연다. 한 줄로 차례차례 열린다. (Docs/가게_초안.md 9장)
// 메뉴의 재료는 적지 않는다. 메뉴에서 읽는다 (OpenGoods).
[Serializable]
public class ShopStep
{
    [Tooltip("주문이면 번역표(GameText)에서 안내를 찾는 이름: shop.order.<이름>.title / .text / .detail")]
    [SerializeField] private string id = "";
    [Tooltip("평판이 이만큼이 되면 열린다. 메뉴의 재료는 바로 팔고, 새 주문은 다음 날부터 들어온다")]
    [SerializeField, Min(0)] private int reputation;
    [Tooltip("새로 파는 메뉴. 비어 있으면 주문의 종류를 여는 단계다")]
    [SerializeField] private List<SandwichRecipe> menus = new List<SandwichRecipe>();
    [Tooltip("여는 주문의 종류. 0 기본 · 2 섞인 순서 · 3 추가 재료 · 4 스페셜 · 5 그림 · 6 연타 · 7 Shift")]
    [SerializeField] private int stage;
    [Tooltip("주문의 안내에서 차례대로 눌리는 모습을 보여 줄 키")]
    [SerializeField] private string demo = "";

    public string Id => id;
    public int Reputation => reputation;
    public IReadOnlyList<SandwichRecipe> Menus => menus;
    public bool IsOrder => menus.Count == 0;
    public int Stage => stage;
    public string Demo => demo;
    public string Title => IsOrder ? GameText.Get($"shop.order.{id}.title") : string.Join(", ", menus.Select(menu => GameText.Name(menu.DisplayName)));   // 화면에 나오는 이름
}
