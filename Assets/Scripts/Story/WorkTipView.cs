using System.Threading;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

// 일하는 중 안내 카드(시안 B ⑤). 왼쪽 위에 잠깐 떴다가 저절로 다음 줄로 넘어간다.
// 게임을 멈추지 않고 키 입력도 받지 않는다. (기획서 4.1 대화창)
public class WorkTipView : DialoguePresenterBase
{
    [SerializeField] private SpeakerBook book;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private Image face;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text body;
    [Tooltip("남은 시간 막대 (Image Type = Filled)")]
    [SerializeField] private Image timerBar;
    [Tooltip("한 줄이 떠 있는 시간(초). TODO(임시): 플레이 테스트로 정한다")]
    [SerializeField, Min(0.5f)] private float secondsPerLine = 4f;
    [SerializeField, Min(0f)] private float fadeSeconds = 0.2f;

    private void Awake() => group.alpha = 0f;

    public override YarnTask OnDialogueStartedAsync(CancellationToken token) => Fade(1f);
    public override YarnTask OnDialogueCompleteAsync(CancellationToken token) => Fade(0f);

    private YarnTask Fade(float alpha)
    {
        group.DOKill();
        group.DOFade(alpha, fadeSeconds);
        return YarnTask.CompletedTask;
    }

    public override async YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
    {
        SpeakerData speaker = book.Find(line.CharacterName);
        nameText.text = speaker != null ? speaker.DisplayName : line.CharacterName;
        face.sprite = speaker != null ? speaker.Portrait : null;
        body.text = line.TextWithoutCharacterName.Text;

        float left = secondsPerLine;
        while (left > 0f && !token.IsNextContentRequested)
        {
            timerBar.fillAmount = left / secondsPerLine;
            left -= Time.unscaledDeltaTime;
            await YarnTask.Yield();
        }
        timerBar.fillAmount = 0f;
    }
}
