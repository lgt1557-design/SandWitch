using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 시작 화면에서 바로 골라 하는 이야기 하나. 가게의 이야기 장면(Tale)에서 시작하고, 그 장면이 나올 만큼 자란 가게로 한다.
// 이름과 설명은 번역표의 "episode.장면 이름."에 있다
[Serializable]
public class Episode
{
    private const float EveningMinute = 21f * 60f;

    [Tooltip("이 이야기 장면부터 시작한다 (TaleRules의 id)")]
    [SerializeField] private string tale = "";
    [Tooltip("며칠째의 가게인가. 장사를 마친 날도 이만큼이다")]
    [SerializeField, Min(1)] private int day = 1;
    [Tooltip("그때의 평판. 이것으로 메뉴와 재료와 주문이 열린다")]
    [SerializeField, Min(0)] private int reputation;
    [SerializeField] private Sprite picture;

    public string Tale => tale;
    public Sprite Picture => picture;
    public string Name => GameText.Get($"episode.{tale}.name");
    public string About => GameText.Get($"episode.{tale}.about");
    public string Length => GameText.Get($"episode.{tale}.length");

    public Episode(string tale, int day, int reputation, Sprite picture)
    {
        this.tale = tale;
        this.day = day;
        this.reputation = reputation;
        this.picture = picture;
    }

    // 그 장면이 나오는 날, 영업을 마친 저녁의 가게. 앞의 장면은 모두 본 것이다
    public ShopProgress NewProgress(TaleRules tales) => new ShopProgress(new ShopSaveData
    {
        version = ShopSaveData.CurrentVersion,
        day = day,
        tradedDays = day,
        minute = EveningMinute,
        traded = true,
        reputation = reputation,
        seenTales = tales.Tales.TakeWhile(each => each.Id != tale).Select(each => each.Id).ToList()
    });
}

// 에피소드 고르기에 나오는 것들. 게임 중에 안 바뀐다.
[CreateAssetMenu(menuName = "SandWitch/Episode Rules")]
public class EpisodeRules : ScriptableObject
{
    [Tooltip("왼쪽부터 차례로")]
    [SerializeField] private List<Episode> episodes = new List<Episode>();

    public IReadOnlyList<Episode> Episodes => episodes;

#if UNITY_EDITOR
    public void Fill(IEnumerable<Episode> first) => episodes = first.ToList();
#endif
}
