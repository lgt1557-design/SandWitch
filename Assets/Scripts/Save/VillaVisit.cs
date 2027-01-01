using System.Collections.Generic;
using UnityEngine;

// 가게와 별장(숲 씬) 사이의 쪽지: 어느 세이브 칸이 어느 장면(경비대)에서 무엇을 가지고(열린 재료와 주문) 떠나서, 영주를 다 먹였나. (Docs/공모전_스토리.md)
// 메모리에만 있다. 게임을 끄면 사라지고, 가게의 저장은 경비대가 오기 전 저녁 그대로라서 그 장면부터 다시 한다.
// ShopDay가 떠날 때 쓰고, PlaytestRun이 다 이겼을 때 적고, 돌아온 ShopDay가 읽고 버린다. 져도 그 라운드를 다시 하므로 진 것은 적지 않는다.
public class VillaVisit
{
    public static VillaVisit Now { get; private set; }              // 없으면 null
    public static bool IsUnderway => Now != null && !Now.Won;       // 별장에서 라운드를 하는 중이다. 숲 씬이 켜질 때 이것으로 별장인지 안다

    public int Slot { get; }
    public string Tale { get; }                // 떠나온 이야기 장면의 이름. 다 이기고 돌아오면 본 것이 된다
    public OpenGoods Goods { get; }            // 떠나는 날 가게에서 열려 있던 메뉴, 재료, 주문. 별장은 이것만 쓴다
    public int Bins { get; }                   // 가게 조리대의 칸 (숲의 규칙표 Levels의 번호). 키가 가게와 같게
    public VillaRules Rules { get; }
    public IReadOnlyCollection<string> Known { get; }   // 가게에서 이미 배워 다시 알려 주지 않을 안내의 이름
    public LunchLedger Ledger { get; }         // 떠난 날의 장부. 돌아와서 잘 때 정산에 쓴다
    public bool Won { get; private set; }

    private VillaVisit(int slot, string tale, OpenGoods goods, int bins, VillaRules rules, IEnumerable<string> known, LunchLedger ledger)
    {
        Slot = slot;
        Tale = tale;
        Goods = goods;
        Bins = bins;
        Rules = rules;
        Known = new HashSet<string>(known);
        Ledger = ledger;
    }

    // 에디터에서 Play를 다시 켜면 앞의 쪽지가 남지 않게
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Discard() => Now = null;

    public static VillaVisit Leave(int slot, string tale, OpenGoods goods, int bins, VillaRules rules, IEnumerable<string> known, LunchLedger ledger) =>
        Now = new VillaVisit(slot, tale, goods, bins, rules, known, ledger);

    // 마지막 라운드를 이겼다
    public void Win() => Won = true;
}
