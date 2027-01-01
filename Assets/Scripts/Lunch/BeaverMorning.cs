using System;
using System.Collections.Generic;
using UnityEngine;

// 목수에게 무언가를 산 다음 날 아침: 비버가 달라진 곳에서 마무리하다가 연장통을 들고 손을 흔들며 나간다. (Docs/가게_초안.md 9장, 시안 Docs/Art/시안/목수공사 3번)
// 보여 주기만 한다. 입력을 막지 않고 충돌체도 없다. 저장하지 않으므로, 아침에 껐다 켜면 나오지 않는다.
[DefaultExecutionOrder(40)]   // ShopDay가 날을 넘기고 가게의 크기와 탁자를 놓은 뒤에 본다
public class BeaverMorning : MonoBehaviour
{
    // 일하는 자리 하나
    [Serializable]
    public class Spot
    {
        [Tooltip("비버의 발(월드)")]
        public Vector3 at;
        [Tooltip("보는 쪽. 0이면 카메라를 보고, 화면 오른쪽으로 돌면 +")]
        public float turn;
        [Tooltip("바닥에 내려놓은 연장통(월드)")]
        public Vector3 toolbox;
        [Tooltip("그 연장통의 방향(월드 y)")]
        public float toolboxTurn;
    }

    private enum Step { Away, Working, Leaving, Waving }

    [SerializeField] private ShopDay day;
    [SerializeField] private LunchRun run;
    [SerializeField] private ItemShop carpenter;
    [SerializeField] private ShopLayout layout;
    [SerializeField] private GuestSeats seats;
    [Tooltip("마을에 나가 있는 동안에는 소리를 내지 않는다")]
    [SerializeField] private VillageTrip trip;
    [Tooltip("손님이 들어오는 길의 문밖과 통로(In_Door, In_Aisle). 비버는 이 문으로 나간다. 가게의 크기에 따라 ShopLayout이 옮긴다")]
    [SerializeField] private Transform door, aisle;

    [Header("비버. 동작의 이름은 WorkFloor, WorkWall, CarryWalk, Wave")]
    [SerializeField] private GuestFigure figure;
    [SerializeField] private Animator body;
    [Tooltip("일하는 동안 손에 든 망치와 바닥의 연장통, 떠나는 동안 손에 든 연장통. 없으면 비워 둔다")]
    [SerializeField] private GameObject hammer, toolboxOnFloor, toolboxInHand;

    [Header("일하는 자리")]
    [SerializeField] private Spot floor = new Spot { at = new Vector3(-14.6f, 0.05f, -17.35f), toolbox = new Vector3(-12.6f, 0.02f, -17.6f), toolboxTurn = -60f };              // TODO(임시)
    [SerializeField] private Spot walls = new Spot { at = new Vector3(-18.7f, 0.05f, -14.73f), turn = 180f, toolbox = new Vector3(-17.2f, 0.02f, -15f), toolboxTurn = -20f };   // TODO(임시)
    [SerializeField] private Spot widen = new Spot { at = new Vector3(-14.2f, 0.05f, -21.9f), toolbox = new Vector3(-12.4f, 0.02f, -22.1f), toolboxTurn = -60f };              // TODO(임시)
    [Tooltip("벽 위에 장식을 놓은 아침. 조리 직원과 부딪히지 않게 벽 고치기보다 왼쪽이다")]
    [SerializeField] private Spot hang = new Spot { at = new Vector3(-19.3f, 0.05f, -14.73f), turn = 180f, toolbox = new Vector3(-20.6f, 0.02f, -15f), toolboxTurn = 20f };    // TODO(임시)
    [Tooltip("더 넓히기. 여섯 번째 탁자가 놓일 자리 앞")]
    [SerializeField] private Spot widenMore = new Spot { at = new Vector3(-17.2f, 0.05f, -21.9f), toolbox = new Vector3(-15.4f, 0.02f, -22.1f), toolboxTurn = -60f };          // TODO(임시): 그림에 없는 자리
    [Tooltip("탁자나 천을 산 아침. 천은 마지막 탁자의 옆이다. 새 탁자의 바 쪽에 앉는 자리(GuestSeats의 sit)에서 비버의 발까지")]
    [SerializeField] private Vector3 besideTable = new Vector3(1.5f, 0f, -0.62f);   // TODO(임시)
    [SerializeField] private float tableTurn = -80f;                                // TODO(임시)
    [Tooltip("그때의 연장통. x는 비버의 발에서, z는 두 줄 사이의 통로에서")]
    [SerializeField] private Vector2 tableToolbox = new Vector2(0.5f, 0.2f);        // TODO(임시)
    [SerializeField] private float tableToolboxTurn = -30f;                         // TODO(임시)

