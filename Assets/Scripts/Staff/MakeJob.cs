using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 직원의 제조·포장: 구역의 맨 앞 샌드위치를 맡아 만들고 다음 칸으로 보낸다. (기획서 4.3 직원의 제조)
// 손동작은 흉내 내지 않는다. 시간이 다 되면 정확도로 결과를 정해 한 번에 넣고, 플레이어의 Enter와 똑같이 확정한다.
public class MakeJob : StaffJob
{
    private readonly StaffMember member;
    private readonly MakingStation station;
    private readonly MakingLine line;
    private readonly StaffRules rules;
    private float workLeft;
    private float workTotal = 1f;

    public ZoneType Zone => station.Zone.Type;
    // 지금 맡은 샌드위치를 얼마나 만들었나 (0~1). 도마 위 모형이 재료를 하나씩 띄우는 데 쓴다
    public float Progress => station.Current == null ? 0f : Mathf.Clamp01(1f - workLeft / workTotal);

    public MakeJob(StaffMember member, MakingStation station, MakingLine line, StaffRules rules, Transform spot)
    {
        this.member = member;
        this.station = station;
        this.line = line;
        this.rules = rules;
        GoTo(spot);
        Label = $"{NameOf(Zone)} 만들기";
    }

    // 다음 칸이 꽉 찼거나 재료가 모자라면 시작하지 않는다. 가 봐야 서 있기만 한다.
    public static bool CanStart(MakingStation station, MakingLine line)
    {
        Sandwich next = station.Queue.FirstUnclaimed();
        return next != null && line.CanSendOn(station.Zone.Type, next, out _) && next.CanReserve(station.Zone, out _);
    }

    public override bool Work(float seconds)
    {
        // 이미 맡은 것이 있으면 다 만들어 두고 못 보낸 것이다. 바로 보낸다.
        if (station.Current == null)
        {
            // 걸어오는 사이 플레이어가 맡았거나 재료가 떨어졌으면 다른 일을 찾는다.
            if (!CanStart(station, line) || !station.TryClaim(Time.time, out _))
                return true;
            workLeft = rules.MakeSecondsOf(Zone) / member.Data.Speed;
            workTotal = Mathf.Max(0.01f, workLeft);
            Label = $"#{station.Current.Order.Number} {NameOf(Zone)} 만드는 중";
        }

        workLeft -= seconds;
        if (workLeft > 0f)
            return false;

        // 다음 칸이 꽉 찼으면 도마에 그대로 두고 다른 일을 한다. 자리가 나면 돌아와서 보낸다.
        if (line.CanSendOn(Zone, station.Current, out _))
        {
            PlaceIngredients(station.Current, station.Zone, member.Data.Accuracy);
            line.SendOn(Zone, station.Submit(member.Data.DisplayName, Time.time, out _));
        }
        return true;
    }

    public override void Cancel() => station.Abandon();

    // 주문대로 넣되, 카테고리마다 정확도만큼만 맞는다. 틀리면 재료 하나를 빼거나 더 넣는다. (구현 중 결정 2026-12-16)
    private static void PlaceIngredients(Sandwich sandwich, IngredientZone zone, float accuracy)
    {
        foreach (var category in sandwich.RequiredIn(zone.Type).GroupBy(pair => pair.Key.Category))
        {
            Dictionary<IngredientData, int> amounts = category.ToDictionary(pair => pair.Key, pair => pair.Value);
            if (Random.value >= accuracy)
            {
                IngredientData wrong = amounts.Keys.ElementAt(Random.Range(0, amounts.Count));
                bool hasSpare = zone.TryGetBinOf(wrong, out IngredientBin bin) && bin.Has(1);   // 예약한 양은 이미 통에서 빠져 있다
                amounts[wrong] += hasSpare && Random.value < 0.5f ? 1 : -1;
            }

            foreach (KeyValuePair<IngredientData, int> pair in amounts)
                if (zone.TryGetBinOf(pair.Key, out IngredientBin bin))
                    for (int i = 0; i < pair.Value; i++)
                        sandwich.TryAdd(bin);
        }
    }

    private static string NameOf(ZoneType zone) => zone switch
    {
        ZoneType.Meat => "고기",
        ZoneType.Vegetable => "야채",
        _ => "포장"
    };
}
