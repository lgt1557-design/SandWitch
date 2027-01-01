using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 시계와 동전 바로 아래의 할 일 쪽지. 한 줄을 마우스로 누르면 그 일이 골라진다. 무엇을 적을지는 ShopTodo가 정한다. (시안 Docs/UI/첫날안내_시안.html)
// 시계의 나무 판 아래에 이어진 나무 판에 붙어 있고, 나무 판은 줄의 수에 맞춰 함께 길어진다. (Docs/UI/가게화면_새단장_시안.html 3번)
// 주인공이 쪽지에 가리는 자리(침대 쪽)에 다가오면 흐려진다. 흐려도 누를 수 있다.
public class TodoNoteView : MonoBehaviour
{
    [SerializeField] private ShopTodo todo;
    [SerializeField] private VillageTrip trip;
    [SerializeField] private Transform player;
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;

    [Header("모양 (화면 가운데가 0)")]
    [Tooltip("쪽지의 위쪽 가운데. 시계와 동전 상자의 바로 아래")]
    [SerializeField] private Vector2 topAt = new Vector2(733f, 318f);        // TODO(임시)
    [SerializeField, Min(1f)] private float width = 394f;                    // TODO(임시)
    [Tooltip("종이의 위쪽과 아래쪽 여백. 아래에는 찢긴 자리와 그늘이 있다")]
    [SerializeField] private Vector2 margin = new Vector2(24f, 58f);         // TODO(임시)
    [SerializeField] private Vector2 rowSize = new Vector2(346f, 52f);       // TODO(임시)
    [SerializeField, Min(1f)] private float boxSize = 34f;                   // TODO(임시)
    [SerializeField, Min(1)] private int fontSize = 29;                      // TODO(임시)
    [SerializeField, Min(1)] private int tipFontSize = 23;                   // TODO(임시)
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color dimColor = new Color(0.54f, 0.435f, 0.3f);
    [SerializeField] private Color boxColor = new Color(1f, 0.98f, 0.94f);
    [SerializeField] private Color pickedBoxColor = new Color(0.85f, 0.54f, 0.11f);
    [SerializeField] private Color doneBoxColor = new Color(0.42f, 0.68f, 0.3f);
    [SerializeField] private Color pickedRowColor = new Color(1f, 0.89f, 0.6f);
    [SerializeField] private Color hoverRowColor = new Color(0.24f, 0.157f, 0.078f, 0.1f);

    [Header("주인공을 가릴 때")]
    [Tooltip("주인공이 쪽지에 이만큼 가까워지면 흐려진다")]
    [SerializeField, Min(0f)] private float nearDistance = 130f;             // TODO(임시)
    [SerializeField, Range(0f, 1f)] private float nearAlpha = 0.28f;         // TODO(임시)
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.2f;           // TODO(임시)

    private const float BodyHeight = 1.6f;

    private class Row
    {
        public TodoStep Step;
        public RectTransform Root;
        public Button Button;
        public Image Box;
        public GameObject Check;
        public Text Label;
        public RectTransform Strike;
    }

    private readonly List<Row> rows = new List<Row>();
    private RectTransform board;   // 쪽지 뒤의 나무 판
    private RectTransform note;
    private CanvasGroup group;
    private Text tip;

    public RectTransform Board => board;   // 안내가 비춘다
    public bool KeepsClear { get; set; }    // 안내가 비추는 동안에는 주인공을 가려도 흐려지지 않는다
    public RectTransform RowOf(TodoStep step) => rows.Find(row => row.Step == step).Root;

    private void Awake()
    {
        board = art.NewBacking(transform, "TodoNote", topAt + Vector2.up * UiArt.BackingRim.y, new Vector2(width, 0f)).rectTransform;
        board.pivot = new Vector2(0.5f, 1f);
        Image paper = TempUi.CreateImage(board, "Paper", Vector2.down * UiArt.BackingRim.y, new Vector2(width, 0f), Color.white);
        UiArt.Slice(paper, art.TornPaper);
        note = paper.rectTransform;
        note.pivot = new Vector2(0.5f, 1f);
        PutOnTop(note);
        group = board.gameObject.AddComponent<CanvasGroup>();
        foreach (TodoStep step in ShopTodo.Steps)
            rows.Add(NewRow(step));
        tip = TempUi.CreateText(note, "Tip", Vector2.zero, rowSize, tipFontSize, TextAnchor.MiddleCenter, font, dimColor);
        PutOnTop(tip.rectTransform);
        board.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        foreach (Row row in rows)
            row.Root.DOKill();
    }

