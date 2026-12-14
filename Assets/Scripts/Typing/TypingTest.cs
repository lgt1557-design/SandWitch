using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// TODO(임시): 공통 입력 틀 확인용 테스트. TypingTest 씬에서만 쓴다. 낮 제조·밤 전투가 붙으면 지운다.
// 열린 9칸(QWE/ASD/ZXC)을 누르면 입력 칸에 쌓이고, Backspace로 지우고, Enter로 콘솔에 보낸다.
public class TypingTest : MonoBehaviour
{
    [SerializeField] private TypingInput typingInput;
    [SerializeField] private KeyGridView grid;
    [SerializeField] private Text bufferText;
    [Tooltip("끄면 재료 손질처럼 Backspace가 동작하지 않는다")]
    [SerializeField] private bool allowBackspace = true;

    private TypingBuffer buffer;
    private HashSet<Key> openKeys;

    private void Start()
    {
        buffer = new TypingBuffer(allowBackspace);
        openKeys = new HashSet<Key>(TypingKeyLayout.StartKeys);

        foreach (Key key in TypingKeyLayout.AllKeys)
            grid.SetCell(key, "", openKeys.Contains(key));

        typingInput.KeyPressed += OnKey;
        typingInput.BackspacePressed += OnBackspace;
        typingInput.EnterPressed += OnEnter;
        Refresh();
    }

    private void OnDestroy()
    {
        if (typingInput == null)
            return;
        typingInput.KeyPressed -= OnKey;
        typingInput.BackspacePressed -= OnBackspace;
        typingInput.EnterPressed -= OnEnter;
    }

    private void OnKey(Key key)
    {
        bool open = openKeys.Contains(key);
        if (open)
            buffer.Add(key);
        grid.Flash(key, open);
        Refresh();
    }

    private void OnBackspace()
    {
        buffer.RemoveLast();
        Refresh();
    }

    private void OnEnter()
    {
        int backspaces = buffer.BackspaceCount;
        List<Key> submitted = buffer.Submit();
        Debug.Log($"[타이핑 테스트] Enter: {Join(submitted)} (Backspace {backspaces}회)");
        Refresh();
    }

    private void Refresh()
    {
        bufferText.text = $"입력: {Join(buffer.Entries)}\nBackspace {buffer.BackspaceCount}회   (Enter로 보내기)";
    }

    private static string Join(IEnumerable<Key> keys) => string.Join(" ", keys.Select(TypingKeyLayout.Label));
}
