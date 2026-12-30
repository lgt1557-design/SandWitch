using System;
using UnityEngine;

// 실시간 음악 B 방식: 최근 타수(TypingMeter)로 음악 단계를 정하고, 단계가 바뀌면 다음 마디 첫 박에서
// 같은 곡의 다른 빠르기 파일로 바꿔 튼다. 곡의 같은 자리에서 이어지므로 빨라지기만 한 것처럼 들린다. (기획서 4.16)
// 지금 고른 장르·곡의 주인이기도 하다. 설정창(MusicPicker)이 바꾸면 서서히 줄였다가 새 곡을 처음부터 튼다. 고른 것은 저장한다.
// 언제 틀지는 이 음악을 쓰는 쪽이 SetPlaying으로 정한다(낮: DayController가 영업 시간에 켠다).
// 박자는 오디오 시계(AudioSettings.dspTime)로 맞춘다. 프레임과 상관없이 정확한 때에 바뀐다.
// 메모리: 곡 파일은 미리 읽지 않게(Preload Audio Data 끔) 가져오고, 지금 곡의 파일만 읽어 둔다.
[DefaultExecutionOrder(-100)]   // 설정창(MusicPicker)이 Awake에서 찾기 전에 먼저 자리를 잡는다
public class TypingMusic : MonoBehaviour
{
    public static TypingMusic Active { get; private set; }

    private const string SaveGenreKey = "MusicGenre";
    private const string SaveTrackKey = "MusicTrack";

    [SerializeField] private MusicLibrary library;
    [SerializeField] private MusicStageRules rules;
    [SerializeField, Range(0f, 1f)] private float volume = 0.5f;   // TODO(임시)
    [Tooltip("파일을 바꿀 때 겹쳐 넘기는 시간(초). 짧을수록 딱 끊기고, 길수록 두 빠르기가 섞여 들린다")]
    [SerializeField, Min(0.01f)] private float crossfadeSeconds = 0.08f;
    [Tooltip("켜고 끌 때, 곡을 바꿀 때 서서히 작아지고 커지는 시간(초)")]
    [SerializeField, Min(0.01f)] private float fadeSeconds = 1f;

    [Header("확인용")]
    [Tooltip("0 이상이면 타수와 상관없이 이 단계로 튼다(0 보통, 1부터 빨라짐). -1이면 타수를 따른다")]
    [SerializeField] private int forceStage = -1;

    private const double ScheduleLead = 0.1;   // 이보다 가까운 마디는 준비가 늦을 수 있어 다음 마디로 넘긴다

    public const float ClearSound = 22000f;
    private const float MuffleSpeed = 5f;
    private const float QuickSpeed = 25f;       // 잠깐 누르거나 확 트일 때
    private const float QuickSeconds = 0.3f;    // 그 뒤로 이만큼은 빠르게 돌아온다

    private class Voice
    {
        public AudioSource Source;
        public MusicTrack.Variant Variant;
        public double StartDsp;   // 이 파일이 울리기 시작하는 오디오 시각
        public double StartBeat;  // 그 시각의 곡 안 박 위치(0부터)
    }

    private Voice current;
    private Voice next;           // 다음 마디에서 넘겨받을 파일. 겹쳐 넘기기가 끝나면 current가 된다
    private readonly Voice[] voices = new Voice[2];
    private MusicStageTracker tracker;
    private int? followedStage;   // 밖에서 정해 주는 단계(FollowStage). 없으면 타수로 스스로 정한다
    private bool playing;
    private bool trackChanging;   // 곡을 바꾸는 중: 다 줄어들면 새 곡을 튼다
    private float master;         // 켜고 끌 때의 크기(0~1)
    private float stopSeconds = 1f;   // 끌 때 줄어드는 시간
    private MusicTrack loadedTrack;
    private AudioLowPassFilter filter;   // 먹먹하게 할 일이 생기면 만든다
    private float muffleTarget = ClearSound;
    private float dipUntil;        // 이때까지 음악을 눌러 둔다 (Dip)
    private float dipHertz = ClearSound;
    private float dipLoudness = 1f;
    private float quickUntil;      // 이때까지는 먹먹함이 빠르게 바뀐다
    private float loudness = 1f;   // 눌림으로 작아진 크기(배)
    private float swell;           // 확 트일 때 커진 크기(배). 0으로 돌아온다
    private float swellFall;       // 1초에 줄어드는 양

