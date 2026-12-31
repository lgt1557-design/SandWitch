using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 내가 만들던 손님이 지쳐 떠날 때: 인내심 막대의 빨간 얼굴이 주문서 가운데로 튀어나와 부풀며 김을 뿜고, 그 주문서는 옅어지며 사라진다.
// (사용자가 고름 2026-12-31, 시안 Docs/UI/화난얼굴_시안.html 2번 "씩씩")
// 주문서를 베껴서 움직이므로 다음 주문서는 그 뒤에 바로 걸려 있고, 입력은 막거나 늦추지 않는다. 보여 주고 들려주기만 한다.
public class AngryLeaveView : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private TicketView ticket;
    [SerializeField] private TicketFeel feel;   // 주문서를 베끼는 방법을 가진다

    [Header("그림 (Docs/UI/만들기/화난얼굴.py)")]
    [SerializeField] private Sprite angry;
    [SerializeField] private Sprite vein;
    [SerializeField] private Sprite puff;

    [Header("모양")]
    [Tooltip("가운데에서 떠는 동안의 얼굴 크기")]
    [SerializeField, Min(1f)] private float faceSize = 224f;                  // TODO(임시)
    [Tooltip("종이의 가운데에서 이만큼 옮긴 곳에 온다")]
    [SerializeField] private Vector2 middleOffset = new Vector2(0f, 10f);     // TODO(임시)
    [Tooltip("다 부풀었을 때 얼굴에 입히는 색. 흰색이면 그대로다")]
    [SerializeField] private Color hotColor = new Color(1f, 0.62f, 0.58f);
    [SerializeField, Min(0f)] private float shakeAngle = 3f;                  // TODO(임시)
    [SerializeField, Min(0f)] private float shakeWidth = 13f;                 // TODO(임시)

    [Header("시간(초)")]
    [SerializeField, Min(0.01f)] private float jumpSeconds = 0.21f;           // TODO(임시)
    [SerializeField, Min(0.01f)] private float fumeSeconds = 0.64f;           // TODO(임시)
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.2f;            // TODO(임시)

    [Header("소리")]
    [SerializeField] private AudioClip sound;   // 대화에서 손님이 놀라는 소리를 함께 쓴다 (사용자가 정함, 2026-12-31)
    [SerializeField, Range(0f, 1f)] private float volume = 0.8f;              // TODO(임시)

    private const int Shakes = 4, Puffs = 2;

    private AudioSource source;
    private GameObject lastPaper, lastFace;   // 아직 화내는 중인 것. 연달아 떠나면 새것이 자리를 넘겨받는다

    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
    }

    private void Start() => run.MineLeaving += OnLeaving;

    private void OnDestroy()
    {
        if (run != null)
            run.MineLeaving -= OnLeaving;
    }

    private void OnLeaving()
    {
        if (!ticket.Paper.gameObject.activeInHierarchy)   // 조리대를 떠나 있어서 주문서가 안 보인다
            return;
        if (sound != null)
            source.PlayOneShot(sound, volume);

        Destroy(lastPaper);
        Destroy(lastFace);
        RectTransform paper = feel.CopyPaper();
        lastPaper = paper.gameObject;
        paper.SetAsLastSibling();
        Transform small = paper.Find(PatienceView.FacePath);
        if (small == null)   // 여기서 오류가 나면 손님이 떠나지 못해 하루가 끝나지 않는다. 연출만 건너뛴다
        {
            Debug.LogWarning($"[화난 얼굴] 주문서에 {PatienceView.FacePath}가 없습니다.");
            Destroy(paper.gameObject);
            return;
        }
        small.gameObject.SetActive(false);   // 이 얼굴이 가운데로 온다
        paper.GetComponent<CanvasGroup>().DOFade(0f, fumeSeconds * 0.7f).SetDelay(jumpSeconds + fumeSeconds * 0.3f).SetLink(paper.gameObject)
            .OnComplete(() => Destroy(paper.gameObject));
        Fume(small, ticket.Paper.TransformPoint(ticket.Paper.rect.center + middleOffset));
    }

    private void Fume(Transform small, Vector3 middle)
    {
        Image face = UiArt.NewPicture(ticket.transform, "AngryFace", Vector2.zero, Vector2.one * faceSize, angry);
        lastFace = face.gameObject;
        RectTransform body = face.rectTransform;
        body.position = small.position;
        body.localScale = Vector3.one * (((RectTransform)small).rect.width / faceSize);
        var whole = face.gameObject.AddComponent<CanvasGroup>();
        whole.blocksRaycasts = false;

        Image mark = UiArt.NewPicture(body, "Vein", new Vector2(0.4f, 0.42f) * faceSize, Vector2.one * faceSize * 0.42f, vein);
        mark.rectTransform.localScale = Vector3.zero;

        DOTween.Sequence().SetLink(face.gameObject)
            .Append(body.DOMove(middle, jumpSeconds).SetEase(Ease.OutQuad))
            .Join(body.DOScale(0.86f, jumpSeconds).SetEase(Ease.OutBack))
            .Append(body.DOScale(1.1f, fumeSeconds).SetEase(Ease.InOutQuad))
            .Join(face.DOColor(hotColor, fumeSeconds * 0.8f))
            .Join(mark.rectTransform.DOScale(1f, 0.14f).SetEase(Ease.OutBack))
            .Join(DOVirtual.Float(0f, 1f, fumeSeconds, t => Shake(body, middle, t)).SetEase(Ease.Linear))
            .Append(body.DOScale(1.28f, fadeSeconds).SetEase(Ease.OutQuad))
            .Join(whole.DOFade(0f, fadeSeconds))
            .OnComplete(() => Destroy(face.gameObject));
        for (int i = 0; i < Puffs; i++)
        {
            float at = jumpSeconds + fumeSeconds * (0.15f + 0.42f * i);
            Puff(body, -1f, at);
            Puff(body, 1f, at);
        }
    }

    private void Shake(RectTransform body, Vector3 middle, float t)
    {
        float wave = Mathf.Sin(t * Shakes * 2f * Mathf.PI);
        body.position = middle + ticket.transform.TransformVector(new Vector3(wave * shakeWidth, 0f, 0f));
        body.localRotation = Quaternion.Euler(0f, 0f, wave * shakeAngle);
    }

    // 김 한 뭉치가 얼굴 옆에서 바깥으로 뿜어져 나간다. side: -1 왼쪽, 1 오른쪽
    private void Puff(RectTransform body, float side, float at)
    {
        float seconds = fumeSeconds * 0.42f;
        Image steam = UiArt.NewPicture(body, "Puff", new Vector2(side * 0.52f, 0.08f) * faceSize, Vector2.one * faceSize * 0.42f, puff);
        steam.color = new Color(1f, 1f, 1f, 0f);
        RectTransform cloud = steam.rectTransform;
        cloud.localScale = new Vector3(side * 0.4f, 0.4f, 1f);
        DOTween.Sequence().SetDelay(at).SetLink(steam.gameObject)
            .Append(cloud.DOAnchorPos(new Vector2(side * 0.86f, 0.2f) * faceSize, seconds).SetEase(Ease.OutQuad))
            .Join(cloud.DOScale(new Vector3(side * 1.2f, 1.2f, 1f), seconds).SetEase(Ease.OutQuad))
            .Join(steam.DOFade(1f, seconds * 0.2f))
            .Insert(seconds * 0.5f, steam.DOFade(0f, seconds * 0.5f));
    }
}
