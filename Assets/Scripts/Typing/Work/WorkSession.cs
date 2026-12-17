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
    private readonly List<WorkEntry> entries = new List<WorkEntry>();

    public WorkOrder Order { get; }
    public IReadOnlyList<WorkEntry> Entries => entries;
    public int BackspaceCount => buffer.BackspaceCount;
    public int WrongKeyCount { get; private set; }   // 손질: 막힌 틀린 키
    public TypingVerdict? Verdict { get; private set; }   // Enter 전에는 null
    public bool IsSubmitted => Verdict.HasValue;

    public WorkSession(WorkOrder order, bool allowBackspace = true)
    {
        Order = order;
        buffer = new TypingBuffer(allowBackspace);
    }

    public void Add(WorkEntry entry)
    {
        if (IsSubmitted)
            return;
        buffer.Add(entry.Key);
        entries.Add(entry);
    }

    // Backspace. 지울 것이 없거나 Backspace를 안 쓰는 작업이면 false.
    public bool RemoveLast()
    {
        if (IsSubmitted || !buffer.RemoveLast())
            return false;
        entries.RemoveAt(entries.Count - 1);
        return true;
    }

    // 손질처럼 틀린 키가 들어가지 않는 작업에서, 틀린 키를 눌렀다고 기록만 한다.
    public void RecordWrongKey()
    {
        if (!IsSubmitted)
            WrongKeyCount++;
    }

    // 손질: 작업서 순서상 다음에 해야 할 것. 다 했으면 null.
    public ScriptableObject ExpectedNext()
    {
        int done = entries.Count;
        foreach (WorkOrderLine line in Order.Lines)
        {
            if (done < line.Required)
                return line.Item;
            done -= line.Required;
        }
        return null;
    }

    public int CountOf(ScriptableObject item)
    {
        int count = 0;
        foreach (WorkEntry entry in entries)
            if (entry.Item == item)
                count++;
        return count;
    }

    // 이것을 작업서보다 더 넣었나. 작업서에 없는 것은 하나만 넣어도 그렇다.
    public bool HasExtra(ScriptableObject item) => CountOf(item) > Order.RequiredOf(item);

    // 이 줄에서 채운 개수 (●의 수). 넘친 것은 세지 않는다.
    public int Filled(WorkOrderLine line) => Mathf.Min(CountOf(line.Item), Order.RequiredOf(line.Item));

    // 이 묶음에서 잘못 넣은 것 (더 넣은 것, 작업서에 없는 것). 빨간 아이콘 하나가 한 개.
    public List<WorkEntry> ExtrasIn(string group)
    {
        var extras = new List<WorkEntry>();
        var seen = new Dictionary<ScriptableObject, int>();

        foreach (WorkEntry entry in entries)
        {
            if (entry.Group != group)
                continue;
            seen.TryGetValue(entry.Item, out int count);
            seen[entry.Item] = ++count;
            if (count > Order.RequiredOf(entry.Item))
                extras.Add(entry);
        }
        return extras;
    }

    // 작업서와 정확히 같은가. 아무것도 안 넣는 작업서는 아무것도 안 넣어야 정확하다.
    public bool IsExact
    {
        get
        {
            if (entries.Count != Order.TotalRequired)
                return false;
            foreach (WorkOrderLine line in Order.Lines)
                if (CountOf(line.Item) != Order.RequiredOf(line.Item))
                    return false;
            return true;
        }
    }

    // 완성도 0~1: 채운 개수에서 잘못 넣은 개수를 빼고 필요 개수로 나눈다.
    public float Completion
    {
        get
        {
            int filled = 0;
            var counted = new HashSet<ScriptableObject>();
            foreach (WorkOrderLine line in Order.Lines)
                if (counted.Add(line.Item))
                    filled += Filled(line);

            int wrong = 0;
            foreach (string group in Order.Groups)
                wrong += ExtrasIn(group).Count;

            if (Order.TotalRequired == 0)
                return wrong == 0 ? 1f : 0f;
            return Mathf.Clamp01((float)(filled - wrong) / Order.TotalRequired);
        }
    }

    // Enter: 판정하고 닫는다. 이후에는 넣거나 지울 수 없다.
    public TypingVerdict Submit()
    {
        if (!IsSubmitted)
            Verdict = TypingVerdictRule.Judge(IsExact, BackspaceCount + WrongKeyCount);
        return Verdict.Value;
    }
}
