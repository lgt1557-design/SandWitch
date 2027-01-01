using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 열기 문패 아래에 이어 단 나무 판의 작은 종이: 재료가 준비된 메뉴가 몇 개이고 그래서 팁이 얼마나 느는가. 보여 주기만 한다. (Docs/제출전_작업.md 4장)
// 문패(ShopDoorButton)와 같은 물체에 붙어서 마을에 나가면 함께 사라진다. 재료 판이 나오면 숨고, 같은 글은 그 판의 종이에 적힌다.
public class MenuTipView : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private StockDeskView stockPanel;
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;

    [Header("모양 (화면 가운데가 0)")]
    [SerializeField] private Vector2 cardAt = new Vector2(-808f, 379f);    // TODO(임시)
    [SerializeField] private Vector2 cardSize = new Vector2(236f, 56f);    // TODO(임시)
    [SerializeField, Min(1)] private int letterSize = 22;                  // TODO(임시)
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);

    private RectTransform card;
    private Text label;
    private int shown = -1;

    public static string TextOf(LunchRun run) => GameText.Get("shop.menu_tip", run.ReadyMenus, Mathf.RoundToInt(run.MenuTip * 100f));

    private void Awake()
    {
        card = art.NewBackedCard(transform, "MenuTip", cardAt, cardSize, out _).rectTransform;
        label = TempUi.CreateText(card, "Label", new Vector2(-3f, 3f), cardSize - new Vector2(26f, 24f), letterSize, TextAnchor.MiddleCenter, font, inkColor);
        label.Shrink(14);   // 칸의 높이가 한 줄뿐이라, 글이 길면 두 줄로 꺾이지 않고 작아진다
    }

    private void OnDestroy() => card.DOKill();

    private void LateUpdate()
    {
        card.gameObject.SetActive((run.IsPreparing || run.IsOpen) && stockPanel.Reach <= 0f);
        label.text = TextOf(run);
        if (run.ReadyMenus == shown)
            return;
        if (shown >= 0 && card.gameObject.activeSelf)   // 재료가 떨어져 메뉴가 줄어든 것도 눈에 띄게
        {
            card.DOKill(true);
            card.DOPunchScale(Vector3.one * 0.12f, 0.3f, 6, 0.5f);
        }
        shown = run.ReadyMenus;
    }
}
