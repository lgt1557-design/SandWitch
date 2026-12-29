using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

// 주문 난이도 단계의 수치 (게임데이터 3.5). 플레이 테스트로 바꾸므로 데이터 에셋에 둔다.
[Serializable]
public class OrderStageNumbers
{
    [Tooltip("3단계: 구역마다 더해지는 재료 종류 수 (최소~최대)")]
    [SerializeField] private Vector2Int extraKinds = new Vector2Int(1, 2);
    [Tooltip("3단계: 더해지는 재료 하나의 개수 (최소~최대)")]
    [SerializeField] private Vector2Int extraAmount = new Vector2Int(1, 3);
    [Tooltip("4단계 스페셜: 구역마다 재료 종류 수 (최소~최대)")]
    [SerializeField] private Vector2Int specialKinds = new Vector2Int(4, 7);
    [Tooltip("4단계 스페셜: 구역 하나의 키 수 합 (최소~최대)")]
    [SerializeField] private Vector2Int specialKeys = new Vector2Int(6, 12);

    public Vector2Int ExtraKinds => extraKinds;
    public Vector2Int ExtraAmount => extraAmount;
    public Vector2Int SpecialKinds => specialKinds;
    public Vector2Int SpecialKeys => specialKeys;
}

// 주문의 모양: 주문 난이도 단계(기획서 4.3, 게임데이터 3.5)에 따라 같은 메뉴라도 무엇을·어떤 순서로 넣는지가 달라진다.
//  0 레시피대로(순서 자유) · 1 순서가 생김(종류별로 차례대로) · 2 순서가 뒤섞임(한 장씩 정해진 순서)
//  3 종류가 뒤섞임(레시피에 없는 재료가 더해짐, 순서 자유) · 4 스페셜(종류와 개수가 자유, 순서 자유)
// 끝없는 배고픔의 라운드에만 나오는 것 (스테이지 기획서 4장, 만드는 일은 RoundOrders):
//  5 그림(조리대의 그림을 따라 친다, 순서 있음) · 6 연타(재료 하나가 아주 많다) · 7 Shift(두툼한 재료가 섞인다)
//  8 양손(왼손 세 키와 오른손 두세 키가 번갈아 나온다, 순서 있음)
// 고기·야채 구역에 똑같이 적용한다. 게임 중에 바뀌지 않는다.
public class OrderShape
{
    public const int SpecialStage = 4;
    public const int PictureStage = 5;
    public const int BurstStage = 6;
    public const int ThickStage = 7;
    public const int DuoStage = 8;

    private readonly Dictionary<IngredientData, int> amounts;
    private readonly HashSet<IngredientData> extras;
    private readonly List<IngredientData> sequence;
    private IReadOnlyDictionary<ZoneType, KeyPicture> pictures;
    private HashSet<IngredientData> thick;

    public int Stage { get; }
    public bool IsSpecial => Stage == SpecialStage;
    public IReadOnlyDictionary<IngredientData, int> Amounts => amounts;   // 샌드위치에 들어갈 재료 전체 (사이드 제외)
    public IReadOnlyCollection<IngredientData> Extras => extras;           // 3단계에서 레시피에 더해진 재료
    public bool IsExtra(IngredientData item) => extras.Contains(item);
    public IReadOnlyList<IngredientData> Sequence => sequence;             // 1·2단계: 넣는 순서(두 구역 모두). 순서 자유면 null
    public bool InOrder => sequence != null;
    public KeyPicture PictureIn(ZoneType zone) => pictures != null && pictures.TryGetValue(zone, out KeyPicture picture) ? picture : null;   // 이 조리대에 그릴 그림. 없으면 null
    public bool IsThick(IngredientData item) => thick != null && thick.Contains(item);   // Shift를 누른 채 넣어야 하는 두툼한 재료

    private OrderShape(int stage, Dictionary<IngredientData, int> amounts, HashSet<IngredientData> extras, List<IngredientData> sequence)
    {
        Stage = stage;
        this.amounts = amounts;
        this.extras = extras;
        this.sequence = sequence;
    }

    // 0단계: 레시피 그대로.
    public static OrderShape Recipe(SandwichRecipe recipe) =>
        new OrderShape(0, recipe.BuildRequiredAmounts(), new HashSet<IngredientData>(), null);

    // 5~8단계: 끝없는 배고픔의 라운드 주문. 무엇을 넣을지는 RoundOrders가 정해서 준다.
    public static OrderShape OfRound(int stage, Dictionary<IngredientData, int> amounts, List<IngredientData> sequence,
                                     IReadOnlyDictionary<ZoneType, KeyPicture> pictures, HashSet<IngredientData> thick) =>
        new OrderShape(stage, amounts, new HashSet<IngredientData>(), sequence) { pictures = pictures, thick = thick };

