using System.Collections.Generic;
using UnityEngine;

// 손님 한 명: 무엇을 원하는지, 주문 번호가 몇 번인지 알고, 시키는 곳까지 곧게 걸어간다. (기획서 4.3 손님과 주문)
// 어디로 갈지는 CustomerFloor가 정한다. 나가기 시작하면 문에 도착해서 스스로 사라진다.
// TODO(임시): 캡슐과 글자. 실제 모델이 생기면 프리팹만 바꾼다.
public class Customer : MonoBehaviour
{
    [SerializeField] private TextMesh label;
    [Tooltip("음식을 받으면 보이는 상자")]
    [SerializeField] private GameObject food;

    private readonly Queue<Vector3> path = new Queue<Vector3>();
    private ShopController shop;
    private Transform viewCamera;
    private float speed;
    private bool leaving;
    private bool takesFood;

    public SandwichRecipe WantedRecipe { get; private set; }
    public IReadOnlyList<IngredientData> WantedSides { get; private set; }
    public int OrderNumber { get; private set; }   // 아직 주문하지 않았으면 0
    public bool HasArrived => path.Count == 0;

    public void Enter(SandwichRecipe recipe, IReadOnlyList<IngredientData> sides, float speed, ShopController shop, Transform viewCamera)
    {
        WantedRecipe = recipe;
        WantedSides = sides;
        this.speed = speed;
        this.shop = shop;
        this.viewCamera = viewCamera;
        label.text = "";
        food.SetActive(false);
    }

    public void SetOrder(int number)
    {
        OrderNumber = number;
        label.text = $"#{number}";
    }

    // 점들을 차례로 지나 걷는다. 마지막 점이 도착지다.
    public void WalkTo(params Vector3[] points)
    {
        path.Clear();
        foreach (Vector3 point in points)
            path.Enqueue(point);
    }

    // way: 음식을 받는 곳, 그다음 나가는 길(마지막이 문)
    public void TakeFoodAndLeave(params Vector3[] way)
    {
        takesFood = true;
        WalkTo(way);
        leaving = true;
    }

    public void LeaveEmptyHanded(params Vector3[] way)
    {
        label.text = "";
        WalkTo(way);
        leaving = true;
    }

    private void Update()
    {
        if (path.Count == 0)
            return;

        Vector3 target = path.Peek();
        Vector3 toTarget = target - transform.position;
        if (toTarget != Vector3.zero)
            transform.forward = toTarget;
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
        if (transform.position == target)
            Arrive();
    }

    private void Arrive()
    {
        path.Dequeue();
        if (takesFood)   // 받으러 갈 때 첫 도착지는 픽업대다
        {
            takesFood = false;
            food.SetActive(true);
            label.text = "";
        }
        if (leaving && path.Count == 0)
            Destroy(gameObject);
    }

    // 글자가 늘 화면을 바라보게 한다. 작업 화면에서는 카메라가 가까워 영수증을 가리므로 숨긴다.
    private void LateUpdate()
    {
        label.gameObject.SetActive(shop.CurrentZone == null);
        label.transform.rotation = viewCamera.rotation;
    }
}
