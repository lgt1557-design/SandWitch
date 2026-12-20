using UnityEngine;
using UnityEngine.UI;

// 설정창의 두 줄: "음악 장르  ◀ 중세 민속 ▶", "곡  ◀ 선술집 1 ▶". 낮 설정창이 쓴다. (기획서 4.16)
// 고르기만 한다. 지금 장르·곡은 TypingMusic이 가진다. 틀고 있으면 바로 새 곡으로 넘어가 들어 볼 수 있다.
// TODO(임시): 회색 임시 UI. 설정창 디자인은 UI 시안 때 정한다. (SkinPicker와 같은 모양)
public class MusicPicker : MonoBehaviour
{
    private const float RowGap = 70f;   // TODO(임시): 임시 UI 줄 간격

    private Text genreText;
    private Text trackText;
    private TypingMusic music;

    public static MusicPicker Create(Transform parent, Vector2 position)
    {
        var rows = new GameObject("MusicPicker", typeof(RectTransform));
        rows.transform.SetParent(parent, false);
        ((RectTransform)rows.transform).anchoredPosition = position;
        MusicPicker picker = rows.AddComponent<MusicPicker>();
        picker.Build();
        return picker;
    }

    private void Build()
    {
        music = TypingMusic.Active;
        genreText = TempUi.CreateStepperRow(transform, "음악 장르", 0f, direction =>
        {
            if (music != null)
                music.StepGenre(direction);
        });
        trackText = TempUi.CreateStepperRow(transform, "곡", -RowGap, direction =>
        {
            if (music != null)
                music.StepTrack(direction);
        });
        if (music != null)
            music.Changed += ShowNames;
        ShowNames();
    }

    private void OnDestroy()
    {
        if (music != null)
            music.Changed -= ShowNames;
    }

    private void ShowNames()
    {
        genreText.text = music != null && music.Genre != null ? music.Genre.displayName : "없음";
        trackText.text = music != null && music.Track != null ? music.Track.displayName : "없음";
    }
}
