using System.Text;
using UnityEngine;

// 작업서(주문서)를 화면 글자로 만든다. 제조·포장·손질이 같은 모양을 쓴다. (기획서 4.2 주문서)
//   #12 HamSandwich
//   Meat: Ham x4 ●●○○ [Turkey]      ← ● 넣음, ○ 아직, 빨간 [ ] 잘못 넣음
//   Cheese: American x2 ○○
//   7,000원
// TODO(임시): 회색 임시 UI용 글자(legacy Text 리치 텍스트). 2주차 HTML 시안 후 아이콘으로 바꾼다.
public static class WorkSheetText
{
    public static string Build(WorkOrder order, WorkSession session, bool withFooter = true)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"<b>{order.Title}</b>");

        foreach (string group in order.Groups)
        {
            sb.Append(group).Append(':');
            bool any = false;

            foreach (WorkOrderLine line in order.Lines)
            {
                if (line.Group != group)
                    continue;
                any = true;
                sb.Append(' ');
                AppendRow(sb, line, session != null ? session.Filled(line) : 0);
            }

            if (!any)
                sb.Append(" -");

            if (session != null)
                foreach (WorkEntry extra in session.ExtrasIn(group))
                    sb.Append(' ').Append(Extra(extra));
            sb.AppendLine();
        }

        if (withFooter && !string.IsNullOrEmpty(order.Footer))
            sb.Append(order.Footer);
        return sb.ToString().TrimEnd();
    }

    // 영수증 모양: 같은 줄 모양을 단계마다 한 줄씩. 제목은 부르는 쪽이 따로 그린다. (손질, 구현 중 결정 2026-12-19)
    //   벗기기 x1 ●            ← 끝난 줄은 흐리게
    //   ▶ 칼 x5 ●●○○○          ← 지금 할 줄 = 작업서 진행이 다음으로 기다리는 것
    public static string BuildLines(WorkSession session, string doneColor)
    {
        var sb = new StringBuilder();
        ScriptableObject next = session.Order.InOrder ? session.ExpectedNext() : null;   // 순서대로 하는 작업만 표시
        foreach (WorkOrderLine line in session.Order.Lines)
        {
            int filled = session.Filled(line);
            bool current = next != null && line.Item == next;
            if (filled >= line.Required)
                sb.Append("<color=").Append(doneColor).Append('>');
            else
                sb.Append(current ? "<b>▶ " : "    ");
            AppendRow(sb, line, filled);
            sb.AppendLine(filled >= line.Required ? "</color>" : current ? "</b>" : "");
        }

        foreach (string group in session.Order.Groups)
            foreach (WorkEntry extra in session.ExtrasIn(group))
                sb.AppendLine(Extra(extra));
        return sb.ToString().TrimEnd();
    }

    // 한 줄: "Ham x4 ●●○○"
    private static void AppendRow(StringBuilder sb, WorkOrderLine line, int filled) =>
        sb.Append(line.Label).Append(" x").Append(line.Required).Append(' ')
          .Append('●', filled).Append('○', line.Required - filled);

    // 잘못 넣은 것: 빨간 [ ]
    private static string Extra(WorkEntry extra) => $"<color=#ff5a5a>[{extra.Label}]</color>";
}