    private void LateUpdate()
    {
        float down = margin.x;
        foreach (Row row in rows)
        {
            bool listed = todo.IsListed(row.Step);
            bool isNew = listed && !row.Root.gameObject.activeSelf;
            row.Root.gameObject.SetActive(listed);
            if (!listed)
                continue;
            row.Root.anchoredPosition = new Vector2(-2f, -down - rowSize.y / 2f);   // 종이의 그늘이 오른쪽에 있어서 조금 왼쪽이 가운데다
            down += rowSize.y;
            Show(row);
            if (isNew)
                Pop(row.Root);
        }

        board.gameObject.SetActive(down > margin.x);
        if (!board.gameObject.activeSelf)
            return;
        tip.enabled = !todo.HasEverPicked;
        if (tip.enabled)
        {
            tip.text = GameText.Get("todo.tip");
            tip.rectTransform.anchoredPosition = new Vector2(-2f, -down - rowSize.y / 2f);
            down += rowSize.y;
        }
        note.sizeDelta = new Vector2(width, down + margin.y);
        board.sizeDelta = note.sizeDelta + UiArt.BackingRim * 2f;
        group.alpha = KeepsClear ? 1f : Mathf.MoveTowards(group.alpha, CoversPlayer() ? nearAlpha : 1f, Time.deltaTime / fadeSeconds);
    }

    private void Show(Row row)
    {
        bool done = todo.IsDone(row.Step), picked = todo.Picked == row.Step;
        string label = GameText.Get(ShopTodo.IdOf(row.Step));
        row.Label.text = todo.ItemOf(row.Step) is IngredientData item ? string.Format(label, GameText.Name(item.DisplayName)) : label;
        row.Label.color = done ? dimColor : inkColor;
        row.Box.color = done ? doneBoxColor : picked ? pickedBoxColor : boxColor;
        row.Check.SetActive(done || picked);
        if (done && !row.Strike.gameObject.activeSelf)
            Pop(row.Root);
        row.Strike.gameObject.SetActive(done);
        row.Strike.sizeDelta = new Vector2(Mathf.Min(row.Label.preferredWidth, row.Label.rectTransform.sizeDelta.x), 3f);
        row.Button.interactable = !done;
        ColorBlock colors = row.Button.colors;
        colors.normalColor = colors.selectedColor = picked ? pickedRowColor : Color.clear;
        colors.disabledColor = Color.clear;
        colors.highlightedColor = colors.pressedColor = picked ? pickedRowColor : hoverRowColor;
        row.Button.colors = colors;
    }

    // 머리나 발이 쪽지에 가까운가
    private bool CoversPlayer()
    {
        return IsNear(player.position) || IsNear(player.position + Vector3.up * BodyHeight);

        bool IsNear(Vector3 world)
        {
            Vector2 at = note.InverseTransformPoint((Vector2)trip.View.WorldToScreenPoint(world));
            Rect area = note.rect;
            var closest = new Vector2(Mathf.Clamp(at.x, area.xMin, area.xMax), Mathf.Clamp(at.y, area.yMin, area.yMax));
            return (at - closest).magnitude <= nearDistance;
        }
    }

    private static void Pop(RectTransform row)
    {
        row.DOKill(true);
        row.DOPunchScale(Vector3.one * 0.08f, 0.3f, 1, 0f);
    }

    private Row NewRow(TodoStep step)
    {
        Text label = TempUi.CreateButton(note, ShopTodo.IdOf(step), Vector2.zero, rowSize, fontSize, () => todo.Pick(step));
        var button = label.GetComponentInParent<Button>();
        button.image.color = Color.white;   // 색은 버튼의 상태가 정한다
        var root = (RectTransform)button.transform;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.clear;   // 처음 나올 때 하얗게 번쩍이지 않게
        button.colors = colors;
        PutOnTop(root);

        float left = -rowSize.x / 2f + 8f, textLeft = left + boxSize + 12f, textWidth = rowSize.x / 2f - textLeft;
        label.font = font;
        label.alignment = TextAnchor.MiddleLeft;
        label.rectTransform.anchoredPosition = new Vector2(textLeft + textWidth / 2f, 0f);
        label.rectTransform.sizeDelta = new Vector2(textWidth, rowSize.y);

        Image edge = TempUi.CreateImage(root, "Box", new Vector2(left + boxSize / 2f, 0f), Vector2.one * boxSize, inkColor);
        Image box = TempUi.CreateImage(edge.transform, "Fill", Vector2.zero, Vector2.one * (boxSize - 8f), boxColor);
        // 체크 표시는 글꼴에 없을 수 있어서 막대 두 개로 그린다
        var check = new GameObject("Check", typeof(RectTransform));
        check.transform.SetParent(box.transform, false);
        Bar(new Vector2(-5.5f, -2.5f), 11f, -45f);
        Bar(new Vector2(3f, 0.5f), 19f, 50f);

        Image strike = TempUi.CreateImage(root, "Strike", new Vector2(textLeft, 0f), new Vector2(textWidth, 3f), dimColor);
        strike.rectTransform.pivot = new Vector2(0f, 0.5f);
        strike.gameObject.SetActive(false);
        root.gameObject.SetActive(false);
        return new Row { Step = step, Root = root, Button = button, Box = box, Check = check, Label = label, Strike = strike.rectTransform };

        void Bar(Vector2 at, float length, float turn) =>
            TempUi.CreateImage(check.transform, "Bar", at, new Vector2(length, 5f), boxColor).rectTransform.localRotation = Quaternion.Euler(0f, 0f, turn);
    }

    // 쪽지의 위쪽 끝에서부터 잰다
    private static void PutOnTop(RectTransform rect) => rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
}
