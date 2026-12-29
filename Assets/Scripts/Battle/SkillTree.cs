using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 스킬 트리의 여섯 줄기. 전투 화면의 처음 6칸이 저마다 한 줄기의 뿌리다. (게임데이터 4장)
public enum SkillStem
{
    Blade,    // 모래 칼날 (스킬1)
    Hammer,   // 모래 망치 (스킬2)
    Step,     // 모래 걸음 (이동)
    Wall,     // 모래 벽 (가드)
    Breath,   // 모래 숨결 (체력)
    Heart     // 모래 심장 (기력)
}

public enum SkillPickResult
{
    Picked,
    NotEnoughPoints,
    MaxLevel,
    NeedsRootLevel,   // 가지는 뿌리를 먼저 키워야 한다
    AlreadyOwned
}

// 스킬 트리의 값과 효과의 크기. BattleRules 안에 들어 있어 Inspector에서 바꾼다.
// 뿌리를 끝까지 키우면 공격 스킬이 처음의 두 배쯤 되게 맞췄다. 이유는 게임데이터 4.2.
// TODO(임시): 플레이 테스트로 정한다.
[Serializable]
public class SkillTreeRules
{
    [Header("포인트")]
    [Min(0)] public int pointsPerWin = 1;
    [Tooltip("뿌리를 레벨 1, 2, 3 … 으로 올릴 때 드는 포인트. 칸 수가 곧 최고 레벨")]
    public int[] rootCosts = { 1, 1, 2, 2, 3 };
    [Min(0)] public int branchCost = 2;
    [Tooltip("1단계 가지를 찍는 데 필요한 뿌리 레벨")]
    [Min(0)] public int branchRootLevel = 2;

    [Header("모래 칼날 (스킬1)")]
    [Min(0)] public int bladeDamagePerLevel = 3;
    [Tooltip("최고 레벨에서 줄어드는 기력. 스킬1은 기력이 10뿐이라 5만 줄여도 두 배로 세진다")]
    [Min(0)] public int bladeMaxLevelDiscount = 0;
    [Tooltip("방패 깨기: 막는 적에게도 들어가는 피해의 비율")]
    [Range(0f, 1f)] public float shieldBreakRatio = 0.5f;

    [Header("모래 망치 (스킬2)")]
    [Min(0)] public int hammerDamagePerLevel = 6;
    [Tooltip("잇는 망치: 바로 이어 넣은 망치가 덜 쓰는 기력. 5면 한 명만 맞혀도 스킬1과 같아져 고를 이유가 없어진다")]
    [Min(0)] public int hammerChainDiscount = 3;

    [Tooltip("할인을 모두 받아도 공격 스킬은 이만큼은 쓴다. 0이 되면 적이 멈춘 채 끝없이 때릴 수 있다")]
    [Min(1)] public int minAttackCost = 5;

    [Header("모래 걸음 (이동)")]
    [Min(0)] public int moveDiscountPerLevel = 1;
    [Tooltip("이동이 빨라지는 레벨")]
    public int[] fasterMoveLevels = { 3, 5 };
    [Min(0f)] public float fasterMoveSeconds = 0.05f;
    [Tooltip("빈자리의 모래: 적의 공격이 빗나가면 얻는 기력")]
    [Min(0)] public int dodgeStamina = 8;

    [Header("모래 벽 (가드)")]
    [Min(0)] public int guardAbsorbPerLevel = 10;
    [Tooltip("되받기: 가드로 막은 피해 가운데 앞의 적에게 돌려주는 비율")]
    [Range(0f, 1f)] public float reflectRatio = 0.5f;

    [Header("모래 숨결 (체력)")]
    [Min(0)] public int healPerLevel = 5;
    [Tooltip("재생: 초당 HP. 게이지가 멈춘 동안에는 차지 않는다")]
    [Min(0f)] public float regenPerSecond = 1f;

    [Header("모래 심장 (기력)")]
    [Min(0f)] public float staminaPerSecondPerLevel = 0.5f;

    public int MaxLevel => rootCosts.Length;
}

// 플레이어가 찍은 스킬 (게임 중에 변하는 정보). 찍은 순서만 기억하고 레벨과 남은 포인트는 거기서 센다.
// 되돌리기는 언제나 마지막에 찍은 것부터라서, 가지만 남고 뿌리가 빠지는 일이 없다.
public class SkillTree
{
    private readonly struct Pick
    {
        public readonly SkillStem Stem;
        public readonly bool IsBranch;
        public readonly int Cost;   // 찍을 때 낸 포인트. 값을 바꿔도 낸 만큼 돌려받는다

        public Pick(SkillStem stem, bool isBranch, int cost)
        {
            Stem = stem;
            IsBranch = isBranch;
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

    public int LevelOf(SkillStem stem) => picks.Count(p => p.Stem == stem && !p.IsBranch);
    public bool HasBranch(SkillStem stem) => picks.Exists(p => p.Stem == stem && p.IsBranch);

    public void Earn(int points) => EarnedPoints += points;

    public SkillPickResult TryRaiseRoot(SkillStem stem)
    {
        int level = LevelOf(stem);
        return level >= rules.MaxLevel
            ? SkillPickResult.MaxLevel
            : TryPick(stem, false, rules.rootCosts[level]);
    }

    public SkillPickResult TryTakeBranch(SkillStem stem)
    {
        if (HasBranch(stem))
            return SkillPickResult.AlreadyOwned;
        return LevelOf(stem) < rules.branchRootLevel
            ? SkillPickResult.NeedsRootLevel
            : TryPick(stem, true, rules.branchCost);
    }

    public bool UndoLast()
    {
        if (picks.Count == 0)
            return false;
        picks.RemoveAt(picks.Count - 1);
        return true;
    }

    private SkillPickResult TryPick(SkillStem stem, bool isBranch, int cost)
    {
        if (Points < cost)
            return SkillPickResult.NotEnoughPoints;
        picks.Add(new Pick(stem, isBranch, cost));
        return SkillPickResult.Picked;
    }
}
