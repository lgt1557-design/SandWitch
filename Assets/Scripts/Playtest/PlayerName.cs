using UnityEngine;

// 주인공의 이름. 게임을 처음 시작할 때 적고(PlaytestNameField), 대화창의 이름표에 나온다. 저장도 여기서 한다.
// 플레이 기록에는 남기지 않는다. (스테이지 기획서 3장)
public static class PlayerName
{
    public const int MaxLength = 8;
    private const string SaveKey = "PlayerName";

    public static string Saved => PlayerPrefs.GetString(SaveKey, "");                          // 적지 않았으면 빈칸
    public static string Shown => Saved != "" ? Saved : GameText.Get("talk.name.me");

    public static void Save(string name)
    {
        PlayerPrefs.SetString(SaveKey, name.Trim());
        PlayerPrefs.Save();
    }
}
