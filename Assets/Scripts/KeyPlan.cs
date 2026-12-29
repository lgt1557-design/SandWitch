using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

// 키 연습 규칙의 수치 (기획서 3.3). 플레이 테스트로 바꾸므로 데이터 에셋에 둔다. 모두 TODO(임시)
[Serializable]
public class KeyPlanNumbers
{
    [Tooltip("끄면 예전처럼 완전 무작위로 주문을 만든다 (비교용)")]
    [SerializeField] private bool on = true;
    [Tooltip("새로 열린 칸들이 구역마다 전체 키에서 차지할 몫. 나머지 칸은 남은 몫을 똑같이 나눈다")]
    [SerializeField, Range(0f, 1f)] private float newKeyShare = 0.4f;
    [Tooltip("이만큼 가까우면 '근처 키' (키 한 칸 = 1)")]
    [SerializeField, Min(0f)] private float nearDistance = 1.6f;
    [Tooltip("섞인 순서: 새 키로 옮겨 가면 그 근처에서 모두 몇 번 치고 떠나는가")]
    [SerializeField, Min(1)] private int stayKeys = 3;
    [Tooltip("섞인 순서: 같은 키를 이어서 치는 최대 횟수 (다른 재료가 남아 있을 때)")]
    [SerializeField, Min(1)] private int maxRepeat = 2;
    [Tooltip("재료를 고를 때 먼 키를 꺼리는 정도 (키 한 칸마다). 크면 덜 뛰지만 덜 골고루 나온다")]
    [SerializeField, Min(0f)] private float farPenalty = 0.15f;
    [Tooltip("스페셜: 재료 하나의 최대 개수")]
    [SerializeField, Min(1)] private int maxPerKind = 2;

    [Tooltip("앞으로 낼 키 몇 개까지 보고 모자람을 재는가 (구역 하나쯤)")]
    [SerializeField, Min(0f)] private float lookAhead = 10f;
    [Tooltip("모자람이 비슷한 키끼리 무작위로 섞는 정도. 0이면 늘 가장 덜 나온 키")]
    [SerializeField, Min(0f)] private float noise = 0.4f;
    [Tooltip("메뉴는 무작위 후보 몇 개 중에서 고르는가. 1이면 완전 무작위")]
    [SerializeField, Min(1)] private int recipeSamples = 3;

    public bool On => on;
    public float LookAhead => lookAhead;
    public float Noise => noise;
    public int RecipeSamples => recipeSamples;
    public float NewKeyShare => newKeyShare;
    public float NearDistance => nearDistance;
    public int StayKeys => stayKeys;
    public int MaxRepeat => maxRepeat;
    public float FarPenalty => farPenalty;
    public int MaxPerKind => maxPerKind;
}

// 키 연습 계획: 한 판 동안 어느 키를 몇 번 냈는지 세고, 다음 주문에 무엇을 넣을지 고른다. 일반 C# 클래스(게임 중에 바뀌는 값).
//  - 새로 열린 칸은 정한 몫(40%)만큼, 나머지 칸은 골고루 나오게: 목표보다 덜 나온 키일수록 먼저 고른다.
//  - 키가 멀리 뛰지 않게: 새 키로 갔으면 그 근처에서 몇 번 더 친 뒤 떠난다.
// 주문의 모양(단계)은 OrderShape가 정하고, 여기서는 "어느 재료를, 어떤 순서로"만 정한다.
public class KeyPlan
{
    private readonly KeyPlanNumbers numbers;
    private readonly IReadOnlyDictionary<IngredientData, Key> keys;
    private readonly HashSet<IngredientData> newItems;
    private readonly Dictionary<IngredientData, int> counts;
    private readonly Dictionary<ZoneType, int> totals = new Dictionary<ZoneType, int>();
    private readonly Dictionary<IngredientData, float> shares = new Dictionary<IngredientData, float>();

    // keys: 열린 칸의 재료와 그 키 (두 구역 모두). newItems: 이번에 새로 열린 칸의 재료 (튜토리얼은 비어 있음)
    public KeyPlan(KeyPlanNumbers numbers, IReadOnlyDictionary<IngredientData, Key> keys, IEnumerable<IngredientData> newItems)
    {
        this.numbers = numbers;
        this.keys = keys;
        this.newItems = new HashSet<IngredientData>(newItems);
        counts = keys.Keys.ToDictionary(item => item, _ => 0);

        foreach (IGrouping<ZoneType, IngredientData> zone in keys.Keys.GroupBy(item => item.Zone))
        {
            totals[zone.Key] = 0;
            int fresh = zone.Count(IsNew);
            int rest = zone.Count() - fresh;
            float newShare = fresh == 0 ? 0f : rest == 0 ? 1f : numbers.NewKeyShare;
            foreach (IngredientData item in zone)
                shares[item] = IsNew(item) ? newShare / fresh : (1f - newShare) / rest;
        }
    }

    public bool IsNew(IngredientData item) => newItems.Contains(item);

    // 이 주문에 들어간 만큼 센다.
    public void Count(IReadOnlyDictionary<IngredientData, int> amounts) => Count(amounts, 1);

    // 만들어 보았지만 내지 않은 주문: 센 것을 되돌린다.
    public void TakeBack(IReadOnlyDictionary<IngredientData, int> amounts) => Count(amounts, -1);

    private void Count(IReadOnlyDictionary<IngredientData, int> amounts, int sign)
    {
        foreach (KeyValuePair<IngredientData, int> pair in amounts)
        {
            if (!counts.ContainsKey(pair.Key))
                continue;
            counts[pair.Key] += sign * pair.Value;
            totals[pair.Key.Zone] += sign * pair.Value;
        }
    }

