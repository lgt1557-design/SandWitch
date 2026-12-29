using System.Linq;
using UnityEngine;

// 규칙의 기본값에 스킬 트리를 더한, 지금 플레이어의 실제 수치. 전투와 화면은 플레이어의 수치를 여기서 읽는다.
// 값을 담아 두지 않고 그때그때 계산한다. 그래서 플레이 중에 Inspector에서 고친 값도 바로 적용된다.
public class BattleStats
{
    private readonly BattleRules rules;
    private readonly SkillTree tree;

    private SkillTreeRules Growth => rules.skillTree;

    public BattleStats(BattleRules rules, SkillTree tree)
    {
        this.rules = rules;
        this.tree = tree;
    }

    // ---------- 뿌리 ----------

    public int DamageOf(BattleAction skill) => skill == BattleAction.Skill1
        ? rules.skill1.damage + tree.LevelOf(SkillStem.Blade) * Growth.bladeDamagePerLevel
        : rules.skill2.damage + tree.LevelOf(SkillStem.Hammer) * Growth.hammerDamagePerLevel;

    public float MoveSeconds
    {
        get
        {
            int level = tree.LevelOf(SkillStem.Step);
            return Mathf.Max(0.05f, rules.moveSeconds - Growth.fasterMoveLevels.Count(l => level >= l) * Growth.fasterMoveSeconds);
        }
    }

    public int GuardAbsorb => rules.guardAbsorb + tree.LevelOf(SkillStem.Wall) * Growth.guardAbsorbPerLevel;
    public int HealAmount => rules.healAmount + tree.LevelOf(SkillStem.Breath) * Growth.healPerLevel;
    public float StaminaPerSecond => rules.staminaPerSecond + tree.LevelOf(SkillStem.Heart) * Growth.staminaPerSecondPerLevel;

    // ---------- 1단계 가지 (없으면 0) ----------

    public float ShieldBreakRatio => tree.HasBranch(SkillStem.Blade) ? Growth.shieldBreakRatio : 0f;
    public int DodgeStamina => tree.HasBranch(SkillStem.Step) ? Growth.dodgeStamina : 0;
    public float ReflectRatio => tree.HasBranch(SkillStem.Wall) ? Growth.reflectRatio : 0f;
    public float RegenPerSecond => tree.HasBranch(SkillStem.Breath) ? Growth.regenPerSecond : 0f;
    public bool HasEmergencyRecovery => rules.emergencyRecoveryEquipped || tree.HasBranch(SkillStem.Heart);

    // ---------- 행동 ----------

    public AttackSkill SkillOf(BattleAction action) => action switch
    {
        BattleAction.Skill1 => rules.skill1,
        BattleAction.Skill2 => rules.skill2,
        _ => null
    };

    public float SecondsOf(BattleAction action) => action switch
    {
        BattleAction.Move => MoveSeconds,
        BattleAction.Skill1 => rules.skill1.seconds,
        BattleAction.Skill2 => rules.skill2.seconds,
        BattleAction.Heal => rules.healSeconds,
        _ => 0f
    };

    // previous: 같은 명령에서 바로 앞에 넣은 행동. 없으면 null
    public int CostOf(BattleAction action, BattleAction? previous) => action switch
    {
        BattleAction.Move => Mathf.Max(0, rules.moveCost - tree.LevelOf(SkillStem.Step) * Growth.moveDiscountPerLevel),
        BattleAction.Skill1 => AttackCost(rules.skill1.staminaCost,
            tree.LevelOf(SkillStem.Blade) >= Growth.MaxLevel ? Growth.bladeMaxLevelDiscount : 0),
        BattleAction.Skill2 => AttackCost(rules.skill2.staminaCost,
            tree.HasBranch(SkillStem.Hammer) && previous == BattleAction.Skill2 ? Growth.hammerChainDiscount : 0),
        BattleAction.Guard => rules.guardCost,
        BattleAction.Heal => rules.healCost,
        _ => 0
    };

    // 할인은 최소 기력 아래로 내려가지 않는다. 처음부터 그보다 싼 스킬은 그대로 둔다.
    private int AttackCost(int cost, int discount) =>
        Mathf.Max(cost - discount, Mathf.Min(cost, Growth.minAttackCost));
}
