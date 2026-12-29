using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 이웃과 나누는 말 한 번: 줄들과, 지금 어느 줄의 몇 글자까지 나왔나. 언제 시작하고 끝낼지는 VillageTalk가, 보여 주는 일은 VillageTalkView가 한다.
// 대사는 번역표(GameText)에서 "town.talk.이웃.묶음.번호"로 시작하는 줄을 읽는다. 묶음은 요일마다 하나씩 차례로 돌아간다 (월요일이 첫 묶음).
public class VillagerTalk
{
    private readonly IReadOnlyList<string> lines;
    private int index;
    private float letters;

    public VillagerTalk(Villager villager, Weekday today)
    {
        Villager = villager;
        lines = LinesOf(villager.Data.id, today);
    }

    public Villager Villager { get; }
    public string Name => GameText.Get($"town.name.{Villager.Data.id}");
    public bool IsEmpty => lines.Count == 0;
    public string Line => lines[index];
    public bool IsFirstLine => index == 0;
    public int Letters => Mathf.Min((int)letters, Line.Length);   // 지금 줄에서 나온 글자 수
    public bool LineShown => Letters >= Line.Length;

    public void Tick(float newLetters) => letters += newLetters;

    // 나오는 중이면 줄 전체를, 다 나왔으면 다음 줄을 보인다. 더 없으면 false
    public bool Next()
    {
        if (!LineShown)
        {
            letters = Line.Length;
            return true;
        }
        if (index + 1 >= lines.Count)
            return false;
        index++;
        letters = 0f;
        return true;
    }

    public static IReadOnlyList<string> LinesOf(string id, Weekday today)
    {
        List<IGrouping<string, string>> sets = GameText.KeysUnder($"town.talk.{id}.").GroupBy(key => key.Split('.')[3]).ToList();
        if (sets.Count == 0)
            return new string[0];
        int dayOfWeek = Mathf.RoundToInt(Mathf.Log((int)today, 2f));   // 월요일 0, 일요일 6
        return sets[dayOfWeek % sets.Count].Select(GameText.Get).ToList();
    }
}