    // 목표보다 몇 번 덜 나왔나. planned: 지금 만드는 주문에 이미 넣기로 한 개수
    private float Need(IngredientData item, int planned = 0) =>
        shares.TryGetValue(item, out float share)
            ? share * (totals[item.Zone] + numbers.LookAhead) - counts[item] - planned
            : 0f;

    // 무작위 후보 몇 개 가운데 덜 나온 키를 가장 많이 쓰는 메뉴.
    public SandwichRecipe PickRecipe(IReadOnlyList<SandwichRecipe> menu) =>
        menu.OrderBy(_ => Random.value).Take(numbers.RecipeSamples)
            .OrderByDescending(recipe => recipe.Items.Where(item => item.Ingredient != null)
                                               .Sum(item => Need(item.Ingredient) * item.Amount))
            .First();

    // 종류 고르기: 덜 나온 키부터. 두 번째부터는 이미 고른 키에서 먼 것을 꺼린다. 가까운 것끼리 이어지게 줄을 세워 돌려준다.
    public List<IngredientData> PickKinds(IEnumerable<IngredientData> from, int count)
    {
        List<IngredientData> left = from.ToList();
        var picked = new List<IngredientData>();
        while (picked.Count < count && left.Count > 0)
        {
            IngredientData best = left
                .OrderByDescending(item => Need(item) + Random.value * numbers.Noise
                                           - (picked.Count == 0 ? 0f : numbers.FarPenalty * picked.Min(p => Distance(p, item))))
                .First();
            picked.Add(best);
            left.Remove(best);
        }
        return InWalkingOrder(picked);
    }

    // 개수 나누기: 종류마다 하나씩 준 뒤, 덜 나온 키부터 하나씩 더 준다. 한 종류는 MaxPerKind까지라서 합이 keyCount보다 적을 수 있다.
    public Dictionary<IngredientData, int> SplitAmounts(IReadOnlyList<IngredientData> kinds, int keyCount)
    {
        Dictionary<IngredientData, int> amounts = kinds.ToDictionary(kind => kind, _ => 1);
        for (int left = keyCount - kinds.Count; left > 0; left--)
        {
            List<IngredientData> open = kinds.Where(kind => amounts[kind] < numbers.MaxPerKind).ToList();
            if (open.Count == 0)
                break;
            amounts[open.OrderByDescending(kind => Need(kind, amounts[kind]) + Random.value * numbers.Noise).First()]++;
        }
        return amounts;
    }

    // 섞인 순서(2단계): 무작위로 섞되 멀리 뛰는 것을 줄인다.
    //  - 새 키로 옮겨 갔으면 근처에서 모두 StayKeys번 친 뒤 떠난다.
    //  - 그 밖에는 무작위 후보 둘 중 가까운 쪽으로 간다.
    //  - 같은 키는 MaxRepeat번까지만 잇는다. 안 그러면 가까운 것만 고르다 "햄햄햄햄"이 되어 섞은 뜻이 없어진다.
    public List<IngredientData> Mix(IEnumerable<IngredientData> items)
    {
        List<IngredientData> left = items.OrderBy(_ => Random.value).ToList();
        var mixed = new List<IngredientData>();
        int stayed = 0;   // 새 키 근처에서 이어서 친 수. 0이면 익숙한 곳
        while (left.Count > 0)
        {
            IngredientData last = mixed.Count > 0 ? mixed[mixed.Count - 1] : null;
            List<IngredientData> open = left.Where(item => !WouldRepeatTooMuch(mixed, item)).ToList();
            if (open.Count == 0)
                open = left;

            IngredientData next = null;
            if (last != null && stayed > 0 && stayed < numbers.StayKeys)
                next = open.Where(item => Distance(last, item) <= numbers.NearDistance)
                           .OrderBy(_ => Random.value).FirstOrDefault();
            bool stays = next != null;
            if (next == null)
                next = last == null ? open[0]
                    : open.OrderBy(_ => Random.value).Take(2).OrderBy(item => Distance(last, item)).First();

            stayed = stays ? stayed + 1 : IsNew(next) ? 1 : 0;
            mixed.Add(next);
            left.Remove(next);
        }
        return mixed;
    }

    private bool WouldRepeatTooMuch(List<IngredientData> mixed, IngredientData item)
    {
        if (mixed.Count < numbers.MaxRepeat)
            return false;
        for (int i = mixed.Count - numbers.MaxRepeat; i < mixed.Count; i++)
            if (mixed[i] != item)
                return false;
        return true;
    }

    // 왼쪽 끝에서 시작해 가장 가까운 키로 이어 간다. 순서 자유 주문은 보통 주문서 위에서부터 치므로 줄 순서가 곧 치는 순서다.
    private List<IngredientData> InWalkingOrder(List<IngredientData> kinds)
    {
        var left = new List<IngredientData>(kinds);
        var ordered = new List<IngredientData>();
        while (left.Count > 0)
        {
            IngredientData next = ordered.Count == 0
                ? left.OrderBy(item => TypingKeyLayout.Position(keys[item]).x).First()
                : left.OrderBy(item => Distance(ordered[ordered.Count - 1], item)).First();
            ordered.Add(next);
            left.Remove(next);
        }
        return ordered;
    }

    private float Distance(IngredientData a, IngredientData b) =>
        keys.TryGetValue(a, out Key from) && keys.TryGetValue(b, out Key to)
            ? Vector2.Distance(TypingKeyLayout.Position(from), TypingKeyLayout.Position(to))
            : 0f;
}
