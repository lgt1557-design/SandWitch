using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum TalkVoice
{
    Tell,      // 해설. 검은 화면에 글만
    Think,     // 주인공의 마음속 생각
    Me,        // 주인공의 말
    Witch,
    Stranger,  // 아직 이름을 모르는 마녀
    Guard,     // 영주의 별장에 함께 있는 경비대장
    Rival,     // 축제에 온 다른 성의 영주 포르테
    Chef       // 그의 요리사 스타카토. 축제에서 겨루는 상대
}

// 조리대 위의 토끼와 거북이가 나오는 대목. 뒤로 갈수록 나아가고, 대화가 끝날 때까지 돌아오지 않는다
public enum GuestCue
{
    None,
    Seen,        // 셋이 함께 보이고, 마녀가 둘에게 눈높이를 맞춘다
    Standing,    // 둘이 일어선다
    Whispering,  // 마녀가 둘에게 속삭인다
    Shocked      // 속삭인 말을 듣고 둘이 충격받는다. 대사 없이 마지막 줄 뒤에 나온다
}

// 마녀와 주인공의 대화 한 번: 줄들과, 지금 어느 줄의 몇 글자까지 나왔나. 언제 시작하고 끝낼지는 PlaytestRun이, 보여 주는 일은 WitchTalkView가 한다.
// 대사는 번역표(GameText)에서 "talk.장면.번호.누가"로 시작하는 줄을 차례로 읽는다. 별장과 축제의 것은 이야기 장면처럼 "story.장면.번호.누가"이고, 거기서는 영주(lord)가 마녀의 자리에, 모래(morae)가 주인공의 자리에 있다. 뒤에 붙일 수 있는 것: dark(검은 화면), happy(만족한 얼굴), wake(눈을 뜨는 장면부터), bugs(벌레들이 모자에 날아온다), guests·stand·whisper(토끼와 거북이: GuestCue의 차례대로), angry·sad·surprised(앉은 사람의 얼굴), quake(뛰어올랐다가 쿵 떨어진다. 축제에서는 화면만 작게 흔들린다), forest(그 쿵에 방이 다 무너진다), point·clutch·doff(경비대장의 몸짓)
public class WitchTalk
{
    public class Line
    {
        public TalkVoice Voice;
        public bool Dark;
        public string Mood;  // happy, angry, sad, surprised. 보통 얼굴이면 null
        public string Gesture;   // 경비대장의 몸짓(TaleLine.Gestures). 없으면 null
        public bool Wake;    // 눈을 떠 마녀를 보고 놀라는 장면이 끝난 뒤에 글자가 나온다
        public bool Quake;
        public bool Forest;
        public bool Bugs;    // 이 줄에서 벌레들이 날아와 대화가 끝날 때까지 있는다
        public GuestCue Guests;
        public string Text;
    }

    private readonly List<Line> lines;
    private readonly float wakeSeconds;
    private int index;
    private float letters;
    private float woken;   // 눈을 뜨는 장면이 지난 시간
    private readonly float bugsLeaveSeconds;
    private readonly float shockSeconds;
    private readonly float quakeSeconds;
    private float quaked;  // 지금 줄에서 뛰어오른 뒤 지난 시간
    private float parted;  // 마지막 줄 뒤의 장면이 지난 시간

    public WitchTalk(string start, float wakeSeconds, float bugsLeaveSeconds, float shockSeconds, float quakeSeconds)
    {
        this.bugsLeaveSeconds = bugsLeaveSeconds;
        this.shockSeconds = shockSeconds;
        this.quakeSeconds = quakeSeconds;
        lines = GameText.KeysUnder(start).Select(Read).ToList();
        this.wakeSeconds = wakeSeconds;
    }

    public bool IsEmpty => lines.Count == 0;
    public Line Now => lines[index];
    public int Letters => Mathf.Min((int)letters, Now.Text.Length);   // 지금 줄에서 나온 글자 수
    public bool LineShown => Letters >= Now.Text.Length;

    public bool BugsCame => lines.Take(index + 1).Any(line => line.Bugs);

    private GuestCue GuestsSaid => lines.Take(index + 1).Max(line => line.Guests);
    private bool Whispered => GuestsSaid == GuestCue.Whispering;
    public GuestCue Guests => Parting && Whispered ? GuestCue.Shocked : GuestsSaid;

    // 마지막 대사 뒤, 벌레들이 날아가거나 토끼와 거북이가 충격받은 것을 보는 동안. 다 지나면 PlaytestRun이 대화를 끝낸다
    public bool Parting { get; private set; }
    public bool Parted => Parting && parted >= (Whispered ? shockSeconds : bugsLeaveSeconds);

    public bool Waking => Now.Wake && woken < wakeSeconds;
    public float WakeShare => Mathf.Clamp01(woken / wakeSeconds);

    // 뛰어올랐다가 떨어지는 정도(0~1). 1이면 바닥에 닿았다. 그런 줄이 아니면 0
    public float QuakeShare => Now.Quake ? Mathf.Clamp01(quaked / quakeSeconds) : 0f;
    public float SinceLanding => Now.Quake ? quaked - quakeSeconds : float.PositiveInfinity;   // 바닥에 닿은 뒤 지난 시간. 아직이면 음수
    public bool Landed => QuakeShare >= 1f || lines.Take(index).Any(line => line.Quake);        // 이 대화에서 한 번 쿵 떨어졌다
    public bool OpensForest => lines.Take(index + 1).Any(line => line.Forest);

    public void Tick(float seconds, float lettersPerSecond)
    {
        if (Parting)
            parted += seconds;
        else if (Waking)
            woken += seconds;
        else
        {
            letters += seconds * lettersPerSecond;
            quaked += seconds;
        }
    }

    // 눈을 뜨는 중이면 바로 대사로 간다. 나오는 중이면 줄 전체를, 다 나왔으면 다음 줄을 보인다. 더 없으면 false
    public bool Next()
    {
        if (Waking)
        {
            woken = wakeSeconds;
            return true;
        }
        if (!LineShown || Now.Quake && QuakeShare < 1f)
        {
            letters = Now.Text.Length;
            quaked = Mathf.Max(quaked, quakeSeconds);
            return true;
        }
        if (index + 1 >= lines.Count)
        {
            bool stay = (BugsCame || Whispered) && !Parting;
            Parting = stay;
            return stay;
        }
        index++;
        letters = quaked = 0f;
        return true;
    }

    private static TalkVoice VoiceOf(string who) => who switch
    {
        "lord" => TalkVoice.Witch,
        TaleLine.Witch => TalkVoice.Me,
        _ => (TalkVoice)System.Enum.Parse(typeof(TalkVoice), who, ignoreCase: true)
    };

    private static Line Read(string key)
    {
        string[] parts = key.Split('.');
        return new Line
        {
            Voice = VoiceOf(parts[3]),
            Dark = parts.Skip(4).Contains("dark"),
            Mood = parts.Skip(4).FirstOrDefault(TaleLine.Faces.Contains),
            Gesture = parts.Skip(4).FirstOrDefault(TaleLine.Gestures.Contains),
            Quake = parts.Skip(4).Contains("quake"),
            Forest = parts.Skip(4).Contains("forest"),
            Wake = parts.Skip(4).Contains("wake"),
            Bugs = parts.Skip(4).Contains("bugs"),
            Guests = parts.Contains("whisper") ? GuestCue.Whispering : parts.Contains("stand") ? GuestCue.Standing : parts.Contains("guests") ? GuestCue.Seen : GuestCue.None,
            Text = GameText.Get(key)
        };
    }
}
