using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// 벌레가 하는 일의 네 경우 (스테이지 기획서 3장, 3라운드)
public enum BugCase
{
    None,    // 안 나온다
    Key,     // 처음부터 재료 하나의 키를 가린다
    Count,   // 처음부터 재료 하나의 개수(그림)를 가린다
    Late     // 안 가리다가, 조금 치고 나면 나중에 칠 재료를 가린다
}

// 벌레의 수치. 게임 중에 안 바뀐다. 규칙표(PlaytestRules)에 둔다.
[Serializable]
public class TicketBugNumbers
{
    [Tooltip("안 나옴 · 키 가림 · 개수 가림 · 나중에 가림이 나올 비중. 조리대마다 하나를 뽑는다")]
    [SerializeField] private int[] caseWeights = { 2, 1, 1, 1 };         // TODO(임시)
    [Tooltip("나중에 가림: 이 조리대의 재료를 이만큼 넣으면 나타난다 (0~1)")]
    [SerializeField, Range(0f, 1f)] private float lateAfter = 0.3f;      // TODO(임시)

    public float LateAfter => lateAfter;

    public BugCase Pick()
    {
        int roll = UnityEngine.Random.Range(0, caseWeights.Sum());
        int i = 0;
        while (roll >= caseWeights[i])
            roll -= caseWeights[i++];
        return (BugCase)i;
    }
}

// 조리대 하나의 주문서에 붙는 벌레. 일반 C# 클래스(게임 중에 바뀌는 값).
// 무엇을 가리는지만 정한다. 입력은 막지 않는다: 내쫓아도 되고, 외워서 버텨도 된다. 한 번 내쫓으면 이 조리대에는 다시 안 온다.
public class TicketBug
{
    public const Key ChaseKey = Key.LeftBracket;   // 재료에 쓰지 않는 칸

    private readonly TicketBugNumbers numbers;
    private readonly bool keyOnly;   // 섞인 순서(2단계) 주문서는 칸마다 키가 있어 개수를 가릴 수 없다

    public WorkSession Session { get; }
    public BugCase Case { get; }
    public bool Appeared { get; private set; }
    public bool Chased { get; private set; }
    public bool Visible => Appeared && !Chased;
    public int Line { get; private set; } = -1;      // 가린 재료 (주문서의 몇 번째 줄)
    public bool HidesCount { get; private set; }     // 참이면 개수, 거짓이면 키를 가린다

    public TicketBug(TicketBugNumbers numbers, WorkSession session, bool keyOnly)
    {
        this.numbers = numbers;
        this.keyOnly = keyOnly;
        Session = session;
        Case = session.Order.Lines.Count > 0 ? numbers.Pick() : BugCase.None;
        if (Case == BugCase.Key || Case == BugCase.Count)
            Appear(UnityEngine.Random.Range(0, session.Order.Lines.Count), Case == BugCase.Count);
    }

    // 나중에 가림: 조금 쳤으면, 아직 안 친 재료 중 맨 뒤의 것을 가린다.
    public void Tick()
    {
        if (Case != BugCase.Late || Appeared)
            return;
        IReadOnlyList<WorkOrderLine> lines = Session.Order.Lines;
        int needed = 0, filled = 0, target = -1;
        for (int i = 0; i < lines.Count; i++)
        {
            needed += lines[i].Required;
            filled += Mathf.Min(Session.FilledAt(i), lines[i].Required);
            if (Session.FilledAt(i) == 0)
                target = i;
        }
        if (target >= 0 && filled > 0 && filled >= needed * numbers.LateAfter)
            Appear(target, UnityEngine.Random.value < 0.5f);
    }

    public void Chase() => Chased = Appeared;

    private void Appear(int line, bool hidesCount)
    {
        Line = line;
        HidesCount = hidesCount && !keyOnly;
        Appeared = true;
    }
}
