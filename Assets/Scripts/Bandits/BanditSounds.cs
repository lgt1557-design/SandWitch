using UnityEngine;

// 강도단이 먹는 소리. 숲에서 마녀가 베어 무는 소리를 다시 쓴다. 듣게만 하고, 누가 먹었는지는 BanditRun의 Feast가 알려 준다.
public class BanditSounds : MonoBehaviour
{
    [SerializeField] private BanditRun run;
    [Tooltip("번갈아 낸다")]
    [SerializeField] private AudioClip[] bites = new AudioClip[0];
    [SerializeField, Range(0f, 1f)] private float volume = 0.8f;          // TODO(임시): 숲과 같다
    [Tooltip("샌드위치 하나를 몇 입에 먹나")]
    [SerializeField, Min(1)] private int bitesEach = 2;                   // TODO(임시)
    [SerializeField, Min(0.05f)] private float biteSeconds = 0.32f;       // TODO(임시): 먹는 얼굴을 하는 동안 끝난다
    [Tooltip("대장은 몸이 커서 소리가 낮다")]
    [SerializeField, Range(0.5f, 1f)] private float bossPitch = 0.8f;     // TODO(임시)
    [Tooltip("한 입마다 높낮이를 이만큼 흔든다")]
    [SerializeField, Range(0f, 0.5f)] private float pitchRange = 0.06f;   // TODO(임시)

    private AudioSource[] mouths;   // 한 입에 하나씩. 앞의 입이 끝나기 전에 다음 입이 나도 된다
    private int nextBite;

    private void Awake()
    {
        mouths = new AudioSource[bitesEach];
        for (int i = 0; i < bitesEach; i++)
        {
            mouths[i] = gameObject.AddComponent<AudioSource>();
            mouths[i].playOnAwake = false;
        }
        run.Started += Listen;
    }

    private void OnDestroy()
    {
        if (run != null)
            run.Started -= Listen;
    }

    private void Listen() => run.Feast.Fed += Eat;   // 판마다 새로 생기고, 앞 판은 버려진다

    private void Eat(int seat)
    {
        if (bites.Length == 0)
            return;
        for (int i = 0; i < mouths.Length; i++)
        {
            mouths[i].clip = bites[nextBite++ % bites.Length];
            mouths[i].volume = volume;
            mouths[i].pitch = (seat == BanditFeast.Boss ? bossPitch : 1f) * Random.Range(1f - pitchRange, 1f + pitchRange);
            mouths[i].PlayDelayed(i * biteSeconds);
        }
    }
}
