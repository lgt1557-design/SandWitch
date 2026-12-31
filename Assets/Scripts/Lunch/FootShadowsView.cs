using System.Collections.Generic;
using UnityEngine;

// 걸어 다니는 주인공, 손님, 직원의 발밑에 까는 둥근 자국. 바닥의 어디에 서 있는지 알아보게 한다. (Docs/가게_초안.md 7장)
// 빛의 그림자는 쓰지 않는다. 움직이지 않는 가구에는 깔지 않고, 앉은 손님의 것은 사라진다. 보여 주기만 한다.
public class FootShadowsView : MonoBehaviour
{
    [SerializeField] private Transform player;
    [Tooltip("침대에 누운 동안에는 주인공의 자국을 깔지 않는다")]
    [SerializeField] private ShopBed bed;
    [SerializeField] private LunchGuestsView guests;
    [SerializeField] private StaffServer[] servers = new StaffServer[0];
    [SerializeField] private StaffCook[] cooks = new StaffCook[0];
    [Tooltip("영주의 하인. 비어 있어도 된다")]
    [SerializeField] private CastleServant servant;
    [Tooltip("가장자리가 부드러운 하얀 동그라미. 크기는 1m로 가져온다")]
    [SerializeField] private Sprite shape;
    [SerializeField] private Color color = new Color(0.1f, 0.05f, 0.03f, 0.75f);   // TODO(임시)
    [Tooltip("자국의 가로와 세로(m)")]
    [SerializeField] private Vector2 size = new Vector2(1.6f, 1.3f);               // TODO(임시)
    [Tooltip("바닥에서 띄우는 높이(m). 바닥과 겹쳐 깜빡이지 않게")]
    [SerializeField, Min(0f)] private float lift = 0.05f;
    [Tooltip("앉고 일어설 때 사라지고 나타나는 시간(초)")]
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.3f;                 // TODO(임시)

    private readonly Dictionary<LunchGuestsView.Walker, SpriteRenderer> marks = new Dictionary<LunchGuestsView.Walker, SpriteRenderer>();
    private readonly List<LunchGuestsView.Walker> gone = new List<LunchGuestsView.Walker>();
    private SpriteRenderer playerMark;
    private SpriteRenderer[] serverMarks;
    private SpriteRenderer[] cookMarks;
    private SpriteRenderer servantMark;

    private void Awake()
    {
        playerMark = NewMark(color.a);
        serverMarks = System.Array.ConvertAll(servers, _ => NewMark(0f));
        cookMarks = System.Array.ConvertAll(cooks, _ => NewMark(0f));
        servantMark = NewMark(0f);
    }

    private void LateUpdate()
    {
        Place(playerMark, player.position, !bed.IsUsed);
        for (int i = 0; i < servers.Length; i++)
            Place(serverMarks[i], servers[i].Feet, servers[i].Worker != null);
        for (int i = 0; i < cooks.Length; i++)
            Place(cookMarks[i], cooks[i].Feet, cooks[i].Worker != null);
        if (servant != null)
            Place(servantMark, servant.transform.position, servant.IsHere);
        foreach (LunchGuestsView.Walker walker in guests.Walkers)
        {
            if (!marks.TryGetValue(walker, out SpriteRenderer mark))
                marks.Add(walker, mark = NewMark(0f));
            Place(mark, walker.Feet, !walker.IsSitting && !walker.IsVanishing);
        }
        if (marks.Count > guests.Walkers.Count)
            RemoveGone();
    }

    private void RemoveGone()
    {
        gone.Clear();
        gone.AddRange(marks.Keys);
        foreach (LunchGuestsView.Walker walker in guests.Walkers)
            gone.Remove(walker);
        foreach (LunchGuestsView.Walker walker in gone)
        {
            Destroy(marks[walker].gameObject);
            marks.Remove(walker);
        }
    }

    private SpriteRenderer NewMark(float alpha)
    {
        var mark = new GameObject("FootShadow").AddComponent<SpriteRenderer>();
        mark.transform.SetParent(transform, false);
        mark.transform.rotation = Quaternion.Euler(90f, 0f, 0f);   // 바닥에 눕힌다
        mark.sprite = shape;
        mark.color = new Color(color.r, color.g, color.b, alpha);
        return mark;
    }

    // 높이는 이 물체의 것(바닥)을 따른다. 앉고 일어서며 몸이 오르내려도 자국은 바닥에 있다
    private void Place(SpriteRenderer mark, Vector3 feet, bool shown)
    {
        mark.transform.position = new Vector3(feet.x, transform.position.y + lift, feet.z);
        mark.transform.localScale = new Vector3(size.x, size.y, 1f);
        float alpha = Mathf.MoveTowards(mark.color.a, shown ? color.a : 0f, color.a * Time.deltaTime / fadeSeconds);
        mark.color = new Color(color.r, color.g, color.b, alpha);
    }
}
