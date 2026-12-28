using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 화면 아래 키 격자(12·11·10칸)를 그린다. 보여 주기만 하고 게임 정보는 갖지 않는다.
// 칸에 무엇을 쓸지, 열렸는지는 격자를 쓰는 쪽(제조, 손질, 전투)이 SetCell로 알려 준다.
// TODO(임시): 회색 임시 격자. 디자인은 2주차에 HTML 시안으로 골라서 입힌다. (구현 중 결정 2026-12-14)
[RequireComponent(typeof(RectTransform))]
public class KeyGridView : MonoBehaviour, IKeyGrid
{
    [Header("크기")]
    [SerializeField] private float cellSize = 80f;
    [SerializeField] private float spacing = 6f;
    [Tooltip("줄마다 오른쪽으로 밀리는 정도(키 1칸 기준). 실제 키보드처럼 0 / 0.25 / 0.75")]
    [SerializeField] private float[] rowOffsets = { 0f, 0.25f, 0.75f };

    [Header("색")]
    [SerializeField] private Color closedColor = new Color(0.15f, 0.15f, 0.15f, 0.6f);
    [SerializeField] private Color openColor = new Color(0.55f, 0.55f, 0.55f, 1f);
    [SerializeField] private Color acceptedFlashColor = Color.white;
    [SerializeField] private Color rejectedFlashColor = new Color(0.9f, 0.25f, 0.25f, 1f);
    [SerializeField] private Color blockedFlashColor = new Color(0.35f, 0.75f, 1f);
    [SerializeField] private float flashSeconds = 0.15f;

    [Header("소리")]
    [Tooltip("구역 전용 스킨(손질대: 칼, 포장대: 종이). 있으면 고른 조리대 스킨 대신 이 소리와 위의 칸 색을 쓴다. 비우면 고른 스킨을 따른다 (기획서 4.16)")]
    [SerializeField] private CounterSkin zoneSkin;

    private class Cell
    {
        public Image Background;
        public Text LabelText;
        public Image DimFill;      // 아래에서 차오르는 채움. 필요한 칸만 만든다 (밤 전투의 체력·기력 칸)
        public Image BrightFill;
        public bool Open;
    }

    private readonly Dictionary<Key, Cell> cells = new Dictionary<Key, Cell>();
    private readonly List<Key> shownKeys = new List<Key>();   // 그리는 칸. 비면 키보드 전체
    private CounterSkins skins;   // 열린 칸 색과 키 소리 (기획서 4.16). 씬에 없으면 소리 없이 위의 색

    private void Awake()
    {
        skins = CounterSkins.Active;
        if (cells.Count == 0)
            Build();
        if (skins != null)
            skins.Changed += RecolorOpenCells;
    }

    private void OnDestroy()
    {
        if (skins != null)
            skins.Changed -= RecolorOpenCells;
    }

    private Color OpenColor => zoneSkin == null && skins != null && skins.Current != null ? skins.Current.CellColor : openColor;

    // 이 칸만 그린다. 위치는 키보드 배치 그대로이고 가운데로 모은다. 비우면 키보드 전체.
    // 손질처럼 일부 칸만 쓰는 화면이 부른다 (기획서 4.5). 칸 목록의 주인은 부르는 쪽이다.
    public void ShowOnly(IEnumerable<Key> keys)
    {
        var next = new List<Key>(keys);
        if (cells.Count > 0 && next.Count == shownKeys.Count && next.TrueForAll(shownKeys.Contains))
            return;

        shownKeys.Clear();
        shownKeys.AddRange(next);
        foreach (Cell cell in cells.Values)
        {
            cell.Background.DOKill();
            Destroy(cell.Background.gameObject);
        }
        cells.Clear();
        Build();
    }

    public void Show(bool on) => gameObject.SetActive(on);

    // 칸에 표시할 이름(재료, 행동)과 열림 여부를 정한다.
    public void SetCell(Key key, string label, bool open, string amount = "")
    {
        if (!cells.TryGetValue(key, out Cell cell))
            return;

        cell.Open = open;
        cell.LabelText.text = amount.Length > 0 ? $"{label}\n{amount}" : label;
        cell.Background.DOKill();
        cell.Background.color = open ? OpenColor : closedColor;
    }

    // 글자만 바꾼다. 반짝임을 끊지 않아서 매 프레임 불러도 된다.
    public void SetLabel(Key key, string label)
    {
        if (cells.TryGetValue(key, out Cell cell))
            cell.LabelText.text = label;
    }

    // 칸을 아래에서 위로 채운다 (0~1). bright까지 밝게, 그 위로 total까지 흐리게.
    // 예: 기력 칸 = 남는 기력은 밝게, 조합 중인 명령이 예약한 기력은 흐리게.
    public void SetFill(Key key, float bright, float total, Color color)
    {
        if (!cells.TryGetValue(key, out Cell cell))
            return;

        if (cell.DimFill == null)
        {
            cell.DimFill = CreateFill(cell, "DimFill", 0);
            cell.BrightFill = CreateFill(cell, "BrightFill", 1);
        }

        color.a = 0.3f;
        cell.DimFill.color = color;
        color.a = 0.6f;
        cell.BrightFill.color = color;
        cell.DimFill.rectTransform.anchorMax = new Vector2(1f, Mathf.Clamp01(total));
        cell.BrightFill.rectTransform.anchorMax = new Vector2(1f, Mathf.Clamp01(bright));
    }

