using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 상대 요리사(스타카토)의 조리대에서 샌드위치가 만들어지는 모습. 보여 주기만 한다. 모형과 움직임은 내 조리대의 것(SandwichModel)을 그대로 쓴다.
// 얼마나 만들었는지는 FairDuel에서 읽는다: 재료가 하나씩 놓이고 → 점수가 오르기 바로 앞에 위 빵이 덮이고 → 오르는 순간 사라지고 새 빵이 놓인다.
// 재료의 가짓수는 점수와 상관없다. 메뉴는 정해 둔 것을 차례로 돌린다. 축제가 아니면 아무것도 하지 않는다. 이 물체의 자리와 크기가 샌드위치의 자리와 크기다.
public class RivalSandwichView : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;
    [SerializeField] private SandwichLook look;
    [Tooltip("이 메뉴를 차례로 만든다")]
    [SerializeField] private SandwichRecipe[] menu = Array.Empty<SandwichRecipe>();

    private readonly List<IngredientData> pieces = new List<IngredientData>();   // 지금 메뉴의 재료, 쌓는 순서
    private Dictionary<IngredientData, int> amounts;
    private FairDuel duel;
    private int making = -1;   // 몇 번째 샌드위치인지
    private SandwichModel model;
    private bool closed;

    private void LateUpdate()
    {
        FairDuel now = run.Duel;
        if (now == null || menu.Length == 0)
            return;
        if (now != duel || now.RivalMade != making)
            Swap(now);
        if (model == null || closed || now.Result != FairResult.None)
            return;

        // 덮는 시간을 빼고, 남은 시간을 재료의 수로 고르게 나눈다
        float closing = (look.DropSeconds + look.FoldSeconds + look.SettleSeconds) / now.RivalSeconds;
        float stacked = now.RivalProgress / Mathf.Max(0.01f, 1f - closing);
        if (stacked < 1f)
        {
            model.SyncFloating(pieces.GetRange(0, Mathf.Min(pieces.Count, (int)(stacked * (pieces.Count + 1)))));
            return;
        }
        model.Land(amounts, close: true);
        closed = true;
    }

    private void Swap(FairDuel now)
    {
        if (model != null)
            model.Vanish();
        model = null;
        closed = false;
        duel = now;
        making = now.RivalMade;
        if (making >= now.RivalSandwiches)
            return;
        SandwichRecipe recipe = menu[making % menu.Length];
        amounts = recipe.BuildRequiredAmounts();
        pieces.Clear();
        foreach (KeyValuePair<IngredientData, int> pair in amounts.OrderBy(pair => pair.Key.Zone).ThenBy(pair => look.Find(pair.Key)?.height ?? 0f))
            pieces.AddRange(Enumerable.Repeat(pair.Key, pair.Value));
        model = SandwichModel.Create(look, transform, new Sandwich(new SandwichOrder(0, recipe, Array.Empty<IngredientData>(), 0f)));
        model.Pop();
    }
}
