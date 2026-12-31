using System;
using UnityEngine;
using UnityEngine.InputSystem;

// 스킬 수첩: K나 평판의 별로 열고, 방향키로 고르고, Space로 올리고, Esc나 K로 닫는다. 여는 동안 가게의 시간이 멈춘다. 영업 중에도, 마을에서도 열 수 있다.
// 여기는 무엇을 골랐는지만 안다. 포인트와 저장은 ShopDay가, 시간을 멈추는 일은 ShopPause가 맡는다. 보여 주는 것은 ShopSkillBookView.
public class ShopSkillBook : MonoBehaviour, IEscWindow
{
    public const Key OpenKey = Key.K;   // 재료 칸에 쓰지 않는 글자

    [SerializeField] private LunchRun run;
    [SerializeField] private ShopDay day;
    [SerializeField] private PlayerMover player;
    [SerializeField] private ShopPause pause;

    public bool IsOpen { get; private set; }
    public int Selected { get; private set; }
    public ShopSkillData Picked => day.SkillRules.Skills[Selected];

    public event Action Changed;   // 열고, 닫고, 다른 것을 고르고, 올렸다. 화면을 다시 그릴 때다
    public event Action Raised;
    public event Action Refused;   // 포인트가 없거나 끝까지 올렸다

    // 다른 창이 열려 있거나, 이웃과 말하거나, 재료를 써는 동안에는 열지 않는다
    private bool CanOpen => day.SkillRules != null && run.IsWorking && !run.HandsBusy && !player.Held && !pause.HasOpenWindow && Time.timeScale > 0f;

    private void Start() => ApplyWalk();

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || pause.IsPaused)
            return;
        if (keyboard[OpenKey].wasPressedThisFrame)
            Toggle();
        else if (!IsOpen)
            return;
        else if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)
            Move(-1);
        else if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
            Move(1);
        else if (keyboard.spaceKey.wasPressedThisFrame)
            RaisePicked();
    }

    // 별을 눌러도 열고 닫는다
    public void Toggle()
    {
        if (IsOpen)
            Close();
        else if (CanOpen)
        {
            IsOpen = true;
            pause.Freeze();
            Changed?.Invoke();
        }
    }

    public void Close()
    {
        if (!IsOpen)
            return;
        IsOpen = false;
        pause.Unfreeze();
        Changed?.Invoke();
    }

    // 마우스로 한 줄을 눌렀다. 이미 고른 것이면 올린다
    public void Click(int index)
    {
        if (!IsOpen || pause.IsPaused)
            return;
        if (index == Selected)
            RaisePicked();
        else
            Select(index);
    }

    private void Move(int by)
    {
        int count = day.SkillRules.Skills.Count;
        Select((Selected + by + count) % count);
    }

    private void Select(int index)
    {
        Selected = index;
        Changed?.Invoke();
    }

    private void RaisePicked()
    {
        if (!day.TryRaiseSkill(Picked))
        {
            Refused?.Invoke();
            return;
        }
        ApplyWalk();
        Changed?.Invoke();
        Raised?.Invoke();
    }

    // 걷는 발(PlayerMover)은 가게의 하루를 모르므로 여기서 알려 준다
    private void ApplyWalk() => player.SpeedRate = 1f + day.SkillOf(ShopSkill.Walk);
}
