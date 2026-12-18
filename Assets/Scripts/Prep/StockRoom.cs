using System.Collections.Generic;
using System.Linq;

// 재료 창고: 손질 전 재료(냉장고·냉동고), 손질을 마친 통(백업 냉장고), 빵. (기획서 4.5 저장 공간)
// 양만 안다. 손질도 화면도 모른다. 조리대 보충(BinCarrier)도 여기서 통을 꺼내 간다.
// 꺼낸 통과 직원이 손질하는 중인 재료의 자리는 일이 끝날 때까지 비워 둔다. 그래서 언제든 되돌려 놓을 수 있다.
public class StockRoom
{
    private readonly Dictionary<IngredientData, int> raw = new Dictionary<IngredientData, int>();
    private readonly Dictionary<IngredientData, List<int>> backup = new Dictionary<IngredientData, List<int>>();   // 통마다 담긴 장 수

    private readonly Dictionary<BreadData, int> bread = new Dictionary<BreadData, int>();

    public int BackupLimit { get; }
    public int BackupCount { get; private set; }
    public int TakenCount { get; private set; }   // 비워 둔 자리 (밖에 있는 통 + 직원이 손질하는 중인 재료)
    public int BackupSpace => BackupLimit - BackupCount - TakenCount;

    public StockRoom(int backupLimit)
    {
        BackupLimit = backupLimit;
    }

    public int RawOf(IngredientData ingredient) => raw.TryGetValue(ingredient, out int count) ? count : 0;

    public int BackupOf(IngredientData ingredient) =>
        backup.TryGetValue(ingredient, out List<int> bins) ? bins.Count : 0;

    // 백업 냉장고에 있는 이 재료의 장 수 합계.
    public int BackupUnitsOf(IngredientData ingredient) =>
        backup.TryGetValue(ingredient, out List<int> bins) ? bins.Sum() : 0;

    public int BreadOf(BreadData kind) => bread.TryGetValue(kind, out int count) ? count : 0;

    public void AddBread(BreadData kind, int count) => bread[kind] = BreadOf(kind) + count;

    // 주문 하나에 빵 하나가 빠진다.
    public void TakeBread(BreadData kind) => bread[kind] = BreadOf(kind) - 1;

    public void AddRaw(IngredientData ingredient, int count) => raw[ingredient] = RawOf(ingredient) + count;

    public bool TryTakeRaw(IngredientData ingredient)
    {
        int count = RawOf(ingredient);
        if (count <= 0)
            return false;
        raw[ingredient] = count - 1;
        return true;
    }

    // 손질을 마친 통 하나를 넣는다. 꽉 찼으면 false.
    public bool TryAddBackup(IngredientData ingredient, int units)
    {
        if (BackupSpace <= 0)
            return false;
        if (!backup.TryGetValue(ingredient, out List<int> bins))
            backup[ingredient] = bins = new List<int>();
        bins.Add(units);
        BackupCount++;
        return true;
    }

    // 보충하려고 통 하나를 꺼낸다. 먼저 넣은 것부터.
    public bool TryTakeBackup(IngredientData ingredient, out int units)
    {
        units = 0;
        if (BackupOf(ingredient) == 0)
            return false;
        units = backup[ingredient][0];
        backup[ingredient].RemoveAt(0);
        BackupCount--;
        TakenCount++;
        return true;
    }

    // 손질의 보조 재료(예: 마요)로 백업 냉장고의 통에서 양을 뺀다. 먼저 넣은 통부터, 빈 통은 치운다.
    // 있는 만큼만 뺀다. 뺀 양을 돌려준다.
    public int TakeUnits(IngredientData ingredient, int units)
    {
        if (!backup.TryGetValue(ingredient, out List<int> bins))
            return 0;
        int taken = 0;
        while (taken < units && bins.Count > 0)
        {
            int use = System.Math.Min(units - taken, bins[0]);
            bins[0] -= use;
            taken += use;
            if (bins[0] > 0)
                continue;
            bins.RemoveAt(0);
            BackupCount--;
        }
        return taken;
    }

    // 직원이 손질을 시작했다. 들어갈 자리 하나를 비워 둔다. 다 하면 ReturnBackup으로 넣는다.
    public void HoldSpace() => TakenCount++;

    // 꺼낸 통을 되돌려 놓는다.
    public void ReturnBackup(IngredientData ingredient, int units)
    {
        ReleaseTaken();
        TryAddBackup(ingredient, units);
    }

    // 꺼낸 통이 조리대에 합쳐졌다. 비워 둔 자리가 풀린다.
    public void ReleaseTaken() => TakenCount--;
}
