using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 낮의 설정창. 매장을 걸어 다닐 때 Esc로 연다(여는 일은 ShopController). 열린 동안 하루가 멈춘다(멈추는 일은 DayController).
// 조리대 스킨과 음악(장르·곡) 고르기가 있다. (기획서 4.16)
// TODO(임시): 회색 임시 UI. 밤의 설정창(BattlePauseWindow)과 같은 모양.
[RequireComponent(typeof(RectTransform))]
public class DaySettingsWindow : MonoBehaviour
{
    private GameObject window;
    private InputAction closeAction;
    private int openedFrame = -1;

    public bool IsOpen { get; private set; }

    public event Action OpenChanged;

    private void Awake()
    {
        // 어두운 배경이 화면 전체의 클릭을 막는다.
        Image shade = TempUi.CreateImage(transform, "Window", Vector2.zero, new Vector2(4000f, 4000f), new Color(0f, 0f, 0f, 0.75f));
        shade.raycastTarget = true;
        window = shade.gameObject;

        Text title = TempUi.CreateText(window.transform, "Title", new Vector2(0f, 200f), new Vector2(600f, 70f), 48, TextAnchor.MiddleCenter);
        title.text = "설정";
        SkinPicker.Create(window.transform, new Vector2(0f, 100f));
        MusicPicker.Create(window.transform, new Vector2(0f, 30f));
        TempUi.CreateButton(window.transform, "계속하기 (Esc)", new Vector2(0f, -150f), new Vector2(320f, 70f), 28, Close);
        window.SetActive(false);

        // 닫는 Esc는 열려 있을 때만 듣는다. 여는 Esc는 매장(ShopController)이 듣는다: 구역 안의 Esc는 구역에서 나오는 키라서.
        closeAction = new InputAction("DaySettingsClose", InputActionType.Button, "<Keyboard>/escape");
        closeAction.performed += _ =>
        {
            if (Time.frameCount != openedFrame)   // 창을 연 그 Esc로 바로 닫히지 않게 한다
                Close();
        };
    }

    private void OnDestroy() => closeAction.Dispose();

    public void Open() => SetOpen(true);
    public void Close() => SetOpen(false);

    private void SetOpen(bool open)
    {
        if (IsOpen == open)
            return;
        IsOpen = open;
        if (open)
            openedFrame = Time.frameCount;
        window.SetActive(open);
        if (open)
            closeAction.Enable();
        else
            closeAction.Disable();
        OpenChanged?.Invoke();
    }
}
