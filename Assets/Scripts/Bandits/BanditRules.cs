using UnityEngine;

// 강도단 먹이기의 규칙표. 게임 중에 안 바뀐다. 먹이는 규칙은 BanditFeast가, 주문과 칸은 가게의 것(LunchRules)을 그대로 쓴다.
[CreateAssetMenu(fileName = "BanditRules", menuName = "SandWitch/Bandit Rules")]
public class BanditRules : ScriptableObject
{
    [SerializeField] private BanditNumbers numbers = new BanditNumbers();
    [Tooltip("조리대를 새로 맡을 때마다 주문서에 벌레가 올 확률 (0~1). 벌레가 하는 일은 숲의 규칙표를 따른다")]
    [SerializeField, Range(0f, 1f)] private float bugChance = 0.3f;        // TODO(임시): 숲 4라운드와 같다
    [Tooltip("끝난 뒤 이만큼은 Enter를 듣지 않는다(초). 치던 Enter가 결과를 넘기지 않게")]
    [SerializeField, Min(0f)] private float resultHoldSeconds = 1f;        // TODO(임시): 숲과 같다

    public BanditNumbers Numbers => numbers;
    public float BugChance => bugChance;
    public float ResultHoldSeconds => resultHoldSeconds;
}
