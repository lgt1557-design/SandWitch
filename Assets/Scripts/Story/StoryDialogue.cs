using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Yarn.Unity;

// "지금 이야기 장면 중인가"의 주인. (기획서 4.1 대화창)
// 이야기 장면: 게임이 멈추고 대화창이 뜬다. Enter = 줄 전체 보기 / 다음 줄, Tab = 대화 전체 건너뛰기.
// 일하는 중 안내: 게임을 멈추지 않는 작은 카드. 입력을 받지 않고 저절로 넘어간다.
// 무엇을 멈출지는 모른다. 하루(DayController)가 Started/Ended를 듣고 스스로 멈춘다.
public class StoryDialogue : MonoBehaviour
{
    [Tooltip("이야기 장면용. 보여 주는 틀은 DialogueBoxView")]
    [SerializeField] private DialogueRunner storyRunner;
    [Tooltip("일하는 중 안내용. 보여 주는 틀은 WorkTipView")]
    [SerializeField] private DialogueRunner tipRunner;
    [Tooltip("Yarn의 줄 넘기기 도우미. 줄이 다 나왔는지 스스로 알아서, Enter 하나로 '전체 보기 / 다음 줄'을 고른다")]
    [SerializeField] private LineAdvancer advancer;

    private InputAction advanceAction;
    private InputAction skipAction;

    public bool IsTalking { get; private set; }

    public event Action Started;
    public event Action Ended;

    private void Awake()
    {
        advanceAction = new InputAction("StoryAdvance", InputActionType.Button);
        advanceAction.AddBinding("<Keyboard>/enter");
        advanceAction.AddBinding("<Keyboard>/numpadEnter");
        advanceAction.performed += _ => Advance();
        skipAction = new InputAction("StorySkip", InputActionType.Button, "<Keyboard>/tab");
        skipAction.performed += _ => Skip();
    }

    private void OnEnable()
    {
        advanceAction.Enable();
        skipAction.Enable();
    }

    private void OnDisable()
    {
        advanceAction.Disable();
        skipAction.Disable();
    }

    private void OnDestroy()
    {
        advanceAction.Dispose();
        skipAction.Dispose();
    }

    // .yarn 파일의 노드(title) 하나를 이야기 장면으로 보여 준다. 이미 대화 중이면 무시한다.
    public async void Play(string node)
    {
        if (IsTalking)
            return;
        IsTalking = true;
        Started?.Invoke();
        try
        {
            await storyRunner.RunDialogue(node);
        }
        finally
        {
            IsTalking = false;
            Ended?.Invoke();
        }
    }

    // 일하는 중 안내. 앞의 안내가 떠 있으면 끊고 새 안내를 띄운다.
    public async void ShowTip(string node)
    {
        if (tipRunner.IsDialogueRunning)
            await tipRunner.Stop();
        await tipRunner.RunDialogue(node);
    }

    private void Advance()
    {
        if (IsTalking)
            advancer.RequestHurryUpContent();   // 나오는 중이면 줄 전체, 다 나왔으면 다음 줄
    }

    private void Skip()
    {
        if (IsTalking)
            advancer.RequestDialogueCancellation();
    }
}
