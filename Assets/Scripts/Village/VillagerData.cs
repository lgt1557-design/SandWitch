using System.Collections.Generic;
using UnityEngine;

// 마을 사람 한 명: 이름표, 입맛, 시간표들. 게임 중에 변하지 않는다.
// 시간표는 위에서부터 보고 요일이 맞는 첫 것을 쓴다. 특별한 요일을 위에, 요일을 고르지 않은 것을 맨 아래에 둔다.
[CreateAssetMenu(fileName = "Villager", menuName = "Sandwich/Villager Data")]
public class VillagerData : ScriptableObject
{
    [Tooltip("저장 파일에 적히는 이름. 영어 소문자로 적고, 한번 정하면 바꾸지 않는다")]
    public string id = "";
    [Tooltip("가게에 손님으로 왔을 때 시키는 것")]
    public VillagerTaste taste = new VillagerTaste();
    public List<DaySchedule> schedules = new List<DaySchedule>();
}
