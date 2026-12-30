using System;
using UnityEngine;
using Random = UnityEngine.Random;

// 재료를 써는 소리와 소스를 담는 소리. 도마를 읽기만 해서 박자(PrepBeat)에 맞춰 낸다. 썰다가 끊기면 소리도 바로 멈춘다.
public class PrepWorkSounds : MonoBehaviour
{
    [Serializable]
    public class Note
    {
        public AudioClip clip;
        [Min(0.1f)] public float pitch = 1f;
        [Range(0f, 1f)] public float volume = 1f;
        [Tooltip("파일 앞의 빈 시간(초). 그만큼 먼저 틀어야 박자가 맞는다")]
        [Min(0f)] public float lead;
    }

    [SerializeField] private CuttingBoard board;
    [Header("칼이 닿을 때마다 (사용자가 고른 \"칼 + 재료 소리\", 2026-12-30)")]
    [SerializeField] private Note[] meat = new Note[0];
    [SerializeField] private Note[] vegetable = new Note[0];
    [Tooltip("야채 마디의 첫 칼에만 이 가운데 하나를 더한다")]
    [SerializeField] private Note[] vegetableBites = new Note[0];
    [Header("담기: 뚜껑을 열고, 마디마다 짠다")]
    [SerializeField] private Note lid;        // TODO(임시): 제안한 소리
    [SerializeField] private Note[] pour = new Note[0];   // TODO(임시): 제안한 소리
    [Header("한 덩어리가 끝날 때")]
    [SerializeField] private Note done;       // TODO(임시): 제안한 소리
    [Header("섞기: 맞게 저을 때마다 차례로 하나씩. 비우면 소리가 없다")]
    [SerializeField] private Note[] stir = new Note[0];
    [Tooltip("이만큼 치지 않으면(초) 저절로 젓는 소리를 작게 낸다")]
    [SerializeField, Min(0.1f)] private float idleStirSeconds = 2.1f;   // TODO(임시): 저절로 반 바퀴 도는 시간
    [SerializeField, Range(0f, 1f)] private float idleStirVolume = 0.45f;   // TODO(임시)
    [Tooltip("칠 때마다 높낮이를 이만큼 안에서 흔든다")]
    [SerializeField, Range(0f, 0.2f)] private float meatWobble = 0.03f;
    [SerializeField, Range(0f, 0.2f)] private float vegetableWobble = 0.06f;

    private const float LidAt = 0.09f;
    private readonly AudioSource[] sources = new AudioSource[8];   // 높이가 서로 달라서 돌려 가며 쓴다
    private int next;
    private float heard = -1f;   // 여기까지 소리를 냈다. 썰고 있지 않으면 -1
    private int strokes;         // 여기까지 저은 소리를 냈다
    private int stirred;         // 저은 소리를 낸 횟수. 차례로 돌려 쓴다
    private float quiet;         // 마지막 저은 소리에서 지난 시간(초)

    private void Awake()
    {
        for (int i = 0; i < sources.Length; i++)
        {
            sources[i] = gameObject.AddComponent<AudioSource>();
            sources[i].playOnAwake = false;
        }
    }

    private void Start()
    {
        foreach (StockDesk desk in board.Group)
            desk.Accepted += OnDone;
    }

    private void OnDestroy()
    {
        foreach (StockDesk desk in board.Group)
            if (desk != null)
                desk.Accepted -= OnDone;
    }

    private void OnDone(IngredientData item)
    {
        heard = -1f;
        Play(done, 0f);
    }

    private void Update()
    {
        CuttingBoard cutter = board.Cutter;
        if (cutter == null)
        {
            if (heard >= 0f)   // 다 썰지 못하고 끊겼다
                foreach (AudioSource source in sources)
                    source.Stop();
            heard = -1f;
            return;
        }
        if (cutter.IsMixing)
        {
            heard = -1f;   // 마지막 칼 소리는 끊지 않는다
            Stir(cutter.Strokes);
            return;
        }
        quiet = 0f;
        float now = cutter.Progress * PrepBeat.Seconds;
        PrepKind kind = PrepBeat.KindOf(cutter);
        if (kind == PrepKind.Pour)
            PlayAt(lid, LidAt, now, 0f);
        foreach (PrepBeat.Hit hit in PrepBeat.Hits(kind))
        {
            foreach (Note note in kind == PrepKind.Meat ? meat : kind == PrepKind.Vegetable ? vegetable : pour)
                PlayAt(note, hit.Time, now, kind == PrepKind.Meat ? meatWobble : vegetableWobble);
            if (kind == PrepKind.Vegetable && hit.Index == 0 && vegetableBites.Length > 0)
                PlayAt(vegetableBites[(int)(hit.Time * 10f) % vegetableBites.Length], hit.Time, now, vegetableWobble);
        }
        heard = now;
    }

    private void Stir(int count)
    {
        bool typed = count > strokes;
        strokes = count;
        quiet += Time.deltaTime;
        if (stir.Length == 0 || !typed && quiet < idleStirSeconds)
            return;
        quiet = 0f;
        Play(stir[stirred++ % stir.Length], vegetableWobble, typed ? 1f : idleStirVolume);
    }

    private void PlayAt(Note note, float time, float now, float wobble)
    {
        float at = Mathf.Max(0f, time - note.lead / note.pitch);
        if (heard < at && at <= now)
            Play(note, wobble);
    }

    private void Play(Note note, float wobble, float loudness = 1f)
    {
        AudioSource source = sources[next];
        next = (next + 1) % sources.Length;
        source.clip = note.clip;
        source.volume = note.volume * loudness;
        source.pitch = note.pitch * (1f + Random.Range(-wobble, wobble));
        source.Play();
    }
}
