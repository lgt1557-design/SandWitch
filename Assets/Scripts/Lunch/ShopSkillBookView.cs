using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 스킬 수첩을 보여 주기만 한다(시안 Docs/UI/스킬창_시안.html 2번). 왼쪽은 스킬의 목록, 오른쪽은 고른 스킬의 큰 그림과 "지금 → 다음".
// 목록은 규칙표에 있는 만큼 나온다. 자리보다 많으면 줄이 함께 낮아진다. 시간이 멈춘 동안에 보이므로 움직임은 멈춘 시간을 따르지 않게 한다.
public class ShopSkillBookView : MonoBehaviour
{
    // 종이의 왼쪽 위에서 잰 자리. 시안의 숫자 그대로다
    private static readonly Vector2 PaperSize = new Vector2(1500f, 880f);
    private static readonly Vector2 RowSize = new Vector2(560f, 100f);
    private const float RowLeft = 64f, RowsTop = 132f, RowsHeight = 680f, RowPitch = 108f;
    private const float PipSize = 26f, PipPitch = 33f;
    private const float DetailLeft = 690f, DetailWidth = 740f;

    private class Row
    {
        public Image Back;
        public Text Name;
        public Image[] Rims, Fills;
    }

    [SerializeField] private ShopSkillBook book;
    [SerializeField] private ShopDay day;
    [SerializeField] private Font font;
    [SerializeField] private UiArt art;

    [Header("모양")]
    [SerializeField] private Vector2 position = Vector2.zero;                       // TODO(임시)
    [SerializeField] private Color shadeColor = new Color(0.12f, 0.07f, 0.03f, 0.5f);
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color dimColor = new Color(0.42f, 0.32f, 0.188f);
    [SerializeField] private Color lineColor = new Color(0.5f, 0.4f, 0.247f);
    [Tooltip("고른 줄의 글자와 동그라미의 둘레")]
    [SerializeField] private Color pickedInk = new Color(1f, 0.945f, 0.81f);
    [SerializeField] private Color noPointColor = new Color(1f, 0.973f, 0.894f);
    [SerializeField] private Color pointColor = new Color(0.88f, 0.627f, 0.173f);
    [Tooltip("지금 올리면 찰 동그라미")]
    [SerializeField] private Color nextPointColor = new Color(0.96f, 0.82f, 0.53f);
    [SerializeField] private Color leftColor = new Color(1f, 0.835f, 0.4f);
    [SerializeField] private Color nextColor = new Color(0.25f, 0.478f, 0.11f);
    [SerializeField] private Color fullColor = new Color(0.66f, 0.415f, 0.03f);

    private readonly List<Row> rows = new List<Row>();
    private Image shade, bigIcon;
    private RectTransform points;
    private Text title, pointsLeft, skillName, skillText, change, keys;

    private void Awake()
    {
        shade = TempUi.CreateImage(transform, "SkillShade", Vector2.zero, new Vector2(4000f, 4000f), shadeColor);
        shade.raycastTarget = true;   // 뒤에 있는 버튼이 눌리지 않게
        Image paper = UiArt.NewPicture(shade.transform, "SkillBook", position, PaperSize, art.WidePaper);
        UiArt.Slice(paper, art.WidePaper);
        Transform root = paper.transform;

        title = Line(root, "Title", PaperSize, 80f, 46f, 400f, 58, TextAnchor.MiddleLeft, inkColor);
        TempUi.CreateImage(root, "Middle", Spot(PaperSize, 660f, 60f, 5f, 720f), new Vector2(5f, 720f), lineColor);

        var pointsSize = new Vector2(380f, 72f);
        points = TempUi.CreateRounded(root, "Points", Spot(PaperSize, 1040f, 54f, pointsSize.x, pointsSize.y), pointsSize, pointsSize.y / 2f, inkColor).rectTransform;
        UiArt.NewPicture(points, "Star", Spot(pointsSize, 16f, 6f, 60f, 60f), Vector2.one * 60f, art.Star);
        pointsLeft = Line(points, "Text", pointsSize, 84f, 7f, 272f, 38, TextAnchor.MiddleCenter, leftColor);

        bigIcon = UiArt.NewPicture(root, "Icon", Spot(PaperSize, DetailLeft + (DetailWidth - 240f) / 2f, 160f, 240f, 240f), Vector2.one * 240f, null);
        skillName = Line(root, "Name", PaperSize, DetailLeft, 424f, DetailWidth, 60, TextAnchor.MiddleCenter, inkColor);
        skillText = Line(root, "Text", PaperSize, DetailLeft, 512f, DetailWidth, 32, TextAnchor.MiddleCenter, dimColor);
        change = Line(root, "Change", PaperSize, DetailLeft, 588f, DetailWidth, 50, TextAnchor.MiddleCenter, inkColor);
        keys = Line(root, "Keys", PaperSize, DetailLeft, 712f, DetailWidth, 32, TextAnchor.MiddleCenter, inkColor);

        if (day.SkillRules != null)
            foreach (ShopSkillData skill in day.SkillRules.Skills)
                rows.Add(NewRow(root, skill, rows.Count, day.SkillRules.Skills.Count));

        book.Changed += Show;
        book.Raised += OnRaised;
        book.Refused += OnRefused;
        shade.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (book != null)
        {
            book.Changed -= Show;
            book.Raised -= OnRaised;
            book.Refused -= OnRefused;
        }
        bigIcon.rectTransform.DOKill();
        points.DOKill();
    }

