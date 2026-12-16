// 작업 자리 하나: 구역 안에서 한 사람이 샌드위치 하나를 맡는 자리. (기획서 4.3 작업 자리)
// 대기열 맨 앞의 샌드위치를 맡아 그 구역 재료를 예약하고, 타이핑 공통 틀의 작업서(WorkSession)를 연다.
// 구역마다 플레이어 자리 하나, 직원 자리 하나가 있다. 각자 아무도 안 맡은 샌드위치만 맡으므로 남의 것을 가져가지 않는다.
public class MakingStation
{
    public IngredientZone Zone { get; }
    public SandwichQueue Queue { get; }
    public Sandwich Current { get; private set; }
    public WorkSession Session { get; private set; }
    public float? LeftAt { get; private set; }   // 자리를 떠난 시각. 자리에 있으면 null

    public MakingStation(IngredientZone zone, SandwichQueue queue)
    {
        Zone = zone;
        Queue = queue;
    }

    // 비어 있으면 대기열 맨 앞 샌드위치를 맡는다. 재료가 부족하면 맡지 못하고 이유를 돌려준다.
    public bool TryClaim(out string failReason)
    {
        failReason = null;
        if (Current != null)
            return true;

        Sandwich next = Queue.FirstUnclaimed();
        if (next == null)
            return false;

        if (!next.TryReserve(Zone, out failReason))
            return false;

        Current = next;
        Session = new WorkSession(next.BuildWorkOrder(Zone.Type));
        return true;
    }

    // Enter: 판정하고 샌드위치를 대기열에서 내보낸다. 다음 대기열로 보내는 일은 MakingLine이 한다.
    public Sandwich Submit(string maker, out TypingVerdict verdict)
    {
        verdict = Session.Submit();
        Sandwich done = Current;
        done.ConfirmZone(maker);
        Queue.Remove(done);
        Clear();
        return done;
    }

    // 자리를 떠난다. 아무것도 넣지 않은 샌드위치는 바로 놓아준다(예약 반환, 대기열 맨 앞에 그대로).
    // 하나라도 넣었으면 "만들다 만 샌드위치"로 자리에 남긴다. (구현 중 결정 2026-12-15)
    public void Leave(float now)
    {
        if (Current == null)
            return;

        if (Session.Entries.Count == 0)
        {
            Current.CancelZone();
            Clear();
            return;
        }

        LeftAt = now;
    }

    public void Return() => LeftAt = null;

    // 떠난 지 abandonSeconds가 지나면 재료를 모두 통에 돌려주고, 샌드위치는 대기열 맨 앞에 그대로 남는다.
    // 돌려줬으면 true.
    public bool CheckAbandon(float now, float abandonSeconds)
    {
        if (Current == null || !LeftAt.HasValue || now - LeftAt.Value < abandonSeconds)
            return false;

        Abandon();
        return true;
    }

    // 만들던 것을 그만둔다. 재료를 모두 통에 돌려준다.
    public void Abandon()
    {
        Current?.CancelZone();
        Clear();
    }

    private void Clear()
    {
        Current = null;
        Session = null;
        LeftAt = null;
    }
}
