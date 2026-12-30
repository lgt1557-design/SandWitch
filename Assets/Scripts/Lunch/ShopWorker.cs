using System;
using UnityEngine;

// 직원이 하는 일. 저장 파일에 숫자로 적히므로 차례를 바꾸지 않는다.
public enum StaffRole { Server, Cook }

// 가게에서 일하는 직원이나 지원자 한 사람. 저장되는 값만 가지고, 만든 뒤에는 바뀌지 않는다. 점수가 무엇을 바꾸는지는 ShopStaffRules에 있다. (Docs/직원_계획.md)
// 칸 이름이 그대로 저장 파일에 들어가므로 이름을 바꾸면 하던 저장을 못 읽는다.
[Serializable]
public class ShopWorker
{
    [SerializeField] private StaffRole role;
    [Tooltip("이름의 번호. 보이는 이름은 번역표의 staff.name.{하는 일}.{번호}에 있다")]
    [SerializeField, Min(0)] private int nameId;
    [Tooltip("털이나 등딱지의 색 번호")]
    [SerializeField, Min(0)] private int hue;
    [Tooltip("빠르기 점수. 한 번 나르는 데 걸리는 시간")]
    [SerializeField, Range(1, ShopStaffRules.MaxPoint)] private int speed = 1;
    [Tooltip("친절함 점수. 이 직원이 나른 손님의 팁. 조리 직원은 정확함으로 읽는다")]
    [SerializeField, Range(1, ShopStaffRules.MaxPoint)] private int kindness = 1;

    public ShopWorker(StaffRole role, int nameId, int hue, int speed, int kindness)
    {
        this.role = role;
        this.nameId = nameId;
        this.hue = hue;
        this.speed = speed;
        this.kindness = kindness;
    }

    public StaffRole Role => role;
    public int NameId => nameId;
    public string Name => GameText.Get($"staff.name.{role.ToString().ToLowerInvariant()}.{nameId}");
    public int Hue => hue;
    public int Speed => speed;
    public int Kindness => kindness;
}
