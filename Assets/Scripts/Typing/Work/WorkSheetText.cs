using System.Collections.Generic;
using System.Text;

// 작업서(주문서)를 화면 글자로 만든다. 제조·포장·손질이 같은 모양을 쓴다. (기획서 4.2 주문서)
//   #12 HamSandwich
//   Meat: Ham x4 ●●○○ [Turkey]      ← ● 넣음, ○ 아직, 빨간 [ ] 잘못 넣음
//   Cheese: American x2 ○○
//   7,000원
// TODO(임시): 회색 임시 UI용 글자(legacy Text 리치 텍스트). 2주차 HTML 시안 후 아이콘으로 바꾼다.
public static class WorkSheetText
{
    public static string Build(WorkOrder order, WorkSession session)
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
                int filled = session != null ? session.Filled(line) : 0;
                sb.Append(' ').Append(line.Label).Append(" x").Append(line.Required).Append(' ');
                sb.Append('●', filled).Append('○', line.Required - filled);
            }

            if (!any)
                sb.Append(" -");

            if (session != null)
            {
                List<WorkEntry> extras = session.ExtrasIn(group);
                foreach (WorkEntry extra in extras)
                    sb.Append(" <color=#ff5a5a>[").Append(extra.Label).Append("]</color>");
            }
            sb.AppendLine();
        }

        if (!string.IsNullOrEmpty(order.Footer))
            sb.Append(order.Footer);
        return sb.ToString().TrimEnd();
    }
}
