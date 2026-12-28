using System;
using System.Collections.Generic;
using UnityEngine;

// 지금 조리대 스킨의 주인. 게임에 하나. (기획서 4.16)
// 스킨을 바꾸면 Changed로 알리고, 고른 것을 저장해 다음에 켜도 유지한다.
// 스킨 소리도 여기서 낸다: AudioSource 여러 개를 돌려 써서 연타해도 앞 소리가 끊기지 않는다.
// 밤 전투 씬은 낮 씬 위에 겹쳐 열리므로 낮과 밤의 키 격자가 같은 것을 써야 한다. 그래서 먼저 생긴 하나(Active)만 남고,
// 나중에 열린 씬의 것은 스스로 사라진다. 전투 씬만 따로 켜도 동작하도록 두 씬 모두에 둔다.
// 이 컴포넌트만 있는 빈 오브젝트에 붙인다 (사라질 때 오브젝트째 사라진다).
[DefaultExecutionOrder(-100)]   // 키 격자들이 Awake에서 찾기 전에 먼저 자리를 잡는다
public class CounterSkins : MonoBehaviour
{
    public static CounterSkins Active { get; private set; }

    private const string SaveKey = "CounterSkin";

    [Tooltip("고를 수 있는 스킨. 첫 번째가 기본")]
    [SerializeField] private List<CounterSkin> skins = new List<CounterSkin>();
    [Tooltip("동시에 낼 수 있는 소리 수")]
    [SerializeField, Min(1)] private int voices = 4;   // TODO(임시)

    private AudioSource[] sources;
    private int nextSource;
    private int nextKeySound;
    private float confirmLoudness = 1f;
    private float confirmPitch = 1f;

    public IReadOnlyList<CounterSkin> Skins => skins;
    public CounterSkin Current { get; private set; }
    public bool IsDefault => skins.Count > 0 && Current == skins[0];
    // 이야기가 데려온 장소의 스킨(숲). 기본 스킨일 때 소리만 이것으로 바뀐다. 다른 스킨을 골랐으면 고른 소리 그대로. 없으면 null
    public CounterSkin Place { get; set; }
    public AudioClip LastPlayed { get; private set; }   // 확인용: 마지막으로 낸 소리

    public event Action Changed;

    private void Awake()
    {
        if (Active != null && Active != this)
        {
            Destroy(gameObject);
            return;
        }
        Active = this;

        sources = new AudioSource[voices];
        for (int i = 0; i < voices; i++)
        {
            sources[i] = gameObject.AddComponent<AudioSource>();
            sources[i].playOnAwake = false;
        }

        string saved = PlayerPrefs.GetString(SaveKey, "");
        Current = skins.Find(skin => skin != null && skin.name == saved);
        if (Current == null && skins.Count > 0)
            Current = skins[0];
    }

    private void OnDestroy()
    {
        if (Active == this)
            Active = null;
    }

    // 설정창: 다음(+1) / 이전(-1) 스킨.
    public void Step(int direction)
    {
        if (skins.Count == 0)
            return;
        int index = (skins.IndexOf(Current) + direction + skins.Count) % skins.Count;
        Current = skins[index];
        PlayerPrefs.SetString(SaveKey, Current.name);
        Changed?.Invoke();
    }

    // 고를 수 없는 화면(플레이테스트)에서는 저장된 것과 상관없이 기본 스킨. 저장된 것은 그대로 둔다.
    public void UseDefault()
    {
        if (skins.Count == 0 || IsDefault)
            return;
        Current = skins[0];
        Changed?.Invoke();
    }

    // 아래 소리들의 skin: 이 스킨의 소리를 낸다. 비우면 고른 스킨. 손질대·포장대처럼 구역 전용 소리를 쓰는 격자가 넘긴다.

    // 열린 칸을 눌렀을 때: 맞으면 키 소리, 틀리면 막히는 소리. 두 격자(조리대 모형, 화면 격자)가 같이 쓴다.
    public void PlayPress(bool right, CounterSkin skin = null)
    {
        if (right)
            PlayKey(skin);
        else
            Play(s => s.WrongSound, skin);
    }

    public void PlayKey(CounterSkin skin = null)
    {
        skin = Pick(skin);
        if (skin == null || skin.KeySounds.Length == 0)
            return;
        nextKeySound = (nextKeySound + 1) % skin.KeySounds.Length;
        Play(skin.KeySounds[nextKeySound], skin);
    }

    // 다음 확정 소리 한 번만 이 크기와 높이(배)로 낸다. 빨리 끝낸 조리대일수록 세게 (TicketFeel)
    public void ShapeConfirm(float loudness, float pitch)
    {
        confirmLoudness = loudness;
        confirmPitch = pitch;
    }

    public void PlayConfirm(CounterSkin skin = null)
    {
        Play(s => s.ConfirmSound, skin, confirmLoudness, confirmPitch);
        ShapeConfirm(1f, 1f);
    }

    public void PlayUndo(CounterSkin skin = null) => Play(s => s.UndoSound, skin);

    private CounterSkin Pick(CounterSkin skin) => skin != null ? skin : Place != null && IsDefault ? Place : Current;

    private void Play(Func<CounterSkin, AudioClip> sound, CounterSkin skin, float loudness = 1f, float pitch = 1f)
    {
        skin = Pick(skin);
        if (skin != null)
            Play(sound(skin), skin, loudness, pitch);
    }

    // 높이를 살짝 흔들어 같은 소리도 매번 조금 다르게 들리게 한다.
    private void Play(AudioClip clip, CounterSkin skin, float loudness = 1f, float pitch = 1f)
    {
        if (clip == null)
            return;
        AudioSource source = sources[nextSource];
        nextSource = (nextSource + 1) % sources.Length;
        source.pitch = pitch * (1f + UnityEngine.Random.Range(-skin.PitchJitter, skin.PitchJitter));
        source.PlayOneShot(clip, skin.Volume * loudness);
        LastPlayed = clip;
    }
}
