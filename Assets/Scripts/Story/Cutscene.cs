using UnityEngine;
using UnityEngine.Playables;

// 인게임 컷신 하나 (Timeline). 씬에 놓고 id로 찾는다. (기획서 3.0)
// Timeline의 신호(Signal) → SignalReceiver → Say("노드 이름")로 대사를 띄운다. 대화 중에는 Timeline이 멈췄다가 끝나면 이어진다.
// 컷신 전용 카메라는 컷신이 도는 동안만 켠다.
[RequireComponent(typeof(PlayableDirector))]
public class Cutscene : MonoBehaviour
{
    [SerializeField] private string id;
    [SerializeField] private Camera cutsceneCamera;

    private PlayableDirector director;
    private StoryDialogue dialogue;

    public string Id => id;
    public bool IsPlaying { get; private set; }

    private void Awake()
    {
        director = GetComponent<PlayableDirector>();
        director.playOnAwake = false;
        director.extrapolationMode = DirectorWrapMode.None;   // 끝나면 멈추고 stopped를 알린다
        if (cutsceneCamera != null)
            cutsceneCamera.enabled = false;
    }

    public void Begin(StoryDialogue storyDialogue)
    {
        dialogue = storyDialogue;
        IsPlaying = true;
        if (cutsceneCamera != null)
            cutsceneCamera.enabled = true;
        director.stopped += OnStopped;
        director.time = 0;
        director.Play();
    }

    // Timeline 신호에서 부른다.
    public void Say(string node)
    {
        if (!IsPlaying || dialogue == null)
            return;
        director.Pause();
        dialogue.Ended += OnLineEnded;
        dialogue.Play(node);
    }

    private void OnLineEnded()
    {
        dialogue.Ended -= OnLineEnded;
        if (IsPlaying)
            director.Resume();
    }

    private void OnStopped(PlayableDirector _)
    {
        director.stopped -= OnStopped;
        if (cutsceneCamera != null)
            cutsceneCamera.enabled = false;
        IsPlaying = false;
    }
}
