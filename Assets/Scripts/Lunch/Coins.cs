using System;
using System.Collections.Generic;

public enum Coin { Gold, Silver, Bronze }

// 게임의 돈. 브론즈 하나가 1이고, 100브론즈가 1실버, 100실버가 1골드다. 계산은 모두 브론즈로 하고, 보여 줄 때만 나눠 적는다 (CoinText).
public static class Coins
{
    public const int Silver = 100;
    public const int Gold = 100 * Silver;

    // 13540 → 골드 1, 실버 35, 브론즈 40. 0인 단위는 빼고, 돈이 하나도 없을 때만 브론즈 0이다(사용자가 정함 2026-12-30). 음수의 부호는 버린다.
    public static List<(Coin coin, int count)> Split(int bronze)
    {
        int left = Math.Abs(bronze);
        var parts = new List<(Coin, int)>();
        if (left >= Gold)
            parts.Add((Coin.Gold, left / Gold));
        if (left % Gold >= Silver)
            parts.Add((Coin.Silver, left % Gold / Silver));
        if (left % Silver > 0 || left == 0)
            parts.Add((Coin.Bronze, left % Silver));
        return parts;
    }
}
