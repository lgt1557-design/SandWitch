using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum BattleOutcome
{
    Fighting,
    Win,
    Lose,
    Retreat
}

// 전투 한 판의 규칙 (밤전투 4~6장). 화면과 키보드는 모른다.
// 시간은 Tick으로 밖에서 흘려보낸다. 안 부르면 전투가 완전히 멈춘다(설정창).
public class Battle
{
    // 한 번에 계산하는 시간 조각. 화면이 잠깐 끊겨도 회피 판정이 건너뛰지 않게 잘게 나눈다.
    private static readonly float SubStep = 0.02f;

    private readonly Queue<BattleStep> steps = new Queue<BattleStep>();
    private readonly List<BattleEnemy> enemies = new List<BattleEnemy>();
    private float stepLeft;
    private float hitPauseLeft;
    private float regenStored;   // 재생으로 쌓이는 1 미만의 HP

    public BattleRules Rules { get; }
    public BattleStats Stats { get; }   // 스킬 트리까지 더한 플레이어의 수치
    public IReadOnlyList<BattleEnemy> Enemies => enemies;
    public BattleCommand Command { get; }
    public int Hp { get; private set; }
    public float Stamina { get; private set; }
    public int Spot { get; private set; }   // 플레이어가 서 있는 자리 (0~3)
    public float GuardLeft { get; private set; }
    public int GuardAbsorbLeft { get; private set; }
    public int RecoveryUsesLeft { get; private set; }
    public BattleStep? CurrentStep { get; private set; }
    public float Elapsed { get; private set; }
    public BattleOutcome Outcome { get; private set; } = BattleOutcome.Fighting;

    public bool IsExecuting => CurrentStep.HasValue;
    public bool IsGuarding => GuardLeft > 0f;

    // 공격 연출과 피격 연출 동안 모든 게이지가 멈춘다. (5.3)
    public bool GaugesPaused => hitPauseLeft > 0f || IsPlayerAttacking || enemies.Any(e => e.IsAttacking);
    private bool IsPlayerAttacking =>
        CurrentStep.HasValue && CurrentStep.Value.Action is BattleAction.Skill1 or BattleAction.Skill2 && IsExecuting;

    // 디버그 치트 (8장). BattleDebugPanel만 켠다.
    public bool Invincible { get; set; }
    public bool InfiniteStamina { get; set; }
    public bool OneHitKill { get; set; }

    public event Action<string> Logged;
    public event Action<int> PlayerDamaged;
    public event Action<BattleEnemy, int> EnemyDamaged;
    public event Action<BattleEnemy> EnemyBlocked;
    public event Action<BattleStep> StepStarted;   // 시간이 걸리는 플레이어 행동(이동·스킬·회복)이 시작될 때. 3D 무대가 동작을 튼다

    public Battle(BattleRules rules, SkillTree tree, IEnumerable<EnemyPlacement> placements)
    {
        Rules = rules;
        Stats = new BattleStats(rules, tree);
        Command = new BattleCommand(rules, Stats);
        Hp = rules.maxHp;
        Stamina = rules.maxStamina;
        RecoveryUsesLeft = rules.emergencyRecoveryUses;

        foreach (EnemyPlacement placement in placements)
            enemies.Add(new BattleEnemy(placement.enemy, placement.seat));
    }

    public int DistanceTo(BattleEnemy enemy) => Rules.spots[Spot].enemySeatDistances[enemy.Seat];

    // 이동 키를 presses번 눌렀을 때의 목적지: 1 좌, 2 뒤, 3 우, 4 다시 좌.
    public int MoveDestination(int presses) => MoveDestination(Spot, presses);

    private int MoveDestination(int from, int presses)
    {
        int[] targets = Rules.spots[from].moveTargets;
        return targets[(presses - 1) % targets.Length];
    }

    // 지금 조합 중인 명령이 칠 적 자리들 (Enter 전에 보여 줌).
    // 스킬마다 그 스킬이 나갈 때 플레이어가 서 있을 자리에서 센다. 실행 중인 명령에 이동이 남아 있으면 그것부터 따라간다.
    public HashSet<int> PlannedHitSeats()
    {
        int spot = Spot;
        if (CurrentStep is { Action: BattleAction.Move } moving)
            spot = MoveDestination(spot, moving.MovePresses);
        foreach (BattleStep step in steps)
            if (step.Action == BattleAction.Move)
                spot = MoveDestination(spot, step.MovePresses);

        var seats = new HashSet<int>();
        foreach (BattleStep step in Command.BuildSteps())
        {
            if (step.Action == BattleAction.Move)
                spot = MoveDestination(spot, step.MovePresses);
            else if (Stats.SkillOf(step.Action) is { } skill)
                for (int seat = 0; seat < Rules.enemySeats.Length; seat++)
                    if (HitsSeat(skill, spot, seat))
                        seats.Add(seat);
        }
        return seats;
    }

