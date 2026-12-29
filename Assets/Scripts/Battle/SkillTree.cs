using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 스킬 트리. 가운데 원(모래의 힘) 하나에서 네 가지로 뻗는다. (게임데이터 4장)
public enum SkillBranch
{
    Attack,    // 공격: 스킬1과 스킬2
    Heal,      // 회복: HP와 기력
    Move,      // 이동
    Control    // 제어: 막고, 돌려주고, 늦춘다
}

public enum SkillPickResult
{
    Picked,
    NotEnoughPoints,
    Finished,          // 이 가지에서 더 찍을 것이 없다
    NeedsMoreNodes     // 곁가지는 가지를 더 뻗어야 닿는다
}

// 스킬 트리의 값과 효과의 크기. BattleRules 안에 들어 있어 Inspector에서 바꾼다.
// 공격 가지를 끝까지 뻗으면 공격 스킬이 처음의 두 배가 되게 맞췄다. 이유는 게임데이터 4.2.
// TODO(임시): 플레이 테스트로 정한다.
[Serializable]
public class SkillTreeRules
{
    // 곁가지는 가지마다 둘. 효과가 코드에 하나씩 있어서 수는 데이터로 바꾸지 않는다.
    public const int TwigCount = 2;

    [Header("포인트")]
    [Min(0)] public int pointsPerWin = 1;
    [Tooltip("가지를 한 마디씩 뻗을 때 드는 포인트. 가운데에서 가까운 것부터. 칸 수가 곧 마디 수")]
    public int[] nodeCosts = { 1, 2, 2, 3, 4 };
    [Tooltip("안쪽, 바깥쪽 곁가지의 포인트")]
    public int[] twigCosts = { 2, 3 };
    [Tooltip("안쪽, 바깥쪽 곁가지가 돋는 마디")]
    public int[] twigNodes = { 2, 4 };

    [Header("공격")]
    [Tooltip("마디마다 스킬1에 더하는 피해")]
    [Min(0)] public int skill1DamagePerNode = 3;
    [Tooltip("마디마다 스킬2에 더하는 피해 (한 명당)")]
    [Min(0)] public int skill2DamagePerNode = 6;
    [Tooltip("방패 깨기: 막는 적에게도 들어가는 스킬1 피해의 비율")]
    [Range(0f, 1f)] public float shieldBreakRatio = 0.5f;
    [Tooltip("잇는 망치: 바로 이어 넣은 스킬2가 덜 쓰는 기력. 5면 한 명만 맞혀도 스킬1과 같아져 고를 이유가 없어진다")]
    [Min(0)] public int hammerChainDiscount = 3;
    [Tooltip("할인을 모두 받아도 공격 스킬은 이만큼은 쓴다. 0이 되면 적이 멈춘 채 끝없이 때릴 수 있다")]
    [Min(1)] public int minAttackCost = 5;

    [Header("회복")]
    [Min(0)] public int healPerNode = 5;
    [Min(0f)] public float staminaPerSecondPerNode = 0.5f;
    [Tooltip("재생: 초당 HP. 게이지가 멈춘 동안에는 차지 않는다")]
    [Min(0f)] public float regenPerSecond = 1f;

    [Header("이동")]
    [Min(0)] public int moveDiscountPerNode = 1;
    [Tooltip("이동이 빨라지는 마디")]
    public int[] fasterMoveNodes = { 3, 5 };
    [Min(0f)] public float fasterMoveSeconds = 0.05f;
    [Tooltip("빈자리의 모래: 적의 공격이 빗나가면 얻는 기력")]
    [Min(0)] public int dodgeStamina = 8;
    [Tooltip("달려들기: 이동 바로 뒤에 넣은 공격 스킬이 덜 쓰는 기력")]
    [Min(0)] public int chargeDiscount = 5;

    [Header("제어")]
    [Min(0)] public int guardAbsorbPerNode = 10;
    [Tooltip("되받기: 가드로 막은 피해 가운데 앞의 적에게 돌려주는 비율")]
    [Range(0f, 1f)] public float reflectRatio = 0.5f;
    [Tooltip("무거운 모래: 스킬2에 맞은 적의 장비 게이지가 뒤로 밀리는 시간(초)")]
    [Min(0f)] public float gaugePushSeconds = 1f;

    public int NodeCount => nodeCosts.Length;
}

// 플레이어가 찍은 스킬 (게임 중에 변하는 정보). 찍은 순서만 기억하고 마디 수와 남은 포인트는 거기서 센다.
// 되돌리기는 언제나 마지막에 찍은 것부터라서, 곁가지만 남고 가지가 빠지는 일이 없다.
public class SkillTree
{
    private readonly struct Pick
    {
        public readonly SkillBranch Branch;
        public readonly bool IsTwig;
        public readonly int Cost;   // 찍을 때 낸 포인트. 값을 바꿔도 낸 만큼 돌려받는다

        public Pick(SkillBranch branch, bool isTwig, int cost)
        {
            Branch = branch;
            IsTwig = isTwig;
            Cost = cost;
        }
    }

    private readonly SkillTreeRules rules;
    private readonly List<Pick> picks = new List<Pick>();

    public int EarnedPoints { get; private set; }
    public int Points => EarnedPoints - picks.Sum(p => p.Cost);

    public SkillTree(SkillTreeRules rules)
    {
        this.rules = rules;
    }

    // 이 가지를 몇 마디 뻗었나 / 곁가지를 몇 개 찍었나 (안쪽부터 차례로)
    public int NodesOf(SkillBranch branch) => picks.Count(p => p.Branch == branch && !p.IsTwig);
    public int TwigsOf(SkillBranch branch) => picks.Count(p => p.Branch == branch && p.IsTwig);

    public void Earn(int points) => EarnedPoints += points;

    // 다음 마디를 지금 찍을 수 있나. 화면이 표시할 때도 같은 규칙을 쓴다.
    public SkillPickResult CheckNode(SkillBranch branch)
    {
        int nodes = NodesOf(branch);
        if (nodes >= rules.NodeCount)
            return SkillPickResult.Finished;
        return Points < rules.nodeCosts[nodes] ? SkillPickResult.NotEnoughPoints : SkillPickResult.Picked;
    }

    public SkillPickResult CheckTwig(SkillBranch branch)
    {
        int twigs = TwigsOf(branch);
        if (twigs >= SkillTreeRules.TwigCount)
            return SkillPickResult.Finished;
        if (NodesOf(branch) < rules.twigNodes[twigs])
            return SkillPickResult.NeedsMoreNodes;
        return Points < rules.twigCosts[twigs] ? SkillPickResult.NotEnoughPoints : SkillPickResult.Picked;
    }

    public SkillPickResult TryNode(SkillBranch branch)
    {
        SkillPickResult result = CheckNode(branch);
        if (result == SkillPickResult.Picked)
            picks.Add(new Pick(branch, false, rules.nodeCosts[NodesOf(branch)]));
        return result;
    }

    public SkillPickResult TryTwig(SkillBranch branch)
    {
        SkillPickResult result = CheckTwig(branch);
        if (result == SkillPickResult.Picked)
            picks.Add(new Pick(branch, true, rules.twigCosts[TwigsOf(branch)]));
        return result;
    }

    public bool UndoLast()
    {
        if (picks.Count == 0)
            return false;
        picks.RemoveAt(picks.Count - 1);
        return true;
    }
}
