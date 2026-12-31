using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// 게임에 나오는 글을 지금 언어로 바꿔 준다. (스테이지 기획서 1장)
// 글은 번역표(Assets/_Project/Resources/GameText.csv) 하나에 모여 있다. 첫 줄이 "key,ko,en"이고 한 칸이 한 언어다.
// 칸 안의 \n은 줄바꿈, {0}은 숫자나 이름이 들어갈 자리. 언어를 더하려면 칸을 하나 더하면 된다.
// 처음에는 컴퓨터 언어를 따르고(한국어가 아니면 영어), 설정창에서 고르면 저장한다.
public static class GameText
{
    private const string TablePath = "GameText";
    private const string SaveKey = "Language";
    private const string Fallback = "en";   // 빈칸은 영어로 보여 준다

    private static readonly List<string> languages = new List<string>();
    private static Dictionary<string, string[]> table;
    private static readonly List<string> order = new List<string>();   // 번역표에 적힌 차례
    private static int current;

    public static event Action Changed;   // 언어가 바뀌었다. 글을 한 번만 쓰는 화면은 이때 다시 쓴다

    // 에디터에서 Play를 다시 켜면 고친 번역표를 새로 읽는다
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        table = null;
        Changed = null;
    }

    public static string Get(string key)
    {
        if (Find(key) is string text)
            return text;
        Debug.LogWarning($"[번역표] {key}가 없습니다.");
        return key;
    }

    public static bool Has(string key) => Find(key) != null;

    // 이 말로 시작하는 줄들의 이름. 번역표에 적힌 차례대로 (대화의 줄들)
    public static IEnumerable<string> KeysUnder(string prefix)
    {
        Load();
        return order.FindAll(key => key.StartsWith(prefix, StringComparison.Ordinal));
    }

    public static string Get(string key, params object[] values) => string.Format(Get(key), values);

    // 재료·메뉴·음악처럼 데이터 에셋에 영어 이름이 있는 것. 표에 없으면 그 이름 그대로 쓴다.
    public static string Name(string name) => Find("name." + name) ?? name;

    // 설정창의 화살표
    public static void Step(int direction)
    {
        Load();
        current = (current + direction + languages.Count) % languages.Count;
        PlayerPrefs.SetString(SaveKey, languages[current]);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    private static string Find(string key)
    {
        Load();
        if (!table.TryGetValue(key, out string[] row))
            return null;
        string text = row[current] != "" ? row[current] : row[Mathf.Max(0, languages.IndexOf(Fallback))];
        return text != "" ? text : null;
    }

    private static void Load()
    {
        if (table != null)
            return;
        table = new Dictionary<string, string[]>();
        List<string[]> rows = ReadCsv(Resources.Load<TextAsset>(TablePath).text.TrimStart('\uFEFF'));
        languages.Clear();
        order.Clear();
        for (int i = 1; i < rows[0].Length; i++)
            languages.Add(rows[0][i]);
        for (int i = 1; i < rows.Count; i++)
        {
            if (rows[i][0] == "")
                continue;
            var texts = new string[languages.Count];
            for (int j = 0; j < texts.Length; j++)
                texts[j] = j + 1 < rows[i].Length ? rows[i][j + 1].Replace("\\n", "\n") : "";
            if (table.TryAdd(rows[i][0], texts))
                order.Add(rows[i][0]);
            else
                Debug.LogWarning($"[번역표] {rows[i][0]}가 두 번 있습니다.");
        }
        string system = Application.systemLanguage == SystemLanguage.Korean ? "ko" : Fallback;
        current = Mathf.Max(0, languages.IndexOf(PlayerPrefs.GetString(SaveKey, system)));
    }

    // 쉼표나 줄바꿈이 든 칸은 "..."로 감싸고, 그 안의 "는 ""로 쓴다 (엑셀이 저장하는 모양)
    private static List<string[]> ReadCsv(string text)
    {
        var rows = new List<string[]>();
        var row = new List<string>();
        var cell = new StringBuilder();
        bool quoted = false;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (quoted)
            {
                if (c != '"')
                    cell.Append(c);
                else if (i + 1 < text.Length && text[i + 1] == '"')
                {
                    cell.Append('"');
                    i++;
                }
                else
                    quoted = false;
            }
            else if (c == '"')
                quoted = true;
            else if (c == ',')
                EndCell();
            else if (c == '\n')
                EndRow();
            else if (c != '\r')
                cell.Append(c);
        }
        if (cell.Length > 0 || row.Count > 0)
            EndRow();
        return rows;

        void EndCell()
        {
            row.Add(cell.ToString());
            cell.Clear();
        }

        void EndRow()
        {
            EndCell();
            rows.Add(row.ToArray());
            row.Clear();
        }
    }
}
