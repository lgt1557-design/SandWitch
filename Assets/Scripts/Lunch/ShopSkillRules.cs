using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 스킬이 바꾸는 것. 새 것을 더하면 그 값을 읽는 곳에서 ShopDay.SkillOf(또는 LunchRun.SkillOf)를 부른다. 에셋에 번호로 적히므로 끝에만 더한다
public enum ShopSkill { Carry, ExtraSlices, Tip, Prep, Walk, Patience, Shopping, Fame, Welcome, Takeout }

// 스킬 하나: 단계마다의 값. 이름과 설명은 번역표의 skill.{id}.name, .text, .value
[Serializable]
public class ShopSkillData
{
    [Tooltip("저장 파일에 적히므로 바꾸지 않는다")]
    [SerializeField] private string id;
    [SerializeField] private ShopSkill kind;
    [SerializeField] private Sprite icon;
    [Tooltip("하나도 올리지 않았을 때의 값")]
    [SerializeField] private float atStart;
    [Tooltip("올릴 때마다의 값. 더하는 만큼이 아니라 그 단계의 값이다. 칸의 수가 올릴 수 있는 횟수다")]
    [SerializeField] private float[] amounts = Array.Empty<float>();
    [Tooltip("화면에는 값에 이것을 곱해 적는다. 비율이면 100")]
    [SerializeField, Min(0.01f)] private float shownAs = 1f;

    public string Id => id;
    public ShopSkill Kind => kind;
    public Sprite Icon => icon;
    public int MaxLevel => amounts.Length;
    public string Name => GameText.Get($"skill.{id}.name");
    public string Description => GameText.Get($"skill.{id}.text");

    public float AmountAt(int level) => level <= 0 ? atStart : amounts[Mathf.Min(level, MaxLevel) - 1];

    // 그 단계에서 무엇이 되나. "6장 더"
    public string ValueAt(int level)
    {
        float amount = AmountAt(level);
        return amount == 0f ? GameText.Get("skill.same") : GameText.Get($"skill.{id}.value", (amount * shownAs).ToString("0.#"));
    }
}

// 플레이어 스킬의 규칙표. 게임 중에 안 바뀐다. 평판의 단계가 하나 열릴 때마다 포인트를 하나 받아 스킬 하나를 한 단계 올린다. (시안 Docs/UI/스킬창_시안.html 2번)
// 받은 포인트는 저장하지 않고 연 단계의 수로 센다. 그래서 스킬이 생기기 전의 저장도 연 만큼 받는다.
[CreateAssetMenu(menuName = "SandWitch/Shop Skill Rules")]
public class ShopSkillRules : ScriptableObject
{
    [Tooltip("수첩에 적히는 차례. 여기에 더하면 수첩에도 나온다. 모두 올리는 데 드는 포인트가 평판의 단계 수(LunchRules, 처음의 것은 빼고)보다 많으면 무엇을 키울지 고르게 된다")]
    [SerializeField] private List<ShopSkillData> skills = new List<ShopSkillData>();   // TODO(임시): 숫자 모두

    public IReadOnlyList<ShopSkillData> Skills => skills;
    public int TotalPoints => skills.Sum(skill => skill.MaxLevel);   // 모두 끝까지 올리는 데 드는 포인트

    public int LevelOf(ShopSkillData skill, ShopSkills raised) => Mathf.Min(raised.LevelOf(skill.Id), skill.MaxLevel);

    public float AmountOf(ShopSkill kind, ShopSkills raised)
    {
        float amount = 0f;
        foreach (ShopSkillData skill in skills)
            if (skill.Kind == kind)
                amount += skill.AmountAt(LevelOf(skill, raised));
        return amount;
    }

    // steps: 지금까지 연 평판의 단계. 더 올릴 스킬이 없으면 남는 포인트는 세지 않는다
    public int PointsLeft(int steps, ShopSkills raised) =>
        Mathf.Max(0, Mathf.Min(steps, TotalPoints) - skills.Sum(skill => LevelOf(skill, raised)));
}
