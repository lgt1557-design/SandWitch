using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 산 팁 항아리가 조리대 왼쪽에 놓이고, 오늘 받은 팁만큼 동전이 차오른다. 보여 주기만 한다.
public class TipJarView : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private ShopDay day;
    [SerializeField] private ShopItem item;

    [Header("그림 (모두 같은 크기. 뒤에서부터 유리, 동전, 앞)")]
    [SerializeField] private Sprite back;
    [Tooltip("동전이 보이는 항아리 안쪽")]
    [SerializeField] private Sprite inside;
    [SerializeField] private Sprite coins;
    [SerializeField] private Sprite front;

    [Header("모양 (화면 가운데가 0)")]
    [SerializeField] private Vector2 position = new Vector2(-825f, -108f);   // TODO(임시)
    [SerializeField] private Vector2 size = new Vector2(150f, 180f);         // TODO(임시)
    [Tooltip("이만큼 팁을 받으면 가득 찬다")]
    [SerializeField, Min(1)] private int fullTips = 6000;                    // TODO(임시)
    [Tooltip("비었을 때 동전 그림을 내려 두는 거리: 항아리 키에 대한 비율")]
    [SerializeField, Range(0f, 1f)] private float emptyDrop = 0.62f;         // TODO(임시)
    [SerializeField, Min(0.01f)] private float fillSeconds = 0.35f;          // TODO(임시)

    private RectTransform jar;
    private RectTransform pile;
    private int shownTips;

    private void Awake()
    {
        jar = UiArt.NewPicture(transform, "TipJar", position, size, back).rectTransform;
        Image window = UiArt.NewPicture(jar, "Inside", Vector2.zero, size, inside);
        window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        pile = UiArt.NewPicture(window.transform, "Coins", Vector2.down * size.y * emptyDrop, size, coins).rectTransform;
        UiArt.NewPicture(jar, "Front", Vector2.zero, size, front);
        jar.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        jar.DOKill();
        pile.DOKill();
    }

    private void LateUpdate()
    {
        jar.gameObject.SetActive(day.IsInUse(item));
        if (!jar.gameObject.activeSelf || run.Ledger.Tips == shownTips)
            return;

        bool more = run.Ledger.Tips > shownTips;   // 새 날에는 비운다
        shownTips = run.Ledger.Tips;
        float full = Mathf.Clamp01((float)shownTips / fullTips);
        pile.DOKill();
        pile.DOAnchorPosY(-size.y * emptyDrop * (1f - full), fillSeconds).SetEase(Ease.OutBack);
        if (!more)
            return;
        jar.DOKill(true);
        jar.DOPunchScale(new Vector3(0.1f, -0.08f, 0f), 0.25f, 2, 0.5f);
    }
}