    private bool HitsSeat(AttackSkill skill, int spot, int seat) =>
        skill.hitDistances.Contains(Rules.spots[spot].enemySeatDistances[seat]);

    // Enter. 실행 중이거나 넣은 것이 없으면 false.
    // 명령 전체의 기력을 이 순간 한 번에 처리한다. 쓴 기력은 돌려받지 않는다. (5.1)
    public bool TryExecute()
    {
        if (Outcome != BattleOutcome.Fighting || IsExecuting || Command.Actions.Count == 0)
            return false;

        int cost = Command.Cost;
        Stamina = Mathf.Clamp(Stamina - cost + Command.Recovery, 0f, Rules.maxStamina);
        RecoveryUsesLeft -= Command.RecoveryCount;

        foreach (BattleStep step in Command.BuildSteps())
            steps.Enqueue(step);
        Command.Clear();

        Log($"플레이어 명령 실행 (기력 -{cost}, 남은 기력 {Stamina:F0})");
        BeginNextStep();
        return true;
    }

    public void Tick(float seconds)
    {
        while (seconds > 0f && Outcome == BattleOutcome.Fighting)
        {
            float slice = Mathf.Min(seconds, SubStep);
            seconds -= slice;
            Advance(slice);
        }
    }

    private void Advance(float dt)
    {
        Elapsed += dt;
        bool paused = GaugesPaused;
        hitPauseLeft = Mathf.Max(0f, hitPauseLeft - dt);

        // 플레이어를 먼저 처리한다. 같은 순간에 이동과 피격이 겹치면 피한 것으로 본다.
        AdvancePlayer(dt);
        paused |= GaugesPaused;   // 이동 직후 공격이 이어지면 그 순간부터 멈춘다
        AdvanceEnemies(dt, paused);
        GuardLeft = Mathf.Max(0f, GuardLeft - dt);

        if (InfiniteStamina)
            Stamina = Rules.maxStamina;
        else if (!paused)
            Stamina = Mathf.Min(Rules.maxStamina, Stamina + Stats.StaminaPerSecond * dt);
        if (!paused)
            Regenerate(dt);

        CheckOutcome();
    }

    // 재생 (회복의 곁가지). 이미 쓰러졌으면 되살리지 않는다.
    private void Regenerate(float dt)
    {
        if (Hp <= 0 || Hp >= Rules.maxHp)
        {
            regenStored = 0f;
            return;
        }
        regenStored += Stats.RegenPerSecond * dt;
        int whole = Mathf.FloorToInt(regenStored);
        regenStored -= whole;
        Hp = Mathf.Min(Rules.maxHp, Hp + whole);
    }

    // ---------- 플레이어 ----------

    private void AdvancePlayer(float dt)
    {
        if (!IsExecuting)
            return;

        stepLeft -= dt;
        if (stepLeft > 0f)
            return;

        FinishStep(CurrentStep.Value);
        BeginNextStep();
    }

    private void BeginNextStep()
    {
        CurrentStep = null;
        while (steps.Count > 0)
        {
            BattleStep step = steps.Dequeue();
            stepLeft = Stats.SecondsOf(step.Action);
            if (stepLeft > 0f)
            {
                CurrentStep = step;
                StepStarted?.Invoke(step);
                return;
            }
            FinishStep(step);   // 가드, 기력 스킬: 실행 시간이 없어 바로 발동
        }
    }

    private void FinishStep(BattleStep step)
    {
        switch (step.Action)
        {
            case BattleAction.Move:
                Spot = MoveDestination(step.MovePresses);
                Log($"플레이어 이동 완료 → {Rules.spots[Spot].name}");
                break;
            case BattleAction.Skill1:
            case BattleAction.Skill2:
                Attack(step.Action);
                break;
            case BattleAction.Guard:
                GuardLeft = Rules.guardSeconds;
                GuardAbsorbLeft = Stats.GuardAbsorb;
                Log("플레이어 가드 시작");
                break;
            case BattleAction.Heal:
                Hp = Mathf.Min(Rules.maxHp, Hp + Stats.HealAmount);
                Log($"플레이어 회복 (HP {Hp})");
                break;
            case BattleAction.StaminaSkill:
                Log("긴급 회복 발동");   // 기력은 Enter 순간에 이미 더했다
                break;
        }
    }

