using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// 매장에 있는 손님의 머리 위에 뜨는 표시: 기다리는 손님은 남은 인내심, 떠나는 손님은 얼굴. 보여 주기만 한다.
// 샌드위치가 만들어진 손님에게는 구름 말풍선 안에 그 메뉴의 대표 재료(햄 샌드위치면 햄)가 뜨고, 그것을 들고 있으면 말풍선이 통통 튀어 갈 곳을 알려 준다.
// 포장 손님은 기다리는 동안 봉투 그림이 함께 떠서 앉는 손님과 구별된다.
// 재료가 없어서 물과 빵을 받는 손님에게는 물과 빵이 뜬다. 스페셜처럼 메뉴가 없는 주문은 샌드위치 그림이다.
public class GuestSignView : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private LunchGuestsView guests;
    [SerializeField] private Camera view;
    [SerializeField] private UiArt art;
    [SerializeField] private Waiter waiter;
    [SerializeField] private BinFoodLook foodLook;   // 재료의 그림
    [SerializeField] private Sprite sandwich;     // TODO(임시)
    [SerializeField] private Sprite waterBread;   // TODO(임시)
    [SerializeField] private Sprite bag;          // TODO(임시): 포장 손님

    [Header("모양")]
    [SerializeField] private Vector2 size = new Vector2(84f, 12f);            // TODO(임시)
    [SerializeField, Min(0f)] private float edge = 3f;                        // TODO(임시)
    [SerializeField, Min(1f)] private float faceSize = 52f;                   // TODO(임시)
    [SerializeField] private Vector2 pictureSize = new Vector2(76f, 60f);     // TODO(임시)
    [SerializeField] private Vector2 bubbleSize = new Vector2(132f, 107f);    // TODO(임시)
    [SerializeField, Min(1f)] private float bagSize = 62f;                    // TODO(임시)
    [Tooltip("말풍선 가운데에서 그림까지. 말풍선 아래에는 작은 구름이 있어서 몸통의 가운데는 조금 위다")]
    [SerializeField] private Vector2 pictureAt = new Vector2(0f, 8f);         // TODO(임시)
    [Tooltip("들고 있는 샌드위치의 말풍선이 튀는 높이와 1초에 튀는 횟수, 커지는 만큼")]
    [SerializeField, Min(0f)] private float hop = 16f;                        // TODO(임시)
    [SerializeField, Min(0f)] private float hopsPerSecond = 2f;               // TODO(임시)
    [SerializeField, Min(1f)] private float carriedScale = 1.5f;              // TODO(임시)
    [SerializeField] private Color edgeColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color emptyColor = new Color(0.55f, 0.47f, 0.36f);
    [SerializeField] private Color calmColor = new Color(0.42f, 0.68f, 0.3f);
    [SerializeField] private Color urgentColor = new Color(0.84f, 0.16f, 0.1f);

    private class Sign
    {
        public RectTransform Root;
        public GameObject Bar;
        public Image Fill;
        public Image Face;
        public GameObject Bubble;   // 그림이 든 구름 말풍선
        public Image Picture;
        public Image Bag;
    }

    private readonly List<Sign> signs = new List<Sign>();   // 손님 수만큼 만들어 돌려 쓴다

    private void LateUpdate()
    {
        IReadOnlyList<LunchGuestsView.Walker> walkers = guests.Walkers;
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
        // 뒷줄 손님의 표시도 화면 위로 넘어가지 않게. 말풍선이 뜰 때만 그만큼 더 내린다
        float room = (size.y + (walker.Guest.IsMade && !walker.Guest.IsServed ? bubbleSize.y * carriedScale + hop : 0f)) * sign.Root.lossyScale.y;
        sign.Root.position = new Vector3(at.x, Mathf.Min(at.y, Screen.height - room), 0f);
        bool hungry = !walker.IsLeaving && !walker.Guest.IsServed;
        sign.Bar.SetActive(hungry);
        sign.Bubble.SetActive(hungry && walker.Guest.IsMade);
        sign.Bag.enabled = hungry && walker.Guest.IsTakeout;
        sign.Picture.sprite = PictureOf(walker.Guest);
        bool carried = waiter.Carried.Contains(walker.Guest);
        float up = carried ? Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI * hopsPerSecond)) * hop : 0f;
        float scale = carried ? carriedScale : 1f;
        var bubble = (RectTransform)sign.Bubble.transform;
        bubble.anchoredPosition = new Vector2(0f, size.y + bubbleSize.y * scale / 2f + up);
        bubble.localScale = Vector3.one * scale;
        sign.Face.enabled = walker.IsLeaving;
        sign.Face.sprite = walker.IsHappy ? art.FaceHappy : art.FaceHungry;
        float patience = walker.Guest.Patience;
        sign.Fill.rectTransform.sizeDelta = new Vector2(size.x * patience, size.y);
        sign.Fill.color = patience < run.UrgentPatience ? urgentColor : calmColor;
    }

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
        Image bar = TempUi.CreateImage(sign.Root, "Bar", Vector2.zero, size + Vector2.one * edge * 2f, edgeColor);
        sign.Bar = bar.gameObject;
        TempUi.CreateImage(bar.transform, "Empty", Vector2.zero, size, emptyColor);
        sign.Fill = TempUi.CreateImage(bar.transform, "Fill", new Vector2(-size.x / 2f, 0f), size, calmColor);
        sign.Fill.rectTransform.pivot = new Vector2(0f, 0.5f);
        sign.Face = UiArt.NewPicture(sign.Root, "Face", Vector2.zero, Vector2.one * faceSize, art.FaceHappy);
        sign.Bag = UiArt.NewPicture(sign.Root, "Bag", new Vector2(0f, size.y + bagSize / 2f), Vector2.one * bagSize, bag);
        Image bubble = UiArt.NewPicture(sign.Root, "Bubble", Vector2.zero, bubbleSize, art.CloudBubble);
        sign.Picture = UiArt.NewPicture(bubble.transform, "Picture", pictureAt, pictureSize, sandwich);
        sign.Picture.preserveAspect = true;
        sign.Bubble = bubble.gameObject;
        return sign;
    }
}
