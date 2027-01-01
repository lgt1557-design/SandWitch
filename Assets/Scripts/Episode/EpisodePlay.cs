using UnityEngine;

// 지금 에피소드 하나만 골라서 하고 있나. 메모리에만 있다.
// 시작 화면(PlaytestRun)이 고를 때 적고, 가게(ShopDay)가 이것을 보고 세이브 칸 대신 에피소드의 가게로 연다. 그동안은 아무것도 저장하지 않는다.
// 끝났거나 그만두어 시작 화면으로 돌아오면, 에피소드 고르기가 다시 나오고 지워진다.
public static class EpisodePlay
{
    public const int NoSlot = -1;   // 떠나는 쪽지(VillaVisit)에 적는 칸 번호. 어느 세이브 칸도 아니다

    public static Episode Now { get; private set; }   // 없으면 null
    public static bool IsOn => Now != null;

    // 에디터에서 Play를 다시 켜면 앞의 것이 남지 않게
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void End() => Now = null;

    public static void Begin(Episode episode) => Now = episode;
}
