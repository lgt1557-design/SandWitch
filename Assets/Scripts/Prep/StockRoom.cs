using System.Collections.Generic;

// 재료 창고: 손질 전 재료(냉장고·냉동고)와 손질을 마친 통(백업 냉장고). (기획서 4.5 저장 공간)
// 양만 안다. 손질도 화면도 모른다. 조리대 보충(다음 단계)도 여기서 통을 꺼내 간다.
public class StockRoom
{
    private readonly Dictionary<IngredientData, int> raw = new Dictionary<IngredientData, int>();
    private readonly Dictionary<IngredientData, List<int>> backup = new Dictionary<IngredientData, List<int>>();   // 통마다 담긴 장 수

    public int BackupLimit { get; }
    public int BackupCount { get; private set; }

    public StockRoom(int backupLimit)
    {
        BackupLimit = backupLimit;
    }

    public int RawOf(IngredientData ingredient) => raw.TryGetValue(ingredient, out int count) ? count : 0;

    public int BackupOf(IngredientData ingredient) =>
        backup.TryGetValue(ingredient, out List<int> bins) ? bins.Count : 0;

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
        if (BackupCount >= BackupLimit)
            return false;
        if (!backup.TryGetValue(ingredient, out List<int> bins))
            backup[ingredient] = bins = new List<int>();
        bins.Add(units);
        BackupCount++;
        return true;
    }
}
