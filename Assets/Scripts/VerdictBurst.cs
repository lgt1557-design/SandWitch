using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Perfect·Marvelous가 뜰 때 판정 글자 뒤에서 퍼지는 반짝임. 보여 주기만 하고 입력을 막지 않는다. (구현 중 결정 2026-12-23)
// 조각은 처음에 한 번 만들어 두고 돌려 쓴다. 앞 반짝임이 끝나기 전에 또 부르면 처음부터 다시 퍼진다.
public class VerdictBurst : MonoBehaviour
{
    [Tooltip("조각 그림. 비우면 마름모")]
    [SerializeField] private Sprite sprite;
    [SerializeField, Min(1)] private int pieces = 14;                              // TODO(임시)
    [SerializeField, Min(1f)] private float pieceSize = 18f;                       // TODO(임시)
    [Tooltip("퍼지는 거리(픽셀). 글자가 가로로 길어서 가로를 더 넓게")]
    [SerializeField] private Vector2 distance = new Vector2(260f, 110f);           // TODO(임시)
    [SerializeField, Min(0.01f)] private float seconds = 0.45f;                    // TODO(임시)

    private Image[] images;

    private void Awake()
    {
        images = new Image[pieces];
        for (int i = 0; i < pieces; i++)
        {
            var piece = new GameObject("Piece", typeof(RectTransform), typeof(Image));
            piece.transform.SetParent(transform, false);
            images[i] = piece.GetComponent<Image>();
            images[i].sprite = sprite;
            images[i].raycastTarget = false;
            images[i].rectTransform.sizeDelta = Vector2.one * pieceSize;
            images[i].enabled = false;
        }
    }

    private void OnDestroy()
    {
        foreach (Image image in images)
            Stop(image);
    }

    // power: 퍼지는 거리와 조각 크기의 배수
    public void Play(Color color, float power)
    {
        for (int i = 0; i < images.Length; i++)
        {
            Image image = images[i];
            Stop(image);

            float angle = (i + Random.Range(-0.3f, 0.3f)) / images.Length * Mathf.PI * 2f;
            Vector2 target = Vector2.Scale(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), distance) * (power * Random.Range(0.7f, 1f));

            image.enabled = true;
            image.color = Color.Lerp(color, Color.white, Random.Range(0f, 0.6f));
            RectTransform rect = image.rectTransform;
            rect.anchoredPosition = target * 0.25f;
            rect.localRotation = Quaternion.Euler(0f, 0f, 45f);
            rect.localScale = Vector3.one * power;

            rect.DOAnchorPos(target, seconds).SetEase(Ease.OutCubic);
            rect.DOScale(0f, seconds).SetEase(Ease.InQuad).OnComplete(() => image.enabled = false);
        }
    }

    private static void Stop(Image image)
    {
        if (image != null)
            image.rectTransform.DOKill();
    }
}
