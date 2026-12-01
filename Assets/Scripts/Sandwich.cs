using System.Collections.Generic;

// 재료 키를 눌렀을 때의 결과.
// bool(성공/실패) 대신 enum을 쓰면 "왜 실패했는지"까지 알려줄 수 있다. → 알맞은 안내 문구를 띄울 수 있음
public enum AddResult
{
    Added,        // 넣었다
    EmptyBin,     // 그 칸에 배치된 재료가 없다
    OutOfStock,   // 통에 남은 재료가 없다 → "재료가 부족합니다."
    Finished      // 이미 완성된 샌드위치
}

// 재료 하나를 넣은 기록.
// Backspace로 되돌릴 때 "어디서 꺼냈는지" 알아야 제자리에 돌려줄 수 있다.
//  - 예약분에서 꺼냄 → 예약분으로 돌려줌
//  - 예약을 넘어서 통에서 직접 꺼냄 → 통으로 돌려줌
// readonly struct: 한 번 만들면 안 바뀌는 작은 값 묶음. (기록은 고칠 일이 없으니까)
public readonly struct PlacedIngredient
{
    public IngredientBin Bin { get; }
    public IngredientData Ingredient { get; }   // 넣던 순간의 재료 (통의 재료가 바뀌어도 기록은 그대로)
    public bool FromReservation { get; }

    public PlacedIngredient(IngredientBin bin, bool fromReservation)
    {
        Bin = bin;
        Ingredient = bin.Ingredient;
        FromReservation = fromReservation;
    }
}

// 조리대 위에서 만들어지고 있는 샌드위치 하나.
// 일반 C# 클래스다. (MonoBehaviour 아님 → 씬에 붙이지 않음, new로 만들지 않고 TryStart로 만든다)
//
// 기획서 4.3 "재료 예약(선차감)":
//  - 제조를 시작하는 순간 레시피만큼 통에서 뺀다.
//  - 돌려줄 양은 샌드위치 쪽이 기억한다. (통은 예약량을 따로 갖지 않는다)
//  → 이 샌드위치의 예약은 이 샌드위치가 가진다. ("정보는 주인이 가진다")
//
// 시간(Time.time)을 직접 읽지 않고 밖에서 받는다.
// 그러면 이 클래스는 Unity 없이도 동작해서 나중에 테스트 코드로 검사하기 쉽다.
public class Sandwich
{
    public SandwichRecipe Recipe { get; }
    public BreadData Bread { get; private set; }
    public float StartTime { get; }
    public bool IsFinished { get; private set; }

    // 아직 쓰지 않은 예약분: 통 → 남은 예약 장 수
    private readonly Dictionary<IngredientBin, int> reservedLeft = new Dictionary<IngredientBin, int>();

    // 공중에 떠 있는(확정 전) 재료. 넣은 순서대로 쌓이고, 되돌릴 때는 맨 끝(마지막에 넣은 것)부터 뺀다.
    private readonly List<PlacedIngredient> floating = new List<PlacedIngredient>();

    // Enter로 확정되어 빵 위에 쌓인 재료: 재료 → 장 수
    private readonly Dictionary<IngredientData, int> confirmed = new Dictionary<IngredientData, int>();

    // 밖에서는 읽기 전용으로만 보여준다.
    public IReadOnlyList<PlacedIngredient> Floating => floating;
    public IReadOnlyDictionary<IngredientData, int> Confirmed => confirmed;

    // private 생성자: 밖에서 new Sandwich(...)를 못 한다.
    // 반드시 TryStart를 거치게 해서 "예약 없이 시작된 샌드위치"가 생기지 않게 막는다.
    private Sandwich(SandwichRecipe recipe, float startTime)
    {
        Recipe = recipe;
        StartTime = startTime;
    }

