using System;
using UnityEngine;
using UnityEngine.InputSystem;

// 스킬 수첩: 마녀의 방의 가마솥에 다가가 E로 열고, 방향키로 고르고, Space로 올리고, Esc나 E로 닫는다. 여는 동안 가게의 시간이 멈춘다. 영업 중에도 열 수 있다.
// 여기는 무엇을 골랐는지만 안다. 포인트와 저장은 ShopDay가, 시간을 멈추는 일은 ShopPause가 맡는다. 보여 주는 것은 ShopSkillBookView.
public class ShopSkillBook : MonoBehaviour, IEscWindow
{
    [SerializeField] private LunchRun run;
    [SerializeField] private ShopDay day;
    [SerializeField] private PlayerMover player;
    [SerializeField] private ShopPause pause;
    [SerializeField] private Transform cauldron;
    [Tooltip("가마솥에 이만큼 다가오면 열 수 있다(m). 침대의 자는 자리와 겹치지 않아야 한다")]
    [SerializeField, Min(0.1f)] private float radius = 1.25f;   // TODO(임시)

    public bool IsOpen { get; private set; }
    public bool IsHere => CanOpen && player.DistanceTo(cauldron.position) <= radius;   // 가마솥 앞에 있고 지금 열 수 있다
    public Vector3 Spot => cauldron.position;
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
        if (!IsOpen)
        {
            if (keyboard.eKey.wasPressedThisFrame && IsHere)
                Open();
        }
        else if (keyboard.eKey.wasPressedThisFrame)
            Close();
        else if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)
            Move(-1);
        else if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
            Move(1);
        else if (keyboard.spaceKey.wasPressedThisFrame)
            RaisePicked();
    }

    private void Open()
    {
        IsOpen = true;
        pause.Freeze();
        Changed?.Invoke();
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