    public int GenreIndex { get; private set; }
    public int TrackIndex { get; private set; }
    public MusicLibrary.Genre Genre => library != null && GenreIndex < library.genres.Count ? library.genres[GenreIndex] : null;
    public MusicTrack Track => Genre != null && TrackIndex < Genre.tracks.Count ? Genre.tracks[TrackIndex] : null;
    public bool HasOtherTracks => Genre != null && Genre.tracks.Count > 1;   // 지금 장르에 고를 다른 곡이 있나
    public bool HasPick => PlayerPrefs.HasKey(SaveTrackKey);   // 플레이어가 설정창에서 곡을 고른 적이 있다
    public int Stage => forceStage >= 0 ? forceStage : followedStage ?? tracker.Stage;

    public event Action Changed;

    private void Awake()
    {
        if (Active != null && Active != this)
        {
            Destroy(gameObject);
            return;
        }
        Active = this;

        tracker = new MusicStageTracker(rules);
        for (int i = 0; i < voices.Length; i++)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.ignoreListenerVolume = true;   // 귀의 크기는 효과음 몫이다 (SoundVolume)
            voices[i] = new Voice { Source = source };
        }

        int genre = PlayerPrefs.GetInt(SaveGenreKey, 0);
        Select(genre, PlayerPrefs.GetInt(SaveTrackKey, 0));
    }

    private void OnDestroy()
    {
        if (Active == this)
            Active = null;
        LoadTrack(null);
    }

    // 단계를 타수로 정하지 않고 밖에서 정한 것을 따른다 (플레이테스트: 초당 점수. 스킨 풍경과 같이 넘어가게).
    public void FollowStage(int stage) => followedStage = stage;

    // fadeOut: 끌 때 줄어드는 시간(초). 안 정하면 켤 때와 같다. 줄어드는 중에 다시 끄면 더 짧은 쪽을 따른다
    public void SetPlaying(bool on, float? fadeOut = null)
    {
        float seconds = Mathf.Max(0.01f, fadeOut ?? fadeSeconds);
        if (on == playing)
        {
            if (!on)
                stopSeconds = Mathf.Min(stopSeconds, seconds);
            return;
        }
        playing = on;
        stopSeconds = seconds;
        if (on && current == null)
            Begin(true);
    }

    // 이 곡으로 바꾼다. 저장하지 않는다: 화면이 정한 시작 곡이지 플레이어가 고른 것이 아니다. 목록에 없으면 그대로 둔다.
    public void StartWith(MusicTrack track)
    {
        int genre = library != null ? library.genres.FindIndex(g => g.tracks.Contains(track)) : -1;
        if (genre < 0)
            return;
        Select(genre, library.genres[genre].tracks.IndexOf(track));
        if (current != null)
            trackChanging = true;
        Changed?.Invoke();
    }

    // 설정창: 다음(+1) / 이전(-1) 장르. 장르를 바꾸면 그 장르의 첫 곡.
    public void StepGenre(int direction)
    {
        int count = library != null ? library.genres.Count : 0;
        if (count > 0)
            ChangeTo((GenreIndex + direction + count) % count, 0);
    }

    // 설정창: 지금 장르 안에서 다음(+1) / 이전(-1) 곡. 곡이 하나뿐이면 듣던 곡을 처음부터 다시 틀지 않게 그대로 둔다.
    public void StepTrack(int direction)
    {
        if (!HasOtherTracks)
            return;
        int count = Genre.tracks.Count;
        ChangeTo(GenreIndex, (TrackIndex + direction + count) % count);
    }

    // 물속에서 듣는 것처럼 높은 소리를 깎는다. hertz: 이보다 높은 소리가 줄어든다. ClearSound면 원래대로
    public void MuffleTo(float hertz) => muffleTarget = hertz;

    // 아주 잠깐 누른다: 틀린 키, 끊긴 콤보. loud: 누르는 동안의 크기(배)
    public void Dip(float seconds, float hertz, float loud)
    {
        dipUntil = Time.unscaledTime + seconds;
        dipHertz = hertz;
        dipLoudness = loud;
        quickUntil = dipUntil + QuickSeconds;
    }

    // 먹먹하던 음악이 확 트인다: 커졌다가 seconds 동안 제 크기로 돌아온다. MuffleTo(ClearSound)와 같이 쓴다
    public void OpenUp(float boost, float seconds)
    {
        swell = boost;
        swellFall = boost / seconds;
        quickUntil = Time.unscaledTime + QuickSeconds;
    }

    private void Muffle()
    {
        bool dipping = Time.unscaledTime < dipUntil;
        float target = dipping ? Mathf.Min(muffleTarget, dipHertz) : muffleTarget;
        float speed = Time.unscaledTime < quickUntil ? QuickSpeed : MuffleSpeed;
        loudness = Mathf.Lerp(loudness, dipping ? dipLoudness : 1f, 1f - Mathf.Exp(-QuickSpeed * Time.unscaledDeltaTime));
        swell = Mathf.MoveTowards(swell, 0f, swellFall * Time.unscaledDeltaTime);
        if (filter == null)
        {
            if (target >= ClearSound)
                return;
            filter = gameObject.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency = ClearSound;
        }
        // 귀는 높낮이를 비율로 듣는다. 비율로 옮겨야 고르게 먹먹해진다
        filter.cutoffFrequency *= Mathf.Pow(target / filter.cutoffFrequency, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
        filter.enabled = target < ClearSound || filter.cutoffFrequency < ClearSound * 0.95f;
    }

    private void ChangeTo(int genre, int track)
    {
        Select(genre, track);
        PlayerPrefs.SetInt(SaveGenreKey, GenreIndex);
        PlayerPrefs.SetInt(SaveTrackKey, TrackIndex);
        if (current != null)
            trackChanging = true;   // 틀고 있으면 서서히 줄인 뒤 새 곡으로(Update). 안 틀면 다음에 틀 때 읽는다(Begin)
        Changed?.Invoke();
    }

    private void Select(int genre, int track)
    {
        int genres = library != null ? library.genres.Count : 0;
        GenreIndex = genres > 0 ? Mathf.Clamp(genre, 0, genres - 1) : 0;
        int tracks = Genre != null ? Genre.tracks.Count : 0;
        TrackIndex = tracks > 0 ? Mathf.Clamp(track, 0, tracks - 1) : 0;
    }

    private void Update()
    {
        Muffle();
        bool audible = playing && !trackChanging;
        master = Mathf.MoveTowards(master, audible ? 1f : 0f, Time.unscaledDeltaTime / (playing ? fadeSeconds : stopSeconds));
        if (current == null)
            return;
        if (master <= 0f && (trackChanging || !playing))
        {
            StopAll();
            if (trackChanging)
            {
                trackChanging = false;
                if (playing)
                    Begin(false);   // 단계는 그대로 두고 새 곡을 처음부터
            }
            return;
        }

        // 버티기 시계도 타수 시계처럼 타이핑 화면에 있을 때만 흐른다. 걸어 다니는 동안 멈춘 타수로 단계가 바뀌지 않게.
        TypingMeter meter = TypingMeter.Active;
        if (followedStage == null && meter != null && meter.IsMeasuring)
            tracker.Update(meter.KeysPerMinute, Time.unscaledDeltaTime);

        if (next == null && !trackChanging)
        {
            MusicTrack.Variant wanted = loadedTrack.ForTempo(rules.TempoOf(Stage));
            if (wanted != null && wanted != current.Variant)
                ScheduleSwitch(wanted);
        }
        ApplyVolumes();
    }

    // 지금 곡을 처음부터 튼다. resetStage면 보통 단계부터(영업 시작), 아니면 지금 단계 그대로(곡만 바꿀 때).
    private void Begin(bool resetStage)
    {
        if (resetStage)
            tracker.Reset();
        LoadTrack(Track);
        MusicTrack.Variant first = loadedTrack != null ? loadedTrack.ForTempo(rules.TempoOf(Stage)) : null;
        if (first == null || first.clip == null)
            return;
        current = voices[0];
        StartVoice(current, first, AudioSettings.dspTime + ScheduleLead, 0);
    }

    // 지금 곡의 파일만 메모리에 둔다. 다른 곡의 파일은 내린다.
    private void LoadTrack(MusicTrack track)
    {
        if (track == loadedTrack)
            return;
        SetLoaded(loadedTrack, false);
        loadedTrack = track;
        SetLoaded(loadedTrack, true);
    }

    // 빠르기별 파일을 모두 읽는다(단계가 바뀔 때 바로 넘어갈 수 있게).
    private static void SetLoaded(MusicTrack track, bool load)
    {
        if (track == null)
            return;
        foreach (MusicTrack.Variant variant in track.variants)
        {
            if (variant.clip == null)
                continue;
            if (load)
                variant.clip.LoadAudioData();
            else
                variant.clip.UnloadAudioData();
        }
    }

    // 다음 마디 첫 박에 wanted 파일의 같은 자리에서 이어서 튼다.
    private void ScheduleSwitch(MusicTrack.Variant wanted)
    {
        if (wanted.clip == null)
            return;
        double now = AudioSettings.dspTime;
        double secondsPerBeat = loadedTrack.SecondsPerBeat(current.Variant);
        double beatNow = current.StartBeat + (now - current.StartDsp) / secondsPerBeat;
        double barBeat = (Math.Floor(beatNow / loadedTrack.beatsPerBar) + 1) * loadedTrack.beatsPerBar;
        double switchDsp = current.StartDsp + (barBeat - current.StartBeat) * secondsPerBeat;
        if (switchDsp - now < ScheduleLead)
        {
            barBeat += loadedTrack.beatsPerBar;
            switchDsp += loadedTrack.beatsPerBar * secondsPerBeat;
        }

        next = current == voices[0] ? voices[1] : voices[0];
        StartVoice(next, wanted, switchDsp, barBeat);
        current.Source.SetScheduledEndTime(switchDsp + crossfadeSeconds);
    }

    private void StartVoice(Voice voice, MusicTrack.Variant variant, double startDsp, double startBeat)
    {
        AudioClip clip = variant.clip;
        double loopBeat = startBeat % loadedTrack.TotalBeats;
        int sample = (int)(loopBeat * loadedTrack.SecondsPerBeat(variant) * clip.frequency);

        voice.Variant = variant;
        voice.StartDsp = startDsp;
        voice.StartBeat = startBeat;
        voice.Source.Stop();
        voice.Source.clip = clip;
        voice.Source.timeSamples = Mathf.Clamp(sample, 0, clip.samples - 1);
        voice.Source.volume = 0f;
        voice.Source.PlayScheduled(startDsp);
    }

    // 겹쳐 넘기는 동안 앞 파일은 작아지고 뒤 파일은 커진다. 끝나면 뒤 파일이 지금 파일이 된다.
    private void ApplyVolumes()
    {
        float level = volume * SoundVolume.Music * master * loudness * (1f + swell);
        if (next == null)
        {
            current.Source.volume = level;
            return;
        }

        double t = (AudioSettings.dspTime - next.StartDsp) / crossfadeSeconds;
        float mix = Mathf.Clamp01((float)t);
        next.Source.volume = level * mix;
        current.Source.volume = level * (1f - mix);
        if (mix >= 1f)
        {
            current.Source.Stop();
            current = next;
            next = null;
        }
    }

    private void StopAll()
    {
        foreach (Voice voice in voices)
            voice.Source.Stop();
        current = next = null;
    }
}
