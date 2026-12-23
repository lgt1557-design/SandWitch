// 작업 자리 하나: 구역 안에서 한 사람이 샌드위치 하나를 맡는 자리. (기획서 4.3 작업 자리)
// 대기열 맨 앞의 샌드위치를 맡아 그 구역 재료를 예약하고, 타이핑 공통 틀의 작업서(WorkSession)를 연다.
// 구역마다 플레이어 자리 하나, 직원 자리 하나가 있다. 각자 아무도 안 맡은 샌드위치만 맡으므로 남의 것을 가져가지 않는다.
// 구역 하나를 확정한 기록. 화면(판정 띄우기)과 플레이테스트 기록(기획서 3.3)이 읽는다.
public readonly struct ZoneWork
{
    public ZoneType Zone { get; }
    public Sandwich Sandwich { get; }
    public TypingVerdict Verdict { get; }
    public int RequiredKeys { get; }   // 작업서대로 눌러야 하는 키 수
    public int RightKeys { get; }      // 확정할 때 맞게 들어 있던 수
    public int PressedKeys { get; }    // 확정할 때 들어 있던 재료 수
    public int WrongKeys { get; }      // 잘못 넣은 횟수(지운 것 포함) + 닫힌·빈 칸을 누른 횟수
    public int Backspaces { get; }
    public int LostGroups { get; }     // 그 구역에서 잃은 별 수
    public float Seconds { get; }      // 맡은 때부터 확정까지

    public ZoneWork(ZoneType zone, Sandwich sandwich, WorkSession session, float seconds)
    {
        Zone = zone;
        Sandwich = sandwich;
        Verdict = session.Verdict ?? TypingVerdict.Miss;
        RequiredKeys = session.Order.TotalRequired - session.GiftCount;
        RightKeys = session.FilledCount - session.GiftCount;
        PressedKeys = session.Entries.Count - session.GiftCount;
        WrongKeys = session.ExtraAddCount + session.WrongKeyCount;
        Backspaces = session.BackspaceCount;
        LostGroups = session.WrongGroupCount;
        Seconds = seconds;
    }
}

public class MakingStation
{
    public IngredientZone Zone { get; }
    public SandwichQueue Queue { get; }
    public Sandwich Current { get; private set; }
    public WorkSession Session { get; private set; }
    public float? LeftAt { get; private set; }   // 자리를 떠난 시각. 자리에 있으면 null
    public float ClaimedAt { get; private set; }   // 지금 샌드위치를 맡은 시각

    public MakingStation(IngredientZone zone, SandwichQueue queue)
    {
        Zone = zone;
        Queue = queue;
    }

    // 비어 있으면 대기열 맨 앞 샌드위치를 맡는다. 재료가 부족하면 맡지 못하고 이유를 돌려준다.
    public bool TryClaim(float now, out string failReason)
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
        // 제조(고기·야채)는 잃은 별 수와 실수로, 포장은 예전처럼 실수 횟수로 판정한다 (기획서 4.2, 구현 중 결정 2026-12-22)
        VerdictRule rule = Zone.Type == ZoneType.Packaging ? VerdictRule.Mistakes : VerdictRule.LostGroups;
        Session = new WorkSession(next.BuildWorkOrder(Zone.Type), rule: rule);
        foreach (IngredientData gift in next.PlaceGifts())
            Session.AddGift(gift, gift.Category.ToString(), gift.DisplayName);
        ClaimedAt = now;
        return true;
    }

    // Enter: 판정하고 샌드위치를 대기열에서 내보낸다. 다음 대기열로 보내는 일은 MakingLine이 한다.
    public Sandwich Submit(string maker, float now, out ZoneWork work)
    {
        Session.Submit();
        work = new ZoneWork(Zone.Type, Current, Session, now - ClaimedAt);
        Sandwich done = Current;
        done.ConfirmZone(maker, Session.WrongGroups);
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

        if (Session.Entries.Count == Session.GiftCount)
        {
            Current.CancelZone();
            Clear();
            return;
        }

        LeftAt = now;
    }

    // 닫힌 칸이나 빈 칸을 눌렀다.
    public void RecordMissedKey() => Session?.RecordWrongKey();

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
