using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 끝없는 배고픔 한 판에서 바뀌는 것: 경험치와 레벨, 가진 선물, 방패, 지금 라운드와 그 시간. 일반 C# 클래스(게임 중에 바뀌는 값).
// 목숨(배고픔 게이지)은 WitchHunger가, 주문과 진행은 PlaytestRun이 맡는다. 여기서는 "이 샌드위치가 몇 점인가"와 "무슨 선물을 내밀까"만 정한다.
// 점수 배수는 곱하지 않고 더한다: 여러 선물이 겹쳐도 갑자기 터무니없이 커지지 않게.
public class EndlessRun
{
    public const int OfferCount = 3;

    private readonly EndlessRules rules;
    public EndlessRules Rules => rules;
    private readonly Dictionary<GiftKind, int> gifts = new Dictionary<GiftKind, int>();   // 가진 선물과 레벨
    private readonly List<GiftKind> order = new List<GiftKind>();                         // 받은 순서 (화면에 보이는 순서)
    private readonly List<(GiftKind gift, float rate)> bonuses = new List<(GiftKind, float)>();
    private readonly List<GiftKind> offer = new List<GiftKind>();
    private float sandwichSeconds;   // 지금 샌드위치를 만들고 있는 시간
    private bool erased;             // 지금 샌드위치에서 한 번이라도 지웠다
    private List<int> lap;           // 이번 바퀴에 나올 라운드의 번호
    private int inLap;
    private float roundSeconds;      // 지금 라운드를 한 시간

    public int Level { get; private set; } = 1;
    public float Experience { get; private set; }
    public float Needed => rules.PointsAt(Level);
    public EndlessRound Round => rules.Rounds[lap[inLap]];
    public int RoundCount { get; private set; } = 1;   // 지금이 몇 번째 라운드인가
    public bool RoundOver => rules.Rounds.Count > 1 && roundSeconds >= rules.RoundSeconds;   // 시간이 다 됐다. 만들던 샌드위치를 보낸 뒤에 바꾼다
    public EndlessStage Stage => rules.StageAt(Level);
    public int Shields { get; private set; }
    public int ShieldsBroken { get; private set; }   // 지금까지 깨진 수. 화면이 새로 깨진 것을 안다
    public IReadOnlyList<GiftKind> Owned => order;
    public IReadOnlyList<GiftKind> Offer => offer;   // 지금 내미는 선물들. 비었으면 고르는 중이 아니다
    public bool Choosing => offer.Count > 0;
    public IReadOnlyList<(GiftKind gift, float rate)> LastBonuses => bonuses;   // 마지막 샌드위치의 점수를 바꾼 선물과 더해진 배수
    public float LastRate { get; private set; } = 1f;

    public EndlessRun(EndlessRules rules)
    {
        this.rules = rules;
        lap = Enumerable.Range(0, rules.Rounds.Count).ToList();
    }

    // 다음 라운드로. 첫 바퀴는 정해진 순서대로, 둘째 바퀴부터 섞는다. 같은 라운드가 이어지지 않게 한다.
    public void NextRound()
    {
        roundSeconds = 0f;
        RoundCount++;
        if (++inLap < lap.Count)
            return;
        int last = lap[^1];
        lap = lap.OrderBy(_ => Random.value).ToList();
        inLap = 0;
        if (lap[0] == last)
            (lap[0], lap[^1]) = (lap[^1], lap[0]);
    }

    public int LevelOf(GiftKind kind) => gifts.TryGetValue(kind, out int level) ? level : 0;
    public float DigestRate(float seconds) => rules.DigestAt(seconds) * Stage.Rule.DigestRate;

    private bool Has(GiftKind kind, out GiftLevel now)
    {
        int level = LevelOf(kind);
        now = level > 0 ? rules.Gift(kind).At(level) : default;
        return level > 0;
    }

    // ---------- 샌드위치 하나 ----------

    public void StartSandwich()
    {
        sandwichSeconds = 0f;
        erased = false;
    }

    public void Tick(float deltaTime)
    {
        sandwichSeconds += deltaTime;
        roundSeconds += deltaTime;
    }

    public void Erase() => erased = true;

    // 식기 전에: 지금 남은 온기 (0~1). 선물이 없으면 0
    public float Warmth => Has(GiftKind.WhileWarm, out GiftLevel warm) ? Mathf.Clamp01(1f - sandwichSeconds / Mathf.Max(0.01f, warm.need)) : 0f;

    // 조리대 하나를 Great로 확정했다. combo는 이번 것까지 센 수다.
    public void CountCombo(int combo)
    {
        if (Has(GiftKind.ComboShield, out GiftLevel shield) && combo > 0 && combo % Mathf.RoundToInt(shield.need) == 0)
            Shields = Mathf.Min(Shields + 1, Mathf.RoundToInt(shield.power));
    }

