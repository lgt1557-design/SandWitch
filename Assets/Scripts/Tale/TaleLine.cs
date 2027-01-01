using System;
using System.Collections.Generic;
using System.Linq;

// 이야기 장면의 대사 한 줄. 번역표(GameText)의 "story.장면.번호.누가.꼬리표..."를 읽는다. 게임 중에 바뀌지 않는다. (Docs/이어하기/이야기틀_넘겨주기.md 2장)
// 꼬리표: happy·angry·sad·surprised(말하는 사람의 얼굴), growl·knock·crash(소리), dark(검은 화면)
// 대본에 더한 연출: here(말하는 사람이 처음부터 서 있다), in·out(들어오고 나간다), in_누가·out_누가(그 사람이), make(이 줄 뒤에 샌드위치를 만들어 준다), eat(이 줄 동안 먹는다), feast(이 줄 뒤에 강도단을 먹인다. 이겨야 다음 줄로 간다), point·clutch·doff(경비대의 몸짓: 창으로 가리킨다, 투구를 붙잡고 떤다, 투구를 벗는다. 그 사람의 다음 말까지 그대로 있는다)
public class TaleLine
{
    public const string Witch = "morae", Tell = "tell", Think = "think";
    private const string In = "in", Out = "out", InOf = "in_", OutOf = "out_", HereTag = "here", DarkTag = "dark", MakeTag = "make", EatTag = "eat", FeastTag = "feast";
    public static readonly IReadOnlyList<string> Faces = new[] { "happy", "angry", "sad", "surprised" };
    public static readonly IReadOnlyList<string> Gestures = new[] { "point", "clutch", "doff" };   // 모형의 동작 이름과 같다 (앞 글자만 크다)
    private static readonly string[] Sounds = { "growl", "knock", "crash" };
    private const string AfterTreat = "_fed";   // 만들어 준 뒤의 대사는 장면 이름에 이것을 붙여 따로 적는다

    private readonly string[] tags;

    public string Who { get; }
    public string Text { get; }
    public bool IsDark => tags.Contains(DarkTag);
    public bool Makes => tags.Contains(MakeTag);
    public bool Eats => tags.Contains(EatTag);
    public bool Feasts => tags.Contains(FeastTag);
    public bool IsHere => tags.Contains(HereTag);
    public string Sound => tags.FirstOrDefault(Sounds.Contains);   // TaleRules의 소리 이름. 없으면 null
    public IEnumerable<string> Enters => tags.Contains(In) ? OthersOf(InOf).Prepend(Who) : OthersOf(InOf);
    public IEnumerable<string> Leaves => tags.Contains(Out) ? OthersOf(OutOf).Prepend(Who) : OthersOf(OutOf);
    public string Face => tags.FirstOrDefault(Faces.Contains);     // 얼굴 꼬리표. 보통 얼굴이면 null
    public GuestFigure.Mood Mood { get; }                          // 모형의 얼굴
    public string Gesture => tags.FirstOrDefault(Gestures.Contains);   // 없으면 null
    public string UnknownTag => tags.FirstOrDefault(tag => !IsKnown(tag));   // 잘못 적은 꼬리표. 없으면 null. 에디터의 검사가 본다

    private TaleLine(string key)
    {
        string[] parts = key.Split('.');
        Who = parts.Length > 3 ? parts[3] : "";
        tags = parts.Skip(4).ToArray();
        Text = GameText.Get(key);
        Mood = Enum.TryParse(Face ?? (Eats ? EatTag : ""), true, out GuestFigure.Mood mood) ? mood : GuestFigure.Mood.Normal;   // sad와 surprised는 모형에 얼굴이 없어서 보통 얼굴이다. 초상화에는 있다
    }

    // 장면의 줄 모두. 번역표에 적힌 차례대로. 만들어 준 뒤의 줄이 그 뒤에 이어진다
    public static List<TaleLine> Of(string scene) => GameText.KeysUnder($"story.{scene}.").Concat(GameText.KeysUnder($"story.{scene}{AfterTreat}.")).Select(key => new TaleLine(key)).ToList();

    private IEnumerable<string> OthersOf(string start) => tags.Where(tag => tag.StartsWith(start, StringComparison.Ordinal)).Select(tag => tag.Substring(start.Length));

    private static bool IsKnown(string tag) =>
        tag == In || tag == Out || tag == HereTag || tag == DarkTag || tag == MakeTag || tag == EatTag || tag == FeastTag || Faces.Contains(tag) || Gestures.Contains(tag) || Sounds.Contains(tag)
        || new[] { InOf, OutOf }.Any(start => tag.Length > start.Length && tag.StartsWith(start, StringComparison.Ordinal));
}
