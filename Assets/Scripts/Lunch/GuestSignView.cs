using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// 매장에 있는 손님의 머리 위에 뜨는 표시: 기다리는 손님은 남은 인내심, 떠나는 손님은 얼굴. 보여 주기만 한다.
// 샌드위치가 만들어진 손님에게는 샌드위치 그림이 뜨고, 그것을 들고 있으면 그림이 통통 튀어 갈 곳을 알려 준다.
public class GuestSignView : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private LunchGuestsView guests;
    [SerializeField] private Camera view;
    [SerializeField] private UiArt art;
    [SerializeField] private Waiter waiter;
    [SerializeField] private Sprite sandwich;   // TODO(임시)

    [Header("모양")]
    [SerializeField] private Vector2 size = new Vector2(84f, 12f);            // TODO(임시)
    [SerializeField, Min(0f)] private float edge = 3f;                        // TODO(임시)
    [SerializeField, Min(1f)] private float faceSize = 52f;                   // TODO(임시)
    [SerializeField] private Vector2 sandwichSize = new Vector2(76f, 50f);    // TODO(임시)
    [Tooltip("들고 있는 샌드위치의 그림이 튀는 높이와 1초에 튀는 횟수, 커지는 만큼")]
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
        public Image Sandwich;
    }

    private readonly List<Sign> signs = new List<Sign>();   // 손님 수만큼 만들어 돌려 쓴다

    private void LateUpdate()
    {
        IReadOnlyList<LunchGuestsView.Walker> walkers = guests.Walkers;
        while (signs.Count < walkers.Count)
            signs.Add(NewSign());
        for (int i = 0; i < signs.Count; i++)
        {
            signs[i].Root.gameObject.SetActive(i < walkers.Count);
            if (i < walkers.Count)
                Show(signs[i], walkers[i]);
        }
    }

    private void Show(Sign sign, LunchGuestsView.Walker walker)
    {
        Vector3 at = view.WorldToScreenPoint(walker.Head);
        // 뒷줄 손님의 표시도 화면 위로 넘어가지 않게. 샌드위치 그림이 뜰 때만 그만큼 더 내린다
        float room = (size.y + (walker.Guest.IsMade && !walker.Guest.IsServed ? sandwichSize.y * carriedScale + hop : 0f)) * sign.Root.lossyScale.y;
        sign.Root.position = new Vector3(at.x, Mathf.Min(at.y, Screen.height - room), 0f);
        bool hungry = !walker.IsLeaving && !walker.Guest.IsServed;
        sign.Bar.SetActive(hungry);
        sign.Sandwich.enabled = hungry && walker.Guest.IsMade;
        bool carried = waiter.Carried.Contains(walker.Guest);
        float up = carried ? Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI * hopsPerSecond)) * hop : 0f;
        sign.Sandwich.rectTransform.anchoredPosition = new Vector2(0f, size.y + sandwichSize.y * (carried ? carriedScale : 1f) / 2f + up);
        sign.Sandwich.rectTransform.localScale = Vector3.one * (carried ? carriedScale : 1f);
        sign.Face.enabled = walker.IsLeaving;
        sign.Face.sprite = walker.IsHappy ? art.FaceHappy : art.FaceHungry;
        float patience = walker.Guest.Patience;
        sign.Fill.rectTransform.sizeDelta = new Vector2(size.x * patience, size.y);
        sign.Fill.color = patience < run.UrgentPatience ? urgentColor : calmColor;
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
        sign.Sandwich = UiArt.NewPicture(sign.Root, "Sandwich", Vector2.zero, sandwichSize, sandwich);
        return sign;
    }
}
