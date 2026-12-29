using System.Collections.Generic;
using UnityEngine;

// 작업서 한 줄: "무엇을 몇 번". 예: Meat 줄의 Ham × 4
public readonly struct WorkOrderLine
{
    public string Group { get; }            // 주문서의 줄 묶음 (Meat, Cheese, 포장, 손질 단계 등)
    public ScriptableObject Item { get; }   // 재료·사이드·손질 도구 데이터
    public string Label { get; }
    public int Required { get; }
    public bool Thick { get; }              // Shift를 누른 채 넣어야 한다 (두툼한 재료)

    public WorkOrderLine(string group, ScriptableObject item, string label, int required, bool thick = false)
    {
        Thick = thick;
        Group = group;
        Item = item;
        Label = label;
        Required = required;
    }
}

// 작업서: 작업 하나(샌드위치의 한 구역, 포장 한 번, 재료 하나 손질)에서 해야 할 것.
// 타이핑 공통 틀 2층. 낮의 제조·포장·손질이 함께 쓴다. (기획서 4.8)
// 게임 중에 바뀌지 않는다. 진행 상황은 WorkSession이 가진다.
public class WorkOrder
{
    private readonly List<string> groups;
    private readonly List<WorkOrderLine> lines;

    public string Title { get; }
    public string Footer { get; }   // 주문서 맨 아래 (가격 등). 없으면 빈 글
    public IReadOnlyList<string> Groups => groups;   // 표시 순서. 주문에 없는 묶음도 줄은 보인다 (잘못 넣은 것을 보여 주려고)
    public IReadOnlyList<WorkOrderLine> Lines => lines;
    public bool InOrder { get; }    // 손질처럼 작업서 순서대로만 하는 작업
    public int TotalRequired { get; }

    public WorkOrder(string title, IEnumerable<string> groups, IEnumerable<WorkOrderLine> lines,
                     string footer = "", bool inOrder = false)
    {
        Title = title;
        Footer = footer;
        InOrder = inOrder;
        this.groups = new List<string>(groups);
        this.lines = new List<WorkOrderLine>(lines);

        foreach (WorkOrderLine line in this.lines)
            TotalRequired += line.Required;
    }

    public bool IsThick(ScriptableObject item)
    {
        foreach (WorkOrderLine line in lines)
            if (line.Item == item)
                return line.Thick;
        return false;
    }

    public int RequiredOf(ScriptableObject item)
    {
        int total = 0;
        foreach (WorkOrderLine line in lines)
            if (line.Item == item)
                total += line.Required;
        return total;
    }
}
