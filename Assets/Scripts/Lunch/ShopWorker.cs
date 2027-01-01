using System;
using UnityEngine;
using UnityEngine.Serialization;

// 직원이 하는 일. 저장 파일에 숫자로 적히므로 차례를 바꾸지 않는다.
public enum ShopJob { Server, Cook }

// 가게에서 일하는 직원이나 지원자 한 사람. 저장되는 값만 가진다. 이름, 색, 점수는 만든 뒤에 바뀌지 않는다. 숙련도만 일하면서 오른다. 점수, 특성, 숙련도가 무엇을 바꾸는지는 ShopStaffRules에 있다. (Docs/직원_계획.md)
// 칸 이름이 그대로 저장 파일에 들어가므로 이름을 바꾸면 하던 저장을 못 읽는다.
[Serializable]
public class ShopWorker
{
    [SerializeField] private ShopJob job;
    [Tooltip("이름의 번호. 이름은 번역표의 shop.staff.name.{하는 일}.{번호}에 있다")]
    [SerializeField, Min(0)] private int nameNumber;
    [Tooltip("털이나 등딱지의 색 번호")]
    [SerializeField, Min(0)] private int color;
    [Tooltip("빠르기 점수. 한 번 나르거나 하나 만드는 데 걸리는 시간")]
    [SerializeField, Range(1, ShopStaffRules.MaxPoint)] private int speed = 1;
    [Tooltip("솜씨 점수. 서빙 직원은 친절함(나른 손님의 팁), 조리 직원은 정확함")]
    [FormerlySerializedAs("kindness")]
    [SerializeField, Range(1, ShopStaffRules.MaxPoint)] private int skill = 1;

    [Tooltip("긍정과 부정 특성. 서로 다른 종류다")]
    [SerializeField] private ShopTrait good = ShopTrait.None;
    [SerializeField] private ShopTrait bad = ShopTrait.None;
    [Tooltip("자기 일을 한 만큼 쌓인 경험. 이것으로 숙련도의 단계를 정한다")]
    [SerializeField, Min(0f)] private float experience;
    [Tooltip("조리 직원이 만들지 않고 재료를 준비한다. 다음 날에도 그대로다")]
    [SerializeField] private bool preps;

    public ShopWorker(ShopJob job, int nameNumber, int color, int speed, int skill)
    {
        this.job = job;
        this.nameNumber = nameNumber;
        this.color = color;
        this.speed = speed;
        this.skill = skill;
    }

    public ShopWorker Copy() => (ShopWorker)MemberwiseClone();   // 데이터 에셋에 적힌 사람을 그대로 쓰면 숙련도가 에셋에 쌓인다

    public ShopJob Job => job;
    public int NameNumber => nameNumber;
    public string Name => GameText.Get($"shop.staff.name.{job.ToString().ToLowerInvariant()}.{nameNumber}");
    public int Color => color;
    public int Speed => speed;
    public int Skill => skill;
    public int Kindness => skill;   // 서빙 직원의 솜씨
    public int Accuracy => skill;   // 조리 직원의 솜씨
    public ShopTrait Good => good;
    public ShopTrait Bad => bad;
    public float Experience => experience;
    public bool Preps => preps;   // 재료 준비를 맡았다

    // 일을 했다. 얼마나 쌓이는지는 ShopStaffRules.Practice가 정한다
    public void Learn(float amount) => experience += amount;

    // 만들기와 재료 준비를 바꾼다. 하던 것을 마치고 바꾸는 일은 StaffCook이 한다
    public void SwitchDuty() => preps = !preps;

    // 특성은 뽑을 때 한 번 정한다. 특성이 생기기 전의 저장에서 온 직원은 켤 때 받는다 (ShopStaff.GiveTraits)
    public void SetTraits(ShopTrait good, ShopTrait bad)
    {
        this.good = good;
        this.bad = bad;
    }
}
