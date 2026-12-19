using UnityEngine;
using UnityEngine.UI;

// 설정창의 한 줄: "조리대 스킨  ◀ 모래 ▶". 낮·밤 설정창이 같이 쓴다. (기획서 4.16)
// 고르기만 한다. 지금 스킨은 CounterSkins가 가진다. 바꾸면 미리 듣기로 키 소리를 한 번 낸다.
// TODO(임시): 회색 임시 UI. 설정창 디자인은 UI 시안 때 정한다.
public class SkinPicker : MonoBehaviour
{
    private Text nameText;
    private CounterSkins skins;

    public static SkinPicker Create(Transform parent, Vector2 position)
    {
        var row = new GameObject("SkinPicker", typeof(RectTransform));
        row.transform.SetParent(parent, false);
        ((RectTransform)row.transform).anchoredPosition = position;
        SkinPicker picker = row.AddComponent<SkinPicker>();
        picker.Build();
        return picker;
    }

    private void Build()
    {
        skins = CounterSkins.Active;
        Text title = TempUi.CreateText(transform, "Title", new Vector2(-230f, 0f), new Vector2(220f, 60f), 28, TextAnchor.MiddleRight);
        title.text = "조리대 스킨";
        TempUi.CreateButton(transform, "◀", new Vector2(-60f, 0f), new Vector2(60f, 60f), 28, () => Step(-1));
        nameText = TempUi.CreateText(transform, "Name", new Vector2(70f, 0f), new Vector2(180f, 60f), 28, TextAnchor.MiddleCenter);
        TempUi.CreateButton(transform, "▶", new Vector2(200f, 0f), new Vector2(60f, 60f), 28, () => Step(1));
        ShowName();
    }

    private void Step(int direction)
    {
        if (skins == null)
            return;
        skins.Step(direction);
        skins.PlayKey();   // 미리 듣기
        ShowName();
    }

    private void ShowName() => nameText.text = skins != null && skins.Current != null ? skins.Current.DisplayName : "없음";
}
