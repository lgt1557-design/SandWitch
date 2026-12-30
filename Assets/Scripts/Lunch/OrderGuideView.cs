using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 새로 들어오는 주문의 방법을 문을 열기 전에 알려 준다. 화면을 어둡게 하고, 왼손 12칸에서 키가 눌리는 모습을 되풀이해 보여 준다. 보여 주기만 한다.
// 무엇을 언제 알려 줄지는 ShopDay가 정한다. 모양은 예전의 라운드 안내(PlaytestGuideView)를 따른다.
public class OrderGuideView : MonoBehaviour
{
    private static readonly string[] Rows = { "QWER", "ASDF", "ZXCV" };

    [SerializeField] private ShopDay day;
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;

    [Header("모양 (화면 가운데가 0)")]
    [SerializeField] private Color shadeColor = new Color(0.063f, 0.039f, 0.016f, 0.9f);
    [SerializeField] private Color titleColor = new Color(1f, 0.878f, 0.541f);
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color detailColor = new Color(0.945f, 0.894f, 0.784f);
    [SerializeField] private Color keyColor = new Color(0.957f, 0.902f, 0.769f);
    [SerializeField] private Color doneColor = new Color(0.94f, 0.75f, 0.42f);
    [SerializeField] private Color pressColor = new Color(1f, 0.85f, 0.3f);
    [SerializeField] private Color keyInkColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField, Min(1f)] private float keySize = 88f;                     // TODO(임시)
    [SerializeField, Min(0f)] private float keyGap = 12f;                      // TODO(임시)
    [Tooltip("아래 줄로 갈수록 오른쪽으로 밀리는 거리. 진짜 키보드처럼")]
    [SerializeField, Min(0f)] private float rowShift = 24f;                    // TODO(임시)
    [SerializeField, Range(0.5f, 1f)] private float pressScale = 0.88f;        // TODO(임시)

    [Header("시범의 빠르기(초)")]
    [SerializeField, Min(0.05f)] private float stepSeconds = 0.38f;            // TODO(임시)
    [SerializeField, Min(0f)] private float restSeconds = 0.9f;                // TODO(임시)

    private readonly Dictionary<char, Image> keys = new Dictionary<char, Image>();
    private Image shade;
    private Image shift;
    private Text head;
    private Text title;
    private Text text;
    private Text detail;
    private Text hint;
    private OrderUnlock shown;
    private float shownAt;

    private void Awake()
    {
        shade = TempUi.CreateImage(transform, "OrderGuideShade", Vector2.zero, new Vector2(4000f, 4000f), shadeColor);
        head = NewText("New", 400f, 40, detailColor);
        title = NewText("Title", 310f, 80, titleColor);
        text = NewText("Text", -165f, 46, textColor);
        detail = NewText("Detail", -235f, 34, detailColor);
        hint = NewText("Hint", -400f, 38, textColor);

        float step = keySize + keyGap;
        for (int row = 0; row < Rows.Length; row++)
            for (int column = 0; column < Rows[row].Length; column++)
                keys[Rows[row][column]] = NewKey(Rows[row][column].ToString(), new Vector2((column - 1.5f) * step + (row - 1) * rowShift, 65f + (1 - row) * step), keySize);
        shift = NewKey("Shift", new Vector2(-3.3f * step, 65f - step), keySize * 1.7f);
        shade.gameObject.SetActive(false);
        GameText.Changed += Write;
    }

    private void OnDestroy() => GameText.Changed -= Write;

    private void LateUpdate()
    {
        if (day.Guiding != shown)
        {
            shown = day.Guiding;
            shownAt = Time.time;
            shade.gameObject.SetActive(shown != null);
            Write();
        }
        if (shown == null)
            return;
        hint.text = day.CanGoOn ? GameText.Get(day.GuidesLeft > 1 ? "shop.order.next" : "shop.order.go") : "";
        PlayDemo();
    }

    // 안내가 바뀌거나 설정에서 언어를 바꿨을 때
    private void Write()
    {
        if (shown == null)
            return;
        head.text = GameText.Get("shop.order.new");
        title.text = GameText.Get($"shop.order.{shown.Id}.title");
        text.text = GameText.Get($"shop.order.{shown.Id}.text");
        detail.text = GameText.Get($"shop.order.{shown.Id}.detail");
        shift.gameObject.SetActive(shown.Stage == OrderShape.ThickStage);
    }

    // 키를 차례대로 누르고, 누른 키는 색이 남는다. 다 누르면 잠깐 쉬고 처음부터.
    private void PlayDemo()
    {
        float time = Mathf.Repeat(Time.time - shownAt, shown.Demo.Length * stepSeconds + restSeconds);
        int now = Mathf.FloorToInt(time / stepSeconds);
        bool down = time - now * stepSeconds < stepSeconds * 0.6f;
        foreach (KeyValuePair<char, Image> key in keys)
        {
            int first = shown.Demo.IndexOf(key.Key);
            Paint(key.Value, now < shown.Demo.Length && down && shown.Demo[now] == key.Key, first >= 0 && first <= now);
        }
        Paint(shift, now < shown.Demo.Length, false);
    }

    private void Paint(Image key, bool pressed, bool done)
    {
        key.color = pressed ? pressColor : done ? doneColor : keyColor;
        key.transform.localScale = Vector3.one * (pressed ? pressScale : 1f);
    }

    private Image NewKey(string label, Vector2 at, float width)
    {
        Image key = TempUi.CreateImage(shade.transform, $"Key_{label}", at, new Vector2(width, keySize), keyColor);
        UiArt.Slice(key, art.Key);
        Text name = TempUi.CreateText(key.transform, "Name", Vector2.zero, new Vector2(width, keySize), 40, TextAnchor.MiddleCenter);
        name.font = font;
        name.color = keyInkColor;
        name.text = label;
        return key;
    }

    private Text NewText(string textName, float y, int size, Color color)
    {
        Text made = TempUi.CreateText(shade.transform, textName, new Vector2(0f, y), new Vector2(1600f, 100f), size, TextAnchor.MiddleCenter);
        made.font = font;
        made.color = color;
        return made;
    }
}