    // 제조 시작 + 예약. 성공하면 샌드위치를, 실패하면 null과 이유를 돌려준다.
    // static: 샌드위치가 아직 없을 때 부르는 메서드라 객체 없이 Sandwich.TryStart(...)로 부른다.
    public static Sandwich TryStart(SandwichRecipe recipe, PrepTable prepTable, float startTime, out string failReason)
    {
        // 1단계: 확인만 한다. 하나라도 모자라면 아무것도 빼지 않고 끝낸다.
        // (확인하면서 바로 빼면, 3번째 재료에서 실패했을 때 1·2번째를 다시 돌려줘야 해서 복잡해진다)
        var needs = new Dictionary<IngredientBin, int>();

        foreach (KeyValuePair<IngredientData, int> pair in recipe.BuildRequiredAmounts())
        {
            IngredientData ingredient = pair.Key;
            int amount = pair.Value;
            IngredientZone zone = prepTable.GetZone(ingredient.Zone);

            if (!zone.TryGetBinOf(ingredient, out IngredientBin bin))
            {
                failReason = $"{ingredient.DisplayName} 통이 조리대에 없습니다.";
                return null;
            }

            if (bin.Remaining < amount)
            {
                failReason = $"재료가 부족합니다. ({ingredient.DisplayName} 필요 {amount}, 남은 양 {bin.Remaining})";
                return null;
            }

            needs[bin] = amount;
        }

        // 2단계: 전부 충분하다는 걸 확인했으니 실제로 뺀다.
        var sandwich = new Sandwich(recipe, startTime);
        foreach (KeyValuePair<IngredientBin, int> pair in needs)
        {
            pair.Key.TryTake(pair.Value);
            sandwich.reservedLeft[pair.Key] = pair.Value;
        }

        failReason = null;
        return sandwich;
    }

    public void SetBread(BreadData bread)
    {
        if (!IsFinished)
            Bread = bread;
    }

    // 재료 키 한 번 = 한 장. 예약분이 있으면 예약분에서, 없으면 통에서 직접 꺼낸다.
    public AddResult TryAdd(IngredientBin bin)
    {
        if (IsFinished)
            return AddResult.Finished;

        if (!bin.HasIngredient)
            return AddResult.EmptyBin;

        // 예약분이 남아 있으면 거기서 쓴다. (통의 남은 양은 이미 빠져 있으므로 건드리지 않음)
        if (reservedLeft.TryGetValue(bin, out int left) && left > 0)
        {
            reservedLeft[bin] = left - 1;
            floating.Add(new PlacedIngredient(bin, fromReservation: true));   // 이름 붙인 인자: 무슨 값인지 읽기 쉽게
            return AddResult.Added;
        }

        // 예약보다 더 넣거나, 주문에 없는 재료 → 통에서 직접 꺼낸다.
        if (bin.TryTake(1))
        {
            floating.Add(new PlacedIngredient(bin, fromReservation: false));
            return AddResult.Added;
        }

        return AddResult.OutOfStock;
    }

    // Backspace: 확정 전(떠 있는) 재료 중 마지막 하나를 되돌린다. 되돌릴 게 없으면 false.
    public bool Undo()
    {
        if (IsFinished || floating.Count == 0)
            return false;

        int lastIndex = floating.Count - 1;
        PlacedIngredient last = floating[lastIndex];
        floating.RemoveAt(lastIndex);

        if (last.FromReservation)
            reservedLeft[last.Bin] += 1;   // 예약분으로 돌려준다 (통은 그대로)
        else
            last.Bin.Return(1);            // 통에서 꺼냈던 것은 통으로

        return true;
    }

    // Enter: 떠 있는 재료를 빵 위에 쌓는다. 이후에는 되돌릴 수 없다.
    public void ConfirmZone()
    {
        foreach (PlacedIngredient placed in floating)
        {
            confirmed.TryGetValue(placed.Ingredient, out int count);
            confirmed[placed.Ingredient] = count + 1;
        }

        floating.Clear();
    }

    // 완성. 쓰지 않은 예약분을 통에 돌려준다. (기획서: 예약보다 적게 넣고 완성하면 남은 예약분은 통으로)
    public void Finish()
    {
        if (IsFinished)
            return;

        ConfirmZone();   // 안전장치: 혹시 떠 있는 재료가 남아 있으면 확정

        foreach (KeyValuePair<IngredientBin, int> pair in reservedLeft)
            pair.Key.Return(pair.Value);

        reservedLeft.Clear();
        IsFinished = true;
    }

    // 확정 + 떠 있는 재료를 합친 개수. 주문서의 ●○ 표시에 쓴다. (키를 누르는 순간 아이콘이 밝아지므로)
    public Dictionary<IngredientData, int> CountAll()
    {
        var counts = new Dictionary<IngredientData, int>(confirmed);   // confirmed를 복사해서 시작

        foreach (PlacedIngredient placed in floating)
        {
            counts.TryGetValue(placed.Ingredient, out int count);
            counts[placed.Ingredient] = count + 1;
        }

        return counts;
    }
}
