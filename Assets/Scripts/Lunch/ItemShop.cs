using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// 가게에 두는 물건을 파는 자리: 마르타의 양탄자(팁 항아리)와 목수의 목공대(탁자). 앞에서 E로 물건 판을 열고 Space로 산다. 산 물건은 다음 날부터 쓴다. 목수는 하루에 하나만 판다. (Docs/가게_초안.md 7장, 9장)
// 마을은 나가 있을 때만 켜지므로, IngredientMarket처럼 마을 밖(Shop 아래)에 두고 자리만 맞춘다. 돈과 저장은 ShopDay가 맡는다.
public class ItemShop : MonoBehaviour, IEscWindow
{
    [SerializeField] private LunchRun run;
    [SerializeField] private ShopDay day;
    [SerializeField] private PlayerMover player;
    [Tooltip("파는 물건. 앞에 있는 것부터 하나씩 산다")]
    [SerializeField] private ShopItem[] items = Array.Empty<ShopItem>();
    [Tooltip("파는 사람의 물건. 주인이 옆에 있을 때만 판다. 비워 두면 언제나 판다")]
    [SerializeField] private VillagerWares wares;
    [Tooltip("하루에 하나만 판다. 목수의 공사")]
    [SerializeField] private bool oneADay;
    [Tooltip("이만큼 다가오면 E로 판을 열 수 있다(m)")]
    [SerializeField, Min(0.1f)] private float enterRadius = 0.95f;   // TODO(임시)
    [Tooltip("이만큼 멀어지면 판이 들어간다(m). 옆의 재료 상점과 겹치지 않게 한다")]
    [SerializeField, Min(0.1f)] private float leaveRadius = 1f;      // TODO(임시)

    private InputAction buyAction;

    public IReadOnlyList<ShopItem> Items => items;
    public ShopItem NextToBuy => items.FirstOrDefault(item => !day.Progress.Owns(item.Id));   // 다 샀으면 null
    public ShopItem TodaysJob => oneADay ? items.FirstOrDefault(item => day.Progress.Owns(item.Id) && !day.IsInUse(item)) : null;   // 하루에 하나만 파는 곳에서 오늘 이미 산 것. 자고 나면 null
    public bool IsHere { get; private set; }   // 주인공이 이 앞에 서 있다. 이웃과 말하는 동안은 아니다
    public bool IsOpen { get; private set; }   // 물건 판을 열었다. Esc나 E를 누르거나 걸어 나가면 닫힌다

    public event Action Bought;
    public event Action Refused;   // 돈이 모자란다

    private void Awake()
    {
        buyAction = new InputAction("ShopBuy", InputActionType.Button, "<Keyboard>/space");
        buyAction.performed += _ => OnBuy();
    }

    private void OnEnable() => buyAction.Enable();
    private void OnDisable() => buyAction.Disable();
    private void OnDestroy() => buyAction.Dispose();

    private void Update()
    {
        if (Time.timeScale == 0f)   // 일시정지. 열린 판은 그대로 두고 키만 듣지 않는다
            return;
        float distance = player.DistanceTo(transform.position);
        IsHere = (wares == null || wares.OwnerIsHere) && run.IsWorking && !run.AtCounter && !player.Held && distance <= (IsHere ? leaveRadius : enterRadius);
        if (!IsHere)
            Close();
        else if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            IsOpen = !IsOpen;
    }

    public void Close() => IsOpen = false;

    private void OnBuy()
    {
        if (Time.timeScale == 0f || !IsOpen || NextToBuy == null || TodaysJob != null)
            return;
        if (day.TryBuyItem(NextToBuy))
            Bought?.Invoke();
        else
            Refused?.Invoke();
    }
}
