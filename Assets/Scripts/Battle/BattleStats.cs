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

    private bool HasTwig(SkillBranch branch, int order) => tree.TwigsOf(branch) >= order;   // 1 안쪽, 2 바깥쪽

    // ---------- 가지의 마디 ----------

    public int DamageOf(BattleAction skill) => skill == BattleAction.Skill1
        ? rules.skill1.damage + tree.NodesOf(SkillBranch.Attack) * Growth.skill1DamagePerNode
        : rules.skill2.damage + tree.NodesOf(SkillBranch.Attack) * Growth.skill2DamagePerNode;

    public float MoveSeconds
    {
        get
        {
            int nodes = tree.NodesOf(SkillBranch.Move);
            return Mathf.Max(0.05f, rules.moveSeconds - Growth.fasterMoveNodes.Count(n => nodes >= n) * Growth.fasterMoveSeconds);
        }
    }

    public int GuardAbsorb => rules.guardAbsorb + tree.NodesOf(SkillBranch.Control) * Growth.guardAbsorbPerNode;
    public int HealAmount => rules.healAmount + tree.NodesOf(SkillBranch.Heal) * Growth.healPerNode;
    public float StaminaPerSecond => rules.staminaPerSecond + tree.NodesOf(SkillBranch.Heal) * Growth.staminaPerSecondPerNode;

    // ---------- 곁가지 (없으면 0) ----------

    public float ShieldBreakRatio => HasTwig(SkillBranch.Attack, 1) ? Growth.shieldBreakRatio : 0f;
    public int DodgeStamina => HasTwig(SkillBranch.Move, 1) ? Growth.dodgeStamina : 0;
    public float ReflectRatio => HasTwig(SkillBranch.Control, 1) ? Growth.reflectRatio : 0f;
    public float GaugePushSeconds => HasTwig(SkillBranch.Control, 2) ? Growth.gaugePushSeconds : 0f;
    public float RegenPerSecond => HasTwig(SkillBranch.Heal, 1) ? Growth.regenPerSecond : 0f;
    public bool HasEmergencyRecovery => rules.emergencyRecoveryEquipped || HasTwig(SkillBranch.Heal, 2);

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
        BattleAction.Move => Mathf.Max(0, rules.moveCost - tree.NodesOf(SkillBranch.Move) * Growth.moveDiscountPerNode),
        BattleAction.Skill1 => AttackCost(rules.skill1.staminaCost, action, previous),
        BattleAction.Skill2 => AttackCost(rules.skill2.staminaCost, action, previous),
        BattleAction.Guard => rules.guardCost,
        BattleAction.Heal => rules.healCost,
        _ => 0
    };

    // 할인은 최소 기력 아래로 내려가지 않는다. 처음부터 그보다 싼 스킬은 그대로 둔다.
    private int AttackCost(int cost, BattleAction action, BattleAction? previous)
    {
        int discount = 0;
        if (previous == BattleAction.Move && HasTwig(SkillBranch.Move, 2))
            discount = Growth.chargeDiscount;        // 달려들기
        else if (previous == BattleAction.Skill2 && action == BattleAction.Skill2 && HasTwig(SkillBranch.Attack, 2))
            discount = Growth.hammerChainDiscount;   // 잇는 망치
        return Mathf.Max(cost - discount, Mathf.Min(cost, Growth.minAttackCost));
    }
}
