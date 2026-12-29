using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 그림 주문: 조리대에 그림을 미리 그려 두고, 치는 대로 노란 소스가 그 위를 덮는다. (스테이지 기획서 4장, 시안 Docs/UI/라운드주문_시안.html)
//  - 앞으로 칠 길은 흰 선과 화살표, 시작하기 전에는 처음 키에 "시작", 마지막 키에 동그라미.
//  - 지금 칠 통은 노란 테두리, 그림에 없는 통은 어둡게, 잘못 넣은 통은 지울 때까지 붉게.
//  - 다 치면 그린 자리에서 진짜 그림(컵, 문 …)으로 바뀌고, 보낸 뒤 떠오르며 사라진다. 바로 보내도 보이게 다음 주문 위에 잠깐 남는다. (시안 Docs/UI/완성그림_시안.html 1안)
// 보여 주기만 한다. 주문과 진행은 조리하는 손(MakingController)의 작업 자리에서 읽고, 통을 칠하는 일은 조리대(CounterKeyGrid)가 한다.
// 통의 글자(BinLabels)보다 앞 순서에 두어야 선이 키 글자를 가리지 않는다.
public class CounterPictureView : MonoBehaviour
{
    [SerializeField] private MakingController controller;
    [SerializeField] private CounterKeyGrid[] counters = Array.Empty<CounterKeyGrid>();
    [SerializeField] private Font font;
    [Tooltip("다 그린 그림이 뜨는 곳. 통의 글자보다 뒤 순서에 두어 키캡에 가리지 않게 한다")]
    [SerializeField] private RectTransform front;

    [Header("선")]
    [SerializeField] private Color edgeColor = new Color(0.14f, 0.08f, 0.04f);
    [SerializeField] private Color lineColor = new Color(1f, 0.984f, 0.91f);
    [SerializeField] private Color sauceColor = new Color(1f, 0.76f, 0.1f);
    [SerializeField, Min(1f)] private float lineWidth = 12f;       // TODO(임시)
    [SerializeField, Min(1f)] private float sauceWidth = 18f;      // TODO(임시)
    [SerializeField, Min(0f)] private float edgeWidth = 6f;        // TODO(임시)
    [SerializeField, Min(1f)] private float arrowSize = 24f;       // TODO(임시)
    [Tooltip("소스가 다음 통까지 흘러가는 시간(초)")]
    [SerializeField, Min(0.01f)] private float sauceSeconds = 0.07f;   // TODO(임시)

    [Header("다 그렸을 때")]
    [SerializeField, Min(1f)] private float artSize = 300f;            // TODO(임시)
    [SerializeField, Min(0.01f)] private float popSeconds = 0.17f;     // TODO(임시)
    [Tooltip("보낸 뒤 떠오르며 사라지는 시간(초)과 높이. 입력은 기다리지 않는다")]
    [SerializeField, Min(0.01f)] private float riseSeconds = 0.48f;    // TODO(임시)
    [SerializeField] private float riseHeight = 190f;                  // TODO(임시)
    [Tooltip("진짜 그림이 뜬 동안 밑의 선이 보이는 정도")]
    [SerializeField, Range(0f, 1f)] private float doneLineAlpha = 0.25f;   // TODO(임시)
    [Header("진짜 그림이 없을 때: 안을 칠하고 이름을 띄움")]
    [SerializeField, Range(0f, 1f)] private float fillAlpha = 0.45f;   // TODO(임시)
    [SerializeField, Min(0.01f)] private float flashSeconds = 0.4f;    // TODO(임시)
    [SerializeField, Min(1)] private int nameSize = 84;                // TODO(임시)

    private readonly List<Vector2> points = new List<Vector2>();
    private readonly HashSet<Key> wrongs = new HashSet<Key>();
    private readonly List<Image> sauces = new List<Image>();
    private Transform fills, lines, sauceEdges, sauceRoot, marks;
    private GameObject startTag;
    private CanvasGroup path;        // 이 물체 아래의 선과 소스 전부
    private Graphic done;            // 다 그렸을 때 뜬 그림(없으면 이름). 아직이면 null
    private CounterKeyGrid lit;      // 지금 그림을 그려 둔 조리대
    private KeyPicture picture;
    private WorkSession shown;
    private int shownVersion;
    private Vector2 drawnAt;         // 그릴 때 첫 통이 있던 자리. 창 크기가 바뀌거나 조리대가 밀려 나오는 동안에는 처음부터 다시 그린다

