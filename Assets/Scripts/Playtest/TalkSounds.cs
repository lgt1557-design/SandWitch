using UnityEngine;

// 대화의 글자가 나타날 때 나는 소리. 듣게만 한다. 글자가 몇 개 나왔는지는 PlaytestRun의 Talk에서 읽는다.
public class TalkSounds : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;
    [Tooltip("번갈아 낸다")]
    [SerializeField] private AudioClip[] letters = new AudioClip[0];
    [SerializeField, Range(0f, 1f)] private float volume = 0.5f;          // TODO(임시)
    [Tooltip("이 글자 수마다 한 번")]
    [SerializeField, Min(1)] private int every = 2;                       // TODO(임시)
    [Tooltip("소리마다 높낮이를 이만큼 흔든다")]
    [SerializeField, Range(0f, 0.5f)] private float shake = 0.06f;        // TODO(임시)

    [Header("누가 말하나에 따른 높낮이")]
    [SerializeField, Range(0.5f, 2f)] private float witchPitch = 1.2f;    // TODO(임시)
    [SerializeField, Range(0.5f, 2f)] private float mePitch = 0.9f;       // TODO(임시)
    [Tooltip("마음속 생각과 해설")]
    [SerializeField, Range(0.5f, 2f)] private float quietPitch = 0.75f;   // TODO(임시)

    private AudioSource source;
    private WitchTalk.Line line;
    private int heard;   // 이 줄에서 소리를 낸 글자 수

    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
    }

    private void Update()
    {
        WitchTalk talk = run.Talk;
        if (talk == null)
        {
            line = null;
            return;
        }
        if (line != talk.Now)
        {
            line = talk.Now;
            heard = 0;
        }
        if (talk.Letters < heard + (heard == 0 ? 1 : every))
            return;
        bool blank = char.IsWhiteSpace(line.Text[talk.Letters - 1]);
        heard = talk.Letters;
        if (blank || letters.Length == 0)
            return;
        source.pitch = PitchOf(line.Voice) * (1f + Random.Range(-shake, shake));
        source.PlayOneShot(letters[Random.Range(0, letters.Length)], volume);
    }

    private float PitchOf(TalkVoice voice) => voice switch
    {
        TalkVoice.Witch or TalkVoice.Stranger => witchPitch,
        TalkVoice.Me => mePitch,
        _ => quietPitch
    };
}
