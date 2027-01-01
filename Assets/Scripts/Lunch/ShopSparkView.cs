using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 가게의 작은 이펙트: 평판의 새 단계에 별에서 튀는 반짝이, 쓰레기를 치운 자리의 먼지, 자는 동안 머리 위로 떠오르는 z.
// (사용자가 고름 2027-01-01, Docs/Sound/가게/빠진소리_제안.md 0절) 보여 주기만 하고 입력을 막거나 늦추지 않는다.
// 영수증과 마을의 어둠보다 아래에 그려진다. 샌드위치가 놓이며 눌렸다 튀는 것은 SandwichesView가 한다.
[RequireComponent(typeof(RectTransform))]
public class ShopSparkView : MonoBehaviour
{
    [SerializeField] private ReputationView reputation;
    [SerializeField] private ShopLitter litter;
    [SerializeField] private ShopBed bed;
    [SerializeField] private VillageTrip trip;
    [SerializeField] private UiArt art;
    [SerializeField] private Font font;
    [SerializeField] private Sprite puff;   // 먼지 한 뭉치

    [Header("새 단계의 반짝이")]
    [SerializeField, Min(0)] private int starCount = 8;                  // TODO(임시)
    [SerializeField, Min(1f)] private float starSize = 30f;              // TODO(임시)
    [SerializeField, Min(0f)] private float starReach = 110f;            // TODO(임시)
    [SerializeField, Min(0.01f)] private float starSeconds = 0.7f;       // TODO(임시)

    [Header("치운 자리의 먼지")]
    [SerializeField, Min(0)] private int dustCount = 6;                  // TODO(임시)
    [SerializeField, Min(1f)] private float dustSize = 54f;              // TODO(임시)
    [SerializeField, Min(0f)] private float dustReach = 62f;             // TODO(임시)
    [SerializeField, Min(0.01f)] private float dustSeconds = 0.5f;       // TODO(임시)
    [SerializeField] private Color dustColor = new Color(0.93f, 0.86f, 0.74f);

    [Header("잠든 머리 위의 z")]
    [Tooltip("발에서 머리까지(m)")]
    [SerializeField, Min(0f)] private float headAt = 1.5f;               // TODO(임시)
    [SerializeField, Min(0.05f)] private float snoreEvery = 0.3f;        // TODO(임시)
    [SerializeField, Min(0.01f)] private float snoreSeconds = 1.1f;      // TODO(임시)
    [SerializeField, Min(1)] private int snoreSize = 46;                 // TODO(임시)
    [SerializeField] private Vector2 snoreDrift = new Vector2(46f, 120f);   // TODO(임시)
    [SerializeField] private Color snoreColor = new Color(1f, 0.945f, 0.81f);
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);

    private float nextSnore;
    private int snores;

    private void Start()
    {
        reputation.StepTold += OnStep;
        litter.Swept += OnSwept;
    }

    private void OnDestroy()
    {
        if (reputation != null)
            reputation.StepTold -= OnStep;
        if (litter != null)
            litter.Swept -= OnSwept;
    }

    private void OnStep()
    {
        for (int i = 0; i < starCount; i++)
        {
            Vector2 way = Around(i, starCount);
            Image star = NewBit(art.Star, reputation.Star.position, starSize * Random.Range(0.6f, 1.1f));
            star.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-40f, 40f));
            star.rectTransform.DORotate(new Vector3(0f, 0f, Random.Range(-160f, 160f)), starSeconds, RotateMode.LocalAxisAdd).SetLink(star.gameObject);
            Fly(star, way * starReach * Random.Range(0.6f, 1f), starSeconds, 0.3f);
        }
    }

    private void OnSwept(Vector3 at)
    {
        if (trip.IsOut)
            return;
        Vector2 spot = trip.View.WorldToScreenPoint(at);
        for (int i = 0; i < dustCount; i++)
        {
            Vector2 way = Around(i, dustCount);
            Image dust = NewBit(puff, spot, dustSize * Random.Range(0.7f, 1f));
            dust.color = dustColor;
            Fly(dust, new Vector2(way.x, way.y * 0.45f + 0.35f) * dustReach, dustSeconds, 1.25f);   // 바닥에 깔려 옆으로 퍼진다
        }
    }

    private void Update()
    {
        if (!bed.IsDozing)
        {
            snores = 0;
            return;
        }
        if (Time.time < nextSnore)
            return;
        nextSnore = Time.time + snoreEvery;
        Snore(snores++ % 3);
    }

    // 작은 것, 중간 것, 큰 것이 차례로 떠오른다
    private void Snore(int step)
    {
        Text letter = TempUi.CreateText(transform, "Snore", Vector2.zero, Vector2.one * snoreSize * 2f, Mathf.RoundToInt(snoreSize * (0.65f + 0.25f * step)), TextAnchor.MiddleCenter, font, snoreColor);
        letter.text = "z";
        var rim = letter.gameObject.AddComponent<Outline>();
        rim.effectColor = inkColor;
        rim.effectDistance = new Vector2(3f, 3f);
        letter.rectTransform.position = (Vector2)trip.View.WorldToScreenPoint(bed.Sleeper.position + bed.Sleeper.up * headAt);
        Fly(letter, snoreDrift, snoreSeconds, 1.15f);
    }

    private Image NewBit(Sprite picture, Vector2 screenAt, float size)
    {
        Image bit = UiArt.NewPicture(transform, "Bit", Vector2.zero, Vector2.one * size, picture);
        bit.preserveAspect = true;
        bit.raycastTarget = false;
        bit.rectTransform.position = screenAt;
        return bit;
    }

    // 고르게 나눈 방향에서 조금씩 어긋난 쪽
    private static Vector2 Around(int index, int count)
    {
        float angle = (index + Random.Range(-0.3f, 0.3f)) * 2f * Mathf.PI / count;
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }

    // 작게 생겨나 날아가며 옅어지고 없어진다
    private static void Fly(Graphic bit, Vector2 by, float seconds, float endScale)
    {
        bit.raycastTarget = false;
        RectTransform body = bit.rectTransform;
        body.localScale = Vector3.one * 0.3f;
        DOTween.Sequence().SetLink(bit.gameObject)
            .Append(body.DOAnchorPos(body.anchoredPosition + by, seconds).SetEase(Ease.OutCubic))
            .Insert(0f, body.DOScale(1f, seconds * 0.25f).SetEase(Ease.OutBack))
            .Insert(seconds * 0.4f, body.DOScale(endScale, seconds * 0.6f))
            .Insert(seconds * 0.5f, bit.DOFade(0f, seconds * 0.5f))
            .OnComplete(() => Destroy(bit.gameObject));
    }
}