    private void Show()
    {
        shade.gameObject.SetActive(book.IsOpen);
        if (!book.IsOpen)
            return;
        ShopSkillRules rules = day.SkillRules;
        title.text = GameText.Get("skill.title");
        pointsLeft.text = GameText.Get("skill.points", day.SkillPoints);
        keys.text = GameText.Get("skill.keys");
        for (int i = 0; i < rows.Count; i++)
            ShowRow(rows[i], rules.Skills[i], rules.LevelOf(rules.Skills[i], day.Progress.Skills), i == book.Selected);

        ShopSkillData picked = book.Picked;
        int level = rules.LevelOf(picked, day.Progress.Skills);
        bigIcon.sprite = picked.Icon;
        skillName.text = picked.Name;
        skillText.text = picked.Description;
        change.text = level >= picked.MaxLevel
            ? Tint(GameText.Get("skill.full", picked.ValueAt(level)), fullColor)
            : $"{picked.ValueAt(level)} {Tint("→", lineColor)} {Tint(picked.ValueAt(level + 1), nextColor)}";
    }

    private void ShowRow(Row row, ShopSkillData skill, int level, bool isPicked)
    {
        row.Back.color = isPicked ? inkColor : Color.clear;
        row.Name.text = skill.Name;
        row.Name.color = isPicked ? pickedInk : inkColor;
        for (int i = 0; i < row.Fills.Length; i++)
        {
            row.Rims[i].color = isPicked ? pickedInk : inkColor;
            row.Fills[i].color = i < level ? pointColor : isPicked && i == level && day.SkillPoints > 0 ? nextPointColor : noPointColor;
        }
    }

    private void OnRaised()
    {
        bigIcon.rectTransform.DOKill(true);
        bigIcon.rectTransform.DOPunchScale(Vector3.one * 0.18f, 0.3f, 1, 0f).SetUpdate(true);
    }

    private void OnRefused()
    {
        points.DOKill(true);
        points.DOShakeAnchorPos(0.25f, new Vector2(16f, 0f), 25, 0f).SetUpdate(true);
    }

    private Row NewRow(Transform root, ShopSkillData skill, int index, int count)
    {
        float scale = Mathf.Min(1f, RowsHeight / (count * RowPitch));
        var size = new Vector2(RowSize.x / scale, RowSize.y);   // 줄여도 너비는 그대로다
        int nameSize = Mathf.RoundToInt(Mathf.Min(48f, 36f / scale));      // 낮아진 줄에서도 이름은 되도록 크게
        Image back = TempUi.CreateRounded(root, "Row", Spot(PaperSize, RowLeft, RowsTop + index * RowPitch * scale, RowSize.x, size.y * scale), size, 18f, Color.clear);
        back.transform.localScale = Vector3.one * scale;
        TempUi.MakeButton(back, () => book.Click(index));
        UiArt.NewPicture(back.transform, "Icon", Spot(size, 14f, 14f, 72f, 72f), Vector2.one * 72f, skill.Icon);

        float pipsLeft = size.x - 14f - skill.MaxLevel * PipPitch;
        var row = new Row
        {
            Back = back,
            Name = Line(back.transform, "Name", size, 108f, (size.y - nameSize * 1.5f) / 2f, pipsLeft - 118f, nameSize, TextAnchor.MiddleLeft, inkColor),
            Rims = new Image[skill.MaxLevel],
            Fills = new Image[skill.MaxLevel]
        };
        for (int i = 0; i < skill.MaxLevel; i++)
        {
            row.Rims[i] = TempUi.CreateImage(back.transform, "Point", Spot(size, pipsLeft + i * PipPitch, 37f, PipSize, PipSize), Vector2.one * PipSize, inkColor);
            row.Rims[i].sprite = TempUi.Circle;
            row.Fills[i] = TempUi.CreateImage(row.Rims[i].transform, "Fill", Vector2.zero, Vector2.one * (PipSize - 8f), noPointColor);
            row.Fills[i].sprite = TempUi.Circle;
        }
        return row;
    }

    private static string Tint(string text, Color color) => $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{text}</color>";

    // 왼쪽 위에서 잰 자리를 가운데에서 잰 자리로 바꾼다. within: 담는 것의 크기
    private static Vector2 Spot(Vector2 within, float left, float top, float width, float height) => new Vector2(left + (width - within.x) / 2f, (within.y - height) / 2f - top);

    private Text Line(Transform parent, string lineName, Vector2 within, float left, float top, float width, int size, TextAnchor alignment, Color color)
    {
        Text text = TempUi.CreateText(parent, lineName, Spot(within, left, top, width, size * 1.5f), new Vector2(width, size * 1.5f), size, alignment, font, color);
        text.Shrink(14);   // 영어처럼 긴 글도 칸 안에
        return text;
    }
}
