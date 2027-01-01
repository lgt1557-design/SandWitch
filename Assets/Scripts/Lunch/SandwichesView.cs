using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 매장에 보이는 다 만든 샌드위치: 조리대 위에 놓이고, 주인공의 손과 머리나 직원의 손에 들리고, 손님 앞에서 줄어든다. 보여 주기만 한다.
public class SandwichesView : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private Waiter waiter;
    [SerializeField] private StaffServer[] servers = new StaffServer[0];
    [Tooltip("조리 직원들. 다 만든 것이 그 앞의 도마에서 바의 자리로 날아온다. 비어 있으면 자리에서 바로 나타난다")]
    [SerializeField] private StaffCook[] cooks = new StaffCook[0];
    [SerializeField] private GuestSeats seats;
    [SerializeField] private GameObject prefab;   // TODO(임시): 메뉴와 상관없이 같은 모양
    [Tooltip("물과 빵을 받는 손님의 것. 비어 있으면 샌드위치와 같은 모양")]
    [SerializeField] private GameObject waterBread;
    [Tooltip("조리대 위에서 샌드위치를 놓는 기준점. 놓는 방향도 이것을 따른다")]
    [SerializeField] private Transform counterTop;
    [Tooltip("기준점에서 놓는 자리들까지")]
    [SerializeField] private Vector3[] counterSpots = { Vector3.zero, new Vector3(0.45f, 0f, 0f), new Vector3(0.9f, 0f, 0f) };   // TODO(임시)
    [Tooltip("자리가 다 차면 그 위에 쌓는다. 샌드위치와, 물과 빵의 높이(쟁반까지)")]
    [SerializeField, Min(0f)] private float sandwichHeight = 0.16f;
    [SerializeField, Min(0f)] private float breadHeight = 0.25f;
    [Tooltip("주인공이 든 자세. 든 것의 자리를 여기서 읽는다")]
    [SerializeField] private CarryPose playerPose;
    [Tooltip("집어 든 것이 손에 다 붙을 때까지(초). 그 뒤로는 손과 함께 움직인다")]
    [SerializeField, Min(0.01f)] private float grabSeconds = 0.16f;              // TODO(임시)
    [Tooltip("자리를 옮기는 빠르기. 클수록 바로 붙는다")]
    [SerializeField, Min(1f)] private float follow = 18f;                        // TODO(임시)
    [Tooltip("조리 직원의 도마에서 날아오는 시간(초)과 높이(m)")]
    [SerializeField, Min(0.01f)] private float flySeconds = 0.5f;                // TODO(임시)
    [SerializeField, Min(0f)] private float flyHeight = 0.8f;                    // TODO(임시)
    [Tooltip("조리대에 놓이는 순간 눌렸다 튀는 시간(초)과 크기(비율)")]
    [SerializeField, Min(0.01f)] private float bounceSeconds = 0.35f;            // TODO(임시)
    [SerializeField, Range(0f, 0.9f)] private float bounceAmount = 0.35f;        // TODO(임시)
    [Tooltip("다 먹기 직전에 남는 길이의 비율")]
    [SerializeField, Range(0f, 1f)] private float leftover = 0.25f;              // TODO(임시)

    public const string TrayPart = "Tray";     // 모형 안의 쟁반. 포장 손님의 것에서는 끈다
    public const string EatenPart = "Bread";   // 모형 안에 이 이름이 있으면 먹는 동안 그것만 줄어든다(쟁반과 물컵은 그대로)

    private readonly Dictionary<LunchGuest, Transform> models = new Dictionary<LunchGuest, Transform>();

    private readonly Dictionary<LunchGuest, (Vector3 from, float since)> flying = new Dictionary<LunchGuest, (Vector3, float)>();   // 조리 직원의 도마에서 날아오는 중인 것
    private readonly Dictionary<LunchGuest, float> grabbed = new Dictionary<LunchGuest, float>();   // 손에 들린 것과 집은 때
    private readonly Dictionary<LunchGuest, (float since, bool isNew)> landed = new Dictionary<LunchGuest, (float, bool)>();   // 막 놓여 튀는 것. isNew: 날아오지 않고 그 자리에서 생겨났다
    private readonly List<LunchGuest> onCounter = new List<LunchGuest>();
    private List<LunchGuest>[] piles;   // 조리대의 자리마다 놓인 것. 아래부터

    private void Awake() => piles = counterSpots.Select(_ => new List<LunchGuest>()).ToArray();

    private void LateUpdate()
    {
        foreach (LunchGuest gone in models.Keys.Where(guest => !run.IsOpen || !run.Guests.Here.Contains(guest)).ToList())
        {
            Destroy(models[gone].gameObject);
            models.Remove(gone);
            flying.Remove(gone);
            grabbed.Remove(gone);
            landed.Remove(gone);
        }
        if (!run.IsOpen)
            return;

        onCounter.Clear();
        foreach (LunchGuest guest in run.Guests.Here)
        {
            if (guest.IsServed || !IsHeld(guest))
                grabbed.Remove(guest);
            if (guest.IsServed)
                Place(guest, seats.Of(guest).dish.position, seats.Of(guest).dish.rotation, Mathf.Lerp(1f, leftover, guest.Eaten));
            else if (guest.IsMade)
            {
                int hold = IndexOf(waiter.Carried, guest);
                StaffServer server = System.Array.Find(servers, each => each.Holds(guest));
                if (server != null)
                    Hold(guest, server.HoldOf(guest), server.Facing);
                else if (hold >= 0)
                    Hold(guest, playerPose.SpotOf(hold), playerPose.Facing);
                else
                    onCounter.Add(guest);
            }
        }
        PlaceOnCounter();
    }

    // 놓인 것은 가져갈 때까지 제자리에 있고(하나를 집을 때마다 모두 밀리지 않게), 새것은 가장 덜 쌓인 자리에 놓인다. 아래의 것을 가져가면 위의 것이 내려온다
    private void PlaceOnCounter()
    {
        foreach (List<LunchGuest> pile in piles)
            pile.RemoveAll(guest => !onCounter.Contains(guest));
        foreach (LunchGuest guest in onCounter)
            if (!piles.Any(pile => pile.Contains(guest)))
                piles.OrderBy(pile => pile.Count).First().Add(guest);
        for (int i = 0; i < piles.Length; i++)
        {
            Vector3 at = counterTop.position + counterSpots[i];
            foreach (LunchGuest guest in piles[i])
            {
                Place(guest, at, counterTop.rotation, 1f);
                at.y += guest.IsBread ? breadHeight : sandwichHeight;
            }
        }
    }

    private bool IsHeld(LunchGuest guest) => IndexOf(waiter.Carried, guest) >= 0 || System.Array.Exists(servers, each => each.Holds(guest));

    private void Hold(LunchGuest guest, Vector3 position, Quaternion facing)
    {
        grabbed.TryAdd(guest, Time.time);
        Place(guest, position, facing, 1f);
    }

    private void Place(LunchGuest guest, Vector3 position, Quaternion rotation, float length)
    {
        GameObject shape = guest.IsBread && waterBread != null ? waterBread : prefab;
        Vector3 shorter = new Vector3(length, 1f, 1f);
        if (!models.TryGetValue(guest, out Transform model))
        {
            StaffCook cook = System.Array.Find(cooks, each => each.LastMade == guest);
            if (cook != null)   // 도마 위에 있던 것이 그대로 날아온다
            {
                model = Instantiate(shape, cook.Board.position, cook.Board.rotation, transform).transform;
                flying.Add(guest, (cook.Board.position, Time.time));
            }
            else
            {
                model = Instantiate(shape, position, rotation, transform).transform;
                model.localScale = Vector3.zero;   // 작게 생겨나 커진다
                landed[guest] = (Time.time, true);
            }
            models.Add(guest, model);
            Transform tray = model.Find(TrayPart);
            if (tray != null && guest.IsTakeout)   // 들고 나가므로 쟁반이 없다
                tray.gameObject.SetActive(false);
        }
        if (flying.TryGetValue(guest, out (Vector3 from, float since) flight))
        {
            float part = (Time.time - flight.since) / flySeconds;
            if (part < 1f)
                position = Vector3.Lerp(flight.from, position, part) + Vector3.up * (4f * flyHeight * part * (1f - part));
            else
            {
                flying.Remove(guest);
                landed[guest] = (Time.time, false);
            }
        }
        float step = 1f - Mathf.Exp(-follow * Time.deltaTime);
        float move = grabbed.TryGetValue(guest, out float since) ? Mathf.Max(step, (Time.time - since) / grabSeconds) : step;   // 손에 들린 것이 걸음보다 늦게 따라오면 공중에 뜬 것처럼 보인다
        model.position = Vector3.Lerp(model.position, position, move);
        model.rotation = Quaternion.Slerp(model.rotation, rotation, move);
        Transform eaten = model.Find(EatenPart);
        if (eaten != null)
            eaten.localScale = Vector3.Lerp(eaten.localScale, shorter, step);
        Vector3 scale = eaten != null ? shape.transform.localScale : Vector3.Scale(shape.transform.localScale, shorter);
        model.localScale = landed.ContainsKey(guest) ? Vector3.Scale(scale, Bounce(guest)) : Vector3.Lerp(model.localScale, scale, step);
    }

    // 놓이는 순간 납작하게 눌렸다가 길게 튀고 제 모양으로 돌아온다
    private Vector3 Bounce(LunchGuest guest)
    {
        (float since, bool isNew) = landed[guest];
        float part = (Time.time - since) / bounceSeconds;
        if (part >= 1f)
        {
            landed.Remove(guest);
            return Vector3.one;
        }
        float press = bounceAmount * (1f - part) * Mathf.Sin(part * 2f * Mathf.PI);   // 양수면 눌리고 음수면 늘어난다
        float grown = isNew ? Mathf.Clamp01(part * 5f) : 1f;
        return new Vector3(1f + press * 0.5f, 1f - press, 1f + press * 0.5f) * grown;
    }

    private static int IndexOf(IReadOnlyList<LunchGuest> guests, LunchGuest guest)
    {
        for (int i = 0; i < guests.Count; i++)
            if (guests[i] == guest)
                return i;
        return -1;
    }
}
