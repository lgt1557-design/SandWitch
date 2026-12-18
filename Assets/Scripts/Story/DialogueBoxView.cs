using System.Linq;
using System.Threading;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

// 이야기 장면의 대화창(시안 B, Docs/UI/대화창_시안.html). 보여 주기만 한다. 넘기는 키는 StoryDialogue가 받는다.
// 아래쪽 양피지 상자 + 양쪽 초상화(말하는 쪽 밝게, 듣는 쪽 어둡게). 글자는 한 글자씩 나온다.
// 속 대화(모래, 또는 #inner 태그를 단 줄): 초상화와 이름표 없이 모래색 상자, 기울임 글씨.
public class DialogueBoxView : DialoguePresenterBase
{
    [SerializeField] private SpeakerBook book;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private Image boxImage;
    [SerializeField] private TMP_Text body;
    [SerializeField] private RectTransform nameTag;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private Image leftPortrait;
    [SerializeField] private Image rightPortrait;

    [Header("모양")]
    [SerializeField] private Color normalBoxColor = new Color(0.98f, 0.94f, 0.86f);
    [SerializeField] private Color innerBoxColor = new Color(0.91f, 0.82f, 0.63f);
    [SerializeField] private Color listenerTint = new Color(0.55f, 0.55f, 0.55f);
    [Tooltip("이름표가 상자 가장자리에서 들어온 거리")]
    [SerializeField] private float nameTagInset = 40f;

    [Header("움직임")]
    [Tooltip("1초에 나오는 글자 수. TODO(임시): 플레이 테스트로 정한다")]
    [SerializeField, Min(1f)] private float lettersPerSecond = 40f;
    [SerializeField, Min(0f)] private float fadeSeconds = 0.15f;

    private const string InnerTag = "inner";

    // 한 글자씩 보여 주는 일은 Yarn의 타자기에 맡긴다. ([pause=500/] 같은 Yarn 표시도 그대로 된다)
    // 타자기를 Typewriter로 내놓으면 줄 넘기기 도우미(LineAdvancer)가 거기 붙어서 줄이 다 나왔는지 안다.
    private LetterTypewriter typewriter;

    private void Awake()
    {
        typewriter = new LetterTypewriter { TextElement = body };
        Typewriter = typewriter;
        group.alpha = 0f;
        HidePortraits();
    }

    public override YarnTask OnDialogueStartedAsync(CancellationToken token)
    {
        HidePortraits();
        body.text = "";
        Fade(1f);
        return YarnTask.CompletedTask;
    }

    public override YarnTask OnDialogueCompleteAsync(CancellationToken token)
    {
        Fade(0f);
        return YarnTask.CompletedTask;
    }

    public override async YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
    {
        SpeakerData speaker = book.Find(line.CharacterName);
        bool inner = (speaker != null && speaker.Inner) || line.Metadata.Contains(InnerTag);
        ShowSpeaker(speaker, line.CharacterName, inner);

        typewriter.CharactersPerSecond = lettersPerSecond;
        await typewriter.RunTypewriter(line.TextWithoutCharacterName, token.HurryUpToken);

        // 다음 줄로 넘기거나 Tab으로 끝낼 때까지 기다린다. 끝나는 것은 정상이므로 예외로 내보내지 않는다.
        await YarnTask.WaitUntilCanceled(token.NextContentToken).SuppressCancellationThrow();
    }

    private void Fade(float alpha)
    {
        group.DOKill();
        group.DOFade(alpha, fadeSeconds);
    }

    private void HidePortraits()
    {
        leftPortrait.gameObject.SetActive(false);
        rightPortrait.gameObject.SetActive(false);
    }

    private void ShowSpeaker(SpeakerData speaker, string rawName, bool inner)
    {
        boxImage.color = inner ? innerBoxColor : normalBoxColor;
        body.fontStyle = inner ? FontStyles.Italic : FontStyles.Normal;
        body.color = speaker != null ? speaker.TextColor : Color.black;

        string shownName = speaker != null ? speaker.DisplayName : rawName;
        nameTag.gameObject.SetActive(!inner && !string.IsNullOrEmpty(shownName));
        nameText.text = shownName;

        if (inner || string.IsNullOrEmpty(shownName))   // 속 대화와 이름 없는 해설(프롤로그 글 등)은 초상화 없이
        {
            HidePortraits();
            return;
        }

        bool left = speaker == null || speaker.StandSide == SpeakerData.Side.Left;
        PlaceNameTag(left);
        if (speaker == null)
            return;

        Image talking = left ? leftPortrait : rightPortrait;
        Image listening = left ? rightPortrait : leftPortrait;
        talking.sprite = speaker.Portrait;
        talking.color = Color.white;
        talking.gameObject.SetActive(true);
        listening.color = listenerTint;
        talking.rectTransform.DOKill(true);
        talking.rectTransform.DOPunchScale(Vector3.one * 0.04f, 0.2f, 1, 0f);
    }

    private void PlaceNameTag(bool left)
    {
        float x = left ? 0f : 1f;
        float y = nameTag.anchoredPosition.y;
        nameTag.anchorMin = nameTag.anchorMax = new Vector2(x, nameTag.anchorMin.y);
        nameTag.pivot = new Vector2(x, nameTag.pivot.y);
        nameTag.anchoredPosition = new Vector2(left ? nameTagInset : -nameTagInset, y);
    }
}
