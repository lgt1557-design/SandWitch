using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 조리 직원 앞의 도마에서 샌드위치가 만들어지는 모습. 보여 주기만 한다. 모형과 움직임은 조리대의 것(SandwichModel)을 그대로 쓴다.
// 손님의 주문과 상관없이 늘 기본 레시피다: 빵이 놓이고 → 고기가 하나씩 떠올랐다가 쌓이고 → 야채와 소스가 떠올랐다가 쌓이고 → 위 빵이 덮인다. (예전 직원 도마, SandwichBoard의 Staff와 같은 방식)
// 덮는 것까지가 직원이 만드는 시간 안에 끝난다. 다 만들면 여기서는 사라지고, SandwichesView가 같은 자리에서 바의 쟁반 자리로 날린다.
public class StaffStackView : MonoBehaviour
{
    [SerializeField] private StaffCook cook;
    [SerializeField] private SandwichLook look;
    [Tooltip("늘 이 레시피로 보인다")]
    [SerializeField] private SandwichRecipe recipe;

    private readonly List<IngredientData> meat = new List<IngredientData>();    // 고기와 치즈, 쌓는 순서
    private readonly List<IngredientData> green = new List<IngredientData>();   // 야채와 소스, 쌓는 순서
    private Dictionary<IngredientData, int> amounts;
    private Dictionary<IngredientData, int> meatAmounts;
    private float closeSeconds;   // 야채가 떨어지기 시작해서 빵이 다 덮일 때까지
    private LunchGuest shown;
    private SandwichModel model;
    private bool meatDown, closed;

    private void Awake()
    {
        amounts = recipe.BuildRequiredAmounts();
        meatAmounts = amounts.Where(pair => pair.Key.Zone == ZoneType.Meat).ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (KeyValuePair<IngredientData, int> pair in amounts.OrderBy(pair => look.Find(pair.Key)?.height ?? 0f))
            (pair.Key.Zone == ZoneType.Meat ? meat : green).AddRange(Enumerable.Repeat(pair.Key, pair.Value));
        closeSeconds = green.Count * look.DropStagger + look.DropSeconds + look.FoldSeconds + look.SettleSeconds;
    }

    private void LateUpdate()
    {
        if (cook.Making != shown)
            Swap();
        if (model == null || closed)
            return;

        // 덮기 전까지의 시간을 재료의 수로 고르게 나눈다
        int all = meat.Count + green.Count;
        float busy = cook.MakingFor + cook.Left - closeSeconds;
        int count = cook.Left <= closeSeconds ? all : Mathf.Min(all, Mathf.FloorToInt(cook.MakingFor / busy * (all + 1)));
        if (!meatDown)
            model.SyncFloating(meat.GetRange(0, Mathf.Min(count, meat.Count)));
        if (!meatDown && count > meat.Count)
        {
            model.Land(meatAmounts, close: false);
            meatDown = true;
        }
        if (meatDown)
            model.SyncFloating(green.GetRange(0, count - meat.Count));
        if (cook.Left > closeSeconds)
            return;
        model.Land(amounts, close: true);
        closed = true;
    }

    private void Swap()
    {
        if (model != null)
        {
            if (cook.LastMade == shown)
                Destroy(model.gameObject);   // 같은 순간에 SandwichesView의 것이 이 자리에서 나타난다
            else
                model.Vanish();              // 만들다 놓았다
        }
        model = null;
        meatDown = closed = false;
        shown = cook.Making;
        if (shown == null)
            return;
        model = SandwichModel.Create(look, cook.Board, new Sandwich(new SandwichOrder(0, recipe, Array.Empty<IngredientData>(), 0f)));
        model.Pop();
    }
}
