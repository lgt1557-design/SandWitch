using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// 가게와 마을을 오가는 길. 문 앞에서 E를 누르면 화면이 잠깐 검어졌다가 반대쪽 문 앞에 선다. 문을 연 채로도 나갈 수 있다. (Docs/가게_초안.md 8장)
// 둘은 한 씬의 멀리 떨어진 자리에 있어서, 나가 있는 동안에도 가게의 손님은 그대로 움직인다. 마을은 나가 있을 때만 켠다.
[DefaultExecutionOrder(30)]   // ShopDay가 날을 넘긴 뒤에 본다
public class VillageTrip : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private ShopDay day;
    [SerializeField] private PlayerMover player;
    [SerializeField] private Village village;
    [SerializeField] private VillageTalk talk;
    [Tooltip("마을 진열대의 재료 상점")]
    [SerializeField] private IngredientMarket market;
    [Tooltip("마을에서 가게에 두는 물건을 파는 자리들")]
    [SerializeField] private ItemShop[] itemShops = new ItemShop[0];
    [Tooltip("마을의 직원 알림판")]
    [SerializeField] private HiringBoard hiringBoard;
    [SerializeField] private Camera shopCamera;
    [SerializeField] private Camera villageCamera;
    [Tooltip("가게 안에서 나가는 자리. 돌아오면 나갔던 문 앞에 선다. 파란 축이 돌아왔을 때 보는 쪽이다")]
    [SerializeField] private Transform[] shopDoors = new Transform[0];
    [Tooltip("마을에서 가게로 들어가는 자리")]
    [SerializeField] private Transform villageDoor;
    [Tooltip("새 날에 깨어 일어서는 자리 (침대 옆)")]
    [SerializeField] private Transform morningSpot;
    [Tooltip("침대. 새 날은 여기에 누운 채 깬다")]
    [SerializeField] private ShopBed bed;
    [Tooltip("나가 있는 동안 끄는 가게의 화면 (손님 머리 위 표시, 여는 버튼)")]
    [SerializeField] private GameObject[] shopScreens = new GameObject[0];
    [Tooltip("문에 이만큼 다가오면 드나들 수 있다(m)")]
    [SerializeField, Min(0.1f)] private float radius = 1.3f;          // TODO(임시)
    [Tooltip("검어지는 시간과 밝아지는 시간(초). 각각")]
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.15f;   // TODO(임시)
    [Tooltip("새 날 아침에 밝아지는 시간(초)")]
    [SerializeField, Min(0.01f)] private float morningSeconds = 0.6f;   // TODO(임시)

    private int lastDay;
    private bool leaving;         // 문을 나서서 화면이 검어지는 중
    private Transform usedDoor;   // 가게에서 나갔던 문

    public bool IsOut { get; private set; }           // 마을에 있다
    public Transform DoorHere { get; private set; }   // 지금 드나들 수 있는 문. 없으면 null
    public float Darkness { get; private set; }       // 화면이 검은 정도(0~1)
    public event Action Left;                         // 문을 열고 나선다. 화면이 검어지기 시작한다
    public event Action Moved;                        // 주인공을 문 앞이나 침대 옆에 옮겨 세웠다. 화면은 검다
    public Camera View => IsOut ? villageCamera : shopCamera;

    private void Start()
    {
        village.UseClock(day);
        lastDay = day.Progress.Day;
        usedDoor = shopDoors[0];
        Show(false);
    }

    private void Update()
    {
        if (Time.timeScale == 0f)   // 일시정지. 검어지던 화면은 그대로 두고 키만 듣지 않는다
            return;
        if (day.Progress.Day != lastDay)
        {
            lastDay = day.Progress.Day;
            WakeUp();
        }
        talk.enabled = run.IsWorking && market.Here == null && !itemShops.Any(shop => shop.IsHere) && !hiringBoard.IsHere;   // 정산이 시작되면 하던 대화를 끝낸다. 진열대 앞에서는 E를 재료 키와 물건 판이 써서 말을 걸지 않는다
        if (leaving)
        {
            Darkness = Mathf.MoveTowards(Darkness, 1f, Time.deltaTime / fadeSeconds);
            if (Darkness >= 1f)
                Arrive();
            return;
        }
        Darkness = bed.Shade > 0f ? bed.Shade : Mathf.MoveTowards(Darkness, 0f, Time.deltaTime / (bed.IsUsed ? morningSeconds : fadeSeconds));
        DoorHere = FindDoor();
        if (DoorHere != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            Leave();
    }

    private Transform FindDoor()
    {
        if (!run.IsWorking || run.HandsBusy || talk.Now != null || talk.Near != null || hiringBoard.IsOpen)   // E는 이웃에게 말 거는 것이 먼저다
            return null;
        if (IsOut)
            return IsNear(villageDoor) ? villageDoor : null;
        foreach (Transform door in shopDoors)
            if (IsNear(door))
                return door;
        return null;
    }

    private bool IsNear(Transform door) => player.DistanceTo(door.position) <= radius;

    private void Leave()
    {
        if (!IsOut)
            usedDoor = DoorHere;
        DoorHere = null;
        leaving = true;
        player.Held = true;
        Left?.Invoke();
    }

    private void Arrive()
    {
        leaving = false;
        player.Held = false;
        Show(!IsOut);
        player.StandAt(IsOut ? villageDoor : usedDoor);
        Moved?.Invoke();
    }

    // 새 날이다. 침대에서 잤든 마을에서 새벽 3시를 넘겼든, 화면이 한 번 검어졌다가 침대에서 깬다
    private void WakeUp()
    {
        leaving = false;
        DoorHere = null;
        Show(false);   // 마을이 꺼지면서 하던 대화도 끝난다
        hiringBoard.Close();   // 채용창을 연 채 새벽 3시를 넘겼다. 나중에 스스로 닫히면 누운 주인공이 걷게 된다
        player.StandAt(morningSpot);
        bed.WakeUp();
        Moved?.Invoke();
        Darkness = 1f;
    }

    private void Show(bool outside)
    {
        IsOut = outside;
        village.gameObject.SetActive(outside);
        villageCamera.enabled = outside;
        shopCamera.enabled = !outside;
        foreach (GameObject screen in shopScreens)
            screen.SetActive(!outside);
    }
}
