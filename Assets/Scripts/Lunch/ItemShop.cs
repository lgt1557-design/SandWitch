using System;
using UnityEngine;
using UnityEngine.InputSystem;

// 가게에 두는 물건(팁 항아리)을 파는 자리. 마을 진열대의 왼쪽 앞에 서서 Space로 산다. 산 물건은 다음 날부터 쓴다. (Docs/가게_초안.md 7장)
// 마을은 나가 있을 때만 켜지므로, IngredientMarket처럼 마을 밖(Shop 아래)에 두고 자리만 맞춘다. 돈과 저장은 ShopDay가 맡는다.
public class ItemShop : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private ShopDay day;
    [SerializeField] private PlayerMover player;
    [Tooltip("이만큼 다가오면 판이 나온다(m)")]
    [SerializeField, Min(0.1f)] private float enterRadius = 0.95f;   // TODO(임시)
    [Tooltip("이만큼 멀어지면 판이 들어간다(m). 옆의 재료 상점과 겹치지 않게 한다")]
    [SerializeField, Min(0.1f)] private float leaveRadius = 1f;      // TODO(임시)

    private InputAction buyAction;

    public bool IsHere { get; private set; }   // 주인공이 이 앞에 서 있다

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
        float distance = Vector3.ProjectOnPlane(transform.position - player.transform.position, Vector3.up).magnitude;
        IsHere = run.IsWorking && !run.AtCounter && distance <= (IsHere ? leaveRadius : enterRadius);
    }

    private void OnBuy()
    {
        if (!IsHere || day.NextToBuy == null)
            return;
        if (day.TryBuyItem(day.NextToBuy))
            Bought?.Invoke();
        else
            Refused?.Invoke();
    }
}
