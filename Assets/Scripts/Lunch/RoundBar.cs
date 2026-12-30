using UnityEngine;
using UnityEngine.UI;

// 끝이 둥근 막대. 0~1만큼 차 있다. 보여 주기만 한다. (평판 게이지와 영수증)
public class RoundBar : MonoBehaviour
{
    private static readonly Color BackColor = new Color(0.353f, 0.22f, 0.125f);
    private static readonly Color FillColor = new Color(0.914f, 0.663f, 0.173f);

    private Image fill;
    private Vector2 inner;
    private float value;

    // 얼마나 찼나 (0~1)
    public float Value
    {
        get => value;
        set
        {
            this.value = Mathf.Clamp01(value);
            fill.enabled = this.value > 0f;
            fill.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(inner.y, inner.x, this.value), inner.y);   // 가장 짧을 때가 동그라미
        }
    }

    public static RoundBar Create(Transform parent, string name, Vector2 position, Vector2 size, float edge, Color inkColor)
    {
        Image rim = TempUi.CreateRounded(parent, name, position, size, size.y / 2f, inkColor);
        var bar = rim.gameObject.AddComponent<RoundBar>();
        bar.inner = size - Vector2.one * edge * 2f;
        TempUi.CreateRounded(rim.transform, "Back", Vector2.zero, bar.inner, bar.inner.y / 2f, BackColor);
        bar.fill = TempUi.CreateRounded(rim.transform, "Fill", new Vector2(-bar.inner.x / 2f, 0f), bar.inner, bar.inner.y / 2f, FillColor);
        bar.fill.rectTransform.pivot = new Vector2(0f, 0.5f);
        bar.fill.rectTransform.anchoredPosition = new Vector2(-bar.inner.x / 2f, 0f);
        bar.Value = 0f;
        return bar;
    }
}
