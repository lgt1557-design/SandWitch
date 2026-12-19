using UnityEngine;
using UnityEngine.UI;

// Esc로 여닫는 설정창 (밤전투 9장). 열려 있는 동안 전투가 멈춘다. 멈추는 일은 BattleController가 한다.
// 조리대 스킨 고르기가 있다 (기획서 4.16, 낮 설정창과 같은 줄).
// TODO(임시): 회색 임시 UI. 소리·난이도 같은 설정은 나중에 이 창에 넣는다.
[RequireComponent(typeof(RectTransform))]
public class BattlePauseWindow : MonoBehaviour
{
    [SerializeField] private BattleController controller;

    private GameObject window;
    private GameObject retreatButton;

    private void Awake()
    {
        // 어두운 배경이 화면 전체의 클릭을 막는다.
        Image shade = TempUi.CreateImage(transform, "Window", Vector2.zero, new Vector2(4000f, 4000f), new Color(0f, 0f, 0f, 0.75f));
        shade.raycastTarget = true;
        window = shade.gameObject;

        Text title = TempUi.CreateText(window.transform, "Title", new Vector2(0f, 130f), new Vector2(600f, 70f), 48, TextAnchor.MiddleCenter);
        title.text = "일시정지";
        SkinPicker.Create(window.transform, new Vector2(0f, 40f));
        TempUi.CreateButton(window.transform, "계속하기 (Esc)", new Vector2(0f, -50f), new Vector2(320f, 70f), 28, controller.TogglePause);
        retreatButton = TempUi.CreateButton(window.transform, "후퇴", new Vector2(0f, -140f), new Vector2(320f, 70f), 28, controller.Retreat)
            .transform.parent.gameObject;
        window.SetActive(false);
    }

    private void Update()
    {
        if (window.activeSelf != controller.IsPaused)
            window.SetActive(controller.IsPaused);
        if (retreatButton.activeSelf != controller.CanGiveUp)
            retreatButton.SetActive(controller.CanGiveUp);   // 이야기가 걸린 밤에는 후퇴할 수 없다
    }
}
