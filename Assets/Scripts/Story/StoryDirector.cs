using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 사건 순서표를 진행하는 사람: "지금 이야기가 진행 중인가"의 주인.
// 하루(DayController)가 시간대가 바뀔 때, 밤에 이겼을 때 알려 주면, 순서표에서 때가 맞는 장면을 차례대로 튼다.
// 대화는 StoryDialogue, 컷신은 CutscenePlayer, 영상은 VideoBeatView가 보여 준다. 무엇을 멈출지는 모른다.
public class StoryDirector : MonoBehaviour
{
    [SerializeField] private ChapterScript chapter;
    [SerializeField] private StoryDialogue dialogue;
    [SerializeField] private CutscenePlayer cutscenes;
    [SerializeField] private VideoBeatView video;

    [Tooltip("에디터 테스트용: 켜면 이야기 장면(대화·영상·컷신) 없이 하루만 돈다. 빌드(실제 게임)에서는 무시한다")]
    [SerializeField] private bool skipInEditor;

    private readonly Queue<StoryBeat> pending = new Queue<StoryBeat>();
    private bool running;

    // 장면이 남아 있거나 대화창이 떠 있으면 true. 하루는 이 동안 멈춘다.
    public bool IsBusy => running || dialogue.IsTalking;

    public event Action BusyChanged;

    private void Awake()
    {
        dialogue.Started += RaiseBusyChanged;
        dialogue.Ended += RaiseBusyChanged;
    }

    private void OnDestroy()
    {
        dialogue.Started -= RaiseBusyChanged;
        dialogue.Ended -= RaiseBusyChanged;
    }

    public void OnPhaseStarted(int day, DayPhase phase) =>
        Enqueue(beat => beat.trigger == StoryTrigger.PhaseStarted && beat.day == day && beat.phase == phase);

    public void OnNightWon(int day) =>
        Enqueue(beat => beat.trigger == StoryTrigger.NightWon && beat.day == day);

    // 이야기가 걸린 밤인가. 이런 밤에는 지면 다시 싸우기만 할 수 있다(기획서 3.0).
    public bool IsStoryNight(int day) =>
        Beats.Any(beat => beat.trigger == StoryTrigger.NightWon && beat.day == day);

    // 순서표가 비어 있거나(테스트 씬 등) 에디터에서 건너뛰기를 켜면 장면 없이 하루만 돈다.
    private IEnumerable<StoryBeat> Beats => chapter != null && !(skipInEditor && Application.isEditor) ? chapter.Beats : Array.Empty<StoryBeat>();

    private void Enqueue(Func<StoryBeat, bool> match)
    {
        foreach (StoryBeat beat in Beats.Where(match))
            pending.Enqueue(beat);
        if (pending.Count > 0 && !running)
            StartCoroutine(Run());   // 첫 yield 전까지는 바로 돌아서, 부른 쪽이 같은 프레임에 IsBusy를 본다
    }

    private IEnumerator Run()
    {
        running = true;
        RaiseBusyChanged();
        while (pending.Count > 0)
            yield return Play(pending.Dequeue());
        running = false;
        RaiseBusyChanged();
    }

    private IEnumerator Play(StoryBeat beat)
    {
        switch (beat.kind)
        {
            case StoryBeatKind.Dialogue:
                dialogue.Play(beat.yarnNode);
                yield return new WaitWhile(() => dialogue.IsTalking);
                break;
            case StoryBeatKind.Video:
                yield return video.Play(beat.video, beat.yarnNode);
                break;
            case StoryBeatKind.Cutscene:
                yield return cutscenes.Play(beat.cutsceneScene, beat.cutsceneId);
                break;
        }
    }

    private void RaiseBusyChanged() => BusyChanged?.Invoke();
}
