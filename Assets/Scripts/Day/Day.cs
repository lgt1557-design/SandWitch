using System;
using UnityEngine;

// 하루 한 번의 흐름: 지금 시간대, 남은 시간, 기다리는 손님 수. (기획서 4.0)
// 화면도 제조 라인도 모른다. 손님이 오면 알리기만 하고, 주문을 넣는 일은 DayController가 한다.
public class Day
{
    private readonly DayRules rules;
    private int periodIndex;
    private float elapsed;
    private float nextCustomerIn;

    public DayPhase Phase { get; private set; }
    public int Waiting { get; private set; }   // 주문하고 아직 음식을 못 받은 손님

    // 지금 시간대. 마감 이후에는 null.
    public DayPeriod Period => periodIndex < rules.periods.Count ? rules.periods[periodIndex] : null;
    public float SecondsLeft => Period != null ? Mathf.Max(0f, Period.seconds - elapsed) : 0f;

    public event Action CustomerArrived;
    public event Action PhaseChanged;

    public Day(DayRules rules)
    {
        this.rules = rules;
    }

    // 이벤트를 연결한 뒤에 부른다.
    public void Begin() => EnterPeriod(0);

    public void Tick(float seconds)
    {
        if (Phase == DayPhase.Closing)
        {
            if (Waiting == 0)
                Next();
            return;
        }

        if (Period == null)
            return;

        elapsed += seconds;
        if (Period.customerInterval > 0f)
        {
            nextCustomerIn -= seconds;
            if (nextCustomerIn <= 0f)
            {
                nextCustomerIn += Period.customerInterval;
                Arrive();
            }
        }

        if (elapsed >= Period.seconds)
            Next();
    }

    // 손님 한 명이 음식을 받았거나, 빵이 타서 주문이 취소됐다.
    public void FinishOrder() => Waiting = Mathf.Max(0, Waiting - 1);

    // 다음 단계로. 시간이 다 됐을 때, 또는 할 일을 마쳤을 때(준비 건너뛰기, 리뷰·정산 확인, 전투 끝).
    public void Next()
    {
        if (Period != null)
        {
            EnterPeriod(periodIndex + 1);
            return;
        }

        if (Phase != DayPhase.Finished)
            SetPhase(Phase + 1);
    }

    public string ClockText()
    {
        if (Period == null)
            return FormatClock(rules.periods[rules.periods.Count - 1].clockTo);
        return FormatClock(Mathf.Lerp(Period.clockFrom, Period.clockTo, elapsed / Period.seconds));
    }

    private static string FormatClock(float hour)
    {
        int minutes = Mathf.FloorToInt(hour * 60f);
        return $"{minutes / 60:00}:{minutes % 60:00}";
    }

    private void EnterPeriod(int index)
    {
        periodIndex = index;
        elapsed = 0f;
        if (Period == null)
        {
            SetPhase(DayPhase.Closing);
            return;
        }

        nextCustomerIn = Period.customerInterval;
        SetPhase(Period.phase);
        for (int i = 0; i < Period.openingCustomers; i++)
            Arrive();
    }

    private void Arrive()
    {
        if (Waiting >= rules.waitingLimit)
            return;
        Waiting++;
        CustomerArrived?.Invoke();
    }

    private void SetPhase(DayPhase phase)
    {
        Phase = phase;
        PhaseChanged?.Invoke();
    }
}
