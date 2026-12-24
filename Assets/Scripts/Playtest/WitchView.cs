using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// 화면 왼쪽의 마녀와, 마녀 바로 옆의 만족 게이지·남은 시간·얻은 점수 (스테이지 기획서 3장, 6장). 보여 주기만 하고 입력을 막지 않는다.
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
    [Tooltip("4라운드: 자는 동안의 게이지와 글자")]
    [SerializeField] private Color sleepColor = new Color(0.66f, 0.6f, 0.95f);
    [SerializeField] private Color frameColor = new Color(0.95f, 0.89f, 0.76f);
    [SerializeField] private Color emptyColor = new Color(0.17f, 0.13f, 0.09f);
    [SerializeField] private Vector2 faceSize = new Vector2(320f, 380f);
    [Tooltip("세로 게이지: 아래에서 위로 찬다")]
    [SerializeField] private Vector2 gaugeSize = new Vector2(34f, 250f);
    [Tooltip("남은 시간과 얻은 점수의 자리 (게이지 가운데가 0)")]
    [SerializeField] private Vector2 timePosition = new Vector2(0f, -156f);
    [SerializeField] private Vector2 gainPosition = new Vector2(0f, 158f);
    [Tooltip("남은 시간이 이보다 적으면 빨갛게 (초)")]
    [SerializeField, Min(0f)] private float hurrySeconds = 15f;          // TODO(임시)

    private const float FrameWidth = 5f;

    private static readonly int FaceId = Shader.PropertyToID("_BaseMap");

    // 1라운드 앞의 게이지 안내: 샌드위치를 먹으면 오르고 그사이 내려가는 모습을 6초마다 되풀이한다 (시안 1-A)
    private static readonly (float time, float fullness)[] Lesson =
    {
        (0f, 0.5f), (0.72f, 0.45f), (0.9f, 0.58f), (1.8f, 0.52f), (1.98f, 0.66f), (2.82f, 0.6f), (3f, 0.76f),
        (3.84f, 0.69f), (4.02f, 0.87f), (4.68f, 0.8f), (4.92f, 1f), (6f, 1f)
    };

    // 4라운드 앞의 재우기 안내: 세 번 먹여 가득 채우면 잠들고, 자는 동안 시작할 때의 양(start)까지 내려가는 모습을 되풀이한다
    private static (float time, float fullness)[] NapLessonFrom(float start) => new[]
    {
        (0f, start), (0.6f, start - 0.03f), (0.7f, 0.65f), (1.3f, 0.61f), (1.4f, 0.8f), (2f, 0.76f), (2.1f, 1f), (3f, 1f), (6.5f, start), (7f, start)
    };
    private const float NapStarts = 2.3f;
    private const float NapEnds = 6.5f;

    // 2라운드 앞의 Backspace 안내: 세 번 지우는 모습을 4초마다 되풀이한다. 실제 벌칙(약 1.3%)은 너무 작아 안 보이므로 크게 보여 준다
    private static readonly float[] PenaltyPresses = { 0.8f, 1.5f, 2.2f };
    private const float PenaltySeconds = 4f;
    private const float PenaltyStart = 0.7f;
    private const float PenaltyDrop = 0.1f;

    public float LessonPressTime { get; private set; } = float.MinValue;   // Backspace 안내에서 마지막으로 누른 시각. 안내 화면의 키가 같이 눌린다
    public RectTransform Gauge => frame.rectTransform;        // 안내 화면이 이 자리를 가리킨다
    public RectTransform TimeLabel => timeText.rectTransform;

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
    private bool shownAsleep;
    private (float time, float fullness)[] napLesson;
    private int lessonPresses;

    private float LessonFullness((float time, float fullness)[] lesson)
    {
        float now = Mathf.Repeat(run.LessonSeconds, lesson[^1].time);
        int next = 1;
        while (lesson[next].time < now)
            next++;
        (float time, float fullness) from = lesson[next - 1], to = lesson[next];
        return Mathf.Lerp(from.fullness, to.fullness, Mathf.InverseLerp(from.time, to.time, now));
    }

    private float PenaltyLessonFullness()
    {
        float now = Mathf.Repeat(run.LessonSeconds, PenaltySeconds);
        int presses = 0;
        while (presses < PenaltyPresses.Length && PenaltyPresses[presses] <= now)
            presses++;
        if (presses > lessonPresses)
        {
            LessonPressTime = Time.time;
            ShowPenalty();
        }
        lessonPresses = presses;
        return PenaltyStart - presses * PenaltyDrop;
    }

    private void Awake()
    {
        face = TempUi.CreateImage(transform, "Face", new Vector2(0f, 210f), faceSize, Color.white);
        face.preserveAspect = true;
        face.enabled = model == null;
        body = model != null ? model.GetComponentInParent<Animator>().transform : face.transform;
        bodyScale = body.localScale;
        bodyRotation = body.localRotation;
        faceBlock = new MaterialPropertyBlock();
        napLesson = NapLessonFrom(run.Rules.Witch.StartFullness);

        frame = TempUi.CreateImage(transform, "Gauge", Vector2.zero, gaugeSize + Vector2.one * FrameWidth * 2f, frameColor);
        TempUi.CreateImage(frame.transform, "Empty", Vector2.zero, gaugeSize, emptyColor);
        fill = TempUi.CreateImage(frame.transform, "Fill", new Vector2(0f, -gaugeSize.y / 2f), gaugeSize, normalColor);
        fill.rectTransform.pivot = new Vector2(0.5f, 0f);
        // 소화가 빨라지는 자리
        foreach (float step in run.Rules.Witch.DigestSteps)
            TempUi.CreateImage(frame.transform, "Step", new Vector2(0f, (step - 0.5f) * gaugeSize.y), new Vector2(gaugeSize.x, 3f), frameColor);

        timeText = NewText("Time", timePosition, 44);
        gainHome = gainPosition;
        gainText = NewText("Gain", gainHome, 36);
        gainText.color = Color.clear;

        // 라운드가 끝나면 이 화면은 꺼져서 Update가 돌지 않는다. 3D 마녀는 이 화면 밖에 있어 알림을 받아 켜고 끈다.
        run.Changed += ShowWitch;
        ShowWitch();
    }

    // 1라운드에서 처음 만난다: 그 전(첫 화면, 튜토리얼)에는 마녀도 게이지도 없다.
    private void ShowWitch()
    {
        bool here = run.Witch != null;
        face.gameObject.SetActive(here);
        body.gameObject.SetActive(here);
        frame.gameObject.SetActive(here);
        timeText.gameObject.SetActive(here);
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
        run.Changed -= ShowWitch;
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
            shownAsleep = false;
        }
        if (run.SandwichesFed > shownSandwiches)
        {
            shownSandwiches = run.SandwichesFed;
            ShowScore();
        }
        if (run.BackspacePenalties > shownPenalties)
        {
            shownPenalties = run.BackspacePenalties;
            ShowPenalty();
        }

        if (shownAsleep && !witch.Asleep)
            ShowGain("Hungry again!", hungryColor, 1.5f);
        shownAsleep = witch.Asleep;

        float fullness = run.Guide switch
        {
            PlaytestGuide.Gauge => LessonFullness(Lesson),
            PlaytestGuide.Nap => LessonFullness(napLesson),
            PlaytestGuide.Penalty => PenaltyLessonFullness(),
            _ => witch.Fullness
        };
        float sleepLeft = witch.SleepLeft;
        if (run.Guide == PlaytestGuide.Nap)
        {
            float now = Mathf.Repeat(run.LessonSeconds, napLesson[^1].time);
            sleepLeft = now < NapStarts ? 0f : Mathf.InverseLerp(NapEnds, NapStarts, now) * run.Rules.Witch.SleepSeconds;
        }
        bool asleep = sleepLeft > 0f;
        shownFullness = Mathf.Lerp(shownFullness, fullness, 1f - Mathf.Exp(-12f * Time.deltaTime));
        fill.rectTransform.sizeDelta = new Vector2(gaugeSize.x, gaugeSize.y * shownFullness);
        bool hungry = fullness < hungryBelow;
        bool happy = fullness >= happyFrom;
        happy |= asleep;   // TODO(임시): 자는 얼굴 그림이 없어 만족한 얼굴로 대신한다
        fill.color = asleep ? sleepColor : hungry ? hungryColor : happy ? happyColor : normalColor;
        face.sprite = hungry ? hungryFace : happy ? happyFace : normalFace;
        if (model != null)
            ShowModelFace(hungry ? hungryTexture : happy ? happyTexture : normalTexture);

        if (witch.Endless)
        {
            // 4라운드: 남은 시간 대신, 얼마나 더 자는지나 지금 듣는 약초
            timeText.text = asleep ? $"Zzz {Mathf.CeilToInt(sleepLeft)}" : witch.Effect == Herb.None ? "" : witch.Effect.ToString();
            timeText.color = asleep || witch.Effect == Herb.Sleepy ? sleepColor : hungryColor;
            return;
        }
        int seconds = Mathf.CeilToInt(witch.TimeLeft);
        timeText.text = $"{seconds / 60}:{seconds % 60:00}";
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

    // 샌드위치가 마녀에게 닿았다 (TurtleRaceView가 알려 준다). 먹으면 몸이 톡 움직이고, 별이 0개라 안 먹으면 몸을 젓는다.
    public void Bite(bool eats)
    {
        ResetBody();
        if (eats)
            body.DOPunchScale(Vector3.Scale(bodyScale, new Vector3(0.08f, -0.08f, 0f)), 0.35f, 4);
        else
            body.DOPunchRotation(new Vector3(0f, 0f, 8f), 0.5f, 6);
    }

    // 샌드위치를 완성했다: 얻은 점수와 별이 바로 뜬다.
    private void ShowScore()
    {
        int stars = run.LastStars;
        ShowGain($"+{run.LastScore}  {new string('★', stars)}{new string('☆', PlaytestRules.MaxStars - stars)}",
                 stars == PlaytestRules.MaxStars ? Color.white : stars > 1 ? normalColor : hungryColor, 1f);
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