    [Header("시간과 빠르기")]
    [SerializeField, Min(0f)] private float workSeconds = 7f;      // TODO(임시)
    [SerializeField, Min(0f)] private float waveSeconds = 1.6f;    // TODO(임시)
    [SerializeField, Min(0.1f)] private float walkSpeed = 2.4f;    // TODO(임시)
    [Tooltip("들고 걷는 동작에서 발이 미끄러지지 않는 빠르기(m/초)")]
    [SerializeField, Min(0.1f)] private float strideSpeed = 2f;    // TODO(임시)
    [SerializeField, Min(1f)] private float turnSpeed = 600f;      // TODO(임시)

    [Header("나가는 길")]
    [Tooltip("손을 흔드는 자리. x는 문에서, z는 두 줄 사이의 통로에서")]
    [SerializeField] private Vector2 waveFrom = new Vector2(-0.25f, 0.7f);   // TODO(임시)
    [SerializeField] private float waveTurn = 12f;                           // TODO(임시)
    [Tooltip("바와 앞줄 탁자 사이를 지나는 z")]
    [SerializeField] private float barLane = -18.05f;                        // TODO(임시)
    [Tooltip("문밖의 점에서 가게 쪽으로 이만큼(m) 들어온 곳에서 사라진다. 손님과 같다(LunchGuestsView)")]
    [SerializeField, Min(0f)] private float rugInside = 1.8f;                // TODO(임시)
    [Tooltip("사라지기 시작하는 거리(m)와 비버의 키(m)")]
    [SerializeField, Min(0.01f)] private float fadeMeters = 0.6f;            // TODO(임시)
    [SerializeField, Min(0.1f)] private float height = 2.6f;                 // TODO(임시)

    [Header("소리")]
    [Tooltip("내려칠 때마다 낸다. 여러 개면 아무거나 하나")]
    [SerializeField] private AudioClip[] knocks = Array.Empty<AudioClip>();   // 소리는 사용자가 정함(2026-12-31)
    [SerializeField, Range(0f, 1f)] private float knockVolume = 0.6f;
    [SerializeField, Range(0.5f, 2f)] private float knockPitch = 1.3f;
    [Tooltip("동작 한 바퀴에서 망치가 닿는 때(0~1)")]
    [SerializeField, Range(0f, 1f)] private float knockAt = 0.78f;            // TODO(임시)

    private readonly Queue<Vector3> path = new Queue<Vector3>();
    private AudioSource voice;
    private ShopItem job;     // 오늘 산 것. 자고 나면 ItemShop.TodaysJob이 비므로 미리 받아 둔다
    private int lastDay;
    private Step step;
    private string work;      // 하고 있는 일의 동작
    private int knocked;      // 여기까지 소리를 냈다
    private float until;      // 일하거나 손을 흔드는 것이 끝나는 때
    private Quaternion facing;
    private Vector3 waveSpot;
    private bool waved;

    private bool InHurry => !run.IsPreparing;   // 문을 열었다(새 주문의 안내부터)
    private Vector3 Feet => body.transform.position;

    private void Start()
    {
        lastDay = day.Progress.Day;
        voice = gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.pitch = knockPitch;
        carpenter.Bought += Remember;
        Remember();   // 사고 나서 껐다 켠 저녁
        Hide();
    }

    private void OnDestroy()
    {
        if (carpenter != null)
            carpenter.Bought -= Remember;
    }

    private void Remember() => job = carpenter.TodaysJob;

    private void Update()
    {
        if (day.Progress.Day != lastDay)
        {
            lastDay = day.Progress.Day;
            if (job != null && job.Decor != ShopDecor.Room)   // 방의 깔개는 비버 없이 깔려 있다
                Come(job);
            else
                Hide();   // 비버가 나가기도 전에 또 잤다
            job = null;
        }
        if (step == Step.Working)
        {
            Knock();
            if (InHurry || Time.time >= until)
                Leave();
        }
        else if (step == Step.Waving && (InHurry || Time.time >= until))
            Walk();
        else if (step == Step.Leaving)
            StepOn();
        if (step != Step.Away)
            body.transform.rotation = Quaternion.RotateTowards(body.transform.rotation, facing, turnSpeed * Time.deltaTime);
    }

    private void Come(ShopItem item)
    {
        Spot spot = SpotOf(item);
        step = Step.Working;
        work = item.Repairs.HasFlag(ShopPart.Walls) || item.Decor == ShopDecor.Wall ? "WorkWall" : "WorkFloor";
        until = Time.time + workSeconds;
        knocked = 0;
        facing = Turned(spot.turn);
        body.transform.SetPositionAndRotation(spot.at, facing);
        body.gameObject.SetActive(true);
        body.speed = 1f;
        body.Play(work, 0, 0f);   // 켜면 처음 동작부터라, 이어 붙이지 않고 바로 시작한다
        figure.Reveal(1f, height);
        figure.Show(GuestFigure.Mood.Normal);
        if (toolboxOnFloor != null)
            toolboxOnFloor.transform.SetPositionAndRotation(spot.toolbox, Quaternion.Euler(0f, spot.toolboxTurn, 0f));
        ShowTools(true);
    }

