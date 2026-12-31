using System;
using System.Collections.Generic;
using System.Linq;

// 플레이어가 올린 스킬의 단계. 올린 것은 되돌리지 않는다. 무엇이 얼마나 좋아지는지와 남은 포인트는 ShopSkillRules가 안다.
public class ShopSkills
{
    private readonly Dictionary<string, int> levels = new Dictionary<string, int>();

    public ShopSkills() { }

    public ShopSkills(IEnumerable<ShopSaveData.Skill> saved)
    {
        foreach (ShopSaveData.Skill skill in saved)
            if (!string.IsNullOrEmpty(skill.id) && skill.level > 0)
                levels[skill.id] = skill.level;
    }

    public int LevelOf(string id) => levels.TryGetValue(id, out int level) ? level : 0;

    public void Raise(string id)
    {
        if (string.IsNullOrEmpty(id))
            throw new ArgumentException("스킬의 id가 비어 있다", nameof(id));
        levels[id] = LevelOf(id) + 1;
    }

    // 지금 규칙에 없는 스킬도 그대로 적는다. 나중에 다시 넣으면 이어진다
    public List<ShopSaveData.Skill> ToSaveData() => levels.Select(pair => new ShopSaveData.Skill { id = pair.Key, level = pair.Value }).ToList();
}
