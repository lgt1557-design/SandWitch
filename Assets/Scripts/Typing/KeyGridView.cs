using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 화면 아래 키 격자(12·11·10칸)를 그린다. 보여 주기만 하고 게임 정보는 갖지 않는다.
// 칸에 무엇을 쓸지, 열렸는지는 격자를 쓰는 쪽(제조, 손질, 전투)이 SetCell로 알려 준다.
// TODO(임시): 회색 임시 격자. 디자인은 2주차에 HTML 시안으로 골라서 입힌다. (구현 중 결정 2026-12-14)
[RequireComponent(typeof(RectTransform))]
public class KeyGridView : MonoBehaviour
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
    [SerializeField] private float flashSeconds = 0.15f;

    private class Cell
    {
        public Image Background;
        public Text LabelText;
        public bool Open;
    }

    private readonly Dictionary<Key, Cell> cells = new Dictionary<Key, Cell>();

    private void Awake() => Build();

    // 칸에 표시할 이름(재료, 행동)과 열림 여부를 정한다.
    public void SetCell(Key key, string label, bool open)
    {
        if (!cells.TryGetValue(key, out Cell cell))
            return;

        cell.Open = open;
        cell.LabelText.text = label;
        cell.Background.DOKill();
        cell.Background.color = open ? openColor : closedColor;
    }

    // 눌렀을 때 반짝임. 받아들인 입력은 흰색, 받아들이지 않은 입력(닫힌 칸, 틀린 키)은 빨간색.
    // 연출은 입력을 막지 않는다. 다음 키를 누르면 바로 새 반짝임으로 바뀐다.
    public void Flash(Key key, bool accepted)
    {
        if (!cells.TryGetValue(key, out Cell cell))
            return;

        Color baseColor = cell.Open ? openColor : closedColor;
        cell.Background.DOKill();
        cell.Background.color = accepted ? acceptedFlashColor : rejectedFlashColor;
        cell.Background.DOColor(baseColor, flashSeconds);
    }

    private void Build()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        float step = cellSize + spacing;
        int maxColumns = TypingKeyLayout.Rows[0].Length;
        float totalWidth = maxColumns * step - spacing;
        float totalHeight = TypingKeyLayout.Rows.Length * step - spacing;

        for (int row = 0; row < TypingKeyLayout.Rows.Length; row++)
        {
            Key[] keys = TypingKeyLayout.Rows[row];
            float offset = row < rowOffsets.Length ? rowOffsets[row] : 0f;

            for (int col = 0; col < keys.Length; col++)
            {
                Vector2 position = new Vector2(
                    (col + offset) * step - totalWidth / 2f + cellSize / 2f,
                    totalHeight / 2f - row * step - cellSize / 2f);

                cells[keys[col]] = CreateCell(keys[col], position, font);
            }
        }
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
