using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 작업서 대로 지금 넣은 것 하나. (어느 키로, 무엇을, 주문서의 어느 줄 묶음에)
public readonly struct WorkEntry
{
    public Key Key { get; }
    public ScriptableObject Item { get; }
    public string Group { get; }
    public string Label { get; }

    public WorkEntry(Key key, ScriptableObject item, string group, string label)
    {
        Key = key;
        Item = item;
        Group = group;
        Label = label;
    }
}

// 작업서 하나를 진행하는 중. 타이핑 공통 틀 2층. (기획서 4.2, 4.8)
// 1층의 TypingBuffer(누른 키, Backspace 횟수) 위에 "무엇을 넣었나"를 얹어
// 진행 표시(●○), 잘못 넣은 것(빨강), 완성도, Enter 때의 Perfect/Good/Bad를 계산한다.
// 재고(통)는 모른다. 재료를 실제로 꺼내고 돌려주는 일은 쓰는 쪽(제조라면 Sandwich)이 한다.
public class WorkSession
{
    private readonly TypingBuffer buffer;
    private readonly VerdictRule rule;
    private readonly List<WorkEntry> entries = new List<WorkEntry>();

    // 넣은 것마다 맞았나 틀렸나. 넣거나 지울 때만 다시 센다 (화면이 한 프레임에 여러 번 물어서).
    private readonly List<bool> wrong = new List<bool>();
    private int matched;              // 순서대로 하는 작업: 작업서 앞에서부터 맞게 넣은 수
    private int version;
    private int evaluatedVersion = -1;

    public WorkOrder Order { get; }
    public IReadOnlyList<WorkEntry> Entries => entries;
    public int BackspaceCount => buffer.BackspaceCount;
    public int WrongKeyCount { get; private set; }   // 손질: 막힌 틀린 키
    public int ExtraAddCount { get; private set; }   // 잘못 넣은 횟수(더 넣음, 없는 것, 순서 틀림). Backspace로 지운 것도 센다 (기록용)
    public TypingVerdict? Verdict { get; private set; }   // Enter 전에는 null
    public bool IsSubmitted => Verdict.HasValue;

    public WorkSession(WorkOrder order, bool allowBackspace = true, VerdictRule rule = VerdictRule.Mistakes)
    {
        Order = order;
        this.rule = rule;
        buffer = new TypingBuffer(allowBackspace);
    }

    public void Add(WorkEntry entry)
    {
        if (IsSubmitted)
            return;
        buffer.Add(entry.Key);
        entries.Add(entry);
        version++;
        if (LastIsWrong)
            ExtraAddCount++;
    }

    // Backspace. 지울 것이 없거나 Backspace를 안 쓰는 작업이면 false.
    public bool RemoveLast()
    {
        if (IsSubmitted || !buffer.RemoveLast())
            return false;
        entries.RemoveAt(entries.Count - 1);
        version++;
        return true;
    }

    // 손질처럼 틀린 키가 들어가지 않는 작업에서, 틀린 키를 눌렀다고 기록만 한다.
    public void RecordWrongKey()
    {
        if (!IsSubmitted)
            WrongKeyCount++;
    }

    // 넣은 것 하나하나가 틀렸나 정한다.
    //  - 순서 자유: 작업서보다 더 넣었거나 작업서에 없으면 틀림.
    //  - 순서대로(손질, 주문 1·2단계): 작업서가 지금 기다리는 것과 다르면 틀림. 틀린 것은 진행을 바꾸지 않고
    //    작업서는 계속 같은 것을 기다린다. (구현 중 결정 2026-12-21: 틀린 키만 빨갛게)
    private void Evaluate()
    {
        if (evaluatedVersion == version)
            return;
        evaluatedVersion = version;
        wrong.Clear();
        matched = 0;

        if (Order.InOrder)
        {
            foreach (WorkEntry entry in entries)
            {
                bool right = entry.Item == ItemAt(matched);
                wrong.Add(!right);
                if (right)
                    matched++;
            }
            return;
        }

        var seen = new Dictionary<ScriptableObject, int>();
        foreach (WorkEntry entry in entries)
        {
            seen.TryGetValue(entry.Item, out int count);
            seen[entry.Item] = ++count;
            wrong.Add(count > Order.RequiredOf(entry.Item));
        }
    }

