using System;
using UnityEngine;
using UnityEngine.InputSystem;

// 영주의 하인: 오는 날 저녁에 가게에 서 있다. 앞에서 E로 초대장을 열고, 방향키로 고르고 Space나 Enter로 답한다. Esc는 "다음에 갈래요"와 같다. (Docs/가게_초안.md 9장 "성의 규칙")
// 오늘 와 있는지와 답한 뒤의 일은 ShopDay가 알고, 여기는 무엇을 골랐는지만 안다. 초대장은 CastleInviteView가 보여 준다.
[DefaultExecutionOrder(40)]   // VillageTrip이 문을 살핀 뒤에 본다. 문과 겹치면 E는 문이 먼저다
public class CastleServant : MonoBehaviour, IEscWindow
{
    [SerializeField] private LunchRun run;
    [SerializeField] private ShopDay day;
    [SerializeField] private PlayerMover player;
    [SerializeField] private VillageTrip trip;
    [Tooltip("와 있을 때만 보이는 몸")]
    [SerializeField] private GuestFigure body;
    [Tooltip("이만큼 다가오면 E로 초대장을 열 수 있다(m)")]
    [SerializeField, Min(0.1f)] private float radius = 1.7f;   // TODO(임시)

    private bool here;   // 몸이 보인다

    public bool IsHere => here;                      // 가게에 와 있다
    public bool IsOpen { get; private set; }         // 초대장을 열었다. 그동안 주인공은 걷지 않는다
    public bool WillGo { get; private set; } = true;   // 지금 고른 답: 갈래요
    public Transform HintSpot => !IsOpen && CanTalk ? transform : null;   // "E를 눌러 초대장 보기"를 띄울 자리. 없으면 null

    public event Action<bool> Answered;   // 답을 정했다. 참이면 내일 성에 간다

    private bool CanTalk => here && !run.AtCounter && !run.HandsBusy && !player.Held && !trip.IsOut && trip.DoorHere == null && player.DistanceTo(transform.position) <= radius;

    private void Awake() => body.gameObject.SetActive(false);

    private void Update()
    {
        if (Time.timeScale == 0f)   // 일시정지. 열린 창은 그대로 두고 키만 듣지 않는다
            return;
        if (day.ServantIsHere != here)
            Stand(day.ServantIsHere);
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;
        if (IsOpen)
            Listen(keyboard);
        else if (keyboard.eKey.wasPressedThisFrame && CanTalk)
            Open();
    }

    private void Stand(bool on)
    {
        here = on;
        if (!on)
            Shut();   // 새벽 3시가 되어 잠들었다. 답은 다음 저녁에 듣는다
        body.gameObject.SetActive(on);
        if (on)
            body.Play(GuestFigure.Idle);   // 꺼져 있던 동안 동작이 처음으로 돌아갔다
    }

    private void Open()
    {
        WillGo = true;
        IsOpen = player.Held = true;
    }

    private void Shut()
    {
        if (!IsOpen)
            return;
        IsOpen = player.Held = false;
    }

    private void Listen(Keyboard keyboard)
    {
        if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame)
            WillGo = true;
        else if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
            WillGo = false;
        else if (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            Answer(WillGo);
    }

    // 마우스로 단추를 눌렀다
    public void Click(bool go)
    {
        if (IsOpen && Time.timeScale > 0f)
            Answer(go);
    }

    void IEscWindow.Close() => Answer(false);

    private void Answer(bool go)
    {
        if (!IsOpen)
            return;
        Shut();
        day.AnswerServant(go);
        Answered?.Invoke(go);
    }
}
