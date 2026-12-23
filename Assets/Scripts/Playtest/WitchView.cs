using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 화면 왼쪽의 마녀와 만족 게이지, 남은 시간 (스테이지 기획서 3장, 시안 B). 보여 주기만 하고 입력을 막지 않는다.
// 정보는 PlaytestRun(마녀의 배부름, 마지막 샌드위치 점수)에서 읽는다. 글자는 영어(itch.io).
// 마녀 모델이 있으면 모델의 얼굴 그림을 바꿔 끼우고, 없으면 임시 그림 세 장을 쓴다.
[RequireComponent(typeof(RectTransform))]
public class WitchView : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;
    [SerializeField] private Font font;

    [Header("얼굴 (임시 그림)")]
    [SerializeField] private Sprite hungryFace;
    [SerializeField] private Sprite normalFace;
    [SerializeField] private Sprite happyFace;
    [Tooltip("게이지가 이보다 낮으면 배고픈 얼굴 (0~1)")]
    [SerializeField, Range(0f, 1f)] private float hungryBelow = 0.3f;    // TODO(임시)
    [Tooltip("게이지가 이만큼 차면 만족한 얼굴 (0~1)")]
    [SerializeField, Range(0f, 1f)] private float happyFrom = 0.75f;     // TODO(임시)

    [Header("마녀 모델 (조리대 건너편에 앉은 할머니)")]
    [SerializeField] private Renderer model;
    [Tooltip("모델에서 얼굴 재질이 있는 칸")]
    [SerializeField, Min(0)] private int faceSlot = 1;
    [SerializeField] private Texture2D hungryTexture;
    [SerializeField] private Texture2D normalTexture;
    [SerializeField] private Texture2D happyTexture;

    [Header("모양 (임시)")]
    [SerializeField] private Color hungryColor = new Color(0.85f, 0.28f, 0.23f);
    [SerializeField] private Color normalColor = new Color(0.91f, 0.66f, 0.23f);
    [SerializeField] private Color happyColor = new Color(0.35f, 0.7f, 0.41f);
    [SerializeField] private Color frameColor = new Color(0.95f, 0.89f, 0.76f);
    [SerializeField] private Color emptyColor = new Color(0.17f, 0.13f, 0.09f);
    [SerializeField] private Vector2 faceSize = new Vector2(320f, 380f);
    [SerializeField] private Vector2 gaugeSize = new Vector2(360f, 34f);
    [Tooltip("남은 시간이 이보다 적으면 빨갛게 (초)")]
    [SerializeField, Min(0f)] private float hurrySeconds = 15f;          // TODO(임시)

    private const float FrameWidth = 5f;

    private static readonly int FaceId = Shader.PropertyToID("_BaseMap");

    private Image face;
    private Transform body;        // 먹을 때 움직이는 것: 모델, 없으면 임시 얼굴
    private Vector3 bodyScale;
    private Quaternion bodyRotation;
    private MaterialPropertyBlock faceBlock;
    private Texture2D shownTexture;
    private Image frame;
    private Image fill;
    private Text timeText;
    private Text gainText;
    private Vector2 gainHome;
    private WitchHunger shownWitch;
    private int shownSandwiches;
    private int shownPenalties;
    private float shownFullness;
    private bool shownPoisoned;

    private void Awake()
    {
        face = TempUi.CreateImage(transform, "Face", new Vector2(0f, 210f), faceSize, Color.white);
        face.preserveAspect = true;
        face.enabled = model == null;
        body = model != null ? model.GetComponentInParent<Animator>().transform : face.transform;
        bodyScale = body.localScale;
        bodyRotation = body.localRotation;
        faceBlock = new MaterialPropertyBlock();

        frame = TempUi.CreateImage(transform, "Gauge", Vector2.zero, gaugeSize + Vector2.one * FrameWidth * 2f, frameColor);
        TempUi.CreateImage(frame.transform, "Empty", Vector2.zero, gaugeSize, emptyColor);
        fill = TempUi.CreateImage(frame.transform, "Fill", new Vector2(-gaugeSize.x / 2f, 0f), gaugeSize, normalColor);
        fill.rectTransform.pivot = new Vector2(0f, 0.5f);
        // 소화가 빨라지는 자리
        foreach (float step in run.Rules.Witch.DigestSteps)
            TempUi.CreateImage(frame.transform, "Step", new Vector2((step - 0.5f) * gaugeSize.x, 0f), new Vector2(3f, gaugeSize.y), frameColor);

        timeText = NewText("Time", new Vector2(-110f, -48f), 44);
        gainHome = new Vector2(100f, -48f);   // 남은 시간 옆. 게이지 위쪽은 긴 주문서와 판정 글자가 가린다
        gainText = NewText("Gain", gainHome, 36);
        gainText.color = Color.clear;
    }

    private Text NewText(string textName, Vector2 position, int size)
    {
        Text text = TempUi.CreateText(transform, textName, position, new Vector2(500f, 60f), size, TextAnchor.MiddleCenter);
        if (font != null)
            text.font = font;
        var outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = emptyColor;
        outline.effectDistance = new Vector2(2f, -2f);
        return text;
    }

    private void OnDestroy()
    {
        gainText.DOKill();
        gainText.rectTransform.DOKill();
        body.DOKill();
        frame.DOKill();
    }

    private void Update()
    {
        WitchHunger witch = run.Witch;
        if (witch == null)
            return;

        if (witch != shownWitch)
        {
            // 새 라운드: 앞 라운드의 모습이 남지 않게
            shownWitch = witch;
            shownSandwiches = run.SandwichesFed;
            shownPenalties = run.BackspacePenalties;
            shownFullness = witch.Fullness;
            gainText.DOKill();
            gainText.color = Color.clear;
        }
        bool feast = run.Race != null && run.Race.Phase == RacePhase.Feast;   // 4라운드의 끝: 차오르는 것이 보이게 천천히
        if (run.SandwichesFed > shownSandwiches)
        {
            shownSandwiches = run.SandwichesFed;
            Eat(feast);
        }
        if (run.BackspacePenalties > shownPenalties)
        {
            shownPenalties = run.BackspacePenalties;
            ShowPenalty();
        }

        shownFullness = feast ? Mathf.MoveTowards(shownFullness, witch.Fullness, Time.deltaTime / 1.5f)
                              : Mathf.Lerp(shownFullness, witch.Fullness, 1f - Mathf.Exp(-12f * Time.deltaTime));
        fill.rectTransform.sizeDelta = new Vector2(gaugeSize.x * shownFullness, gaugeSize.y);
        bool hungry = witch.Fullness < hungryBelow;
        bool happy = witch.Fullness >= happyFrom;
        bool poisoned = run.Race != null && run.Race.Phase == RacePhase.Poisoned;   // 4라운드: 도끼 가루를 먹었다
        if (poisoned && !shownPoisoned)
            Spit();
        shownPoisoned = poisoned;
        fill.color = hungry ? hungryColor : happy ? happyColor : normalColor;
        face.sprite = hungry || poisoned ? hungryFace : happy ? happyFace : normalFace;
        if (model != null)
            ShowModelFace(hungry || poisoned ? hungryTexture : happy ? happyTexture : normalTexture);

        int seconds = Mathf.CeilToInt(witch.TimeLeft);
        timeText.text = witch.Endless ? "" : $"{seconds / 60}:{seconds % 60:00}";
        timeText.color = seconds <= hurrySeconds ? hungryColor : Color.white;
    }

    private void ShowModelFace(Texture2D texture)
    {
        if (texture == shownTexture)
            return;
        shownTexture = texture;
        faceBlock.SetTexture(FaceId, texture);
        model.SetPropertyBlock(faceBlock, faceSlot);
    }

    private void ResetBody()
    {
        body.DOKill();
        body.localScale = bodyScale;
        body.localRotation = bodyRotation;
    }

    // 하나 먹었다: 얼굴이 톡 움직이고, 얻은 점수와 별이 게이지 아래에 뜬다. 토끼 샌드위치는 점수가 없다.
    private void Eat(bool feast)
    {
        int stars = run.LastStars;
        if (feast)
            ShowGain("Delicious!", happyColor, 2.5f);
        else
            ShowGain($"+{run.LastScore}  {new string('★', stars)}{new string('☆', PlaytestRules.MaxStars - stars)}",
                 stars == PlaytestRules.MaxStars ? Color.white : stars > 1 ? normalColor : hungryColor, 1f);

        ResetBody();
        body.DOPunchScale(Vector3.Scale(bodyScale, new Vector3(0.08f, -0.08f, 0f)), 0.35f, 4);
    }

    // 못 먹을 것을 먹었다: 샌드위치가 날아올 때쯤 얼굴을 부르르 떤다.
    private void Spit()
    {
        ShowGain("Yuck!", hungryColor, 2.5f);
        ResetBody();
        body.DOShakeRotation(1.5f, new Vector3(0f, 0f, 14f), 14).SetDelay(0.5f);
    }

    // Backspace 벌칙: 깎인 점수가 뜨고 게이지 테두리가 잠깐 빨개진다.
    private void ShowPenalty()
    {
        ShowGain($"-{run.Round.BackspacePenalty}", hungryColor, 0.4f);
        frame.DOKill();
        frame.color = hungryColor;
        frame.DOColor(frameColor, 0.4f);
    }

    private void ShowGain(string text, Color color, float holdSeconds)
    {
        gainText.DOKill();
        gainText.rectTransform.DOKill();
        gainText.text = text;
        gainText.color = color;
        gainText.rectTransform.anchoredPosition = gainHome + Vector2.down * 16f;
        gainText.rectTransform.DOAnchorPosY(gainHome.y, 0.25f).SetEase(Ease.OutQuad);
        gainText.DOFade(0f, 0.4f).SetDelay(holdSeconds);
    }
}