    // 작업서를 한 장씩 늘어놓았을 때 index번째. 넘으면 null.
    private ScriptableObject ItemAt(int index)
    {
        foreach (WorkOrderLine line in Order.Lines)
        {
            if (index < line.Required)
                return line.Item;
            index -= line.Required;
        }
        return null;
    }

    public bool IsWrong(int entryIndex)
    {
        Evaluate();
        return wrong[entryIndex];
    }

    public bool LastIsWrong => entries.Count > 0 && IsWrong(entries.Count - 1);

    // 순서대로 하는 작업: 작업서 앞에서부터 맞게 넣은 수 (주문서 아이콘 띠의 "지금 칸").
    public int MatchedCount
    {
        get
        {
            Evaluate();
            return matched;
        }
    }

    // 순서대로 하는 작업에서 다음에 해야 할 것. 다 했으면 null.
    public ScriptableObject ExpectedNext() => ItemAt(MatchedCount);

    public int CountOf(ScriptableObject item)
    {
        int count = 0;
        foreach (WorkEntry entry in entries)
            if (entry.Item == item)
                count++;
        return count;
    }

    // 작업서 lineIndex번째 줄에서 채운 개수 (●의 수). 넘친 것·틀린 것은 세지 않는다.
    public int FilledAt(int lineIndex)
    {
        WorkOrderLine line = Order.Lines[lineIndex];
        if (!Order.InOrder)
            return Mathf.Min(CountOf(line.Item), Order.RequiredOf(line.Item));

        int start = 0;
        for (int i = 0; i < lineIndex; i++)
            start += Order.Lines[i].Required;
        return Mathf.Clamp(MatchedCount - start, 0, line.Required);
    }

    // 줄로 묻기. 같은 줄이 두 번 있는 작업서(주문 2단계)에서는 FilledAt을 쓴다.
    public int Filled(WorkOrderLine line)
    {
        for (int i = 0; i < Order.Lines.Count; i++)
            if (Order.Lines[i].Equals(line))
                return FilledAt(i);
        return 0;
    }

    // 이 묶음에서 잘못 넣은 것 (더 넣은 것, 작업서에 없는 것, 순서가 틀린 것). 빨간 아이콘 하나가 한 개.
    public List<WorkEntry> ExtrasIn(string group)
    {
        Evaluate();
        var extras = new List<WorkEntry>();
        for (int i = 0; i < entries.Count; i++)
            if (wrong[i] && entries[i].Group == group)
                extras.Add(entries[i]);
        return extras;
    }

    private bool AllFilled(string group)
    {
        for (int i = 0; i < Order.Lines.Count; i++)
            if ((group == null || Order.Lines[i].Group == group) && FilledAt(i) < Order.Lines[i].Required)
                return false;
        return true;
    }

    // 작업서와 정확히 같은가. 아무것도 안 넣는 작업서는 아무것도 안 넣어야 정확하다.
    public bool IsExact => entries.Count == Order.TotalRequired && AllFilled(null);

    // 틀린 줄 묶음: 묶음 안에 모자라거나, 잘못 넣은 것이 있다. 제조에서는 잃은 별과 같다.
    public IEnumerable<string> WrongGroups
    {
        get
        {
            foreach (string group in Order.Groups)
                if (ExtrasIn(group).Count > 0 || !AllFilled(group))
                    yield return group;
        }
    }

    public int WrongGroupCount
    {
        get
        {
            int count = 0;
            foreach (string _ in WrongGroups)
                count++;
            return count;
        }
    }

    // 완성도 0~1: 채운 개수에서 잘못 넣은 개수를 빼고 필요 개수로 나눈다.
    public float Completion
    {
        get
        {
            int filled = 0;
            for (int i = 0; i < Order.Lines.Count; i++)
                filled += FilledAt(i);

            Evaluate();
            int wrongCount = 0;
            foreach (bool isWrong in wrong)
                if (isWrong)
                    wrongCount++;

            if (Order.TotalRequired == 0)
                return wrongCount == 0 ? 1f : 0f;
            return Mathf.Clamp01((float)(filled - wrongCount) / Order.TotalRequired);
        }
    }

    // Enter: 판정하고 닫는다. 이후에는 넣거나 지울 수 없다.
    public TypingVerdict Submit()
    {
        if (!IsSubmitted)
            Verdict = rule == VerdictRule.LostGroups
                ? TypingVerdictRule.ByLostGroups(WrongGroupCount)
                : TypingVerdictRule.Judge(IsExact, BackspaceCount + WrongKeyCount);
        return Verdict.Value;
    }
}
