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
    public bool Thick { get; }   // Shift를 누른 채 넣었다

    public WorkEntry(Key key, ScriptableObject item, string group, string label, bool thick = false)
    {
        Thick = thick;
        Key = key;
        Item = item;
        Group = group;
        Label = label;
    }
}

// 작업서 하나를 진행하는 중. 타이핑 공통 틀 2층. (기획서 4.2, 4.8)
// 1층의 TypingBuffer(누른 키, Backspace 횟수) 위에 "무엇을 넣었나"를 얹어
// 진행 표시(●○), 잘못 넣은 것(빨강), 완성도, Enter 때의 판정(TypingVerdict)을 계산한다.
// 재고(통)는 모른다. 재료를 실제로 꺼내고 돌려주는 일은 쓰는 쪽(제조라면 Sandwich)이 한다.
public class WorkSession
{
    private readonly TypingBuffer buffer;
    private readonly VerdictRule rule;
    private readonly List<WorkEntry> entries = new List<WorkEntry>();

    // 넣은 것마다 맞았나 틀렸나. 넣거나 지울 때만 다시 센다 (화면이 한 프레임에 여러 번 물어서).
    private readonly List<bool> wrong = new List<bool>();
    private readonly List<int> lineOf = new List<int>();   // 넣은 것마다 작업서의 몇 번째 줄에서 일어났나
    private readonly List<int> readingOrder = new List<int>();   // 화면에서 읽는 줄 순서
    private int[] filled;             // 줄마다 맞게 채운 수
    private int matched;              // 순서대로 하는 작업: 작업서 앞에서부터 맞게 넣은 수
    private int version;
    private int evaluatedVersion = -1;

    public WorkOrder Order { get; }
    public IReadOnlyList<WorkEntry> Entries => entries;
    public int Version => version;   // 넣거나 지울 때마다 오른다. 화면이 다시 그릴지 판단할 때 본다 (지우고 바로 넣으면 개수는 같다)
    public int BackspaceCount => buffer.BackspaceCount;
    public int WrongKeyCount { get; private set; }   // 들어가지 않은 틀린 키 (손질: 막힌 키, 제조: 닫힌·빈 칸)
    public int ExtraAddCount { get; private set; }   // 잘못 넣은 횟수(더 넣음, 없는 것, 순서 틀림). Backspace로 지운 것도 센다 (기록용)
    public TypingVerdict? Verdict { get; private set; }   // Enter 전에는 null
    public bool IsSubmitted => Verdict.HasValue;

    public WorkSession(WorkOrder order, bool allowBackspace = true, VerdictRule rule = VerdictRule.Mistakes)
    {
        Order = order;
        this.rule = rule;
        buffer = new TypingBuffer(allowBackspace);

        // 순서대로 하는 작업은 줄 순서 그대로, 순서 자유는 묶음(Meat, Cheese …)끼리 모아서 보여 준다.
        for (int i = 0; order.InOrder && i < order.Lines.Count; i++)
            readingOrder.Add(i);
        foreach (string group in order.Groups)
            for (int i = 0; !order.InOrder && i < order.Lines.Count; i++)
                if (order.Lines[i].Group == group)
                    readingOrder.Add(i);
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

    // 가장 최근에 잘못 넣은 것 하나만 지운다. 맞게 넣은 것은 그대로다. 지운 자리를 돌려주고, 틀린 것이 없으면 -1.
    // 틀린 것은 순서를 세지 않으므로(Evaluate) 가운데에서 빼도 나머지의 맞고 틀림은 바뀌지 않는다.
    public int RemoveLastWrong()
    {
        if (IsSubmitted)
            return -1;
        Evaluate();
        int index = wrong.LastIndexOf(true);
        if (index < 0 || !buffer.RemoveAt(index))
            return -1;
        entries.RemoveAt(index);
        version++;
        return index;
    }

    // 방금 넣은 것이 없던 일이 된다 (방패가 막았다). Backspace로 세지 않으므로 판정도 깎이지 않는다. 틀린 횟수(기록용)에는 남는다.
    public void CancelLast()
    {
        if (IsSubmitted || entries.Count == 0)
            return;
        buffer.CancelLast();
        entries.RemoveAt(entries.Count - 1);
        version++;
    }

    // 틀린 키가 들어가지 않았을 때(손질, 닫힌·빈 칸), 눌렀다고 기록만 한다.
    public void RecordWrongKey()
    {
        if (!IsSubmitted)
            WrongKeyCount++;
    }

    // 넣은 것 하나하나가 틀렸나 정한다.
    //  - 두툼한 재료를 Shift 없이 넣거나, 보통 재료를 Shift와 함께 넣으면 틀림. 넣은 수에도 들어가지 않는다.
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
        MarkWrong();
        PlaceOnLines();
    }

