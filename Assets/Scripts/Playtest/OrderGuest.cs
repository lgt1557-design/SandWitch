using System;
using UnityEngine;

// 끝없는 배고픔의 손님 하나: 어떤 종류의 주문을 하러 오고, 벌레를 데려오나. (스테이지 기획서 4장 "손님")
// 게임 중에 안 바뀐다. 규칙표(EndlessRules)에 둔다.
[Serializable]
public class OrderGuest
{
    [Tooltip("누구인지 알아보는 이름 (화면에는 안 나온다)")]
    [SerializeField] private string id = "";
    [Tooltip("이 손님이 하는 주문의 종류. 번호는 라운드의 주문 종류와 같다 (0 기본 · 2 섞인 순서 · 5 그림 ...)")]
    [SerializeField] private int[] stages = Array.Empty<int>();
    [Tooltip("조리대를 새로 맡을 때 이 손님의 벌레가 주문서에 올 확률 (0~1)")]
    [SerializeField, Range(0f, 1f)] private float bugChance;
    [SerializeField] private Sprite art;   // TODO(임시): 자리를 보려고 간단히 그린 그림

    public string Id => id;
    public float BugChance => bugChance;
    public Sprite Art => art;
    public bool Orders(int stage) => Array.IndexOf(stages, stage) >= 0;

    public OrderGuest(string id, float bugChance, params int[] stages)
    {
        this.id = id;
        this.bugChance = bugChance;
        this.stages = stages;
    }
}
