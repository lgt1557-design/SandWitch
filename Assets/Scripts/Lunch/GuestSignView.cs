using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// 매장에 있는 손님의 머리 위에 뜨는 표시: 인내심이 얼마 안 남은 손님은 빨간 얼굴, 떠나는 손님은 웃거나 화난 얼굴. 보여 주기만 한다.
// 급하지 않은 손님 위에는 인내심을 띄우지 않는다. 얼굴은 급해진 순간 한 번 톡 튀어나온 뒤 가만히 있다. (사용자가 정함 2026-12-31)
// 샌드위치가 만들어진 손님에게는 구름 말풍선 안에 그 메뉴의 대표 재료(햄 샌드위치면 햄)가 뜨고, 그것을 들고 있으면 말풍선이 통통 튀어 갈 곳을 알려 준다.
// 포장 손님은 기다리는 동안 봉투 그림이 함께 떠서 앉는 손님과 구별된다.
// 조리 직원이 만들고 있는 손님은 그 직원의 얼굴이 뜨고, 둘레의 고리가 만든 만큼 차오른다. 봉투나 빨간 얼굴도 있으면 한 줄로 나란히 선다. 다 만들면 얼굴 대신 말풍선이 뜬다. (시안 Docs/UI/조리직원표시_시안.html B)
// 재료가 없어서 물과 빵을 받는 손님에게는 물과 빵이 뜬다. 스페셜처럼 메뉴가 없는 주문은 샌드위치 그림이다.
// 가운데에 나온 주문서나 조리대에 가려지는 표시는 빈 곳으로 비켜 나온다. 어디로 비킬지는 GuestSignAside가 정하고, 여기는 옮기고 말풍선의 꼬리를 그 손님 쪽으로 돌린다.
public class GuestSignView : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private LunchGuestsView guests;
    [SerializeField] private Camera view;
    [SerializeField] private UiArt art;
    [SerializeField] private Waiter waiter;
    [Tooltip("가운데의 조리대와 주문서. 비어 있으면 비켜나지 않는다")]
    [SerializeField] private CounterPanel panel;
    [SerializeField] private AreaCamera areas;
    [SerializeField] private BinFoodLook foodLook;   // 재료의 그림
    [SerializeField] private Sprite sandwich;     // TODO(임시)
    [SerializeField] private Sprite waterBread;   // TODO(임시)
    [SerializeField] private Sprite bag;          // TODO(임시): 포장 손님
    [Tooltip("조리 직원들. 비어 있으면 얼굴이 뜨지 않는다")]
    [SerializeField] private StaffCook[] cooks = new StaffCook[0];
    [Tooltip("조리 직원의 얼굴. 등딱지의 색 번호 차례")]
    [SerializeField] private Sprite[] cookFaces = new Sprite[0];

    [Header("모양")]
    [Tooltip("동그라미의 테두리")]
    [SerializeField, Min(0f)] private float edge = 3f;                        // TODO(임시)
    [Tooltip("급하거나 떠나는 손님의 얼굴")]
    [SerializeField, Min(1f)] private float moodSize = 62f;                   // TODO(임시)
    [Tooltip("급해진 순간 얼굴이 튀어나오는 시간(초), 그때 더 커지는 만큼, 뛰어오르는 높이")]
    [SerializeField, Min(0.01f)] private float moodPopSeconds = 0.4f;         // TODO(임시)
    [SerializeField, Min(0f)] private float moodPopScale = 0.9f;              // TODO(임시)
    [SerializeField, Min(0f)] private float moodPopHop = 18f;                 // TODO(임시)
    [Tooltip("말풍선이 있을 때 얼굴이 붙는 곳. 말풍선 가운데에서 그 크기의 몇 배")]
    [SerializeField] private Vector2 moodOnBubble = new Vector2(0.42f, 0.36f);   // TODO(임시)
    [Tooltip("나란히 선 표시들 사이")]
    [SerializeField, Min(0f)] private float rowGap = 4f;                      // TODO(임시)
    [SerializeField] private Vector2 pictureSize = new Vector2(76f, 60f);     // TODO(임시)
    [SerializeField] private Vector2 bubbleSize = new Vector2(132f, 107f);    // TODO(임시)
    [SerializeField, Min(1f)] private float bagSize = 62f;                    // TODO(임시)
    [Tooltip("말풍선 가운데에서 그림까지. 말풍선 아래에는 작은 구름이 있어서 몸통의 가운데는 조금 위다")]
    [SerializeField] private Vector2 pictureAt = new Vector2(0f, 8f);         // TODO(임시)
    [Tooltip("들고 있는 샌드위치의 말풍선이 튀는 높이와 1초에 튀는 횟수, 커지는 만큼")]
    [SerializeField, Min(0f)] private float hop = 16f;                        // TODO(임시)
    [SerializeField, Min(0f)] private float hopsPerSecond = 2f;               // TODO(임시)
    [SerializeField, Min(1f)] private float carriedScale = 1.5f;              // TODO(임시)
    [Header("만들고 있는 조리 직원")]
    [Tooltip("얼굴 동그라미의 전체 크기, 고리 안쪽의 크기, 얼굴 그림의 크기")]
    [SerializeField, Min(1f)] private float cookSize = 54f;                   // TODO(임시)
    [SerializeField, Min(1f)] private float cookInside = 33f;                 // TODO(임시)
    [SerializeField, Min(1f)] private float cookFaceSize = 30f;               // TODO(임시)
    [Tooltip("주문을 맡을 때 한 번 커졌다 돌아오는 시간(초)")]
    [SerializeField, Min(0.01f)] private float cookPopSeconds = 0.25f;        // TODO(임시)

    [Header("마주 앉은 일행")]
    [Tooltip("화면에 등을 보이고 앉은 손님의 표시는 옆으로 이만큼 옮긴다. 제자리에 두면 맞은편에 앉은 손님의 얼굴을 덮는다")]
    [SerializeField] private Vector2 acrossAt = new Vector2(115f, -60f);      // TODO(임시): 카메라의 자리로 계산한 값

    [Header("비켜나기 (주문서나 조리대에 가려질 때)")]
    [SerializeField] private GuestSignAside aside = new GuestSignAside();
    [Tooltip("꼬리의 동그라미들. 말풍선에서 손님 쪽으로 차례로")]
    [SerializeField] private float[] tailSizes = { 16f, 12f, 9f };            // TODO(임시)
    [SerializeField, Min(0f)] private float tailGap = 2f;                     // TODO(임시)
    [Tooltip("구름 그림에서 몸통이 차지하는 높이. 비켜나면 그 아래의 작은 구름을 자른다")]
    [SerializeField, Range(0f, 1f)] private float cloudBody = 0.79f;
    [SerializeField] private Color tailColor = new Color(0.953f, 0.89f, 0.76f);

    [Header("색")]
    [SerializeField] private Color edgeColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color cookColor = new Color(0.29f, 0.525f, 0.769f);        // 채용창의 조리 핀과 같은 파랑
    [SerializeField] private Color cookEmptyColor = new Color(0.85f, 0.765f, 0.604f);
    [SerializeField] private Color cookPaperColor = new Color(1f, 0.965f, 0.875f);

    private class Sign
    {
        public RectTransform Root;
        public Image Face;
        public Image Bubble;        // 그림이 든 구름 말풍선
        public Image Picture;
        public Image Bag;
        public RectTransform Cook;  // 만들고 있는 조리 직원의 얼굴과 고리
        public Image CookRing;
        public Image CookFace;
        public Image[] Tail;        // 비켜난 표시에서 손님 쪽으로 가는 작은 동그라미
    }

    // 말풍선이 없을 때 나란히 선 것들의 가운데(x)와 모두 합친 너비. 없는 것은 자리를 차지하지 않는다
    private struct Row
    {
        public float Cook, Bag, Face, Width;
    }

    private const float AsideFrom = 12f;   // 제자리에서 이만큼 벗어나면 꼬리를 손님 쪽으로 돌린다

    private readonly List<Sign> signs = new List<Sign>();   // 손님 수만큼 만들어 돌려 쓴다

    private void LateUpdate()
    {
        IReadOnlyList<LunchGuestsView.Walker> walkers = guests.Walkers;
        aside.Plan(walkers, view, areas != null ? view.transform.position - areas.Destination : Vector3.zero, panel, SpotOf, BoxOf, transform.lossyScale.y);
        while (signs.Count < walkers.Count)
            signs.Add(NewSign());
        for (int i = 0; i < signs.Count; i++)
        {
            Vector3 at = i < walkers.Count ? view.WorldToScreenPoint(walkers[i].Head) : Vector3.zero;
            bool seen = at.z > 0f && at.y > 0f;   // 머리가 화면 아래로 나간 손님(가게 뒤쪽에 있을 때)의 표시가 화면 끝에 걸리지 않게
            signs[i].Root.gameObject.SetActive(seen);
            if (seen)
                Show(signs[i], walkers[i], at);
        }
    }

    private void Show(Sign sign, LunchGuestsView.Walker walker, Vector3 at)
    {
        Vector2 away = aside.OffsetOf(walker);
        sign.Root.position = SpotOf(walker, at) + away;
        bool hungry = IsHungry(walker), made = hungry && walker.Guest.IsMade;
        float urgent = UrgentPart(walker);
        Row row = RowOf(walker, urgent);
        sign.Bubble.gameObject.SetActive(made);
        sign.Bag.enabled = hungry && walker.Guest.IsTakeout;
        sign.Bag.rectTransform.anchoredPosition = new Vector2(row.Bag, RowHeight / 2f);
        sign.Cook.anchoredPosition = new Vector2(row.Cook, RowHeight / 2f);
        ShowCook(sign, hungry ? CookOf(walker.Guest) : null);
        sign.Picture.sprite = PictureOf(walker.Guest);
        bool carried = waiter.Carried.Contains(walker.Guest);
        float up = carried ? Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI * hopsPerSecond)) * hop : 0f;
        float scale = carried ? carriedScale : 1f;
        RectTransform bubble = sign.Bubble.rectTransform;
        bubble.anchoredPosition = new Vector2(0f, bubbleSize.y * scale / 2f + up);
        bubble.localScale = Vector3.one * scale;
        ShowMood(sign, walker, urgent, made ? bubble.anchoredPosition + Vector2.Scale(moodOnBubble, bubbleSize) * scale : new Vector2(row.Face, RowHeight / 2f));
        PointTail(sign, walker, row, hungry && (IsBeside(walker) || away.magnitude > AsideFrom * sign.Root.lossyScale.y));
    }

    // 급한 손님은 빨간 얼굴이 톡 튀어나오고, 떠나는 손님은 그 자리에서 웃거나 화난다
    private void ShowMood(Sign sign, LunchGuestsView.Walker walker, float urgent, Vector2 at)
    {
        bool shown = walker.IsLeaving || urgent > 0f;
        sign.Face.enabled = shown;
        if (!shown)
            return;
        float wave = walker.IsLeaving ? 0f : Mathf.Sin(urgent * Mathf.PI);
        sign.Face.sprite = walker.IsLeaving && walker.IsHappy ? art.FaceHappy : art.FaceHungry;
        sign.Face.rectTransform.anchoredPosition = at + Vector2.up * (wave * moodPopHop);
        sign.Face.rectTransform.localScale = Vector3.one * (walker.IsLeaving ? 1f : urgent + wave * moodPopScale);
    }

    private float RowHeight => Mathf.Max(moodSize, bagSize, cookSize);

    // 빨간 얼굴이 나온 만큼. 급하지 않으면 0, 다 나왔으면 1. 인내심은 고르게 닳으므로 급해진 지 몇 초인지를 남은 양으로 안다
    private float UrgentPart(LunchGuestsView.Walker walker)
    {
        float under = run.UrgentPatience - walker.Guest.Patience;
        return IsHungry(walker) && under > 0f ? Mathf.Clamp01(under * run.Rules.PatienceSeconds / moodPopSeconds) : 0f;
    }

    // 직원의 얼굴, 봉투, 손님의 얼굴을 왼쪽부터 놓는다. 얼굴이 나오는 동안(face: 0~1) 옆의 것이 부드럽게 비켜난다
    private Row RowOf(LunchGuestsView.Walker walker, float face)
    {
        bool hungry = IsHungry(walker);
        float cook = hungry && CookOf(walker.Guest) != null ? cookSize + rowGap : 0f;
        float takeout = hungry && walker.Guest.IsTakeout ? bagSize + rowGap : 0f;
        float mood = (walker.IsLeaving ? 1f : face) * (moodSize + rowGap);
        float all = cook + takeout + mood, left = -all / 2f;
        return new Row { Cook = left + cook / 2f, Bag = left + cook + takeout / 2f, Face = left + cook + takeout + mood / 2f, Width = all };
    }

    // 주문하고 아직 받지 못했다. 자리로 걸어가는 동안에는 아무것도 띄우지 않는다
    private static bool IsHungry(LunchGuestsView.Walker walker) => !walker.IsLeaving && walker.Guest.HasOrdered && !walker.Guest.IsServed;

    // 그 손님의 것을 만들고 있는 조리 직원. 없으면 null
    private StaffCook CookOf(LunchGuest guest)
    {
        foreach (StaffCook cook in cooks)
            if (cook.Making == guest)
                return cook;
        return null;
    }

    private void ShowCook(Sign sign, StaffCook cook)
    {
        sign.Cook.gameObject.SetActive(cook != null);
        if (cook == null)
            return;
        sign.CookRing.fillAmount = cook.Progress;
        sign.CookFace.enabled = cookFaces.Length > 0;
        if (cookFaces.Length > 0)
            sign.CookFace.sprite = cookFaces[cook.Worker.Color % cookFaces.Length];
        float pop = Mathf.Clamp01(cook.MakingFor / cookPopSeconds);
        sign.Cook.localScale = Vector3.one * (Mathf.Lerp(0.3f, 1f, pop) + 0.25f * Mathf.Sin(pop * Mathf.PI));
    }

    // 비켜나지 않았을 때 표시의 자리(픽셀). 뒷줄 손님의 표시도 화면 위로 넘어가지 않게, 말풍선이 뜰 때만 그만큼 더 내린다
    private Vector2 SpotOf(LunchGuestsView.Walker walker, Vector2 head)
    {
        float room = (walker.Guest.IsMade && !walker.Guest.IsServed ? bubbleSize.y * carriedScale + hop : RowHeight) * transform.lossyScale.y;
        if (IsBeside(walker))
            head += acrossAt * transform.lossyScale.y;
        return new Vector2(head.x, Mathf.Min(head.y, Screen.height - room));
    }

    // 맞은편에 앉아 있어서 표시를 옆에 둔다. 걸어 다닐 때는 머리 위다
    private static bool IsBeside(LunchGuestsView.Walker walker) => walker.Guest.IsAcross && walker.IsSitting;

    // 표시가 그 자리에서 차지하는 네모(픽셀). 아무것도 안 떠 있어도 얼굴 하나의 자리를 잡아 둔다. 급해져서 얼굴이 나올 때 옮기지 않게
    private Rect BoxOf(LunchGuestsView.Walker walker)
    {
        bool bubble = IsHungry(walker) && walker.Guest.IsMade, urgent = UrgentPart(walker) > 0f;
        float half = (bubble ? bubbleSize.x : Mathf.Max(moodSize, RowOf(walker, urgent ? 1f : 0f).Width)) / 2f;
        float right = bubble && urgent ? Mathf.Max(half, bubbleSize.x * moodOnBubble.x + moodSize / 2f) : half;
        float scale = transform.lossyScale.y;
        return Rect.MinMaxRect(-half * scale, 0f, right * scale, (bubble ? bubbleSize.y : RowHeight) * scale);
    }

    // 비켜난 표시는 손님의 얼굴 쪽으로 동그라미를 이어 누구 것인지 알려 준다. 말풍선은 아래의 작은 구름을 자르고 잇는다
    private void PointTail(Sign sign, LunchGuestsView.Walker walker, Row row, bool turned)
    {
        bool cloud = sign.Bubble.gameObject.activeSelf;
        turned &= cloud || row.Width > 0f;
        sign.Bubble.type = turned ? Image.Type.Filled : Image.Type.Simple;
        if (!turned)
        {
            foreach (Image dot in sign.Tail)
                dot.gameObject.SetActive(false);
            return;
        }

        // 여기부터는 표시의 자리가 0이고 단위는 화면 글자와 같다
        Rect face = aside.FaceOf(walker, view, Vector3.zero);
        float canvas = sign.Root.lossyScale.y;
        RectTransform bubble = sign.Bubble.rectTransform;
        Vector2 from = cloud ? bubble.anchoredPosition + pictureAt * bubble.localScale.y : new Vector2(0f, RowHeight / 2f);
        Vector2 body = cloud ? bubbleSize * (bubble.localScale.y * 0.4f) : new Vector2(row.Width, RowHeight) / 2f;
        Vector2 way = (face.center - (Vector2)sign.Root.position) / canvas - from;
        float length = way.magnitude;
        way = length > 1f ? way / length : Vector2.down;
        float at = EdgeOf(way, body) + tailGap;                         // 표시의 몸통을 벗어난 곳
        float end = length - EdgeOf(way, face.size / (2f * canvas));    // 얼굴에 닿는 곳
        for (int i = 0; i < sign.Tail.Length; i++)
        {
            float round = tailSizes[i];
            sign.Tail[i].rectTransform.anchoredPosition = from + way * (at + round / 2f);
            at += round + tailGap;
            sign.Tail[i].gameObject.SetActive(at <= end + tailGap);
        }
    }

    // 가운데에서 그 방향으로 타원의 테두리까지
    private static float EdgeOf(Vector2 way, Vector2 radius) => 1f / new Vector2(way.x / radius.x, way.y / radius.y).magnitude;

    private Sprite PictureOf(LunchGuest guest)
    {
        if (guest.IsBread)
            return waterBread;
        if (guest.Order.Stage >= OrderShape.SpecialStage)   // 이 종류부터는 메뉴의 재료가 들어가지 않는다
            return sandwich;
        Sprite food = foodLook.Find(guest.Recipe.MainIngredient)?.icon;
        return food != null ? food : sandwich;
    }

    private Sign NewSign()
    {
        var sign = new Sign { Root = (RectTransform)new GameObject("GuestSign", typeof(RectTransform)).transform };
        sign.Root.SetParent(transform, false);
        sign.Bag = UiArt.NewPicture(sign.Root, "Bag", Vector2.zero, Vector2.one * bagSize, bag);
        Image cook = NewRound(sign.Root, "Cook", cookSize, edgeColor);
        sign.Cook = cook.rectTransform;
        NewRound(cook.transform, "RingEmpty", cookSize - edge * 2f, cookEmptyColor);
        sign.CookRing = NewRound(cook.transform, "Ring", cookSize - edge * 2f, cookColor);
        sign.CookRing.type = Image.Type.Filled;
        sign.CookRing.fillMethod = Image.FillMethod.Radial360;
        sign.CookRing.fillOrigin = (int)Image.Origin360.Top;
        NewRound(cook.transform, "Paper", cookInside, cookPaperColor);
        sign.CookFace = UiArt.NewPicture(cook.transform, "Face", Vector2.zero, Vector2.one * cookFaceSize, null);
        sign.CookFace.preserveAspect = true;
        Image bubble = UiArt.NewPicture(sign.Root, "Bubble", Vector2.zero, bubbleSize, art.CloudBubble);
        sign.Picture = UiArt.NewPicture(bubble.transform, "Picture", pictureAt, pictureSize, sandwich);
        sign.Picture.preserveAspect = true;
        bubble.fillMethod = Image.FillMethod.Vertical;
        bubble.fillOrigin = (int)Image.OriginVertical.Top;
        bubble.fillAmount = cloudBody;
        sign.Bubble = bubble;
        sign.Face = UiArt.NewPicture(sign.Root, "Face", Vector2.zero, Vector2.one * moodSize, art.FaceHungry);
        sign.Tail = tailSizes.Select(NewDot).ToArray();
        return sign;

        Image NewDot(float round)
        {
            Image dot = NewRound(sign.Root, "Tail", round, edgeColor);
            NewRound(dot.transform, "Inside", Mathf.Max(0f, round - edge * 2f), tailColor);
            return dot;
        }
    }

    private static Image NewRound(Transform parent, string name, float round, Color color)
    {
        Image image = UiArt.NewPicture(parent, name, Vector2.zero, Vector2.one * round, TempUi.Circle);
        image.color = color;
        return image;
    }
}
