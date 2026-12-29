using System.Collections.Generic;

// 게임의 돈. 브론즈 하나가 1이고, 100브론즈가 1실버, 100실버가 1골드다. 계산은 모두 브론즈로 하고, 보여 줄 때만 나눠 적는다.
public static class Coins
{
    public const int Silver = 100;
    public const int Gold = 100 * Silver;

    // 13540 → "1G 35S 40B". 0인 단위는 적지 않는다. TODO(임시): 동전 그림이 생기면 글자 대신 쓴다
    public static string Text(int bronze)
    {
        if (bronze == 0)
            return "0B";
        int left = bronze < 0 ? -bronze : bronze;
        var parts = new List<string>();
        if (left >= Gold)
            parts.Add($"{left / Gold:N0}G");
        if (left % Gold >= Silver)
            parts.Add($"{left % Gold / Silver}S");
        if (left % Silver > 0)
            parts.Add($"{left % Silver}B");
        return (bronze < 0 ? "-" : "") + string.Join(" ", parts);
    }
}
