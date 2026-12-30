using System;
using System.Collections.Generic;
using UnityEngine;

// 손님 머리 위의 표시가 주문서나 조리대에 가려질 때 어디로 비켜날지 정한다. 그리는 일은 GuestSignView가 한다. (Docs/가게_초안.md 7장, 시안 Docs/UI/조리대가운데_시안.html D)
//  - 가장 가까운 빈 곳으로 간다. 다른 손님의 얼굴과 다른 표시도 가리지 않는다.
//  - 떨리지 않게: 한번 비켜난 자리는 그 자리가 가려지거나, 제자리가 한동안 비어 있을 때까지 지킨다. 나오는 중인 조리대와 움직이는 카메라는 다 움직인 뒤의 자리로 본다.
//  - 걷는 손님의 표시는 주문서와 조리대만 피한다. 지나가는 손님 때문에 앉은 손님의 표시가 움직이지 않는다.
[Serializable]
public class GuestSignAside
{
    [Tooltip("비켜난 표시와 다른 것 사이(화면 글자 단위)")]
    [SerializeField, Min(0f)] private float gap = 8f;                 // TODO(임시)
    [Tooltip("말풍선과 그 손님의 얼굴 사이. 꼬리가 들어갈 자리")]
    [SerializeField, Min(0f)] private float tailRoom = 28f;           // TODO(임시)
    [Tooltip("제자리가 이만큼 비어 있으면 돌아온다(초). 짧은 주문과 긴 주문이 번갈아 와도 오락가락하지 않게")]
    [SerializeField, Min(0f)] private float returnSeconds = 1.5f;     // TODO(임시)
    [Tooltip("옮겨 가는 빠르기(초). 작을수록 빠르다")]
    [SerializeField, Min(0.01f)] private float moveSeconds = 0.1f;    // TODO(임시)
    [Tooltip("손님의 얼굴: 표시의 자리에서 아래로 여기부터 여기까지(m)와 너비(m)")]
    [SerializeField] private Vector2 faceBelow = new Vector2(0.45f, 1.4f);   // TODO(임시)
    [SerializeField, Min(0f)] private float faceWidth = 0.9f;                // TODO(임시)

    private class Place
    {
        public Vector2 Target, Now, Speed;   // 제자리에서 벗어난 만큼(픽셀)
        public float FreeFor;                // 제자리가 비어 있은 시간
        public Vector3 Head;                 // 지난 프레임의 머리. 걷고 있는지 안다
        public bool IsStill;
        public bool IsSeen;
        public Vector2 Home;
        public Rect Box;
        public Rect Face;
    }

    private readonly Dictionary<LunchGuestsView.Walker, Place> places = new Dictionary<LunchGuestsView.Walker, Place>();
    private readonly List<LunchGuestsView.Walker> gone = new List<LunchGuestsView.Walker>();
    private readonly List<Rect> covers = new List<Rect>();   // 주문서와 조리대
    private readonly List<Rect> taken = new List<Rect>();    // 자리를 지키는 다른 표시와 얼굴
    private readonly List<Rect> blocks = new List<Rect>();
    private readonly List<float> xs = new List<float>(), ys = new List<float>();

    // 지금 제자리에서 벗어난 만큼(픽셀)
    public Vector2 OffsetOf(LunchGuestsView.Walker walker) => places.TryGetValue(walker, out Place place) ? place.Now : Vector2.zero;

    // 손님의 얼굴이 화면에서 차지하는 네모(픽셀). shift는 카메라가 다 옮겨 간 자리로 볼 때 더하는 만큼
    public Rect FaceOf(LunchGuestsView.Walker walker, Camera view, Vector3 shift)
    {
        Vector3 head = walker.Head + shift;
        Vector2 top = view.WorldToScreenPoint(head + Vector3.down * faceBelow.x), bottom = view.WorldToScreenPoint(head + Vector3.down * faceBelow.y);
        float half = Mathf.Abs(view.WorldToScreenPoint(head + view.transform.right * (faceWidth / 2f)).x - view.WorldToScreenPoint(head).x);
        return Rect.MinMaxRect(top.x - half, bottom.y, top.x + half, top.y);
    }