    // 틀린 재료를 방패로 막는다. 막았으면 gauge는 게이지에 더할 점수다.
    public bool BlockMistake(out int gauge)
    {
        gauge = 0;
        if (Shields == 0)
            return false;
        Shields--;
        ShieldsBroken++;
        if (Has(GiftKind.ShieldCrack, out GiftLevel crack))
            gauge = Mathf.RoundToInt(crack.power);
        return true;
    }

    // 라운드의 배수를 곱하고 선물을 더한 점수. fullness는 먹기 직전의 게이지(0~1)
    public int ScoreOf(int score, int stars, int combo, float fullness)
    {
        bonuses.Clear();
        if (Has(GiftKind.CarefulHands, out GiftLevel careful))
        {
            // 별을 잃은 채 안 지우고 넘긴 것은 꼼꼼하게 만든 것이 아니다
            if (erased)
                bonuses.Add((GiftKind.CarefulHands, -careful.need));
            else if (stars == PlaytestRules.MaxStars)
                bonuses.Add((GiftKind.CarefulHands, careful.power));
        }
        if (Has(GiftKind.WhileWarm, out GiftLevel warm) && Warmth > 0f)
            bonuses.Add((GiftKind.WhileWarm, warm.power * Warmth));
        if (Has(GiftKind.GrowingAppetite, out GiftLevel appetite) && combo >= rules.AppetiteCombo)
            bonuses.Add((GiftKind.GrowingAppetite, Mathf.Min(appetite.power, appetite.need * (combo / rules.AppetiteCombo))));
        if (Has(GiftKind.CliffEdge, out GiftLevel cliff) && fullness < cliff.need)
            bonuses.Add((GiftKind.CliffEdge, cliff.power));
        LastRate = Mathf.Max(0f, 1f + bonuses.Sum(b => b.rate));
        return Mathf.RoundToInt(score * Round.ScoreRate * LastRate);
    }

    // ---------- 경험치와 선물 ----------

    public void Earn(float points) => Experience += points;

    // 경험치가 찼으면 레벨을 올리고 선물을 내민다. 더 줄 선물이 없으면 레벨만 오른다. 올랐으면 참.
    public bool TryLevelUp()
    {
        if (!rules.GivesGifts || Experience < Needed)
            return false;
        Experience -= Needed;
        Level++;
        MakeOffer();
        return true;
    }

    // 셋 중 하나는 이미 가진 것이 나온다: 운이 나빠 못 키우는 일이 없게.
    private void MakeOffer()
    {
        offer.Clear();
        bool full = gifts.Count >= rules.MaxKinds;
        List<GiftKind> open = rules.Gifts
            .Where(g => LevelOf(g.Kind) < g.MaxLevel && (LevelOf(g.Kind) > 0 || !full))
            .Where(g => g.Kind != GiftKind.ShieldCrack || LevelOf(GiftKind.ComboShield) > 0)   // 방패가 없으면 쓸모가 없다
            .Select(g => g.Kind).OrderBy(_ => Random.value).ToList();
        int owned = open.FindIndex(k => LevelOf(k) > 0);
        if (owned >= 0)
        {
            offer.Add(open[owned]);
            open.RemoveAt(owned);
        }
        offer.AddRange(open.Take(OfferCount - offer.Count));
        for (int i = offer.Count - 1; i > 0; i--)   // 가진 것이 늘 첫 번째에 오지 않게 섞는다
        {
            int j = Random.Range(0, i + 1);
            (offer[i], offer[j]) = (offer[j], offer[i]);
        }
    }

    public bool Pick(int index)
    {
        if (index < 0 || index >= offer.Count)
            return false;
        GiftKind kind = offer[index];
        if (LevelOf(kind) == 0)
            order.Add(kind);
        gifts[kind] = LevelOf(kind) + 1;
        offer.Clear();
        return true;
    }

    // 화면에 쓸 설명. level은 1부터
    public string Describe(GiftKind kind, int level)
    {
        GiftLevel n = rules.Gift(kind).At(level);
        string key = $"gift.{kind}.text";
        return kind switch
        {
            GiftKind.CarefulHands => GameText.Get(key, 1f + n.power, 1f - n.need),
            GiftKind.WhileWarm => GameText.Get(key, 1f + n.power, n.need),
            GiftKind.ComboShield => GameText.Get(key, n.need, n.power),
            GiftKind.ShieldCrack => GameText.Get(key, n.power),
            GiftKind.GrowingAppetite => GameText.Get(key, rules.AppetiteCombo, n.need * 100f, n.power * 100f),
            _ => GameText.Get(key, n.need * 100f, 1f + n.power)
        };
    }

    public static string NameOf(GiftKind kind) => GameText.Get($"gift.{kind}.name");

    // 기록용: "WhileWarm2/ComboShield1"
    public override string ToString() => string.Join("/", order.Select(k => $"{k}{LevelOf(k)}"));
}
