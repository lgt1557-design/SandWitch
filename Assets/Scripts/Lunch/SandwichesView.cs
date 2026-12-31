using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 매장에 보이는 다 만든 샌드위치: 조리대 위에 놓이고, 주인공의 손과 머리나 직원의 손에 들리고, 손님 앞에서 줄어든다. 보여 주기만 한다.
public class SandwichesView : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private Waiter waiter;
    [SerializeField] private StaffServer[] servers = new StaffServer[0];
    [SerializeField] private GuestSeats seats;
    [SerializeField] private GameObject prefab;   // TODO(임시): 메뉴와 상관없이 같은 모양
    [Tooltip("물과 빵을 받는 손님의 것. 비어 있으면 샌드위치와 같은 모양")]
    [SerializeField] private GameObject waterBread;
    [Tooltip("조리대 위의 첫 자리와, 다음 샌드위치가 놓이는 간격")]
    [SerializeField] private Transform counterTop;
    [SerializeField] private Vector3 counterStep = new Vector3(0.45f, 0f, 0f);   // TODO(임시)
    [Tooltip("드는 곳: 왼손, 오른손, 머리")]
    [SerializeField] private Transform[] holds = new Transform[0];
    [Tooltip("드는 곳에서 샌드위치까지")]
    [SerializeField] private Vector3[] holdOffsets = new Vector3[0];             // TODO(임시)
    [SerializeField] private Transform player;
    [Tooltip("자리를 옮기는 빠르기. 클수록 바로 붙는다")]
    [SerializeField, Min(1f)] private float follow = 18f;                        // TODO(임시)
    [Tooltip("다 먹기 직전에 남는 길이의 비율")]
    [SerializeField, Range(0f, 1f)] private float leftover = 0.25f;              // TODO(임시)

    public const string TrayPart = "Tray";     // 모형 안의 쟁반. 포장 손님의 것에서는 끈다
    public const string EatenPart = "Bread";   // 모형 안에 이 이름이 있으면 먹는 동안 그것만 줄어든다(쟁반과 물컵은 그대로)

    private readonly Dictionary<LunchGuest, Transform> models = new Dictionary<LunchGuest, Transform>();

    private void LateUpdate()
    {
        foreach (LunchGuest gone in models.Keys.Where(guest => !run.IsOpen || !run.Guests.Here.Contains(guest)).ToList())
        {
            Destroy(models[gone].gameObject);
            models.Remove(gone);
        }
        if (!run.IsOpen)
            return;

        int onCounter = 0;
        foreach (LunchGuest guest in run.Guests.Here)
        {
            if (guest.IsServed)
                Place(guest, seats.Of(guest).dish.position, seats.Of(guest).dish.rotation, Mathf.Lerp(1f, leftover, guest.Eaten));
            else if (guest.IsMade)
            {
                int hold = IndexOf(waiter.Carried, guest);
                StaffServer server = System.Array.Find(servers, each => each.Carried == guest);
                if (server != null)
                    Place(guest, server.Hold, server.Facing, 1f);
                else if (hold >= 0)
                    Place(guest, holds[hold % holds.Length].position + player.rotation * holdOffsets[hold % holdOffsets.Length], player.rotation, 1f);
                else
                    Place(guest, counterTop.position + counterStep * onCounter++, counterTop.rotation, 1f);
            }
        }
    }

    private void Place(LunchGuest guest, Vector3 position, Quaternion rotation, float length)
    {
        GameObject shape = guest.IsBread && waterBread != null ? waterBread : prefab;
        Vector3 shorter = new Vector3(length, 1f, 1f);
        if (!models.TryGetValue(guest, out Transform model))
        {
            model = Instantiate(shape, position, rotation, transform).transform;
            model.localScale = Vector3.zero;   // 작게 생겨나 커진다
            models.Add(guest, model);
            Transform tray = model.Find(TrayPart);
            if (tray != null && guest.IsTakeout)   // 들고 나가므로 쟁반이 없다
                tray.gameObject.SetActive(false);
        }
        float step = 1f - Mathf.Exp(-follow * Time.deltaTime);
        model.position = Vector3.Lerp(model.position, position, step);
        model.rotation = Quaternion.Slerp(model.rotation, rotation, step);
        Transform eaten = model.Find(EatenPart);
        if (eaten != null)
            eaten.localScale = Vector3.Lerp(eaten.localScale, shorter, step);
        Vector3 scale = eaten != null ? shape.transform.localScale : Vector3.Scale(shape.transform.localScale, shorter);
        model.localScale = Vector3.Lerp(model.localScale, scale, step);
    }

    private static int IndexOf(IReadOnlyList<LunchGuest> guests, LunchGuest guest)
    {
        for (int i = 0; i < guests.Count; i++)
            if (guests[i] == guest)
                return i;
        return -1;
    }
}
