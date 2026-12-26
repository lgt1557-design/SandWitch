using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 이름을 적는 칸 (튜토리얼 앞의 화면). PlaytestView가 만들고 그 화면일 때만 켠다. 적은 이름의 주인은 PlayerName이다.
public class PlaytestNameField : MonoBehaviour
{
    private static readonly Vector2 Size = new Vector2(560f, 110f);
    private static readonly Color FieldColor = new Color(1f, 0.98f, 0.9f);
    private const int CommitFrames = 2;   // 한글은 Enter를 누를 때 마지막 글자가 들어온다. 이만큼 기다렸다가 읽는다

    private PlaytestRun run;
    private InputField field;
    private InputAction enterAction;   // 이 화면에서는 TypingInput이 꺼져 있어 따로 받는다
    private int confirmIn;             // 0보다 크면 이만큼의 프레임 뒤에 이름을 읽는다

    public static PlaytestNameField Create(Transform parent, Font font, int fontSize, Color textColor, PlaytestRun run)
    {
        Image image = TempUi.CreateImage(parent, "NameField", Vector2.zero, Size, FieldColor);
        image.raycastTarget = true;
        var layout = image.gameObject.AddComponent<LayoutElement>();
        layout.preferredWidth = Size.x;
        layout.preferredHeight = Size.y;
        var line = image.gameObject.AddComponent<Outline>();
        line.effectColor = textColor;
        line.effectDistance = new Vector2(3f, -3f);

        Text text = TempUi.CreateText(image.transform, "Text", Vector2.zero, Size - new Vector2(40f, 0f), fontSize, TextAnchor.MiddleCenter);
        text.color = textColor;
        text.supportRichText = false;
        if (font != null)
            text.font = font;

        var name = image.gameObject.AddComponent<PlaytestNameField>();
        name.run = run;
        name.field = image.gameObject.AddComponent<InputField>();
        name.field.targetGraphic = image;
        name.field.textComponent = text;
        name.field.characterLimit = PlayerName.MaxLength;
        name.field.customCaretColor = true;
        name.field.caretColor = textColor;
        name.field.caretWidth = 3;
        name.field.navigation = new Navigation { mode = Navigation.Mode.None };
        return name;
    }

    private void Awake()
    {
        enterAction = new InputAction("NameEnter", InputActionType.Button);
        enterAction.AddBinding("<Keyboard>/enter");
        enterAction.AddBinding("<Keyboard>/numpadEnter");
        enterAction.performed += _ => Confirm();
    }

    private void OnEnable()
    {
        enterAction.Enable();
        confirmIn = 0;
        if (field != null)
            field.text = PlayerName.Saved;
    }

    private void OnDisable() => enterAction.Disable();
    private void OnDestroy() => enterAction.Dispose();

    private void Confirm()
    {
        if (confirmIn == 0 && run.State == PlaytestState.Naming && run.StateSeconds > 0f)   // 앞 화면을 넘긴 그 Enter가 아니다
            confirmIn = CommitFrames;
    }

    private void Update()
    {
        if (confirmIn > 0)
        {
            if (--confirmIn == 0)
                run.StartNamed(field.text);
        }
        else if (!field.isFocused)
            field.ActivateInputField();   // 다른 곳을 눌러도 바로 칠 수 있게
    }
}
