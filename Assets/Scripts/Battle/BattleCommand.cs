using System.Collections.Generic;
using UnityEngine.InputSystem;

public enum BattleAction
{
    Heal,
    Guard,
    StaminaSkill,
    Skill1,
    Move,
    Skill2
}

// 실행할 행동 하나. Move일 때만 MovePresses(이동 키를 누른 횟수)를 쓴다.
public readonly struct BattleStep
{
    public BattleAction Action { get; }
    public int MovePresses { get; }

    public BattleStep(BattleAction action, int movePresses = 0)
    {
        Action = action;
        MovePresses = movePresses;
    }
}

public enum CommandAddResult
{
    Added,
    NotEnoughStamina,
    MoveAlreadyUsed,   // 이동 뒤에 다른 행동을 넣었는데 또 이동
    NoEffect           // 패시브 기력 스킬, 남은 횟수 없음
}

// Enter 전까지 조합 중인 명령 (밤전투 5.1). 타이핑 공통 틀 1층의 TypingBuffer 위에 얹는다.
// 키를 넣을 때마다 기력을 예약하고, Backspace로 지우면 예약도 취소된다.
public class BattleCommand
{
    private readonly BattleRules rules;
    private readonly TypingBuffer buffer = new TypingBuffer();
    private readonly List<BattleAction> actions = new List<BattleAction>();   // buffer의 키와 같은 순서

    public IReadOnlyList<BattleAction> Actions => actions;

    public BattleCommand(BattleRules rules)
    {
        this.rules = rules;
    }

    public int RecoveryCount => actions.FindAll(a => a == BattleAction.StaminaSkill).Count;
    public int Recovery => RecoveryCount * rules.emergencyRecoveryAmount;

    // 예약한 기력. 이동은 몇 번을 눌러도 1회분.
    public int Cost
    {
        get
        {
            int cost = 0;
            bool moveCounted = false;
            foreach (BattleAction action in actions)
            {
                if (action == BattleAction.Move)
                {
                    if (moveCounted)
                        continue;
                    moveCounted = true;
                }
                cost += CostOf(action);
            }
            return cost;
        }
    }

    public CommandAddResult TryAdd(Key key, BattleAction action, float stamina, int recoveryUsesLeft)
    {
        bool repeatedMove = false;
        if (action == BattleAction.Move && actions.Contains(BattleAction.Move))
        {
            // 이동을 이어서 누르면 목적지만 바뀐다. 한 번의 Enter에 이동은 한 번뿐이다.
            if (actions[actions.Count - 1] != BattleAction.Move)
                return CommandAddResult.MoveAlreadyUsed;
            repeatedMove = true;
        }

        if (action == BattleAction.StaminaSkill &&
            (!rules.emergencyRecoveryEquipped || RecoveryCount >= recoveryUsesLeft))
            return CommandAddResult.NoEffect;

        int added = repeatedMove ? 0 : CostOf(action);
        if (added > 0 && Cost + added > stamina + Recovery)
            return CommandAddResult.NotEnoughStamina;

        buffer.Add(key);
        actions.Add(action);
        return CommandAddResult.Added;
    }

    public bool RemoveLast()
    {
        if (!buffer.RemoveLast())
            return false;
        actions.RemoveAt(actions.Count - 1);
        return true;
    }

    // 이어진 이동 키를 이동 1회로 묶은 실행 순서.
    public List<BattleStep> BuildSteps()
    {
        var steps = new List<BattleStep>();
        foreach (BattleAction action in actions)
        {
            int last = steps.Count - 1;
            if (action == BattleAction.Move && last >= 0 && steps[last].Action == BattleAction.Move)
                steps[last] = new BattleStep(BattleAction.Move, steps[last].MovePresses + 1);
            else
                steps.Add(new BattleStep(action, action == BattleAction.Move ? 1 : 0));
        }
        return steps;
    }

    public void Clear()
    {
        buffer.Clear();
        actions.Clear();
    }

    private int CostOf(BattleAction action) => action switch
    {
        BattleAction.Move => rules.moveCost,
        BattleAction.Skill1 => rules.skill1.staminaCost,
        BattleAction.Skill2 => rules.skill2.staminaCost,
        BattleAction.Guard => rules.guardCost,
        BattleAction.Heal => rules.healCost,
        _ => 0
    };
}