    // 눌렀을 때 반짝임. 맞는 키는 흰색, 틀린 키(주문에 없거나 더 넣음, 재료 부족, 닫힌 칸)는 빨간색.
    // 연출은 입력을 막지 않는다. 다음 키를 누르면 바로 새 반짝임으로 바뀐다.
    public void FlashBlocked(Key key)
    {
        if (!cells.TryGetValue(key, out Cell cell))
            return;
        FlashColor(cell, blockedFlashColor);
        if (cell.Open && TypingMeter.Active != null)
            TypingMeter.Active.Record(false);
    }

    public void Flash(Key key, bool right)
    {
        if (!cells.TryGetValue(key, out Cell cell))
            return;

        FlashColor(cell, right ? acceptedFlashColor : rejectedFlashColor);
        if (!cell.Open)   // 열리지 않은 칸은 조용하고 타수에도 세지 않는다
            return;
        if (skins != null)
            skins.PlayPress(right, zoneSkin);
        if (TypingMeter.Active != null)
            TypingMeter.Active.Record(right);
    }

    // 누른 키가 아니라 알림용 빨간 반짝임(예: 기력 부족일 때 기력 칸). 소리도 없고 타수에도 세지 않는다.
    public void Hint(Key key)
    {
        if (cells.TryGetValue(key, out Cell cell))
            FlashColor(cell, rejectedFlashColor);
    }

    // 칸을 color로 반짝인 뒤 원래 색(열림/닫힘)으로 돌아간다.
    private void FlashColor(Cell cell, Color color)
    {
        cell.Background.DOKill();
        cell.Background.color = color;
        cell.Background.DOColor(cell.Open ? OpenColor : closedColor, flashSeconds);
    }

    public void Confirm()
    {
        if (skins != null)
            skins.PlayConfirm(zoneSkin);
    }

    public void Undo()
    {
        if (skins != null)
            skins.PlayUndo(zoneSkin);
    }

    private void RecolorOpenCells()
    {
        foreach (Cell cell in cells.Values)
        {
            if (!cell.Open)
                continue;
            cell.Background.DOKill();
            cell.Background.color = OpenColor;
        }
    }

    private void Build()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        float step = cellSize + spacing;

        // 그릴 칸의 키보드 위 자리(칸 단위). 가운데로 모으려고 범위를 같이 잰다.
        var slots = new List<(Key key, Vector2 slot)>();
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 max = new Vector2(float.MinValue, float.MinValue);
        for (int row = 0; row < TypingKeyLayout.Rows.Length; row++)
        {
            Key[] keys = TypingKeyLayout.Rows[row];
            float offset = row < rowOffsets.Length ? rowOffsets[row] : 0f;

            for (int col = 0; col < keys.Length; col++)
            {
                if (shownKeys.Count > 0 && !shownKeys.Contains(keys[col]))
                    continue;
                var slot = new Vector2(col + offset, -row);
                slots.Add((keys[col], slot));
                min = Vector2.Min(min, slot);
                max = Vector2.Max(max, slot);
            }
        }

        Vector2 center = (min + max) / 2f;
        foreach ((Key key, Vector2 slot) in slots)
            cells[key] = CreateCell(key, (slot - center) * step, font);
    }

    private Cell CreateCell(Key key, Vector2 position, Font font)
    {
        var go = new GameObject($"Key_{TypingKeyLayout.Label(key)}", typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)go.transform;
        rect.SetParent(transform, false);
        rect.sizeDelta = new Vector2(cellSize, cellSize);
        rect.anchoredPosition = position;

        var background = go.GetComponent<Image>();
        background.color = closedColor;

        // 왼쪽 위: 키 글자
        Text keyText = CreateText(rect, "KeyText", font, Mathf.RoundToInt(cellSize * 0.25f), TextAnchor.UpperLeft);
        keyText.text = TypingKeyLayout.Label(key);

        // 가운데: 재료·행동 이름
        Text labelText = CreateText(rect, "LabelText", font, Mathf.RoundToInt(cellSize * 0.2f), TextAnchor.MiddleCenter);

        return new Cell { Background = background, LabelText = labelText, Open = false };
    }

    private static Image CreateFill(Cell cell, string name, int order)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)go.transform;
        rect.SetParent(cell.Background.transform, false);
        rect.SetSiblingIndex(order);   // 글자보다 뒤에 그린다
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var image = go.GetComponent<Image>();
        image.raycastTarget = false;
        return image;
    }

    private static Text CreateText(RectTransform parent, string name, Font font, int fontSize, TextAnchor alignment)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(6f, 4f);
        rect.offsetMax = new Vector2(-6f, -4f);

        var text = go.GetComponent<Text>();
        text.font = font;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.black;
        text.raycastTarget = false;
        return text;
    }
}