    private void Awake()
    {
        path = gameObject.AddComponent<CanvasGroup>();
        fills = NewLayer("Fill");
        lines = NewLayer("Lines");
        sauceEdges = NewLayer("SauceEdges");
        sauceRoot = NewLayer("Sauce");
        marks = NewLayer("Marks");
        GameText.Changed += Redraw;
    }

    private void OnDestroy() => GameText.Changed -= Redraw;

    private void Redraw() => shown = null;

    private Transform NewLayer(string layerName)
    {
        Transform layer = new GameObject(layerName, typeof(RectTransform)).transform;
        layer.SetParent(transform, false);
        return layer;
    }

    private void LateUpdate()
    {
        MakingStation station = controller.IsInZone ? controller.CurrentStation : null;
        KeyPicture wanted = station?.Current?.Order.Shape.PictureIn(station.Zone.Type);
        if (wanted == null)
        {
            Clear();
            return;
        }

        WorkSession session = station.Session;
        CounterKeyGrid counter = Array.Find(counters, each => each.Zone == station.Zone.Type);
        Vector2 at = counter.RestOnScreen(wanted.Keys[0]);
        if (session != shown || at != drawnAt || session.MatchedCount < sauces.Count)
        {
            Clear();
            shown = session;
            drawnAt = at;
            picture = wanted;
            lit = counter;
            DrawPath();
        }
        else if (session.Version == shownVersion)
            return;
        shownVersion = session.Version;
        Follow(session, station.Zone);
    }

    private void Clear()
    {
        bool sent = shown != null && shown.IsSubmitted;
        shown = null;
        if (lit == null)
            return;
        lit.ClearLights();
        lit = null;
        foreach (Transform layer in transform)
            foreach (Transform piece in layer)
                Destroy(piece.gameObject);
        if (done != null && sent)
            Rise(done);
        else if (done != null)
            Destroy(done.gameObject);
        done = null;
        path.alpha = 1f;
        sauces.Clear();
    }

    private void DrawPath()
    {
        points.Clear();
        foreach (Key key in picture.Keys)
            points.Add(transform.InverseTransformPoint(lit.RestOnScreen(key)));

        PathArt.Line(lines, points, points.Count, lineWidth + edgeWidth * 2f, edgeColor);
        PathArt.Line(lines, points, points.Count, lineWidth, lineColor);
        for (int i = 1; i < points.Count; i++)
        {
            Quaternion turn = PathArt.Along(points[i] - points[i - 1]);
            Vector2 middle = (points[i] + points[i - 1]) / 2f;
            NewArrow(middle, turn, arrowSize * 1.7f, edgeColor);
            NewArrow(middle, turn, arrowSize, lineColor);
        }

        // 닫히는 그림은 끝이 처음 키와 같다. 소스보다 위에 두어 돌아올 자리가 끝까지 보이게 한다
        Vector2 end = points[points.Count - 1];
        PathArt.Dot(marks, end, 44f, edgeColor);
        PathArt.Dot(marks, end, 32f, lineColor);
        PathArt.Dot(marks, end, 16f, edgeColor);

        Image tag = TempUi.CreateImage(marks, "Start", points[0] + new Vector2(0f, 70f), new Vector2(98f, 46f), edgeColor);
        TempUi.CreateImage(tag.transform, "Face", Vector2.zero, new Vector2(90f, 38f), new Color(1f, 0.85f, 0.2f));
        NewText(tag.transform, GameText.Get("picture.start"), Vector2.zero, 30, edgeColor);
        startTag = tag.gameObject;
    }

    private void NewArrow(Vector2 at, Quaternion turn, float size, Color color)
    {
        Image arrow = UiArt.NewPicture(lines, "Arrow", at, Vector2.one * size, PathArt.Arrow);
        arrow.color = color;
        arrow.transform.localRotation = turn;
    }

    private Text NewText(Transform parent, string words, Vector2 at, int size, Color color)
    {
        Text text = TempUi.CreateText(parent, "Text", at, new Vector2(200f, 50f), size, TextAnchor.MiddleCenter);
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.color = color;
        text.text = words;
        if (font != null)
            text.font = font;
        return text;
    }

