using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

// 키별 기록: 재료 키를 누를 때마다 한 줄 (기획서 3.3). 어느 키가 어려운지, 멀리서 올 때만 어려운지 보려고 남긴다. 일반 C# 클래스.
//  - 걸린 시간은 바로 앞 입력부터 잰다. 구역의 첫 키는 주문서를 읽는 시간이 섞이므로 앞 키를 비워 둔다.
//  - 앞 입력이 Backspace면 앞 키 자리에 Backspace라고 쓴다 (고치는 시간이 섞임).
public class PlaytestKeyLog
{
    public const string CsvHeader = "round,bins,attempt,practice,stage,order,zone,key,isNew,prev,distance,seconds,right,expected";
    private const string Backspace = "Backspace";

    private readonly List<string> lines = new List<string>();
    private Key previousKey = Key.None;
    private string previous = "";
    private float lastTime;

    // 새 구역(주문)을 치기 시작한다.
    public void StartZone(float now)
    {
        previousKey = Key.None;
        previous = "";
        lastTime = now;
    }

    public void AddBackspace(float now)
    {
        previousKey = Key.None;
        previous = Backspace;
        lastTime = now;
    }

    // context: 라운드~구역까지의 앞 칸들. expected: 틀렸을 때 눌러야 했던 키. 순서가 자유인 주문은 알 수 없어 비워 둔다.
    // 키는 맞았는데 Shift만 틀렸으면 Shift(눌러야 했다)나 NoShift(누르지 말아야 했다).
    public void AddKey(string context, Key key, bool isNew, bool right, string expected, float now)
    {
        string distance = previousKey == Key.None
            ? ""
            : Number(Vector2.Distance(TypingKeyLayout.Position(previousKey), TypingKeyLayout.Position(key)));
        // 쉼표 키가 있어서 화면 글자(,) 대신 키 이름(Comma)을 쓴다. 안 그러면 표의 칸이 밀린다.
        lines.Add(string.Join(",", context, key, isNew ? 1 : 0, previous, distance, Number(now - lastTime), right ? 1 : 0, expected));
        previousKey = key;
        previous = key.ToString();
        lastTime = now;
    }

    // 모아 둔 줄을 꺼내고 비운다.
    public List<string> TakeLines()
    {
        var taken = new List<string>(lines);
        lines.Clear();
        return taken;
    }

    private static string Number(float value) => value.ToString("F3", CultureInfo.InvariantCulture);
}

// 기록을 이 컴퓨터의 파일에 이어 쓴다. 유니티 로그는 에디터를 다시 켜면 사라지기 때문이다. 켤 때마다 새 파일.
// 웹에서는 파일이 플레이어의 브라우저에 갇히므로 쓰지 않는다. 구글 시트 전송(기획서 3.3 ③)이 그 자리를 맡는다.
public class PlaytestFile
{
    private readonly string path;
    private readonly string header;
    private bool failed;

    public static string Folder => Path.Combine(Application.persistentDataPath, "Playtest");

    public PlaytestFile(string name, string header)
    {
        path = Path.Combine(Folder, $"{DateTime.Now:yyyyMMdd_HHmmss}_{name}.csv");
        this.header = header;
    }

    public void Append(IReadOnlyList<string> lines)
    {
        if (failed || lines.Count == 0 || Application.platform == RuntimePlatform.WebGLPlayer)
            return;
        try
        {
            var text = new StringBuilder();
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(Folder);
                text.AppendLine(header);
            }
            foreach (string line in lines)
                text.AppendLine(line);
            File.AppendAllText(path, text.ToString());
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            failed = true;   // 기록을 못 써도 게임은 계속한다
            Debug.LogWarning($"[플레이테스트] 기록 파일을 쓸 수 없음: {e.Message}");
        }
    }
}