    private Spot SpotOf(ShopItem item)
    {
        if (item.Tables > 0 || item.Decor == ShopDecor.Tables)   // 하루에 하나만 팔아서, 맨 끝의 탁자가 새것이다
        {
            Vector3 at = seats.At(seats.Count - 1).sit.position + besideTable;
            return new Spot { at = at, turn = tableTurn, toolbox = new Vector3(at.x + tableToolbox.x, floor.toolbox.y, aisle.position.z + tableToolbox.y), toolboxTurn = tableToolboxTurn };
        }
        if (item.Decor == ShopDecor.Wall)
            return hang;
        if (item.Wider > 0)
            return layout.Now < layout.Largest ? widen : widenMore;
        return item.Repairs.HasFlag(ShopPart.Walls) ? walls : floor;
    }

    private void Leave()
    {
        ShowTools(false);
        figure.Show(GuestFigure.Mood.Happy);
        Vector3 way = aisle.position, exit = door.position + Vector3.forward * rugInside;
        waveSpot = new Vector3(door.position.x + waveFrom.x, Feet.y, way.z + waveFrom.y);
        waved = false;
        path.Clear();
        foreach (Vector3 point in WayOut(Feet, waveSpot, new Vector3(exit.x, Feet.y, exit.z), barLane, way.z))
            path.Enqueue(point);
        Walk();
    }

    // 탁자에 부딪히지 않게 바 앞이나 두 줄 사이의 통로로 왼쪽 끝까지 간다. 손을 흔드는 자리를 지나 문으로 나간다
    private static IEnumerable<Vector3> WayOut(Vector3 from, Vector3 wave, Vector3 exit, float barLane, float aisleZ)
    {
        const float tableEdge = 0.7f;   // 손을 흔드는 자리에서 왼쪽 탁자의 옆까지. 여기까지는 통로를 똑바로 걷는다
        if (from.z >= barLane)
            yield return new Vector3(wave.x, from.y, barLane);
        else
        {
            yield return new Vector3(from.x, from.y, aisleZ);
            yield return new Vector3(wave.x + tableEdge, from.y, aisleZ);
        }
        yield return wave;
        yield return exit;
    }

    private void Walk()
    {
        step = Step.Leaving;
        body.speed = walkSpeed / strideSpeed;
        body.CrossFadeInFixedTime("CarryWalk", 0.15f);
    }

    private void StepOn()
    {
        Vector3 next = path.Peek(), ahead = next - Feet;
        if (ahead != Vector3.zero)
            facing = Quaternion.LookRotation(ahead);
        body.transform.position = Vector3.MoveTowards(Feet, next, walkSpeed * Time.deltaTime);
        if (path.Count == 1)
            figure.Reveal(Mathf.Clamp01(Vector3.Distance(Feet, next) / fadeMeters), height);
        if (Feet != next)
            return;
        path.Dequeue();
        if (path.Count == 0)
            Hide();
        else if (next == waveSpot && !waved && !InHurry)
            Wave();
    }

    private void Wave()
    {
        step = Step.Waving;
        waved = true;
        until = Time.time + waveSeconds;
        facing = Turned(waveTurn);
        body.speed = 1f;
        body.CrossFadeInFixedTime("Wave", 0.15f);
    }

    private void Hide()
    {
        step = Step.Away;
        path.Clear();
        body.gameObject.SetActive(false);
        if (toolboxOnFloor != null)
            toolboxOnFloor.SetActive(false);
    }

    private void ShowTools(bool working)
    {
        if (hammer != null)
            hammer.SetActive(working);
        if (toolboxOnFloor != null)
            toolboxOnFloor.SetActive(working);
        if (toolboxInHand != null)
            toolboxInHand.SetActive(!working);
    }

    // 동작이 한 바퀴 돌 때마다 망치가 닿는 때에 한 번
    private void Knock()
    {
        AnimatorStateInfo now = body.GetCurrentAnimatorStateInfo(0);
        int hits = now.IsName(work) ? Mathf.FloorToInt(now.normalizedTime - knockAt) + 1 : 0;
        if (hits <= knocked)
            return;
        knocked = hits;
        if (knocks.Length > 0 && !trip.IsOut)
            voice.PlayOneShot(knocks[UnityEngine.Random.Range(0, knocks.Length)], knockVolume);
    }

    private static Quaternion Turned(float turn) => Quaternion.Euler(0f, 180f - turn, 0f);
}