    // 사람이 아니라 자리를 친다. 실행 순간 그 자리에 있는 적이 맞고, 비어 있으면 아무 일도 없다. (4장)
    private void Attack(BattleAction action)
    {
        AttackSkill skill = Stats.SkillOf(action);
        bool hitAny = false;
        foreach (BattleEnemy enemy in enemies)
        {
            if (!enemy.IsAlive || !HitsSeat(skill, Spot, enemy.Seat))
                continue;

            hitAny = true;
            int damage = Stats.DamageOf(action);

            // 방어는 바로 앞(거리 1)에서 오는 공격만 막는다. 옆에서 맞는 광역은 못 막는다. (6장)
            if (enemy.IsDefending && DistanceTo(enemy) == 1)
            {
                // 방패 깨기 (공격의 곁가지): 피해 일부가 들어가고 방어가 끝난다.
                if (action == BattleAction.Skill1 && Stats.ShieldBreakRatio > 0f)
                {
                    enemy.BreakDefend();
                    Log($"{enemy.Data.DisplayName}의 방패를 깸");
                    DamageEnemy(enemy, Mathf.RoundToInt(damage * Stats.ShieldBreakRatio), skill.name);
                    continue;
                }

                Log($"플레이어 {skill.name} → {enemy.Data.DisplayName}가 막음");
                EnemyBlocked?.Invoke(enemy);
                continue;
            }

            DamageEnemy(enemy, damage, skill.name);
            if (action == BattleAction.Skill2 && enemy.IsAlive)
                enemy.PushBackCharge(Stats.GaugePushSeconds);   // 무거운 모래 (제어의 곁가지)
        }

        if (!hitAny)
            Log($"플레이어 {skill.name} → 빈자리");
    }

    private void DamageEnemy(BattleEnemy enemy, int damage, string source)
    {
        if (OneHitKill)
            damage = enemy.Hp;
        enemy.TakeDamage(damage);
        hitPauseLeft = Rules.hitPauseSeconds;
        Log($"플레이어 {source} → {enemy.Data.DisplayName} 피해 {damage} (HP {enemy.Hp})");
        if (!enemy.IsAlive)
            Log($"{enemy.Data.DisplayName} 쓰러짐");
        EnemyDamaged?.Invoke(enemy, damage);
    }

    // ---------- 적 ----------

    private void AdvanceEnemies(float dt, bool paused)
    {
        foreach (BattleEnemy enemy in enemies)
        {
            if (!enemy.IsAlive)
                continue;

            // 모션과 방어는 게이지가 아니므로 연출 중에도 시간이 흐른다.
            if (enemy.AdvanceMotion(dt))
            {
                ResolveEnemyAttack(enemy);
                continue;
            }
            if (enemy.AdvanceDefend(dt))
                Log($"{enemy.Data.DisplayName} 방어 끝");

            // 플레이어가 옆으로 빠지면 방패를 든 채 따라간다. 게이지가 아니므로 연출 중에도 움직인다.
            if (enemy.IsDefending && enemy.FollowsLeft > 0 && MoveToFront(enemy))
                enemy.UseFollow();

            if (paused)
                continue;

            enemy.AddCharge(dt);
            enemy.AddMoveCharge(dt, NeedsToMove(enemy));
            if (!enemy.IsBusy)
                StartEnemyAction(enemy);
        }
    }

    private bool NeedsToMove(BattleEnemy enemy) => enemy.Data.DistanceGap(DistanceTo(enemy)) > 0;

    private void StartEnemyAction(BattleEnemy enemy)
    {
        if (enemy.IsCharged && enemy.Data.CanAttack && DistanceTo(enemy) <= enemy.Data.AttackRange)
        {
            enemy.StartAttack(Spot);
            Log($"{enemy.Data.DisplayName} 공격 모션 시작 → 노린 자리: {Rules.spots[Spot].name}");
        }
        else if (enemy.IsCharged && enemy.Data.CanDefend)
        {
            enemy.StartDefend();
            Log($"{enemy.Data.DisplayName} 방어 시작");
            MoveToFront(enemy);
        }
        else if (enemy.IsMoveCharged)
        {
            MoveEnemy(enemy);
        }
    }

