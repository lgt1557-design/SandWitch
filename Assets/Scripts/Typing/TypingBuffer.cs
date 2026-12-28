using System.Collections.Generic;
using UnityEngine.InputSystem;

// Enter 전까지 누른 키를 순서대로 모아 두는 입력 칸. 낮과 밤이 함께 쓴다.
// - 낮 제조: 넣은 재료 키, Backspace 횟수(Perfect/Good 판정용)
// - 밤 전투: 조합한 명령 키
// - 재료 손질: Backspace 없음 (allowBackspace = false)
public class TypingBuffer
{
    private readonly List<Key> entries = new List<Key>();

    public IReadOnlyList<Key> Entries => entries;
    public int BackspaceCount { get; private set; }
    public bool AllowBackspace { get; }

    public TypingBuffer(bool allowBackspace = true)
    {
        AllowBackspace = allowBackspace;
    }

    public void Add(Key key) => entries.Add(key);

    // 마지막 키 하나를 지운다. 지울 것이 없거나 Backspace를 안 쓰는 작업이면 false.
    public bool RemoveLast()
    {
        if (!AllowBackspace || entries.Count == 0)
            return false;

        entries.RemoveAt(entries.Count - 1);
        BackspaceCount++;
        return true;
    }

    // index번째 키 하나를 지운다 (틀린 것만 골라 지우기). RemoveLast와 같이 센다.
    public bool RemoveAt(int index)
    {
        if (!AllowBackspace || index < 0 || index >= entries.Count)
            return false;

        entries.RemoveAt(index);
        BackspaceCount++;
        return true;
    }

    // 마지막 키가 없던 일이 된다 (방패가 막았다). 지운 것으로 세지 않는다.
    public void CancelLast()
    {
        if (entries.Count > 0)
            entries.RemoveAt(entries.Count - 1);
    }

    // Enter: 지금까지의 입력을 넘겨주고 비운다.
    public List<Key> Submit()
    {
        var submitted = new List<Key>(entries);
        Clear();
        return submitted;
    }

    public void Clear()
    {
        entries.Clear();
        BackspaceCount = 0;
    }
}