    private void MarkWrong()
    {
        if (Order.InOrder)
        {
            foreach (WorkEntry entry in entries)
            {
                bool right = entry.Item == ItemAt(matched) && ThickFits(entry);
                wrong.Add(!right);
                if (right)
                    matched++;
            }
            return;
        }

        var seen = new Dictionary<ScriptableObject, int>();
        foreach (WorkEntry entry in entries)
        {
            if (!ThickFits(entry))
            {
                wrong.Add(true);
                continue;
            }
            seen.TryGetValue(entry.Item, out int count);
            seen[entry.Item] = ++count;
            wrong.Add(count > Order.RequiredOf(entry.Item));
        }
    }

    private bool ThickFits(WorkEntry entry) => entry.Thick == Order.IsThick(entry.Item);

    // 넣은 것마다 어느 줄에서 일어났나.
    //  - 맞은 것과, Shift를 틀린 것: 그 재료의 줄.
    //  - 틀린 것: 이미 다 채운 재료를 더 넣었으면 그 재료의 줄, 아니면 그때 채우고 있던(다음에 채울) 줄.
    // 주문서가 틀린 것을 "틀린 그 자리"에 보여 주려고 쓴다. (구현 중 결정 2026-12-22)
    private void PlaceOnLines()
    {
        lineOf.Clear();
        filled = new int[Order.Lines.Count];
        int at = 0;   // readingOrder에서 마지막으로 맞게 넣은 줄의 자리
        for (int e = 0; e < entries.Count; e++)
        {
            int open = readingOrder.FindIndex(i => Order.Lines[i].Item == entries[e].Item && filled[i] < Order.Lines[i].Required);
            if (!wrong[e] && open >= 0)
            {
                at = open;
                filled[readingOrder[at]]++;
                lineOf.Add(readingOrder[at]);
                continue;
            }
            int own = open < 0 ? readingOrder.FindLastIndex(i => Order.Lines[i].Item == entries[e].Item)
                    : Order.InOrder ? -1 : open;   // 순서가 자유인데 덜 찬 줄이 있으면 Shift만 틀린 것이다
            int place = own >= 0 ? own : NextOpen(at);
            lineOf.Add(place < readingOrder.Count ? readingOrder[place] : -1);
        }
    }

    // 지금 채우고 있는 줄: from부터 아래로, 없으면 위에서부터 덜 찬 줄. 모두 찼으면 from.
    private int NextOpen(int from)
    {
        for (int step = 0; step < readingOrder.Count; step++)
        {
            int place = (from + step) % readingOrder.Count;
            if (filled[readingOrder[place]] < Order.Lines[readingOrder[place]].Required)
                return place;
        }
        return from;
    }

    // 넣은 것이 일어난 작업서 줄 번호. 작업서에 줄이 하나도 없으면 -1.
    public int LineOf(int entryIndex)
    {
        Evaluate();
        return lineOf[entryIndex];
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

    // 방금 넣은 것이 Shift를 틀렸나 (빼먹었거나, 보통 재료에 눌렀거나)
    public bool LastMissedShift => entries.Count > 0 && !ThickFits(entries[entries.Count - 1]);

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
        Evaluate();
        return filled[lineIndex];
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

    // 맞게 넣은 개수. 넘친 것·틀린 것은 세지 않는다.
    public int FilledCount
    {
        get
        {
            int filled = 0;
            for (int i = 0; i < Order.Lines.Count; i++)
                filled += FilledAt(i);
            return filled;
        }
    }

    // 완성도 0~1: 채운 개수에서 잘못 넣은 개수를 빼고 필요 개수로 나눈다.
    public float Completion
    {
        get
        {
            int filled = FilledCount;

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
                ? TypingVerdictRule.ByLostGroups(WrongGroupCount, BackspaceCount + WrongKeyCount)
                : TypingVerdictRule.Judge(IsExact, BackspaceCount + WrongKeyCount);
        return Verdict.Value;
    }
}