    // 이동 게이지가 찼을 때. 원거리는 반대편으로 한 번에, 나머지는 원하는 거리에 가까워지게 옆자리로 한 칸.
    private void MoveEnemy(BattleEnemy enemy)
    {
        int[] distances = Rules.spots[Spot].enemySeatDistances;
        int target = enemy.Data.JumpDistance > 0
            ? SeatAtDistance(enemy.Data.JumpDistance)
            : Rules.enemySeats[enemy.Seat].neighbors
                .OrderBy(seat => enemy.Data.DistanceGap(distances[seat]))
                .ThenBy(seat => EnemyAt(seat) == null ? 0 : 1)
                .First();
        MoveToSeat(enemy, target);
    }

    // 방패: 플레이어 바로 앞으로 즉시 간다. 이미 앞이거나, 앞에서 다른 적이 방어 중이면 가지 않는다.
    private bool MoveToFront(BattleEnemy enemy)
    {
        int front = SeatAtDistance(1);
        if (enemy.Seat == front || EnemyAt(front) is { IsDefending: true })
            return false;
        MoveToSeat(enemy, front);
        return true;
    }

    // 다른 적이 서 있으면 서로 자리를 바꾼다. (3장)
    private void MoveToSeat(BattleEnemy enemy, int target)
    {
        BattleEnemy other = EnemyAt(target);
        other?.MoveTo(enemy.Seat, false);
        enemy.MoveTo(target, true);
        Log($"{enemy.Data.DisplayName} 이동 → 거리 {DistanceTo(enemy)}" +
            (other != null ? $" ({other.Data.DisplayName}와 자리 교환)" : ""));
    }

    private int SeatAtDistance(int distance) =>
        System.Array.IndexOf(Rules.spots[Spot].enemySeatDistances, distance);

    private BattleEnemy EnemyAt(int seat) => enemies.Find(e => e.IsAlive && e.Seat == seat);

    private void ResolveEnemyAttack(BattleEnemy enemy)
    {
        bool hit = enemy.TargetSpot == Spot;
        enemy.EndAttack();

        if (!hit)
        {
            Log($"{enemy.Data.DisplayName} 공격 빗나감");
            Stamina = Mathf.Min(Rules.maxStamina, Stamina + Stats.DodgeStamina);   // 빈자리의 모래 (이동의 곁가지)
            return;
        }

        if (Invincible)
        {
            Log($"{enemy.Data.DisplayName} 공격 명중 (무적)");
            return;
        }

        int damage = AbsorbByGuard(enemy.Data.AttackDamage);
        Reflect(enemy.Data.AttackDamage - damage);
        if (damage <= 0)
        {
            Log($"{enemy.Data.DisplayName} 공격을 가드로 막음 (남은 흡수량 {GuardAbsorbLeft})");
            return;
        }

        Hp = Mathf.Max(0, Hp - damage);
        hitPauseLeft = Rules.hitPauseSeconds;
        Log($"{enemy.Data.DisplayName} 공격 명중, 피해 {damage} (HP {Hp})");
        PlayerDamaged?.Invoke(damage);
    }

    // 되받기 (제어의 곁가지): 막은 피해의 일부를 바로 앞의 적에게 돌려준다. 때린 적이 아니라 앞자리다.
    private void Reflect(int blocked)
    {
        int damage = Mathf.RoundToInt(blocked * Stats.ReflectRatio);
        BattleEnemy front = EnemyAt(SeatAtDistance(1));
        if (damage > 0 && front != null)
            DamageEnemy(front, damage, "되받기");
    }

    // 받은 피해의 합이 흡수량 이상이면 가드가 깨지고, 넘은 만큼은 맞는다.
    private int AbsorbByGuard(int damage)
    {
        if (!IsGuarding)
            return damage;

        int overflow = Mathf.Max(0, damage - GuardAbsorbLeft);
        GuardAbsorbLeft = Mathf.Max(0, GuardAbsorbLeft - damage);
        if (GuardAbsorbLeft == 0)
        {
            GuardLeft = 0f;
            Log("가드가 깨짐");
        }
        return overflow;
    }

    // 설정창의 "후퇴" (9장)
    public void Retreat()
    {
        if (Outcome == BattleOutcome.Fighting)
            End(BattleOutcome.Retreat, "후퇴");
    }

    private void CheckOutcome()
    {
        if (Hp <= 0)
            End(BattleOutcome.Lose, "패배");
        else if (enemies.Count > 0 && enemies.All(e => !e.IsAlive))
            End(BattleOutcome.Win, "승리");
    }

    private void End(BattleOutcome outcome, string message)
    {
        Outcome = outcome;
        CurrentStep = null;
        steps.Clear();
        Log(message);
    }

    private void Log(string message) => Logged?.Invoke($"{Elapsed:F1}s {message}");
}
