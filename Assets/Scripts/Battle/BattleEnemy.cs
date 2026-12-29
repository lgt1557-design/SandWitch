using UnityEngine;

// 전투 중인 적 하나의 상태 (밤전투 4장, 6장). 장비 게이지와 이동 게이지를 따로 가진다.
// 한 번에 행동 하나만 한다: 공격 모션 중이거나 방어 중이면 다른 행동을 시작하지 않는다.
public class BattleEnemy
{
    public EnemyData Data { get; }
    public int Seat { get; private set; }
    public int Hp { get; private set; }
    public float Charge { get; private set; }       // 장비 게이지에 쌓인 시간(초). 공격 또는 방어
    public float MoveCharge { get; private set; }   // 이동 게이지에 쌓인 시간(초)
    public int? TargetSpot { get; private set; }    // 공격 모션 중에 노리는 플레이어 자리. 모션 중이 아니면 null
    public float MotionLeft { get; private set; }
    public float DefendLeft { get; private set; }
    public int FollowsLeft { get; private set; }    // 이번 방어에서 플레이어를 더 따라갈 수 있는 횟수

    public bool IsAlive => Hp > 0;
    public bool IsAttacking => TargetSpot.HasValue;
    public bool IsDefending => DefendLeft > 0f;
    public bool IsBusy => IsAttacking || IsDefending;

    // 프로토타입은 적 하나에 장비 하나: 공격 아니면 방어.
    public float ChargeSeconds => Data.CanAttack ? Data.AttackChargeSeconds : Data.DefendChargeSeconds;
    public bool HasEquipment => Data.CanAttack || Data.CanDefend;
    public bool IsCharged => HasEquipment && Charge >= ChargeSeconds;
    public bool IsMoveCharged => MoveCharge >= Data.MoveChargeSeconds;
    public float ChargeRatio => HasEquipment ? Mathf.Clamp01(Charge / ChargeSeconds) : 0f;
    public float MoveRatio => Mathf.Clamp01(MoveCharge / Data.MoveChargeSeconds);

    public BattleEnemy(EnemyData data, int seat)
    {
        Data = data;
        Seat = seat;
        Hp = data.MaxHp;
    }

    public void AddCharge(float seconds)
    {
        if (HasEquipment && !IsBusy)
            Charge = Mathf.Min(Charge + seconds, ChargeSeconds);
    }

    // 무거운 모래: 차던 장비 게이지가 뒤로 밀린다. 이미 시작한 공격 모션은 막지 못한다.
    public void PushBackCharge(float seconds) => Charge = Mathf.Max(0f, Charge - seconds);

    // 움직일 필요가 있을 때만 찬다. 좋은 자리에 있게 되면 이동 준비를 그만둔다(0부터 다시).
    public void AddMoveCharge(float seconds, bool needsToMove) =>
        MoveCharge = needsToMove ? Mathf.Min(MoveCharge + seconds, Data.MoveChargeSeconds) : 0f;

    public void StartAttack(int playerSpot)
    {
        TargetSpot = playerSpot;
        MotionLeft = Data.AttackMotionSeconds;
    }

    // 모션이 끝난 순간 true.
    public bool AdvanceMotion(float seconds)
    {
        if (!IsAttacking)
            return false;
        MotionLeft -= seconds;
        return MotionLeft <= 0f;
    }

    // 맞았든 빗나갔든 게이지는 0부터 다시 찬다.
    public void EndAttack()
    {
        TargetSpot = null;
        MotionLeft = 0f;
        Charge = 0f;
    }

    public void StartDefend()
    {
        DefendLeft = Data.DefendSeconds;
        FollowsLeft = Data.DefendFollows;
        Charge = 0f;
    }

    // 방패 깨기: 방어가 바로 끝난다.
    public void BreakDefend() => DefendLeft = 0f;

    public void UseFollow() => FollowsLeft--;

    // 방어가 끝난 순간 true.
    public bool AdvanceDefend(float seconds)
    {
        if (!IsDefending)
            return false;
        DefendLeft = Mathf.Max(0f, DefendLeft - seconds);
        return !IsDefending;
    }

    // 스스로 이동했을 때만 이동 게이지를 비운다. 자리 교환으로 밀려난 적은 게이지를 그대로 둔다.
    public void MoveTo(int seat, bool byOwnAction)
    {
        Seat = seat;
        if (byOwnAction)
            MoveCharge = 0f;
    }

    public void TakeDamage(int damage)
    {
        Hp = Mathf.Max(0, Hp - damage);
        if (IsAlive)
            return;
        EndAttack();
        DefendLeft = 0f;
    }
}
