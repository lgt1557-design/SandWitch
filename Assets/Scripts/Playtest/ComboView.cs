using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 콤보가 쌓이고 끊기는 연출: 주문서 아래에 끈으로 매달린 도장, 금빛으로 밝아지는 주문서 둘레.
// (구현 중 결정 2026-12-28, 시안 Docs/UI/물약병자리_시안.html) 도장은 주문서의 재료와 번호를 가리지 않게 아래에 매단다.
// 쌓일 때는 소리를 내지 않는다(만들었다가 뺐다, 사용자). 끊기는 순간(틀린 키, 지우기, 덜 만든 채 확정)에만 유리 깨지는 소리와 함께 금빛이 꺼지고 음악이 잠깐 눌린다. 보여 주고 들려주기만 한다. 콤보는 조리하는 손(MakingController)에게서 읽는다.
public class ComboView : MonoBehaviour
{
    [Tooltip("스테이지 방식의 진행. 가게 씬에서는 비워 둔다: 조리대에 있는 동안 보인다")]
    [SerializeField] private PlaytestRun run;
    [SerializeField] private MakingController controller;
    [SerializeField] private TicketView ticket;
    [SerializeField] private Font font;

    [Header("도장")]
    [Tooltip("이 콤보부터 도장이 보인다")]
    [SerializeField, Min(1)] private int showFrom = 2;
    [Tooltip("이 콤보부터 금색. 주문서 둘레도 이때 가장 밝다")]
    [SerializeField, Min(2)] private int goldFrom = 10;
    [Tooltip("종이의 왼쪽 아래 끝에서 도장 한가운데까지")]
    [SerializeField] private Vector2 tagOffset = new Vector2(66f, -62f);  // TODO(임시)
    [Tooltip("종이를 걸지 않을 때(조리대가 주문서): 도마 위의 도장 한가운데 (화면 가운데가 0)")]
    [SerializeField] private Vector2 onBoard = new Vector2(200f, -122f);  // TODO(임시)
    [SerializeField, Min(1f)] private float tagSize = 108f;               // TODO(임시)
    [SerializeField] private Color redColor = new Color(0.69f, 0.227f, 0.18f);
    [SerializeField] private Color paperColor = new Color(0.969f, 0.918f, 0.796f);
    [SerializeField] private Color goldColor = new Color(0.79f, 0.54f, 0f);
    [SerializeField] private Color goldPaperColor = new Color(1f, 0.94f, 0.7f);
    [SerializeField] private Color stringColor = new Color(0.42f, 0.29f, 0.15f);

    [Header("주문서 둘레의 금빛")]
    [SerializeField] private Color glowColor = new Color(1f, 0.8f, 0.2f);
    [Tooltip("종이 밖으로 퍼지는 너비")]
    [SerializeField, Min(1f)] private float glowWidth = 26f;              // TODO(임시)

    [Header("끊김")]
    [SerializeField] private AudioClip breakSound;
    [SerializeField, Range(0f, 1f)] private float breakVolume = 0.9f;     // TODO(임시)
    [Tooltip("금빛이 잿빛으로 식으며 꺼지는 시간")]
    [SerializeField, Min(0.01f)] private float glowOutSeconds = 0.3f;     // TODO(임시)
    [SerializeField] private Color deadGlowColor = new Color(0.35f, 0.33f, 0.28f);
    [SerializeField, Min(0f)] private float dipSeconds = 0.25f;           // TODO(임시)
    [SerializeField, Min(100f)] private float dipHertz = 1400f;           // TODO(임시)
    [SerializeField, Range(0f, 1f)] private float dipLoudness = 0.63f;    // TODO(임시)

    private const float StampSeconds = 0.18f;
    private const float FallSeconds = 0.45f;
    private const float FallDistance = 180f;
    private const int GlowPixels = 64;

    private RectTransform tag;
    private CanvasGroup tagGroup;
    private readonly Image[] strings = new Image[2];
    private RectTransform stamp;
    private Image rim;
    private Image face;
    private Text number;
    private Text label;
    private Image glow;
    private Sprite paperGlow;    // 종이 둘레
    private Sprite stampGlow;    // 도마 위의 도장 둘레
    private AudioSource source;
    private float lostBright;   // 끊기는 순간의 금빛 밝기
    private float lostLeft;     // 꺼지는 중이면 1에서 0으로
    private int shownCombo;
    private bool falling;
    private float fallen;   // 매달린 자리에서 떨어진 거리
    private readonly Vector3[] corners = new Vector3[4];

