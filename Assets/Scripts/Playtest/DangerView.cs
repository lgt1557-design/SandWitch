using UnityEngine;
using UnityEngine.UI;

// 마녀의 배고픔이 위험할 때의 연출: 심장 소리, 먹먹해지는 음악, 붉게 조여 오는 화면 가장자리. (구현 중 결정 2026-12-28, 시안 Docs/UI/위기와콤보_시안.html)
// 위기에서 벗어나면 심장이 멎고, 음악이 확 트이고, 초록 테두리가 밖으로 퍼진다. (시안 Docs/UI/치는재미_시안.html)
// 플레이어는 주문서만 보고 있어서 병이나 마녀의 얼굴로는 위기를 알기 어렵다. 귀와 곁눈으로 알게 한다.
// 보여 주고 들려주기만 한다. 게이지는 PlaytestRun의 마녀에게서 읽는다. 캔버스의 맨 아래에 두어 주문서와 병은 어두워지지 않는다.
public class DangerView : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;

    [Header("언제 (게이지 0~1)")]
    [SerializeField, Range(0f, 1f)] private float lowBelow = 0.3f;        // TODO(임시)
    [SerializeField, Range(0f, 1f)] private float veryLowBelow = 0.15f;   // TODO(임시)
    [Tooltip("이만큼 더 올라야 풀린다. 경계에서 켜졌다 꺼졌다 하지 않게")]
    [SerializeField, Range(0f, 0.2f)] private float margin = 0.03f;       // TODO(임시)

    [Header("심장 소리")]
    [Tooltip("두근 한 번")]
    [SerializeField] private AudioClip heartbeat;
    [SerializeField, Range(0f, 1f)] private float volume = 0.9f;          // TODO(임시)
    [Tooltip("두근거리는 간격(초): 위험, 아주 위험")]
    [SerializeField] private Vector2 beatEvery = new Vector2(0.95f, 0.55f);   // TODO(임시)
    [Tooltip("음악에서 이보다 높은 소리를 깎는다(Hz): 위험, 아주 위험")]
    [SerializeField] private Vector2 muffle = new Vector2(900f, 450f);    // TODO(임시)

    [Header("화면 가장자리")]
    [SerializeField] private Color color = new Color(0.42f, 0.02f, 0.01f);
    [Tooltip("진하기: 위험, 아주 위험")]
    [SerializeField] private Vector2 strength = new Vector2(0.75f, 1f);   // TODO(임시)
    [Tooltip("두근거릴 때 이만큼 진해졌다 돌아온다")]
    [SerializeField, Range(0f, 1f)] private float pulse = 0.3f;           // TODO(임시)
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.4f;        // TODO(임시)

    [Header("살아남")]
    [SerializeField] private AudioClip rescueSound;
    [SerializeField, Range(0f, 1f)] private float rescueVolume = 1f;      // TODO(임시)
    [SerializeField] private Color rescueColor = new Color(0.24f, 0.88f, 0.3f, 0.65f);   // TODO(임시): 진하면 아래 줄의 키 글자가 가려진다
    [SerializeField, Min(0.1f)] private float rescueSeconds = 1.5f;       // TODO(임시)
    [Tooltip("퍼지며 커지는 배수")]
    [SerializeField, Min(1f)] private float rescueSpread = 1.35f;         // TODO(임시)
    [Tooltip("음악이 트일 때 잠깐 이만큼 더 크다(배)")]
    [SerializeField, Range(0f, 1f)] private float musicBoost = 0.6f;      // TODO(임시)
    [SerializeField, Min(0.1f)] private float musicBoostSeconds = 1.2f;   // TODO(임시)

    private const int ShadeWidth = 96;
    private const int ShadeHeight = 54;
    private const float PulseSeconds = 0.3f;

    public int Level { get; private set; }   // 0 괜찮다, 1 위험, 2 아주 위험

    private Image shade;
    private Image rescueShade;
    private float rescued = 1f;   // 살아난 뒤 0에서 1로. 1이면 끝났다
    private int trouble;          // 지금 위기의 정도. 설정창이나 선물 화면으로 시간이 멈춰도 잊지 않는다
    private Texture2D shadeTexture;
    private AudioSource source;
    private float shown;     // 지금 진하기 (두근거림을 빼고)
    private float beatIn;    // 다음 두근까지 남은 시간(초)
    private float beaten;    // 두근거린 직후 1에서 0으로

    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;

        shade = NewEdge("Edge", MakeShade());
        rescueShade = NewEdge("RescueEdge", shade.sprite);
        rescueShade.enabled = false;
    }

    private Image NewEdge(string edgeName, Sprite sprite)
    {
        Image image = TempUi.CreateImage(transform, edgeName, Vector2.zero, Vector2.zero, Color.clear);
        image.sprite = sprite;
        image.rectTransform.anchorMin = Vector2.zero;
        image.rectTransform.anchorMax = Vector2.one;
        return image;
    }

    private void OnDestroy()
    {
        if (TypingMusic.Active != null)
            TypingMusic.Active.MuffleTo(TypingMusic.ClearSound);
        if (shadeTexture == null)
            return;
        Destroy(shade.sprite);
        Destroy(shadeTexture);
    }

    private void Update()
    {
        // 설정창이나 선물 화면에서는 시간이 멈추므로 두근거리지 않고 옅어진다. 돌아오면 이어진다
        bool flowing = run.State == PlaytestState.Playing && !run.IsPaused && !run.Choosing && run.Guide == PlaytestGuide.None;
        if (flowing)
        {
            int before = trouble;
            trouble = LevelOf(run.Witch);
            if (before > 0 && trouble == 0 && IsHungry(run.Witch))   // 잠들거나 판이 끝난 것은 살아난 것이 아니다
                Rescue();
        }
        else if (run.State != PlaytestState.Playing)
        {
            trouble = 0;
        }
        Level = flowing ? trouble : 0;

        if (TypingMusic.Active != null)
            TypingMusic.Active.MuffleTo(Level == 0 ? TypingMusic.ClearSound : Of(muffle));

        beatIn -= Time.deltaTime;
        if (Level == 0)
            beatIn = 0f;
        else if (beatIn <= 0f)
            Beat();
        beatIn = Mathf.Min(beatIn, Level == 0 ? 0f : Of(beatEvery));   // 더 위험해지면 바로 빨라진다

        beaten = Mathf.MoveTowards(beaten, 0f, Time.deltaTime / PulseSeconds);
        shown = Mathf.MoveTowards(shown, Level == 0 ? 0f : Of(strength), Time.deltaTime / fadeSeconds);
        float alpha = shown * (1f - pulse + pulse * beaten);
        shade.enabled = alpha > 0.001f;
        shade.color = new Color(color.r, color.g, color.b, alpha);
        ShowRescue();
    }

    private void Rescue()
    {
        rescued = 0f;
        source.Stop();   // 심장이 멎는다
        source.volume = 1f;
        if (rescueSound != null)
            source.PlayOneShot(rescueSound, rescueVolume);
        if (TypingMusic.Active != null)
            TypingMusic.Active.OpenUp(musicBoost, musicBoostSeconds);
    }

    // 초록 테두리: 빠르게 밝아졌다가 밖으로 퍼지며 사라진다.
    private void ShowRescue()
    {
        rescued = Mathf.MoveTowards(rescued, 1f, Time.deltaTime / rescueSeconds);
        rescueShade.enabled = rescued < 1f;
        if (rescued >= 1f)
            return;
        float bright = rescued < 0.18f ? rescued / 0.18f : rescued < 0.4f ? Mathf.Lerp(1f, 0.85f, (rescued - 0.18f) / 0.22f) : Mathf.Lerp(0.85f, 0f, (rescued - 0.4f) / 0.6f);
        rescueShade.color = new Color(rescueColor.r, rescueColor.g, rescueColor.b, rescueColor.a * bright);
        rescueShade.transform.localScale = Vector3.one * Mathf.Lerp(1f, rescueSpread, Mathf.InverseLerp(0.3f, 1f, rescued));
    }

    private float Of(Vector2 levels) => Level == 2 ? levels.y : levels.x;

    private static bool IsHungry(WitchHunger witch) => witch != null && !witch.Asleep && witch.Result == FeedResult.None;

    private int LevelOf(WitchHunger witch)
    {
        if (!IsHungry(witch))
            return 0;
        if (witch.Fullness < veryLowBelow + (trouble == 2 ? margin : 0f))
            return 2;
        return witch.Fullness < lowBelow + (trouble > 0 ? margin : 0f) ? 1 : 0;
    }

    private void Beat()
    {
        beatIn = Of(beatEvery);
        beaten = 1f;
        if (heartbeat == null)
            return;
        source.clip = heartbeat;
        source.volume = volume;
        source.Play();
    }

    // 가운데는 비고 가장자리로 갈수록 진한 그림. 작게 그려 늘려 쓴다.
    private Sprite MakeShade()
    {
        shadeTexture = new Texture2D(ShadeWidth, ShadeHeight, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[ShadeWidth * ShadeHeight];
        for (int y = 0; y < ShadeHeight; y++)
            for (int x = 0; x < ShadeWidth; x++)
            {
                var at = new Vector2((x + 0.5f) / ShadeWidth * 2f - 1f, (y + 0.5f) / ShadeHeight * 2f - 1f);
                pixels[y * ShadeWidth + x] = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 0.92f, Mathf.InverseLerp(0.6f, 1.2f, at.magnitude)));
            }
        shadeTexture.SetPixels(pixels);
        shadeTexture.Apply();
        return Sprite.Create(shadeTexture, new Rect(0f, 0f, ShadeWidth, ShadeHeight), Vector2.one * 0.5f);
    }
}
