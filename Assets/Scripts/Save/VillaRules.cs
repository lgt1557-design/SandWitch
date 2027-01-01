using System.Collections.Generic;
using UnityEngine;

// 영주의 별장에서 하는 라운드의 수치. 숲의 규칙표(PlaytestRules)에서 여기 적힌 것만 바꿔 쓴다. 게임 중에 안 바뀐다.
// 가게(ShopDay)가 가지고 있다가 떠날 때 쪽지(VillaVisit)에 담아 보낸다.
[CreateAssetMenu(fileName = "VillaRules", menuName = "Sandwich/Villa Rules")]
public class VillaRules : ScriptableObject
{
    [Tooltip("라운드마다의 제한 시간(초)")]
    [SerializeField, Min(1f)] private float timeLimit = 120f;   // TODO(임시): 성의 쉬운 숫자를 그대로 쓴다
    [Tooltip("개수가 곧 라운드 수")]
    [SerializeField] private List<PlaytestRound> rounds = new List<PlaytestRound>   // TODO(임시): 위와 같다
    {
        new PlaytestRound(0, 0.3f),
        new PlaytestRound(10, 0.3f),
    };

    public float TimeLimit => timeLimit;
    public IReadOnlyList<PlaytestRound> Rounds => rounds;
}
