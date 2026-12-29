using System;
using UnityEngine;

// 지금까지 번 돈이 얼마가 되면 어떤 주문이 새로 들어오는가. (Docs/가게_초안.md 8장)
[Serializable]
public class OrderUnlock
{
    [Tooltip("번역표(GameText)에서 안내를 찾는 이름. shop.order.<이름>.title / .text / .detail")]
    [SerializeField] private string id = "";
    [Tooltip("주문의 종류. 0 기본 · 2 섞인 순서 · 3 추가 재료 · 4 스페셜 · 5 그림 · 6 연타 · 7 Shift")]
    [SerializeField] private int stage;
    [Tooltip("지금까지 번 돈(브론즈)이 이만큼이 되면 다음 날부터 들어온다. 쓴 돈은 빼지 않는다")]
    [SerializeField, Min(0)] private int earned;
    [Tooltip("안내에서 차례대로 눌리는 모습을 보여 줄 키")]
    [SerializeField] private string demo = "";

    public string Id => id;
    public int Stage => stage;
    public int Earned => earned;
    public string Demo => demo;

    public OrderUnlock(string id, int stage, int earned, string demo)
    {
        this.id = id;
        this.stage = stage;
        this.earned = earned;
        this.demo = demo;
    }
}