    // 단계에 맞는 주문을 만든다. openIn: 구역마다 지금 열린 칸의 재료 (3·4단계는 이 안에서만 고른다).
    // plan이 있으면 섞는 순서·더할 재료·스페셜의 재료를 키 연습 계획이 고르고, 없으면 완전 무작위.
    public static OrderShape Make(int stage, SandwichRecipe recipe, Func<ZoneType, IEnumerable<IngredientData>> openIn, OrderStageNumbers numbers,
                                  KeyPlan plan = null)
    {
        Dictionary<IngredientData, int> amounts = recipe.BuildRequiredAmounts();
        var extras = new HashSet<IngredientData>();
        List<IngredientData> sequence = null;

        switch (stage)
        {
            case 1:
                sequence = MakingZones.SelectMany(zone => Grouped(amounts, zone)).ToList();
                break;
            case 2:
                sequence = MakingZones.SelectMany(zone => plan != null ? plan.Mix(Grouped(amounts, zone)) : Shuffled(amounts, zone)).ToList();
                break;
            case 3:
                foreach (ZoneType zone in MakingZones)
                {
                    List<IngredientData> candidates = openIn(zone).Where(item => !amounts.ContainsKey(item)).ToList();
                    foreach (IngredientData item in PickKinds(candidates, RandomIn(numbers.ExtraKinds), plan))
                    {
                        amounts[item] = RandomIn(numbers.ExtraAmount);
                        extras.Add(item);
                    }
                }
                break;
            case SpecialStage:
                amounts = new Dictionary<IngredientData, int>();
                foreach (ZoneType zone in MakingZones)
                    AddSpecial(amounts, openIn(zone).ToList(), numbers, plan);
                break;
        }
        plan?.Count(amounts);
        return new OrderShape(Mathf.Clamp(stage, 0, SpecialStage), amounts, extras, sequence);
    }

    public static readonly ZoneType[] MakingZones = { ZoneType.Meat, ZoneType.Vegetable };

    // 1단계: 종류별로 한 줄씩. 고기 → 치즈, 야채 → 소스 순서이고, 같은 종류 안에서는 레시피 순서.
    private static IEnumerable<IngredientData> Grouped(Dictionary<IngredientData, int> amounts, ZoneType zone) =>
        amounts.Where(pair => pair.Key.Zone == zone)
               .OrderBy(pair => (int)pair.Key.Category)
               .SelectMany(pair => Enumerable.Repeat(pair.Key, pair.Value));

    // 2단계: 한 장씩 뒤섞는다. 1단계와 똑같이 나오면 다시 섞는다(몇 번만).
    private static IEnumerable<IngredientData> Shuffled(Dictionary<IngredientData, int> amounts, ZoneType zone)
    {
        List<IngredientData> grouped = Grouped(amounts, zone).ToList();
        List<IngredientData> mixed = grouped;
        for (int attempt = 0; attempt < 5 && mixed.SequenceEqual(grouped); attempt++)
            mixed = grouped.OrderBy(_ => Random.value).ToList();
        return mixed;
    }

    // 4단계: 열린 재료에서 종류를 고르고, 키 수 합을 종류마다 나눈다(한 종류 최소 1개).
    private static void AddSpecial(Dictionary<IngredientData, int> amounts, List<IngredientData> open, OrderStageNumbers numbers, KeyPlan plan)
    {
        List<IngredientData> kinds = PickKinds(open, RandomIn(numbers.SpecialKinds), plan);
        if (kinds.Count == 0)
            return;
        int keys = Mathf.Max(kinds.Count, RandomIn(numbers.SpecialKeys));
        if (plan != null)
        {
            foreach (KeyValuePair<IngredientData, int> pair in plan.SplitAmounts(kinds, keys))
                amounts[pair.Key] = pair.Value;
            return;
        }
        foreach (IngredientData kind in kinds)
            amounts[kind] = 1;
        for (int left = keys - kinds.Count; left > 0; left--)
            amounts[kinds[Random.Range(0, kinds.Count)]]++;
    }

    public static List<IngredientData> PickKinds(IEnumerable<IngredientData> from, int count, KeyPlan plan) =>
        plan != null ? plan.PickKinds(from, count) : from.OrderBy(_ => Random.value).Take(count).ToList();

    public static int RandomIn(Vector2Int range) => Random.Range(range.x, Mathf.Max(range.x, range.y) + 1);
}
