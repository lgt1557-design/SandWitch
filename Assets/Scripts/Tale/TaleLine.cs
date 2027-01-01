using System;
using System.Collections.Generic;
using System.Linq;

// 이야기 장면의 대사 한 줄. 번역표(GameText)의 "story.장면.번호.누가.꼬리표..."를 읽는다. 게임 중에 바뀌지 않는다. (Docs/이어하기/이야기틀_넘겨주기.md 2장)
// 꼬리표: happy·angry·eat(말하는 사람의 얼굴), in·out(말하는 사람이 들어오고 나간다), in_누가·out_누가(그 사람이), dark(검은 화면), sound_이름(소리), make(이 줄 뒤에 샌드위치를 만들어 준다)
public class TaleLine
{
    public const string Witch = "morae", Tell = "tell", Think = "think";
    private const string In = "in", Out = "out", InOf = "in_", OutOf = "out_", SoundOf = "sound_", DarkTag = "dark", MakeTag = "make";
    private static readonly string[] Moods = { "happy", "angry", "eat" };

    private readonly string[] tags;

    public string Who { get; }
    public string Text { get; }
    public bool IsDark => tags.Contains(DarkTag);
    public bool Makes => tags.Contains(MakeTag);
    public string Sound => OthersOf(SoundOf).FirstOrDefault();   // 없으면 null
    public IEnumerable<string> Enters => tags.Contains(In) ? OthersOf(InOf).Prepend(Who) : OthersOf(InOf);
    public IEnumerable<string> Leaves => tags.Contains(Out) ? OthersOf(OutOf).Prepend(Who) : OthersOf(OutOf);
    public GuestFigure.Mood Mood { get; }
    public string UnknownTag => tags.FirstOrDefault(tag => !IsKnown(tag));   // 잘못 적은 꼬리표. 없으면 null. 에디터의 검사가 본다

    private TaleLine(string key)
    {
        string[] parts = key.Split('.');
        Who = parts.Length > 3 ? parts[3] : "";
        tags = parts.Skip(4).ToArray();
        Text = GameText.Get(key);
        Mood = tags.FirstOrDefault(Moods.Contains) is string mood ? (GuestFigure.Mood)Enum.Parse(typeof(GuestFigure.Mood), mood, true) : GuestFigure.Mood.Normal;
    }

    // 장면의 줄 모두. 번역표에 적힌 차례대로
    public static List<TaleLine> Of(string scene) => GameText.KeysUnder($"story.{scene}.").Select(key => new TaleLine(key)).ToList();

    private IEnumerable<string> OthersOf(string start) => tags.Where(tag => tag.StartsWith(start, StringComparison.Ordinal)).Select(tag => tag.Substring(start.Length));

    private static bool IsKnown(string tag) =>
        tag == In || tag == Out || tag == DarkTag || tag == MakeTag || Moods.Contains(tag)
        || new[] { InOf, OutOf, SoundOf }.Any(start => tag.Length > start.Length && tag.StartsWith(start, StringComparison.Ordinal));
}
