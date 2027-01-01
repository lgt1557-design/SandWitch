using System;
using System.Collections.Generic;
using System.Linq;

// 가게의 재료: 아직 안 썬 덩어리, 조리대에 있는 썬 재료, 그 가운데 들어온 주문에 맡긴 양. 개수 제한은 없다. 일반 C# 클래스(게임 중에 바뀌는 값).
// 재료는 IngredientData의 id로 적는다. ShopProgress가 가지고 함께 저장한다. 맡긴 양은 영업 중에만 있어서 저장하지 않는다.
public class LunchStock
{
    private class Pile
    {
        public int Chunks;
        public int Slices;
        public int Held;
    }

    private readonly Dictionary<string, Pile> piles = new Dictionary<string, Pile>();

    public event Action Changed;

    public bool IsEmpty => piles.Count == 0;   // 재료를 한 번도 가진 적이 없다. 다 쓴 것과 다르다
    public bool HasHad(IngredientData item) => piles.ContainsKey(item.Id);   // 가진 적이 있다. 다 썼어도 참이다
    public int ChunksOf(IngredientData item) => piles.TryGetValue(item.Id, out Pile pile) ? pile.Chunks : 0;
    public int SlicesOf(IngredientData item) => piles.TryGetValue(item.Id, out Pile pile) ? pile.Slices : 0;
    public int FreeOf(IngredientData item) => piles.TryGetValue(item.Id, out Pile pile) ? pile.Slices - pile.Held : 0;   // 새 주문에 쓸 수 있는 양
    public bool CanMake(IReadOnlyDictionary<IngredientData, int> amounts) => amounts.All(pair => FreeOf(pair.Key) >= pair.Value);
    public bool HasFor(IReadOnlyDictionary<IngredientData, int> amounts) => amounts.All(pair => SlicesOf(pair.Key) >= pair.Value);   // 맡아 둔 것까지 센다

    public bool HasMixFor(IngredientData item) => !item.NeedsMix || FreeOf(item.MixWith) >= item.MixAmount;   // 손질할 때 섞을 재료가 있다

    public LunchStock() { }

    public LunchStock(IEnumerable<ShopSaveData.Ingredient> saved)
    {
        foreach (ShopSaveData.Ingredient item in saved)
            piles[item.id] = new Pile { Chunks = Math.Max(0, item.chunks), Slices = Math.Max(0, item.slices) };
    }

    public List<ShopSaveData.Ingredient> ToSaveData() =>
        piles.Select(pair => new ShopSaveData.Ingredient { id = pair.Key, chunks = pair.Value.Chunks, slices = pair.Value.Slices }).ToList();

    public void Add(IngredientData item, int chunks, int slices)
    {
        Pile pile = PileOf(item);
        pile.Chunks += chunks;
        pile.Slices += slices;
        Changed?.Invoke();
    }

    // 덩어리 하나를 다 썰었다. 덩어리가 없으면 아무것도 바꾸지 않고 false.
    public bool TrySlice(IngredientData item, int slices)
    {
        if (ChunksOf(item) == 0)
            return false;
        Add(item, -1, slices);
        return true;
    }

    // 주문이 들어올 때 맡기고, 손님이 그냥 떠나면 돌려주고, 다 만들면 쓴다.
    public void Hold(IReadOnlyDictionary<IngredientData, int> amounts) => Move(amounts, held: 1, slices: 0);
    public void Release(IReadOnlyDictionary<IngredientData, int> amounts) => Move(amounts, held: -1, slices: 0);
    public void Use(IReadOnlyDictionary<IngredientData, int> amounts) => Move(amounts, held: -1, slices: -1);

    private void Move(IReadOnlyDictionary<IngredientData, int> amounts, int held, int slices)
    {
        foreach (KeyValuePair<IngredientData, int> pair in amounts)
        {
            Pile pile = PileOf(pair.Key);
            pile.Held += held * pair.Value;
            pile.Slices += slices * pair.Value;
        }
        Changed?.Invoke();
    }

    private Pile PileOf(IngredientData item)
    {
        if (!piles.TryGetValue(item.Id, out Pile pile))
            piles[item.Id] = pile = new Pile();
        return pile;
    }
}
