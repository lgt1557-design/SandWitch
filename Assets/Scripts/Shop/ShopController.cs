using System;
using UnityEngine;
using UnityEngine.InputSystem;

// 매장 돌아다니기 ↔ 구역 작업 전환. 구역 앞에서 E로 들어가고 Esc로 나온다. (기획서 4.1)
// 구역 안에서 무엇을 하는지는 모른다. 제조는 MakingController, 손질은 PrepController에 "들어왔다 / 나갔다"만 알린다.
// 영업이 끝나면 DayController가 이 컴포넌트를 끈다. 그때 구역에서 나온다.
public class ShopController : MonoBehaviour
{
    [SerializeField] private PlayerMover player;
    [SerializeField] private ShopCamera shopCamera;
    [SerializeField] private MakingController making;
    [SerializeField] private PrepController prep;
    [SerializeField] private TypingInput typingInput;
    [Tooltip("제조 화면의 UI 묶음. 구역 안에서만 보인다")]
    [SerializeField] private GameObject makingScreen;
    [Tooltip("손질 화면의 UI 묶음. 손질대 안에서만 보인다")]
    [SerializeField] private GameObject prepScreen;
    [SerializeField] private ShopZone[] zones;
    [Tooltip("걸어 다닐 때 Esc로 여는 설정창. 구역 안의 Esc는 구역에서 나온다")]
    [SerializeField] private DaySettingsWindow settings;
    [Tooltip("영업 전에 조리대에 들어가려 할 때 안내를 보여 주는 시간")]
    [SerializeField, Min(0f)] private float closedNoticeSeconds = 2f;

    private InputAction enterAction;
    private InputAction leaveAction;
    private float closedNoticeUntil;

    public bool IsOpen { get; set; } = true;   // 가게를 열었나. 하루(DayController)가 알려 준다
    public ShopZone CurrentZone { get; private set; }   // 들어가 있는 구역. 매장을 돌아다니는 중이면 null
    public ShopZone NearZone { get; private set; }      // E로 들어갈 수 있는 구역. 없으면 null

    // 준비 시간에는 만들 주문이 없으므로 손질대에만 들어갈 수 있다. (구현 중 결정 2026-12-17)
    public bool CanEnter(ShopZone zone) => IsOpen || zone.Kind == ShopZoneKind.Prep;
    public bool ShowsClosedNotice => NearZone != null && !CanEnter(NearZone) && Time.time < closedNoticeUntil;

    // 구역에 들어가는 순간. 작업이 시작되기 전이라 들고 온 통을 먼저 넣을 수 있다.
    public event Action<ShopZone> ZoneEntered;

    private void Awake()
    {
        enterAction = new InputAction("ShopEnterZone", InputActionType.Button, "<Keyboard>/e");
        leaveAction = new InputAction("ShopLeaveZone", InputActionType.Button, "<Keyboard>/escape");
        enterAction.performed += _ => EnterNearZone();
        leaveAction.performed += _ => OnEscape();
        ApplyMode();
    }

    private void OnEnable()
    {
        enterAction.Enable();
        leaveAction.Enable();
        ApplyMode();
    }

    private void OnDisable()
    {
        enterAction.Disable();
        leaveAction.Disable();
        if (!gameObject.scene.isLoaded)
            return;   // Play를 끄거나 씬이 닫히는 중: 플레이어와 카메라가 먼저 사라졌을 수 있다
        LeaveZone();
        player.enabled = false;
    }

    private void OnDestroy()
    {
        enterAction.Dispose();
        leaveAction.Dispose();
    }

    private void Update()
    {
        NearZone = CurrentZone == null ? FindNearZone() : null;

        // 타이핑은 들어온 다음에 켠다. E를 누른 그 입력이 재료 키 E로 또 들어가지 않게 한다.
        typingInput.enabled = CurrentZone != null;
    }

    public static ZoneType MakingZoneOf(ShopZoneKind kind) => kind switch
    {
        ShopZoneKind.Meat => ZoneType.Meat,
        ShopZoneKind.Vegetable => ZoneType.Vegetable,
        _ => ZoneType.Packaging
    };

    public void EnterNearZone()
    {
        if (CurrentZone != null || NearZone == null)
            return;

        if (!CanEnter(NearZone))
        {
            closedNoticeUntil = Time.time + closedNoticeSeconds;
            return;
        }

        CurrentZone = NearZone;
        NearZone = null;
        ApplyMode();   // 화면을 먼저 켜야 키 격자에 글자를 쓸 수 있다
        ZoneEntered?.Invoke(CurrentZone);
        if (CurrentZone.Kind == ShopZoneKind.Prep)
            prep.Enter();
        else
            making.EnterZone(MakingZoneOf(CurrentZone.Kind));
        shopCamera.ShowZone(CurrentZone);
    }

    private void OnEscape()
    {
        if (CurrentZone != null)
            LeaveZone();
        else if (settings != null)
            settings.Open();
    }

    public void LeaveZone()
    {
        if (CurrentZone == null)
            return;

        CurrentZone = null;
        typingInput.enabled = false;
        making.LeaveZone();   // 들어가 있지 않은 쪽은 아무 일도 하지 않는다
        prep.Leave();
        shopCamera.ShowShop();
        ApplyMode();
    }

    private void ApplyMode()
    {
        player.enabled = CurrentZone == null;
        bool prepping = CurrentZone != null && CurrentZone.Kind == ShopZoneKind.Prep;
        makingScreen.SetActive(CurrentZone != null && !prepping);
        prepScreen.SetActive(prepping);
    }

    private ShopZone FindNearZone()
    {
        ShopZone nearest = null;
        float nearestDistance = float.MaxValue;
        foreach (ShopZone zone in zones)
        {
            Vector3 offset = zone.transform.position - player.transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            if (distance > zone.Radius || distance >= nearestDistance)
                continue;
            nearest = zone;
            nearestDistance = distance;
        }
        return nearest;
    }
}
