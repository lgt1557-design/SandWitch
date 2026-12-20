using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// TODO(임시): 회색 임시 UI를 코드로 그리는 도구. 실제 UI를 만들면 지운다.
public static class TempUi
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
        button.onClick.AddListener(ClearSelection);

        Text text = CreateText(image.transform, "Text", Vector2.zero, size, fontSize, TextAnchor.MiddleCenter);
        text.text = label;
        return text;
    }

    // 설정창의 한 줄: "제목  ◀ 이름 ▶". 이름 글자를 돌려준다. step은 ◀이면 -1, ▶이면 +1로 불린다.
    public static Text CreateStepperRow(Transform parent, string label, float y, System.Action<int> step)
    {
        Text title = CreateText(parent, label, new Vector2(-230f, y), new Vector2(220f, 60f), 28, TextAnchor.MiddleRight);
        title.text = label;
        CreateButton(parent, "◀", new Vector2(-60f, y), new Vector2(60f, 60f), 28, () => step(-1));
        Text name = CreateText(parent, label + " Name", new Vector2(70f, y), new Vector2(180f, 60f), 28, TextAnchor.MiddleCenter);
        CreateButton(parent, "▶", new Vector2(200f, y), new Vector2(60f, 60f), 28, () => step(1));
        return name;
    }

    // 누른 버튼이 선택된 채로 남으면 타이핑의 Enter가 그 버튼을 또 누른다. 누른 뒤 선택을 푼다.
    private static void ClearSelection()
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    // 숫자만 적는 칸.
    public static InputField CreateNumberField(Transform parent, string name, Vector2 position, Vector2 size, int fontSize)
    {
        Image image = CreateImage(parent, name, position, size, new Color(0.1f, 0.1f, 0.13f));
        image.raycastTarget = true;
        Text text = CreateText(image.transform, "Text", Vector2.zero, size, fontSize, TextAnchor.MiddleCenter);
        text.supportRichText = false;

        var field = image.gameObject.AddComponent<InputField>();
        field.targetGraphic = image;
        field.textComponent = text;
        field.contentType = InputField.ContentType.IntegerNumber;
        field.characterLimit = 3;
        field.navigation = new Navigation { mode = Navigation.Mode.None };
        return field;
    }

    private static void Place(GameObject go, Transform parent, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
