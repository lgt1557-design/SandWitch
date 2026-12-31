using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// 가게의 일시정지: Esc로 멈추고 이어 한다. 열린 창(IEscWindow)이 있으면 Esc는 그 창만 닫는다. 시간이 멈춰서 시계, 손님, 써는 일이 함께 멈추고, 키를 듣는 것들은 잠시 끈다. (Docs/가게_초안.md 8장)
// 창의 X나 Alt+F4로 끌 때도 영업 중이면 멈추고 묻는다. 음악은 숲처럼 계속 나온다. 화면은 ShopPauseView가 보여 준다.
public class ShopPause : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [Tooltip("멈춘 동안 끌 것: 키를 듣는 것들. 이웃과의 대화(VillageTalk)는 끄면 대화가 끝나므로 넣지 않는다. 시간이 멈추면 스스로 듣지 않는다")]
    [SerializeField] private Behaviour[] stopped = new Behaviour[0];

    [Tooltip("시작 화면이 있는 씬")]
    [SerializeField] private string titleScene = "PlaytestMaking";

    private Action leave;   // 정말 나갈지 묻는 동안: 나가면 할 일 (시작 화면으로, 게임 끄기)
    private bool confirmed;   // 정말 나가기로 했다. 게임을 끌 때 또 묻지 않는다
    private readonly List<Behaviour> wasOn = new List<Behaviour>();   // 이어 할 때 도로 켤 것
    private InputAction escAction;
    private int frozen;   // 시간을 멈춘 것의 수. 스킬 수첩을 연 채로 게임을 끄려고 하면 둘이 된다
    private IEscWindow[] windows;   // 마을이 꺼져 있어도 찾아 둔다

    public bool IsPaused { get; private set; }
    public bool IsAsking { get; private set; }   // 영업 중에 나가려고 해서, 정말 나갈지 묻고 있다

    public bool HasOpenWindow => windows.Any(window => window.IsOpen);   // Esc로 닫을 창이 열려 있다

    public event Action Changed;

    private void Awake()
    {
        windows = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).OfType<IEscWindow>().ToArray();
        escAction = new InputAction("ShopPause", InputActionType.Button, "<Keyboard>/escape");
        escAction.performed += _ => OnEsc();
        Application.wantsToQuit += OnWantsToQuit;
    }

    private void OnEnable() => escAction.Enable();
    private void OnDisable() => escAction.Disable();

    private void OnDestroy()
    {
        Application.wantsToQuit -= OnWantsToQuit;
        escAction.Dispose();
        if (frozen > 0)
            Time.timeScale = 1f;
    }

    private void OnEsc()
    {
        if (IsAsking)
            CancelLeave();
        else if (IsPaused)
            Resume();
        else if (windows.FirstOrDefault(window => window.IsOpen) is IEscWindow open)
            open.Close();
        else
            Pause();
    }

    private void Pause()
    {
        IsPaused = true;
        Freeze();
        Changed?.Invoke();
    }

    // 가게의 시간과 키를 멈춘다. 멈춘 화면(ShopPauseView)은 나오지 않는다. 부른 쪽이 Unfreeze로 되돌린다
    public void Freeze()
    {
        if (frozen++ > 0)
            return;
        Time.timeScale = 0f;
        foreach (Behaviour part in stopped)
        {
            if (!part.enabled)
                continue;
            part.enabled = false;
            wasOn.Add(part);
        }
    }

    public void Unfreeze()
    {
        if (--frozen > 0)
            return;
        Time.timeScale = 1f;
        foreach (Behaviour part in wasOn)
            part.enabled = true;
        wasOn.Clear();
    }

    public void Resume()
    {
        if (!IsPaused)
            return;
        IsPaused = IsAsking = false;
        Unfreeze();
        Changed?.Invoke();
    }

    // 영업 중의 돈은 정산 때 저장된다. 그 전에 나가면 문을 열기 전으로 돌아가므로 한 번 묻는다.
    public void GoToTitle() => Leave(() => SceneManager.LoadScene(titleScene));   // 멈춘 시간은 OnDestroy가 되돌린다
    public void Quit() => Leave(PlaytestRun.CloseGame);

    private void Leave(Action go)
    {
        if (!run.IsOpen)
        {
            go();
            return;
        }
        Ask(go);
    }

    private void Ask(Action go)
    {
        leave = go;
        IsAsking = true;
        Changed?.Invoke();
    }

    // 게임이 꺼지기 직전에 Unity가 묻는다 (창의 X, Alt+F4, 게임 끄기 버튼). 거짓을 주면 꺼지지 않는다. 에디터의 Play에서는 불리지 않는다.
    private bool OnWantsToQuit()
    {
        if (confirmed || !run.IsOpen)
            return true;
        if (!IsPaused)
            Pause();
        Ask(PlaytestRun.CloseGame);
        return false;
    }

    public void ConfirmLeave()
    {
        confirmed = true;
        leave();
    }

    public void CancelLeave()
    {
        IsAsking = false;
        Changed?.Invoke();
    }
}
