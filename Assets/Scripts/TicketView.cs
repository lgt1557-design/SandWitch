using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 주문서 (기획서 4.2, 시안 D: Docs/UI/주문서/주문서_시안.html). 밧줄에 나무 집게로 매단 양피지.
// 줄마다 "재료 이름 · 그 재료의 키 · 개수만큼 아이콘". 넣은 것은 원래 색, 아직은 흐린 회색,
// 잘못 넣은 것은 빨간 테두리로 그 종류의 마지막 줄 끝에 붙는다. 다 넣은 줄은 흐려진다.
// 보여 주기만 한다. 주문·진행은 MakingController(지금 자리)에서, 키는 조리대(PrepTable)에서, 아이콘은 BinFoodLook에서 읽는다.
// 주문 난이도 단계(기획서 4.3)마다 모양이 다르다 (시안: Docs/UI/주문서/주문서_단계별.html):
//   0·4단계 종류별 줄 · 1단계 순서 번호와 지금 줄 강조 · 2단계 한 줄 아이콘 띠 · 3단계 더해진 재료에 +Extra. 4단계 제목은 Special.
public class TicketView : MonoBehaviour
{
    [SerializeField] private MakingController controller;
    [SerializeField] private BinFoodLook look;
    [SerializeField] private TMP_FontAsset font;