    // 친 만큼 소스를 잇고, 통의 모습을 맞춘다.
    private void Follow(WorkSession session, IngredientZone zone)
    {
        int matched = session.MatchedCount;
        startTag.SetActive(matched == 0);
        for (int i = sauces.Count; i < matched; i++)
        {
            if (i == 0)
            {
                PathArt.Dot(sauceEdges, points[0], sauceWidth + edgeWidth * 2f, edgeColor);
                sauces.Add(PathArt.Dot(sauceRoot, points[0], sauceWidth, sauceColor));
                continue;
            }
            Pour(i, sauceEdges, sauceWidth + edgeWidth * 2f, edgeColor);
            sauces.Add(Pour(i, sauceRoot, sauceWidth, sauceColor));
        }

        wrongs.Clear();
        for (int i = 0; i < session.Entries.Count; i++)
            if (session.IsWrong(i))
                wrongs.Add(session.Entries[i].Key);
        Key? now = matched < picture.Keys.Count ? picture.Keys[matched] : (Key?)null;
        foreach (IngredientBin bin in zone.Bins)
            lit.Light(bin.Key, new BinSign(
                wrongs.Contains(bin.Key) ? BinLight.Wrong
                : bin.Key == now ? wrongs.Count > 0 ? BinLight.Hold : BinLight.Now
                : picture.Keys.Contains(bin.Key) ? BinLight.Next : BinLight.Off));

        if (session.IsExact && done == null)
            Finish();
        if (done == null)
            return;
        // 다 그린 뒤 더 넣으면 완성이 아니다: 지울 때까지 그림을 숨긴다
        done.gameObject.SetActive(session.IsExact);
        path.alpha = session.IsExact && picture.Art != null ? doneLineAlpha : 1f;
    }

    // i번째 키까지 소스가 뻗어 간다
    private Image Pour(int i, Transform layer, float width, Color color)
    {
        Image segment = PathArt.Segment(layer, points[i - 1], points[i], width, color);
        RectTransform rect = segment.rectTransform;
        Vector2 full = rect.sizeDelta;
        rect.sizeDelta = new Vector2(width, width);
        rect.DOSizeDelta(full, sauceSeconds).SetEase(Ease.OutQuad).SetLink(segment.gameObject);
        return segment;
    }

    // 다 그렸다: 소스가 번쩍이고, 진짜 그림이 톡 뜬다. Enter를 기다리게 하지 않는다.
    private void Finish()
    {
        foreach (Transform mark in marks)
            mark.gameObject.SetActive(false);
        if (picture.Filled && picture.Art == null)
            PathArt.Fill(fills, points, new Color(sauceColor.r, sauceColor.g, sauceColor.b, fillAlpha));
        foreach (Image sauce in sauces)
        {
            sauce.color = Color.white;
            sauce.DOColor(sauceColor, flashSeconds).SetLink(sauce.gameObject);
        }
        var middle = new Vector2((points.Min(p => p.x) + points.Max(p => p.x)) / 2f, (points.Min(p => p.y) + points.Max(p => p.y)) / 2f);
        if (picture.Art != null)   // 맨 아랫줄만 쓰는 그림은 화면 밑으로 잘린다
            middle.y = Mathf.Max(middle.y, transform.InverseTransformPoint(Vector3.zero).y + artSize / 2f);
        done = picture.Art != null ? UiArt.NewPicture(front, "Art", middle, Vector2.one * artSize, picture.Art) : NewName(middle);
        done.transform.localScale = Vector3.one * 0.3f;
        done.transform.DOScale(1f, popSeconds).SetEase(Ease.OutBack).SetLink(done.gameObject);
    }

    private Graphic NewName(Vector2 at)
    {
        Text text = NewText(front, GameText.Name(picture.DisplayName) + "!", at, nameSize, sauceColor);
        var outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = edgeColor;
        outline.effectDistance = new Vector2(4f, -4f);
        return text;
    }

    // 보냈다: 다음 그림을 칠 수 있게 바로 비켜 떠오르며 사라진다. 선물 화면으로 게임이 멈춰도 끝까지 사라진다.
    private void Rise(Graphic art)
    {
        Transform move = art.transform;
        move.DOKill();
        DOTween.Sequence().SetUpdate(true).SetLink(art.gameObject)
            .Append(move.DOLocalMoveY(move.localPosition.y + riseHeight, riseSeconds).SetEase(Ease.OutQuad))
            .Join(move.DOScale(1.1f, riseSeconds))
            .Insert(riseSeconds * 0.45f, art.DOFade(0f, riseSeconds * 0.55f))
            .OnComplete(() => Destroy(art.gameObject));
    }
}
