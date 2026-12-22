using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 조작법 그림 (기획서 3.3): 왼쪽 작은 주문서, 오른쪽 키보드 키. 되풀이되는 애니메이션으로 보여 준다.
//   주문서의 재료 키를 차례로 누르면 그 줄의 아이콘에 색이 들어오고, 마지막에 Enter를 누르면 Perfect!
// 보여 주기만 한다. 실제 입력과 상관없다. PlaytestView가 만들고, 조작법 화면일 때만 켠다.
// TODO(임시): 임시 그림 (구현 중 결정 2026-12-22)
public class PlaytestHowTo : MonoBehaviour
{
    private const float KeySize = 124f;
    private const float KeyGap = 16f;
    private const float EnterWidth = 220f;
    private const float KeyLift = 14f;      // 안 눌린 키가 떠 있는 높이
    private const float RowHeight = 88f;
    private const float TicketWidth = 400f;
    private const float ArrowWidth = 110f;

    private static readonly Color PaperColor = new Color(1f, 0.97f, 0.88f);
    private static readonly Color KeyColor = new Color(0.98f, 0.95f, 0.88f);
    private static readonly Color PressedColor = new Color(1f, 0.78f, 0.25f);
    private static readonly Color TodoTint = new Color(0.55f, 0.55f, 0.55f, 0.4f);   // 주문서(TicketView)의 아직 안 넣은 아이콘과 같은 느낌
    private static readonly Color PerfectColor = new Color(0.25f, 0.48f, 0.11f);

    private class Row
    {
        public Image Icon;
        public Color Tint;
        public Image KeyTop;
    }

    private readonly List<Row> rows = new List<Row>();
    private Font font;
    private Color inkColor;
    private Image enterTop;
    private Text perfectText;
    private Sequence motion;

    // ingredients: 첫 라운드 통에 놓인 순서 그대로 (앞에서부터 Q, W, E ...). 통이 없는 조작법 화면에서도 진짜 키와 맞게 한다.
    public static PlaytestHowTo Create(Transform parent, Font font, Color inkColor, BinFoodLook look, IReadOnlyList<IngredientData> ingredients)
    {
        var go = new GameObject("PlaytestHowTo", typeof(RectTransform), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var howTo = go.AddComponent<PlaytestHowTo>();
        howTo.font = font;
        howTo.inkColor = inkColor;
        howTo.Build(look, ingredients);
        return howTo;
    }

    private void Build(BinFoodLook look, IReadOnlyList<IngredientData> ingredients)
    {
        const int Count = 3;
        List<Key> keys = TypingKeyLayout.OpenOrder(Count);
        float keysWidth = Count * KeySize + Count * KeyGap + EnterWidth;
        float width = TicketWidth + ArrowWidth + keysWidth;
        float height = Count * RowHeight + 32f;
        var layout = GetComponent<LayoutElement>();
        layout.preferredWidth = width;
        layout.preferredHeight = height;

        float ticketX = -width / 2f + TicketWidth / 2f;
        TempUi.CreateImage(transform, "Ticket", new Vector2(ticketX, 0f), new Vector2(TicketWidth, height), PaperColor);
        NewText("Arrow", new Vector2(-width / 2f + TicketWidth + ArrowWidth / 2f, 0f), ArrowWidth, 80, inkColor).text = ">";

        float keyX = -width / 2f + TicketWidth + ArrowWidth + KeySize / 2f;
        for (int i = 0; i < Count && i < ingredients.Count; i++)
        {
            string label = TypingKeyLayout.Label(keys[i]);
            float y = height / 2f - 16f - RowHeight * (i + 0.5f);

            Text ingredientName = NewText("Name", new Vector2(ticketX - 70f, y), 220f, 38, inkColor);
            ingredientName.alignment = TextAnchor.MiddleLeft;
            ingredientName.text = ingredients[i].name;
            TempUi.CreateImage(transform, "Badge", new Vector2(ticketX + 70f, y), new Vector2(58f, 58f), inkColor);
            NewText("BadgeKey", new Vector2(ticketX + 70f, y), 58f, 36, PaperColor).text = label;

            BinFoodLook.Entry entry = look != null ? look.Find(ingredients[i]) : null;
            Image icon = TempUi.CreateImage(transform, "Icon", new Vector2(ticketX + 146f, y), new Vector2(72f, 72f), TodoTint);
            icon.sprite = entry?.icon;
            icon.preserveAspect = true;

            rows.Add(new Row { Icon = icon, Tint = entry != null ? entry.tint : Color.white, KeyTop = NewKey(label, keyX, KeySize, 60) });
            keyX += KeySize + KeyGap;
        }
        float enterX = width / 2f - EnterWidth / 2f;
        enterTop = NewKey("Enter", enterX, EnterWidth, 50);
        perfectText = NewText("Perfect", new Vector2((width - keysWidth) / 2f, height / 2f - 36f), 400f, 56, PerfectColor);
        perfectText.text = "<b>Perfect!</b>";

        BuildMotion();
    }

    // 어두운 바닥 위에 밝은 키 윗면. 누르면 윗면이 바닥까지 내려간다. 윗면을 돌려준다.
    private Image NewKey(string label, float x, float width, int size)
    {
        var keySize = new Vector2(width, KeySize);
        Image baseImage = TempUi.CreateImage(transform, $"Key_{label}", new Vector2(x, -20f), keySize, inkColor);
        Image top = TempUi.CreateImage(baseImage.transform, "Top", new Vector2(0f, KeyLift), keySize - new Vector2(8f, 8f), KeyColor);
        Text text = NewText("Label", Vector2.zero, width, size, inkColor);
        text.transform.SetParent(top.transform, false);
        text.text = $"<b>{label}</b>";
        return top;
    }

    private Text NewText(string textName, Vector2 position, float width, int size, Color color)
    {
        Text text = TempUi.CreateText(transform, textName, position, new Vector2(width, RowHeight), size, TextAnchor.MiddleCenter);
        text.color = color;
        if (font != null)
            text.font = font;
        return text;
    }

    private void BuildMotion()
    {
        motion = DOTween.Sequence().SetAutoKill(false).SetLoops(-1).SetLink(gameObject).Pause();
        motion.AppendCallback(ResetPicture).AppendInterval(0.7f);
        foreach (Row row in rows)
        {
            Press(row.KeyTop, () => row.Icon.color = row.Tint);
            motion.AppendInterval(0.35f);
        }
        motion.AppendInterval(0.15f);
        Press(enterTop, () => perfectText.gameObject.SetActive(true));
        motion.Append(perfectText.transform.DOPunchScale(Vector3.one * 0.25f, 0.35f, 4)).AppendInterval(1.1f);
    }

    // 키 하나: 내려가며 노랗게 → 닿는 순간 결과 → 올라오며 원래 색.
    private void Press(Image top, TweenCallback hit)
    {
        motion.AppendCallback(() => top.color = PressedColor)
              .Append(top.transform.DOLocalMoveY(0f, 0.08f))
              .AppendCallback(hit)
              .AppendInterval(0.14f)
              .AppendCallback(() => top.color = KeyColor)
              .Append(top.transform.DOLocalMoveY(KeyLift, 0.1f));
    }

    private void ResetPicture()
    {
        foreach (Row row in rows)
            row.Icon.color = TodoTint;
        perfectText.gameObject.SetActive(false);
    }

    private void OnEnable() => motion?.Restart();

    private void OnDisable() => motion?.Pause();
}
