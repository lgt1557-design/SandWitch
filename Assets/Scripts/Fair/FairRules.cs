using System.Collections.Generic;
using UnityEngine;

// 축제의 점수 대결의 규칙표. 게임 중에 안 바뀐다. 이기고 지는 규칙은 FairDuel이, 주문과 점수 계산은 숲의 규칙표(PlaytestRules)를 그대로 쓴다.
// 가게(ShopDay)가 가지고 있다가 떠날 때 쪽지(VillaVisit)에 담아 보낸다.
[CreateAssetMenu(fileName = "FairRules", menuName = "Sandwich/Fair Rules")]
public class FairRules : ScriptableObject
{
    [SerializeField] private FairNumbers numbers = new FairNumbers();

    public FairNumbers Numbers => numbers;

    // 라운드 하나. 게이지가 없어서 벌칙과 소화력은 쓰이지 않고, 벌레와 경주와 토끼와 거북이도 없다
    public IReadOnlyList<PlaytestRound> Rounds { get; } = new[] { new PlaytestRound(0, 1f) };
}