    [Header("모양 (시안 D)")]
    [SerializeField] private Color paperColor = new Color(0.957f, 0.902f, 0.769f);
    [SerializeField] private Color inkColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField] private Color softInkColor = new Color(0.54f, 0.416f, 0.235f);
    [SerializeField] private Color ropeColor = new Color(0.50f, 0.37f, 0.20f);
    [SerializeField] private Color clipColor = new Color(0.64f, 0.47f, 0.25f);
    [SerializeField] private Color wrongColor = new Color(0.84f, 0.16f, 0.10f);
    [Tooltip("아직 안 넣은 아이콘: 회색으로 바꾸고 흐리게")]
    [SerializeField] private Color todoTint = new Color(0.55f, 0.55f, 0.55f, 0.45f);
    [SerializeField, Range(0f, 1f)] private float doneLineAlpha = 0.5f;
    [Header("주문 난이도 단계 (Docs/UI/주문서/주문서_단계별.html)")]
    [Tooltip("1·2단계: 지금 넣을 줄·칸의 바탕과 테두리")]
    [SerializeField] private Color nowColor = new Color(1f, 0.965f, 0.847f);
    [SerializeField] private Color nowEdgeColor = new Color(0.886f, 0.659f, 0.227f);
    [Tooltip("1·2단계: 아직 차례가 아닌 줄·칸의 흐림")]
    [SerializeField, Range(0f, 1f)] private float laterAlpha = 0.4f;
    [Tooltip("3단계: 레시피에 더해진 재료의 이름과 +Extra 색")]
    [SerializeField] private Color extraColor = new Color(0.25f, 0.48f, 0.11f);
    [Tooltip("2단계: 아이콘 띠 한 줄에 놓는 칸 수. 넘으면 다음 줄")]
    [SerializeField, Min(1)] private int stripPerRow = 10;
    [SerializeField] private float paperWidth = 460f;
    [SerializeField] private float topMargin = 12f;   // 화면 위에서 밧줄까지
    [SerializeField] private float iconSize = 56f;
    [SerializeField] private float nameWidth = 150f;
    [SerializeField] private float titleSize = 38f;
    [SerializeField] private float nameSize = 29f;

    private RectTransform paper;
    private RectTransform body;      // 제목 아래 줄들
    private TMP_Text titleText;
    private TMP_Text numberText;
    private GameObject rope;
    private Sprite tornSprite;
    private WorkSession shownSession;
    private int shownEntries = -1;

    private void Awake()
    {
        var root = (RectTransform)transform;
        root.anchorMin = new Vector2(0f, 1f);
        root.anchorMax = new Vector2(1f, 1f);
        root.pivot = new Vector2(0.5f, 1f);
        root.anchoredPosition = Vector2.zero;
        root.sizeDelta = new Vector2(0f, 0f);

        tornSprite = MakeTornPaper();
        rope = NewImage("Rope", transform, ropeColor).gameObject;
        var ropeRect = (RectTransform)rope.transform;
        ropeRect.anchorMin = new Vector2(0f, 1f);
        ropeRect.anchorMax = new Vector2(1f, 1f);
        ropeRect.pivot = new Vector2(0.5f, 0.5f);
        ropeRect.sizeDelta = new Vector2(0f, 7f);
        ropeRect.anchoredPosition = new Vector2(0f, -topMargin);

        Image paperImage = NewImage("Paper", transform, paperColor);
        paperImage.sprite = tornSprite;
        paperImage.type = Image.Type.Sliced;
        paper = (RectTransform)paperImage.transform;
        paper.anchorMin = paper.anchorMax = new Vector2(0.5f, 1f);
        paper.pivot = new Vector2(0.5f, 1f);
        paper.anchoredPosition = new Vector2(0f, -topMargin - 4f);
        paper.localRotation = Quaternion.Euler(0f, 0f, 1f);
        var layout = paper.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(20, 20, 26, 26);
        layout.spacing = 4f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        var fit = paper.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;   // 긴 줄(스페셜 등)이 있으면 종이가 넓어진다
        paper.sizeDelta = new Vector2(paperWidth, 0f);

        // 제목 줄: 메뉴 이름 ··· #주문 번호, 아래 점선 대신 가는 줄
        RectTransform title = NewRow("Title", paper, 0f);
        title.gameObject.AddComponent<LayoutElement>().minWidth = paperWidth - layout.padding.horizontal;   // 종이 최소 폭
        titleText = NewText("Name", title, titleSize, inkColor, TextAlignmentOptions.Left);
        titleText.GetComponent<LayoutElement>().flexibleWidth = 1f;
        numberText = NewText("Number", title, nameSize * 0.8f, softInkColor, TextAlignmentOptions.BottomRight);
        Image rule = NewImage("Rule", paper, softInkColor);
        rule.gameObject.AddComponent<LayoutElement>().preferredHeight = 2f;

        body = (RectTransform)new GameObject("Lines", typeof(RectTransform)).transform;
        body.SetParent(paper, false);
        var bodyLayout = body.gameObject.AddComponent<VerticalLayoutGroup>();
        bodyLayout.spacing = 2f;
        bodyLayout.childControlWidth = true;
        bodyLayout.childControlHeight = true;
        bodyLayout.childForceExpandHeight = false;

        Image clip = NewImage("Clip", transform, clipColor);
        var clipRect = (RectTransform)clip.transform;
        clipRect.anchorMin = clipRect.anchorMax = new Vector2(0.5f, 1f);
        clipRect.pivot = new Vector2(0.5f, 1f);
        clipRect.sizeDelta = new Vector2(18f, 40f);
        clipRect.anchoredPosition = new Vector2(0f, -topMargin + 10f);

        paper.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (tornSprite != null)
        {
            Destroy(tornSprite.texture);
            Destroy(tornSprite);
        }
    }

    // 주문이 바뀌거나 키를 누르거나 지웠을 때만 다시 그린다.
    private void LateUpdate()
    {
        MakingStation station = controller.IsInZone ? controller.CurrentStation : null;
        WorkSession session = station?.Session;
        int entries = session?.Entries.Count ?? -1;
        if (session == shownSession && entries == shownEntries)
            return;
        shownSession = session;
        shownEntries = entries;

        paper.gameObject.SetActive(session != null);
        if (session != null)
            Rebuild(station, session);
    }

    private enum LineState { Free, Done, Now, Later }

    private void Rebuild(MakingStation station, WorkSession session)
    {
        for (int i = body.childCount - 1; i >= 0; i--)
            Destroy(body.GetChild(i).gameObject);

        Sandwich sandwich = station.Current;
        OrderShape shape = sandwich?.Order.Shape;
        titleText.text = sandwich != null ? Spaced(sandwich.MenuName) : session.Order.Title;
        numberText.text = sandwich != null ? $"#{sandwich.Order.Number}" : "";

        if (session.Order.InOrder && shape != null && shape.Stage == 2)
            BuildStrip(station, session);
        else if (session.Order.InOrder)
            BuildSteps(station, session);
        else
            BuildGroups(station, session, shape);
        LayoutRebuilder.ForceRebuildLayoutImmediate(paper);
    }

    // 0·3·4단계 (순서 자유): 종류별 머리글 아래 줄들. 잘못 넣은 것은 그 종류 마지막 줄 끝에. 3단계에서 더해진 재료는 +Extra.
    private void BuildGroups(MakingStation station, WorkSession session, OrderShape shape)
    {
        WorkOrder order = session.Order;
        foreach (string group in order.Groups)
        {
            RectTransform last = null;
            for (int i = 0; i < order.Lines.Count; i++)
            {
                WorkOrderLine line = order.Lines[i];
                if (line.Group != group)
                    continue;
                if (last == null)
                    NewGroupHead(group);
                bool extra = shape != null && line.Item is IngredientData item && shape.IsExtra(item);
                last = BuildLine(station, line, session.FilledAt(i), LineState.Free, 0, extra);
            }

            List<WorkEntry> wrongs = session.ExtrasIn(group);
            if (wrongs.Count == 0)
                continue;
            if (last == null)   // 주문에 없는 종류를 넣었다: 종류 이름만 있는 줄에 붙인다
            {
                NewGroupHead(group);
                last = NewRow("Line", body, iconSize);
            }
            foreach (WorkEntry wrong in wrongs)
                NewIcon(last, wrong.Item as IngredientData, wrong: true);
        }
    }

    // 1단계 (순서가 생김): 줄마다 순서 번호. 지금 넣을 줄만 밝게, 끝난 줄과 아직 차례가 아닌 줄은 흐리게.
    // 순서를 틀린 재료는 그 재료의 줄 끝에(없으면 맨 끝 줄에) 빨간 테두리로 붙는다.
    private void BuildSteps(MakingStation station, WorkSession session)
    {
        WorkOrder order = session.Order;
        var rows = new List<RectTransform>();
        int now = -1;
        for (int i = 0; i < order.Lines.Count; i++)
        {
            int filled = session.FilledAt(i);
            bool done = filled >= order.Lines[i].Required;
            if (!done && now < 0)
                now = i;
            LineState state = done ? LineState.Done : i == now ? LineState.Now : LineState.Later;
            rows.Add(BuildLine(station, order.Lines[i], filled, state, i + 1, false));
        }
        if (rows.Count == 0)
            rows.Add(NewRow("Line", body, iconSize));

        for (int i = 0; i < session.Entries.Count; i++)
        {
            if (!session.IsWrong(i))
                continue;
            WorkEntry wrong = session.Entries[i];
            int at = rows.Count - 1;
            for (int line = 0; line < order.Lines.Count; line++)
                if (order.Lines[line].Item == wrong.Item)
                {
                    at = line;
                    break;
                }
            NewIcon(rows[at], wrong.Item as IngredientData, wrong: true);
        }
    }

    // 2단계 (순서가 뒤섞임): 종류별 줄 대신 한 줄로 늘어선 아이콘 띠, 아이콘마다 아래에 키.
    // 넣은 것을 누른 순서대로(틀린 것은 빨간 칸) 놓고, 이어서 아직 넣을 것을 놓는다. 다음에 넣을 칸만 밝다.
    private void BuildStrip(MakingStation station, WorkSession session)
    {
        RectTransform row = null;
        int cells = 0;
        RectTransform NextRow()
        {
            if (row == null || cells % stripPerRow == 0)
                row = NewRow("Strip", body, iconSize * 1.6f);
            cells++;
            return row;
        }

        for (int i = 0; i < session.Entries.Count; i++)
            NewCell(NextRow(), station, session.Entries[i].Item as IngredientData, session.IsWrong(i) ? LineState.Free : LineState.Done, session.IsWrong(i));

        var sequence = new List<ScriptableObject>();
        foreach (WorkOrderLine line in session.Order.Lines)
            for (int n = 0; n < line.Required; n++)
                sequence.Add(line.Item);
        for (int i = session.MatchedCount; i < sequence.Count; i++)
            NewCell(NextRow(), station, sequence[i] as IngredientData, i == session.MatchedCount ? LineState.Now : LineState.Later, false);
    }

    private void NewCell(RectTransform row, MakingStation station, IngredientData ingredient, LineState state, bool wrong)
    {
        Image cell = NewImage("Cell", row, wrong ? WithAlpha(wrongColor, 0.25f) : state == LineState.Now ? nowColor : Color.clear);
        if (wrong || state == LineState.Now)
            AddOutline(cell, wrong ? wrongColor : nowEdgeColor);
        var layout = cell.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(3, 3, 3, 3);
        layout.spacing = 2f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;

        float alpha = state == LineState.Done ? doneLineAlpha : 1f;
        NewIcon((RectTransform)cell.transform, ingredient, wrong: false, todo: state == LineState.Later, alpha: alpha);
        NewKeyBadge(cell.transform, KeyOf(station, ingredient), state == LineState.Later ? laterAlpha : alpha, 0.6f);
    }

    // 한 줄: [순서 번호] 이름 · [키] · 아이콘 × 필요 개수 [+Extra]
    private RectTransform BuildLine(MakingStation station, WorkOrderLine line, int filled, LineState state, int step, bool extra)
    {
        RectTransform row = NewRow("Line", body, iconSize);
        if (state == LineState.Now)
        {
            Image glow = row.gameObject.AddComponent<Image>();
            glow.color = nowColor;
            glow.raycastTarget = false;
            AddOutline(glow, nowEdgeColor);
        }
        bool done = filled >= line.Required;
        float alpha = state == LineState.Later ? laterAlpha : done ? doneLineAlpha : 1f;

        if (step > 0)
        {
            TMP_Text number = NewText("Step", row, nameSize * 0.75f, WithAlpha(state == LineState.Now ? nowEdgeColor : softInkColor, alpha), TextAlignmentOptions.Center);
            number.text = step.ToString();
            number.GetComponent<LayoutElement>().preferredWidth = iconSize * 0.5f;
        }

        TMP_Text name = NewText("Name", row, nameSize, WithAlpha(extra ? extraColor : inkColor, alpha), TextAlignmentOptions.Left);
        name.text = line.Label;
        name.GetComponent<LayoutElement>().preferredWidth = nameWidth;

        var ingredient = line.Item as IngredientData;
        NewKeyBadge(row, KeyOf(station, ingredient), alpha, 0.75f);

        for (int i = 0; i < line.Required; i++)
            NewIcon(row, ingredient, wrong: false, todo: i >= filled, alpha: done ? alpha : 1f);

        if (extra)
        {
            Image tag = NewImage("Extra", row, extraColor);
            var tagLayout = tag.gameObject.AddComponent<LayoutElement>();
            tagLayout.preferredWidth = iconSize * 1.2f;
            tagLayout.preferredHeight = iconSize * 0.5f;
            TMP_Text label = NewText("Label", tag.transform, nameSize * 0.55f, paperColor, TextAlignmentOptions.Center);
            label.text = "+Extra";
            Stretch((RectTransform)label.transform);
        }
        return row;
    }

    private void NewGroupHead(string group) =>
        NewText("Group", body, nameSize * 0.6f, softInkColor, TextAlignmentOptions.Left).text = group;

    private void NewKeyBadge(Transform parent, string key, float alpha, float scale)
    {
        Image badge = NewImage("Key", parent, WithAlpha(inkColor, alpha));
        var badgeLayout = badge.gameObject.AddComponent<LayoutElement>();
        badgeLayout.preferredWidth = badgeLayout.preferredHeight = iconSize * scale;
        TMP_Text keyText = NewText("Label", badge.transform, nameSize * scale * 1.1f, paperColor, TextAlignmentOptions.Center);
        keyText.text = key;
        Stretch((RectTransform)keyText.transform);
    }

    private static string KeyOf(MakingStation station, IngredientData ingredient) =>
        ingredient != null && station.Zone.TryGetBinOf(ingredient, out IngredientBin bin) ? TypingKeyLayout.Label(bin.Key) : "?";

    private static void AddOutline(Graphic graphic, Color color)
    {
        var outline = graphic.gameObject.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(2f, -2f);
    }

    private void NewIcon(RectTransform row, IngredientData ingredient, bool wrong, bool todo = false, float alpha = 1f)
    {
        Image frame = NewImage("Icon", row, wrong ? WithAlpha(wrongColor, 0.25f) : Color.clear);
        var element = frame.gameObject.AddComponent<LayoutElement>();
        element.preferredWidth = element.preferredHeight = iconSize;
        if (wrong)
            AddOutline(frame, wrongColor);

        Image icon = NewImage("Picture", frame.transform, todo ? todoTint : WithAlpha(Color.white, alpha));
        icon.sprite = ingredient != null && look != null ? look.IconOf(ingredient) : null;
        icon.preserveAspect = true;
        if (icon.sprite == null)
            icon.color = todo ? todoTint : WithAlpha(softInkColor, alpha);   // 아이콘이 없는 재료는 색 네모
        Stretch((RectTransform)icon.transform);
    }

    private RectTransform NewRow(string rowName, Transform parent, float height)
    {
        var go = new GameObject(rowName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var layout = go.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 4f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        if (height > 0f)
            go.AddComponent<LayoutElement>().minHeight = height;
        return (RectTransform)go.transform;
    }

    private TMP_Text NewText(string textName, Transform parent, float size, Color color, TextAlignmentOptions alignment)
    {
        var go = new GameObject(textName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<TextMeshProUGUI>();
        if (font != null)
            text.font = font;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        go.AddComponent<LayoutElement>();
        return text;
    }

    private static Image NewImage(string imageName, Transform parent, Color color)
    {
        var go = new GameObject(imageName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, color.a * alpha);

    // "HamSandwich" → "Ham Sandwich". TODO(임시): 레시피 이름을 데이터에서 띄어 쓰면 지운다.
    private static string Spaced(string name)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < name.Length; i++)
        {
            if (i > 0 && char.IsUpper(name[i]) && !char.IsUpper(name[i - 1]))
                sb.Append(' ');
            sb.Append(name[i]);
        }
        return sb.ToString();
    }

    // 아래 끝이 톱니처럼 찢긴 흰 종이. 색은 Image가 입힌다. 위·양옆은 9칸 나누기로 늘어난다.
    private static Sprite MakeTornPaper()
    {
        // 종이 그림 크기와 톱니 모양 (고정값: 모양만 정하고 크기는 Image가 늘린다)
        const int w = 64, h = 64, tooth = 8, depth = 6;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int edge = Mathf.Abs((x % tooth) - tooth / 2) * depth * 2 / tooth;   // 0..depth 톱니
                pixels[y * w + x] = y >= edge ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            }
        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(0, depth + 2, 0, 0));
    }
}
