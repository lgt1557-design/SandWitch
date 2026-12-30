using System.IO;
using System.Linq;
using UnityEngine;

// 가게의 세이브 칸 셋: 칸마다 어느 폴더에 저장하나, 지금(마지막에) 하는 칸이 어디인가. 칸 번호는 0부터.
// 시작 화면이 칸을 고르고(PlaytestRun.OpenShop), 가게(ShopDay)가 그 칸을 읽고 쓴다. 파일을 다루는 일은 ShopSaveFile이 한다.
public static class ShopSlots
{
    public const int Count = 3;
    private const string CurrentKey = "ShopSlot";

    public static int Current => Mathf.Clamp(PlayerPrefs.GetInt(CurrentKey, 0), 0, Count - 1);
    public static bool AnySaved => Enumerable.Range(0, Count).Any(IsSaved);

    // 이어 할 칸: 마지막에 하던 칸. 그 칸을 못 이으면 이을 수 있는 첫 칸, 하나도 없으면 첫 빈 칸
    public static int ToContinue => CanContinue(Current) ? Current : Enumerable.Range(0, Count).OrderBy(slot => CanContinue(slot) ? 0 : IsSaved(slot) ? 2 : 1).First();

    // 더 새 게임이 쓴 세이브는 이어 하지 않는다. 저장되지 않는 줄 모르고 오래 하게 된다
    private static bool CanContinue(int slot)
    {
        FileOf(slot).Peek(out bool newer);
        return IsSaved(slot) && !newer;
    }

    public static bool IsSaved(int slot) => FileOf(slot).Exists;

    // 첫 칸은 칸이 생기기 전의 저장과 같은 폴더(Shop)다. 다음은 Shop2, Shop3
    public static ShopSaveFile FileOf(int slot) =>
        new ShopSaveFile(Path.Combine(Application.persistentDataPath, slot == 0 ? "Shop" : $"Shop{slot + 1}"));

    public static void Choose(int slot)
    {
        PlayerPrefs.SetInt(CurrentKey, slot);
        PlayerPrefs.Save();
    }
}
