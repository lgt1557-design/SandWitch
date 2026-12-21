using System;
using System.Collections.Generic;
using UnityEngine;

// 손님이 있는 매장 앞쪽: 손님을 들여보내고 키오스크와 기다리는 자리를 나눠 준다. (기획서 4.3 손님과 주문)
// 주문할 순간을 알리기만 한다. 재고, 돈, 제조는 모른다. 그것은 DayController가 이어 준다.
public class CustomerFloor : MonoBehaviour
{
    [SerializeField] private Customer customerPrefab;
    [SerializeField] private ShopController shop;
    [SerializeField] private Transform viewCamera;

    [Header("TODO(임시): 플레이 테스트로 조정")]
    [Tooltip("1초에 걷는 거리(m)")]
    [SerializeField, Min(0.1f)] private float walkSpeed = 6f;
    [Tooltip("키오스크 앞에서 주문하는 시간(초)")]
    [SerializeField, Min(0f)] private float orderSeconds = 1.5f;

    [Header("자리")]
    [SerializeField] private Transform entrance;
    [SerializeField] private Transform exit;
    [SerializeField] private Transform pickup;
    [Tooltip("키오스크마다 손님이 서는 곳")]
    [SerializeField] private Transform[] kioskSpots;
    [Tooltip("키오스크가 모두 찼을 때 맨 앞 손님이 서는 곳. 오른쪽(빨간 축)으로 줄을 선다")]
    [SerializeField] private Transform kioskLine;
    [SerializeField, Min(0.1f)] private float lineGap = 1.6f;
    [Tooltip("음식을 기다리는 곳. 손님 한도(DayRules)만큼 필요하다. 앞에 있는 곳부터 채운다")]
    [SerializeField] private Transform[] waitSpots;
    [Tooltip("주문대에서 기다리는 자리로 갈 때 거치는 통로 (탁자를 뚫고 가지 않게). 비워 두면 곧장 간다")]
    [SerializeField] private Transform toWaitAisle;
    [Tooltip("나갈 때 거치는 통로. 비워 두면 곧장 문으로 간다")]
    [SerializeField] private Transform toExitAisle;

    private readonly List<Customer> inLine = new List<Customer>();   // 키오스크 차례를 기다리는 손님
    private Customer[] atKiosk;
    private float[] orderLeft;   // 키오스크마다 주문이 끝날 때까지 남은 시간
    private Customer[] atWaitSpot;

    // 키오스크에서 주문을 마쳤다. 받은 쪽은 TakeOrder나 SendAway로 답한다.
    public event Action<Customer> Ordering;

    private void Awake()
    {
        atKiosk = new Customer[kioskSpots.Length];
        orderLeft = new float[kioskSpots.Length];
        atWaitSpot = new Customer[waitSpots.Length];
    }

    // 새 날: 매장에 남아 있는 손님을 모두 내보낸다.
    public void StartNewDay()
    {
        foreach (Customer customer in GetComponentsInChildren<Customer>())
            Destroy(customer.gameObject);
        inLine.Clear();
        Array.Clear(atKiosk, 0, atKiosk.Length);
        Array.Clear(atWaitSpot, 0, atWaitSpot.Length);
    }

    public void Enter(SandwichRecipe recipe, IReadOnlyList<IngredientData> sides)
    {
        Customer customer = Instantiate(customerPrefab, entrance.position, entrance.rotation, transform);
        customer.Enter(recipe, sides, walkSpeed, shop, viewCamera);
        inLine.Add(customer);
        customer.WalkTo(LinePoint(inLine.Count - 1));
    }

    // 주문을 받았다. 빈 자리로 가서 기다린다.
    public void TakeOrder(Customer customer, int orderNumber)
    {
        customer.SetOrder(orderNumber);
        int spot = Array.IndexOf(atWaitSpot, null);
        if (spot < 0)
        {
            Debug.LogError("[손님] 기다리는 자리가 모자랍니다. waitSpots를 손님 한도만큼 늘려 주세요.", this);
            return;
        }
        atWaitSpot[spot] = customer;
        customer.WalkTo(Via(toWaitAisle, waitSpots[spot].position));
    }

    // 팔 수 있는 메뉴가 없어 주문하지 못한 손님을 내보낸다.
    public void SendAway(Customer customer) => customer.LeaveEmptyHanded(Via(toWaitAisle, ExitWay()));

    // 환불 후 다시 주문해 번호가 바뀌었다. 자리는 그대로다.
    public void ChangeOrder(int oldNumber, int newNumber) => Find(oldNumber)?.SetOrder(newNumber);

    // 음식이 나왔다. 먼저 완성된 손님이 먼저 받는다.
    public void Serve(int orderNumber) => Release(orderNumber)?.TakeFoodAndLeave(Via(pickup, ExitWay()));

    // 음식을 받지 못하고 끝난 주문 (환불).
    public void SendAway(int orderNumber) => Release(orderNumber)?.LeaveEmptyHanded(ExitWay());

    private void Update()
    {
        for (int i = 0; i < atKiosk.Length; i++)
        {
            if (atKiosk[i] == null)
                CallNext(i);
            else if (atKiosk[i].HasArrived)
                TickOrder(i);
        }
    }

    private void CallNext(int kiosk)
    {
        if (inLine.Count == 0)
            return;

        Customer customer = inLine[0];
        inLine.RemoveAt(0);
        atKiosk[kiosk] = customer;
        orderLeft[kiosk] = orderSeconds;
        customer.WalkTo(kioskSpots[kiosk].position);
        for (int i = 0; i < inLine.Count; i++)
            inLine[i].WalkTo(LinePoint(i));
    }

    private void TickOrder(int kiosk)
    {
        orderLeft[kiosk] -= Time.deltaTime;
        if (orderLeft[kiosk] > 0f)
            return;

        Customer customer = atKiosk[kiosk];
        atKiosk[kiosk] = null;
        Ordering?.Invoke(customer);
    }

    private Vector3[] ExitWay() => Via(toExitAisle, exit.position);

    // 지점이 있으면 먼저 거쳐 가는 길을 만든다.
    private static Vector3[] Via(Transform first, params Vector3[] rest)
    {
        if (first == null)
            return rest;
        var way = new Vector3[rest.Length + 1];
        way[0] = first.position;
        rest.CopyTo(way, 1);
        return way;
    }

    private Vector3 LinePoint(int index) => kioskLine.position + kioskLine.right * (lineGap * index);

    private Customer Find(int orderNumber) =>
        Array.Find(atWaitSpot, customer => customer != null && customer.OrderNumber == orderNumber);

    // 기다리던 자리를 비운다.
    private Customer Release(int orderNumber)
    {
        Customer customer = Find(orderNumber);
        if (customer != null)
            atWaitSpot[Array.IndexOf(atWaitSpot, customer)] = null;
        return customer;
    }
}
