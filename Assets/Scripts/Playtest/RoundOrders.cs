using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

// 끝없는 배고픔의 라운드에만 나오는 주문을 만든다: 그림 · 연타 · Shift · 양손. 고기와 야채 조리대에 하나씩 같은 종류로 낸다.
// 보통 주문(0~4단계)은 OrderShape.Make가 만든다.
public class RoundOrders
{
    private const int BurstKinds = 3;    // 많이 넣는 재료 하나 + 다른 재료 둘
    private const int ThickKinds = 2;    // 두툼한 재료의 종류
    private const int PlainKinds = 2;    // 같이 넣는 보통 재료의 종류
    private const int DuoTurns = 2;      // 왼손과 오른손이 번갈아 나오는 횟수

    private KeyPicture lastPicture;   // 같은 그림이 이어서 나오지 않게

    // keys: 열린 칸의 재료와 그 키 (두 조리대 모두). plan: 키 연습 계획. 없으면 완전 무작위
    public OrderShape Make(int stage, EndlessRound round, IReadOnlyDictionary<IngredientData, Key> keys, KeyPlan plan)
    {
        var amounts = new Dictionary<IngredientData, int>();
        List<IngredientData> sequence = stage is OrderShape.PictureStage or OrderShape.DuoStage ? new List<IngredientData>() : null;
        var pictures = new Dictionary<ZoneType, KeyPicture>();
        var thick = new HashSet<IngredientData>();
        foreach (ZoneType zone in OrderShape.MakingZones)
        {
            List<IngredientData> open = keys.Keys.Where(item => item.Zone == zone).ToList();
            switch (stage)
            {
                case OrderShape.PictureStage:
                    KeyPicture picture = PickPicture(round.Pictures, open.Select(item => keys[item]).ToList());
                    pictures[zone] = picture;
                    AddInOrder(picture.Keys);
                    break;
                case OrderShape.DuoStage:
                    List<string> left = Shuffled(round.LeftRuns), right = Shuffled(round.RightRuns);
                    for (int i = 0; i < DuoTurns; i++)
                        AddInOrder(TypingKeyLayout.Parse(left[i] + right[i]));
                    break;
                case OrderShape.BurstStage:
                    List<IngredientData> kinds = OrderShape.PickKinds(open, BurstKinds, plan);
                    int burst = Random.Range(0, kinds.Count);
                    for (int i = 0; i < kinds.Count; i++)
                        amounts[kinds[i]] = OrderShape.RandomIn(i == burst ? round.BurstAmount : round.SmallAmount);
                    break;
                case OrderShape.ThickStage:
                    List<IngredientData> big = OrderShape.PickKinds(open.Where(item => round.CanBeThick(keys[item])), ThickKinds, plan);
                    thick.UnionWith(big);
                    foreach (IngredientData item in big.Concat(OrderShape.PickKinds(open.Except(big), PlainKinds, plan)))
                        amounts[item] = OrderShape.RandomIn(round.SmallAmount);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(stage), stage, "라운드 주문이 아닙니다.");
            }

            void AddInOrder(IEnumerable<Key> typed)
            {
                foreach (Key key in typed)
                {
                    IngredientData item = open.First(other => keys[other] == key);
                    amounts.TryGetValue(item, out int count);   // 같은 키가 또 나올 수 있다: 닫히는 그림의 처음 키, 양손의 두 번 치는 키
                    amounts[item] = count + 1;
                    sequence.Add(item);
                }
            }
        }
        plan?.Count(amounts);
        return OrderShape.OfRound(stage, amounts, sequence, pictures, thick);
    }

    private static List<string> Shuffled(IEnumerable<string> runs) => runs.OrderBy(_ => Random.value).ToList();

    private KeyPicture PickPicture(IReadOnlyList<KeyPicture> pictures, ICollection<Key> open) =>
        lastPicture = pictures.Where(picture => picture.Keys.All(open.Contains))
                              .OrderBy(picture => picture == lastPicture ? 1f : Random.value).First();
}
