using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// 타이핑 키 격자의 고정 배치 (기획서 4.3 구역과 키, 밤전투 2장).
// 실제 키보드 배열 그대로: 윗줄 12, 가운데 줄 11, 아랫줄 10. 키의 위치는 절대 변하지 않는다.
// 낮(제조·포장·손질)과 밤(전투)이 모두 이 배치를 쓴다.
public static class TypingKeyLayout
{
    public static readonly Key[][] Rows =
    {
        new[] { Key.Q, Key.W, Key.E, Key.R, Key.T, Key.Y, Key.U, Key.I, Key.O, Key.P, Key.LeftBracket, Key.RightBracket },
        new[] { Key.A, Key.S, Key.D, Key.F, Key.G, Key.H, Key.J, Key.K, Key.L, Key.Semicolon, Key.Quote },
        new[] { Key.Z, Key.X, Key.C, Key.V, Key.B, Key.N, Key.M, Key.Comma, Key.Period, Key.Slash },
    };

    // 처음에 여는 9칸 (QWE / ASD / ZXC). 성장하면서 오른쪽으로 넓혀 간다.
    public static readonly Key[] StartKeys =
    {
        Key.Q, Key.W, Key.E,
        Key.A, Key.S, Key.D,
        Key.Z, Key.X, Key.C,
    };

    // 칸이 열리는 순서 (기획서 4.3): 처음 9칸 다음, 바로 오른쪽 줄의 맨 윗칸부터 아래로, 그다음 오른쪽 줄. (R → F → V → T → G → B …)
    // 앞에서부터 count개. 플레이테스트(3.3)는 6칸(QWE / ASD)부터 쓴다.
    public static List<Key> OpenOrder(int count)
    {
        var keys = new List<Key>(StartKeys);
        for (int column = 3; keys.Count < count; column++)
        {
            bool any = false;
            foreach (Key[] row in Rows)
            {
                if (column >= row.Length)
                    continue;
                keys.Add(row[column]);
                any = true;
            }
            if (!any)
                break;
        }
        return keys.GetRange(0, System.Math.Min(count, keys.Count));
    }

    public static IEnumerable<Key> AllKeys
    {
        get
        {
            foreach (Key[] row in Rows)
                foreach (Key key in row)
                    yield return key;
        }
    }

    // "QWE"나 "L;'"처럼 붙여 적은 글자를 키로
    public static List<Key> Parse(string labels) => labels.Select(letter => AllKeys.First(key => Label(key)[0] == letter)).ToList();

    // 오른손이 치는 쪽인가 (Y·H·N부터 오른쪽)
    public static bool IsRightHand(Key key) => Rows.Any(row => System.Array.IndexOf(row, key) >= 5);

    // 화면에 보여 줄 글자. 예: Key.Semicolon → ";"
    public static string Label(Key key) => key switch
    {
        Key.LeftBracket => "[",
        Key.RightBracket => "]",
        Key.Semicolon => ";",
        Key.Quote => "'",
        Key.Comma => "<",    // , 와 . 는 작아서 구분하기 힘들다. 같은 키의 윗글자로 쓴다 (구현 중 결정 2026-12-22)
        Key.Period => ">",
        Key.Slash => "/",
        _ => key.ToString(),
    };

    // 기호 키는 글자보다 작아 보여서 화면에서 이만큼 크게 쓴다. 글자 키는 1.
    public static float LabelScale(Key key) => key switch
    {
        Key.Comma or Key.Period => 1.4f,
        Key.Quote => 2.6f,
        Key.Semicolon or Key.Slash or Key.LeftBracket or Key.RightBracket => 1.6f,
        _ => 1f,
    };

    // 키의 자리. 키 한 칸 = 1. 아랫줄로 갈수록 조금씩 오른쪽으로 밀린 실제 키보드 모양. 키 사이 거리를 잴 때 쓴다.
    public static Vector2 Position(Key key)
    {
        for (int row = 0; row < Rows.Length; row++)
        {
            int column = System.Array.IndexOf(Rows[row], key);
            if (column >= 0)
                return new Vector2(column + RowShift[row], row);
        }
        return Vector2.zero;
    }

    private static readonly float[] RowShift = { 0f, 0.25f, 0.75f };

    // Input System 바인딩 경로. 예: Key.LeftBracket → "<Keyboard>/leftBracket"
    public static string BindingPath(Key key)
    {
        string name = key.ToString();
        return "<Keyboard>/" + char.ToLowerInvariant(name[0]) + name.Substring(1);
    }
}
