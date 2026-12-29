using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 매장에 있는 손님의 머리 위에 뜨는 표시: 줄을 선 손님은 남은 인내심, 떠나는 손님은 얼굴. 보여 주기만 한다.
// 조리대에서 떨어져 있어도 누가 급한지 보인다.
public class GuestSignView : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private LunchGuestsView guests;
    [SerializeField] private Camera view;
    [SerializeField] private UiArt art;

    [Header("모양")]
    [SerializeField] private Vector2 size = new Vector2(84f, 12f);            // TODO(임시)
    [SerializeField, Min(0f)] private float edge = 3f;                        // TODO(임시)
    [SerializeField, Min(1f)] private float faceSize = 52f;                   // TODO(임시)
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
        sign.Root.position = new Vector3(at.x, at.y, 0f);
        sign.Bar.SetActive(!walker.IsLeaving);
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
        return sign;
    }
}