    // homeOf는 머리의 자리에서 표시의 제자리를, boxOf는 그 표시가 차지하는 네모를 알려 준다. canvas는 화면 글자 하나의 픽셀
    public void Plan(IReadOnlyList<LunchGuestsView.Walker> walkers, Camera view, Vector3 shift, CounterPanel panel,
                     Func<LunchGuestsView.Walker, Vector2, Vector2> homeOf, Func<LunchGuestsView.Walker, Rect> boxOf, float canvas)
    {
        covers.Clear();
        if (panel != null)
            panel.FindCovers(covers);
        Forget(walkers);
        taken.Clear();
        foreach (LunchGuestsView.Walker walker in walkers)
        {
            if (!places.TryGetValue(walker, out Place place))
                places[walker] = place = new Place { Head = walker.Head };
            Vector3 at = view.WorldToScreenPoint(walker.Head + shift);
            place.IsSeen = at.z > 0f && at.y > 0f;
            place.IsStill = (walker.Head - place.Head).sqrMagnitude < 1e-6f;
            place.Head = walker.Head;
            place.Home = homeOf(walker, at);
            place.Box = boxOf(walker);
            place.Face = FaceOf(walker, view, shift);
            DecideHome(place);
            if (place.IsSeen && place.IsStill)
            {
                taken.Add(place.Face);
                if (place.Target == Vector2.zero && !IsBlocked(place))
                    taken.Add(At(place, Vector2.zero));
            }
        }
        foreach (LunchGuestsView.Walker walker in walkers)
        {
            Place place = places[walker];
            if (place.IsSeen && (place.Target != Vector2.zero || IsBlocked(place)))
                StepAside(place, canvas);
            place.Now = Vector2.SmoothDamp(place.Now, place.Target, ref place.Speed, moveSeconds, Mathf.Infinity, Time.deltaTime);
            if (place.Target == Vector2.zero && place.Now.sqrMagnitude < 0.25f)
                place.Now = place.Speed = Vector2.zero;
        }
    }

    private void Forget(IReadOnlyList<LunchGuestsView.Walker> walkers)
    {
        if (places.Count == 0)
            return;
        gone.Clear();
        foreach (LunchGuestsView.Walker walker in places.Keys)
        {
            bool here = false;
            for (int i = 0; i < walkers.Count && !here; i++)
                here = walkers[i] == walker;
            if (!here)
                gone.Add(walker);
        }
        foreach (LunchGuestsView.Walker walker in gone)
            places.Remove(walker);
    }

    private static Rect At(Place place, Vector2 offset) => new Rect(place.Box.position + place.Home + offset, place.Box.size);

    private bool IsBlocked(Place place) => Hits(covers, At(place, Vector2.zero));

    // 제자리로 돌아갈 때인가. 조리대를 떠났거나 걷는 중이면 바로, 아니면 한동안 비어 있은 뒤에
    private void DecideHome(Place place)
    {
        if (IsBlocked(place))
        {
            place.FreeFor = 0f;
            return;
        }
        place.FreeFor += Time.deltaTime;
        if (covers.Count == 0 || !place.IsStill || !place.IsSeen || place.FreeFor >= returnSeconds)
            place.Target = Vector2.zero;
    }

    private void StepAside(Place place, float canvas)
    {
        blocks.Clear();
        blocks.AddRange(covers);
        if (place.IsStill)
        {
            foreach (Rect rect in taken)
                blocks.Add(rect == place.Face ? Grown(rect, tailRoom * canvas) : rect);
        }
        if (place.Target == Vector2.zero || Hits(blocks, At(place, place.Target)))
            place.Target = Nearest(place, gap * canvas);
        if (place.IsStill)
            taken.Add(At(place, place.Target));
    }

    // 가장 가까운 빈 곳. 그런 곳은 늘 가리는 네모들의 가장자리에 붙어 있으므로 그 자리들만 본다. 없으면 제자리
    private Vector2 Nearest(Place place, float space)
    {
        Rect home = At(place, Vector2.zero);
        xs.Clear();
        ys.Clear();
        xs.Add(0f);
        ys.Add(0f);
        foreach (Rect block in blocks)
        {
            xs.Add(block.xMin - space - home.xMax);
            xs.Add(block.xMax + space - home.xMin);
            ys.Add(block.yMin - space - home.yMax);
            ys.Add(block.yMax + space - home.yMin);
        }
        Vector2 best = Vector2.zero;
        float nearest = float.PositiveInfinity;
        foreach (float x in xs)
            foreach (float y in ys)
            {
                var offset = new Vector2(x, y);
                if (offset.sqrMagnitude >= nearest)
                    continue;
                Rect spot = At(place, offset);
                if (spot.xMin < 0f || spot.yMin < 0f || spot.xMax > Screen.width || spot.yMax > Screen.height || Hits(blocks, Grown(spot, space * 0.9f)))
                    continue;
                nearest = offset.sqrMagnitude;
                best = offset;
            }
        return best;
    }

    private static Rect Grown(Rect rect, float by) => Rect.MinMaxRect(rect.xMin - by, rect.yMin - by, rect.xMax + by, rect.yMax + by);

    private static bool Hits(List<Rect> rects, Rect spot)
    {
        foreach (Rect rect in rects)
            if (rect.Overlaps(spot))
                return true;
        return false;
    }
}
