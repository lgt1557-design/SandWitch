using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

// 타이핑 키 33개 + Backspace + Enter를 읽어서 알려 주기만 한다.
// 어떤 키가 열렸는지, 눌렀을 때 무슨 일이 생기는지는 이 키를 쓰는 쪽(제조, 손질, 전투)이 정한다.
// 작업 화면에 들어갔을 때만 켠다 (컴포넌트 enabled).
// 키를 꾹 누르고 있어도 한 번만 들어간다 (구현 중 결정 2026-12-14).
public class TypingInput : MonoBehaviour
{
    public event Action<Key> KeyPressed;
    public event Action BackspacePressed;
    public event Action EnterPressed;

    private InputAction keyAction;
    private InputAction backspaceAction;
    private InputAction enterAction;

    private void Awake()
    {
        // PassThrough: 여러 키를 동시에 눌러도 각각 들어온다. (Button 타입은 먼저 누른 키만 받는다)
        keyAction = new InputAction("TypingKey", InputActionType.PassThrough);
        foreach (Key key in TypingKeyLayout.AllKeys)
            keyAction.AddBinding(TypingKeyLayout.BindingPath(key));

        backspaceAction = new InputAction("TypingBackspace", InputActionType.Button, "<Keyboard>/backspace");

        enterAction = new InputAction("TypingEnter", InputActionType.PassThrough);
        enterAction.AddBinding("<Keyboard>/enter");
        enterAction.AddBinding("<Keyboard>/numpadEnter");

        keyAction.performed += OnKey;
        backspaceAction.performed += OnBackspace;
        enterAction.performed += OnEnter;
    }

    private void OnEnable()
    {
        keyAction.Enable();
        backspaceAction.Enable();
        enterAction.Enable();
    }

    private void OnDisable()
    {
        keyAction.Disable();
        backspaceAction.Disable();
        enterAction.Disable();
    }

    private void OnDestroy()
    {
        keyAction.Dispose();
        backspaceAction.Dispose();
        enterAction.Dispose();
    }

    private void OnKey(InputAction.CallbackContext ctx)
    {
        if (!ctx.ReadValueAsButton())
            return;   // 뗄 때

        if (ctx.control is KeyControl keyControl)
            KeyPressed?.Invoke(keyControl.keyCode);
    }

    private void OnBackspace(InputAction.CallbackContext ctx) => BackspacePressed?.Invoke();

    private void OnEnter(InputAction.CallbackContext ctx)
    {
        if (ctx.ReadValueAsButton())
            EnterPressed?.Invoke();
    }
}
