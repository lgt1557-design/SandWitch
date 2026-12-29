using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 돈을 적는 글자. 숫자마다 옆에 동전 그림을 붙인다. 앞뒤에 다른 말이 있어도 된다. 자리보다 길면 통째로 줄인다. (시안 Docs/UI/동전_시안.html 1번)
public class CoinText : MonoBehaviour
{
    // 글자 크기에 대한 비율
    private const float CoinSize = 1.05f;
    private const float CoinGap = 0.06f;   // 숫자와 동전
    private const float PartGap = 0.26f;   // 동전과 다음 숫자

    private readonly List<(Text count, Image coin)> parts = new List<(Text, Image)>();
    private RectTransform row;   // 글자와 동전을 담는다. 길면 이것을 줄인다
    private Text before;
    private Text after;
    private UiArt art;
    private float width;
    private float fontSize;
    private float align;         // 0 왼쪽, 0.5 가운데, 1 오른쪽
    private string shownFormat;
    private int shownMoney;

    // align: 자리의 왼쪽(0), 가운데(0.5), 오른쪽(1) 가운데 어디에 맞추나
    public static CoinText Create(Transform parent, string name, Vector2 position, Vector2 size, int fontSize, float align, Font font, Color color, UiArt art)
    {
        CoinText made = new GameObject(name, typeof(RectTransform)).AddComponent<CoinText>();
        var rect = (RectTransform)made.transform;
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        made.art = art;
        made.width = size.x;
        made.fontSize = fontSize;
        made.align = align;
        made.row = (RectTransform)new GameObject("Row", typeof(RectTransform)).transform;
        made.row.SetParent(rect, false);
        made.row.anchoredPosition = new Vector2((align - 0.5f) * size.x, 0f);

        made.before = NewText("Before");
        for (int i = 0; i < 3; i++)
            made.parts.Add((NewText("Count"), TempUi.CreateImage(made.row, "Coin", Vector2.zero, Vector2.one * fontSize * CoinSize, Color.white)));
        made.after = NewText("After");
        return made;

        Text NewText(string textName)
        {
            Text text = TempUi.CreateText(made.row, textName, Vector2.zero, new Vector2(0f, size.y), fontSize, TextAnchor.MiddleLeft);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.font = font;
            text.color = color;
            return text;
        }
    }

    // format: "{0}" 자리에 돈이 들어간다. 앞뒤의 말은 그대로 적는다
    public void Show(int bronze, string format = "{0}")
    {
        if (format == shownFormat && bronze == shownMoney)
            return;
        shownFormat = format;
        shownMoney = bronze;

        int at = format.IndexOf("{0}", System.StringComparison.Ordinal);
        float x = Put(before, format.Substring(0, at) + (bronze < 0 ? "-" : ""), 0f);
        List<(Coin coin, int count)> money = Coins.Split(bronze);
        for (int i = 0; i < parts.Count; i++)
        {
            bool used = i < money.Count;
            parts[i].coin.gameObject.SetActive(used);
            if (i > 0 && used)
                x += PartGap * fontSize;
            x = Put(parts[i].count, used ? money[i].count.ToString("N0") : "", x);
            if (!used)
                continue;
            x += (CoinGap + CoinSize / 2f) * fontSize;
            parts[i].coin.sprite = art.CoinOf(money[i].coin);
            parts[i].coin.rectTransform.anchoredPosition = new Vector2(x, 0f);
            x += CoinSize / 2f * fontSize;
        }
        x = Put(after, format.Substring(at + 3), x);

        row.localScale = Vector3.one * Mathf.Min(1f, width / x);
        foreach (RectTransform piece in row)
            piece.anchoredPosition += Vector2.left * align * x;
    }

    // 글을 x에서 시작하게 놓고, 끝나는 곳을 돌려준다
    private static float Put(Text text, string value, float x)
    {
        text.text = value;
        text.rectTransform.pivot = new Vector2(0f, 0.5f);
        text.rectTransform.anchoredPosition = new Vector2(x, 0f);
        return x + (value != "" ? text.preferredWidth : 0f);
    }
}
