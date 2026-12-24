using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 눌러 달라고 알리는 키 버튼의 모양 (임시). 쓰는 화면의 Inspector에서 바꾼다.
[Serializable]
public class PromptKeyStyle
{
    [Tooltip("키의 모양. 비우면 네모")]
    [SerializeField] private Sprite shape;
    [SerializeField] private Color color = new Color(1f, 0.8f, 0.16f);
    [SerializeField] private Color sideColor = new Color(0.72f, 0.45f, 0.05f);
    [SerializeField] private Color textColor = new Color(0.24f, 0.157f, 0.078f);
    [SerializeField, Min(1f)] private float size = 88f;
    [Tooltip("눌릴 때 내려가는 깊이")]
    [SerializeField, Min(0f)] private float depth = 14f;
    [Tooltip("한 번 눌렸다 올라오는 시간(초)")]
    [SerializeField, Min(0.1f)] private float pressSeconds = 0.6f;
    [Tooltip("나타나는 순간 이만큼 커졌다가 돌아온다 (배, 초)")]
    [SerializeField, Min(1f)] private float pop = 1.5f;
    [SerializeField, Min(0.01f)] private float popSeconds = 0.25f;

    public Sprite Shape => shape;
    public Color Color => color;
    public Color SideColor => sideColor;
    public Color TextColor => textColor;
    public float Size => size;
    public float Depth => depth;
    public float PressSeconds => pressSeconds;
    public float Pop => pop;
    public float PopSeconds => popSeconds;
}

// 꾹꾹 눌리는 노란 키 버튼. 재료가 아닌 키(벌레 내쫓기 …)를 누르라고 알린다.
// 재료 키(갈색)와 헷갈리지 않게 색이 다르다. (구현 중 결정 2026-12-23) 보여 주기만 하고, 언제 어디에 뜰지는 쓰는 화면이 정한다.
public class PromptKey : MonoBehaviour
{
    private PromptKeyStyle style;
    private CanvasGroup fade;
    private RectTransform top;   // 옆면 위에 얹힌 윗면. 눌리면 내려간다

    public static PromptKey Create(Transform parent, Key key, Font font, PromptKeyStyle style)
    {
        var size = new Vector2(style.Size, style.Size);
        var prompt = TempUi.CreateImage(parent, $"PromptKey_{key}", Vector2.zero, size, style.SideColor).gameObject.AddComponent<PromptKey>();
        prompt.style = style;
        prompt.fade = prompt.gameObject.AddComponent<CanvasGroup>();
        prompt.top = TempUi.CreateImage(prompt.transform, "Top", Vector2.zero, size, style.Color).rectTransform;
        if (style.Shape != null)
        {
            UiArt.Slice(prompt.GetComponent<Image>(), style.Shape);
            UiArt.Slice(prompt.top.GetComponent<Image>(), style.Shape);
        }
        Text label = TempUi.CreateText(prompt.top, "Label", Vector2.zero, size, Mathf.RoundToInt(style.Size * 0.68f), TextAnchor.MiddleCenter);
        if (font != null)
            label.font = font;
        label.color = style.TextColor;
        label.fontStyle = FontStyle.Bold;
        label.text = TypingKeyLayout.Label(key);
        prompt.gameObject.SetActive(false);
        return prompt;
    }

    // sinceShown: 뜬 뒤 지난 시간(초). calling: 꾹꾹 눌리며 부르나, 가만히 있나. held: 눌린 채로 있나.
    public void Show(Vector2 position, float sinceShown, bool calling = true, bool held = false, float alpha = 1f)
    {
        gameObject.SetActive(true);
        float press = held ? 1f : calling ? Mathf.Max(0f, Mathf.Sin(sinceShown / style.PressSeconds * Mathf.PI * 2f)) : 0f;
        top.anchoredPosition = new Vector2(0f, style.Depth * (1f - press));
        transform.localScale = Vector3.one * (calling || held ? Mathf.Lerp(style.Pop, 1f, sinceShown / style.PopSeconds) : 1f);
        fade.alpha = alpha;
        ((RectTransform)transform).anchoredPosition = position;
    }

    public void Hide() => gameObject.SetActive(false);
}