    // 매달려 있는 도장. 없거나 떨어지는 중이면 null. 가게의 손님 표시가 비켜난다 (CounterPanel)
    public RectTransform Tag => tag.gameObject.activeSelf && !falling ? tag : null;

    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;

        tag = (RectTransform)new GameObject("ComboTag", typeof(RectTransform)).transform;
        tag.SetParent(transform, false);
        tagGroup = tag.gameObject.AddComponent<CanvasGroup>();
        tagGroup.blocksRaycasts = false;
        for (int side = -1; side <= 1; side += 2)
            strings[(side + 1) / 2] = TempUi.CreateImage(tag, "String", new Vector2(side * tagSize * 0.18f, tagSize * 0.5f), new Vector2(4f, 26f), stringColor);
        stamp = TempUi.CreateImage(tag, "Stamp", Vector2.zero, Vector2.zero, Color.clear).rectTransform;
        rim = UiArt.NewPicture(stamp, "Rim", Vector2.zero, Vector2.one * tagSize, TempUi.Circle);
        face = UiArt.NewPicture(stamp, "Face", Vector2.zero, Vector2.one * (tagSize - 12f), TempUi.Circle);
        number = NewText("Number", 7f, 52);
        label = NewText("Label", -29f, 20);
        tag.gameObject.SetActive(false);
    }

    private void Start()
    {
        // 종이 뒤에 있어야 해서 주문서 쪽에 둔다
        glow = TempUi.CreateImage(ticket.transform, "ComboGlow", Vector2.zero, Vector2.zero, Color.clear);
        glow.transform.SetAsFirstSibling();
        paperGlow = MakeGlow(glowWidth + 4f, 1f);   // 종이의 그림이 네모보다 조금 작다
        stampGlow = MakeGlow(GlowPixels / 2f, 2f);
        UiArt.Slice(glow, paperGlow);
        controller.ZoneSubmitted += Follow;
        controller.ComboBroken += Break;
        controller.KeyJudged += Shielded;
    }

    private void OnDestroy()
    {
        if (controller != null)
        {
            controller.ZoneSubmitted -= Follow;
            controller.ComboBroken -= Break;
            controller.KeyJudged -= Shielded;
        }
        Still();
        foreach (Sprite sprite in new[] { paperGlow, stampGlow })
        {
            if (sprite == null)
                continue;
            Destroy(sprite.texture);
            Destroy(sprite);
        }
    }

    private Text NewText(string textName, float y, int size)
    {
        Text text = TempUi.CreateText(stamp, textName, new Vector2(0f, y), Vector2.one * tagSize, size, TextAnchor.MiddleCenter);
        if (font != null)
            text.font = font;
        return text;
    }

    // 조리대 하나를 확정했다.
    private void Follow(ZoneWork work)
    {
        int combo = controller.Combo.Combo;
        if (combo > shownCombo)
            Stamp(combo);
        else if (combo == 0)
            Break();
        shownCombo = combo;
    }

    private void Break()
    {
        if (shownCombo >= showFrom)
            Fall();
        shownCombo = 0;
    }

    // 방패가 막아서 콤보가 지켜졌다: 도장이 제자리에서 한 번 튄다.
    private void Shielded(UnityEngine.InputSystem.Key key, KeyResult result)
    {
        if (result != KeyResult.Blocked || falling || shownCombo < showFrom)
            return;
        stamp.DOKill();
        stamp.localScale = Vector3.one * 1.35f;
        stamp.DOScale(1f, StampSeconds * 1.5f).SetEase(Ease.OutBack);
    }

    private void Stamp(int combo)
    {
        Still();
        tag.gameObject.SetActive(combo >= showFrom);
        tagGroup.alpha = 1f;
        tag.localRotation = Quaternion.identity;
        bool gold = combo >= goldFrom;
        number.text = combo.ToString();
        label.text = GameText.Get("combo.label");
        rim.color = number.color = label.color = gold ? goldColor : redColor;
        face.color = gold ? goldPaperColor : paperColor;
        stamp.localScale = Vector3.one * 1.6f;
        stamp.DOScale(1f, StampSeconds).SetEase(Ease.OutBack);
    }

    // 끈이 끊어진 것처럼 떨어진다.
    private void Fall()
    {
        Still();
        falling = true;
        lostBright = BrightAt(shownCombo);
        lostLeft = 1f;
        if (breakSound != null)
            source.PlayOneShot(breakSound, breakVolume);
        if (TypingMusic.Active != null)
            TypingMusic.Active.Dip(dipSeconds, dipHertz, dipLoudness);
        DOTween.To(() => fallen, drop => fallen = drop, FallDistance, FallSeconds).SetEase(Ease.InQuad).SetTarget(tag);
        tag.DOLocalRotate(new Vector3(0f, 0f, -40f), FallSeconds);
        tagGroup.DOFade(0f, FallSeconds).SetEase(Ease.InQuad).OnComplete(Hide);
    }

    private void Hide()
    {
        falling = false;
        tag.gameObject.SetActive(false);
    }

    private void Still()
    {
        falling = false;
        fallen = 0f;
        tag.DOKill();
        tagGroup.DOKill();
        stamp.DOKill();
    }

    private float BrightAt(int combo) => combo >= showFrom ? Mathf.Clamp01((float)combo / goldFrom) : 0f;

    // 주문서가 다시 그려진 뒤에 자리를 맞춘다.
    private void LateUpdate()
    {
        bool playing = run != null ? run.State == PlaytestState.Playing : controller.IsInZone;
        if (!falling && (controller.Combo.Combo == 0 || !playing))
        {
            shownCombo = 0;   // 새 라운드: 떨어뜨리지 않고 치운다
            tag.gameObject.SetActive(false);
        }

        RectTransform paper = ticket.Paper;
        bool board = ticket.Hidden;
        bool open = board || paper.gameObject.activeInHierarchy;
        float bright = playing ? BrightAt(shownCombo) : 0f;
        lostLeft = playing ? Mathf.MoveTowards(lostLeft, 0f, Time.deltaTime / glowOutSeconds) : 0f;
        Color light = glowColor;
        if (bright <= 0f && lostLeft > 0f)
        {
            bright = lostBright * lostLeft;
            light = Color.Lerp(deadGlowColor, glowColor, lostLeft);
        }
        glow.enabled = open && bright > 0f;
        if (!open)
            return;   // 주문이 바뀌는 사이: 도장은 있던 자리에 둔다

        glow.color = new Color(light.r, light.g, light.b, bright);
        foreach (Image line in strings)
            line.enabled = !board;
        glow.sprite = board ? stampGlow : paperGlow;
        glow.type = board ? Image.Type.Simple : Image.Type.Sliced;
        if (board)
        {
            // 도마 위: 금빛은 도장 둘레에만. 통의 "지금 칠 키" 빛과 헷갈리지 않게 한다
            tag.anchoredPosition = onBoard + Vector2.down * fallen;
            glow.transform.SetPositionAndRotation(transform.TransformPoint(onBoard), Quaternion.identity);
            glow.rectTransform.sizeDelta = Vector2.one * (tagSize + glowWidth * 3f);
            return;
        }

        // 떨어지는 동안에도 지금 주문서의 아래에서부터 잰다. 새 주문서가 더 길어도 재료를 가리지 않는다
        paper.GetWorldCorners(corners);
        tag.anchoredPosition = (Vector2)transform.InverseTransformPoint(corners[0]) + tagOffset + Vector2.down * fallen;
        glow.transform.SetPositionAndRotation(paper.TransformPoint(paper.rect.center), paper.rotation);
        glow.rectTransform.sizeDelta = paper.rect.size * paper.localScale.x + Vector2.one * glowWidth * 2f;
    }

    // 가장자리로 갈수록 옅어지는 네모. 테두리는 그대로 두고 가운데만 늘려 쓴다. 테두리(edge)가 그림의 절반이면 동그라미가 된다.
    private static Sprite MakeGlow(float edge, float strength)
    {
        var texture = new Texture2D(GlowPixels, GlowPixels, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[GlowPixels * GlowPixels];
        for (int y = 0; y < GlowPixels; y++)
            for (int x = 0; x < GlowPixels; x++)
            {
                var outside = new Vector2(Mathf.Max(0f, edge - Mathf.Min(x + 0.5f, GlowPixels - x - 0.5f)), Mathf.Max(0f, edge - Mathf.Min(y + 0.5f, GlowPixels - y - 0.5f)));
                float near = Mathf.Clamp01((1f - outside.magnitude / edge) * strength);
                pixels[y * GlowPixels + x] = new Color(1f, 1f, 1f, near * near);
            }
        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, GlowPixels, GlowPixels), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect, Vector4.one * (GlowPixels / 2f - 1f));
    }
}
