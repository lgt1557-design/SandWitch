using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// TODO(임시): 전투의 회색 임시 UI를 코드로 그리는 도구. 실제 UI를 만들면 지운다.
public static class BattleUi
{
    public static Image CreateImage(Transform parent, string name, Vector2 position, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        Place(go, parent, position, size);

        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public static Text CreateText(Transform parent, string name, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        Place(go, parent, position, size);

        var text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    // 버튼의 글자를 돌려준다. 누를 때마다 글자가 바뀌는 버튼(디버그)에 쓴다.
    public static Text CreateButton(Transform parent, string label, Vector2 position, Vector2 size, int fontSize, UnityAction onClick)
    {
        Image image = CreateImage(parent, $"Button_{label}", position, size, new Color(0.3f, 0.3f, 0.38f));
        image.raycastTarget = true;

        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(onClick);

        Text text = CreateText(image.transform, "Text", Vector2.zero, size, fontSize, TextAnchor.MiddleCenter);
        text.text = label;
        return text;
    }

    private static void Place(GameObject go, Transform parent, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
