using UnityEngine;
using UnityEngine.InputSystem;

// 숲에서 뚜껑을 여는 때: 통이 늘었다는 안내가 뜨면 그때 연다. 안내를 이미 봤으면 첫 주문이 나올 때까지 덮어 두었다가 연다. 안 보이는 조리대의 뚜껑은 조용히 치운다.
public class PlaytestLidOpener : CounterLidOpener
{
    [Header("숲")]
    [SerializeField] private PlaytestRun run;
    [Tooltip("통이 늘었다는 안내가 뜬 뒤 뚜껑이 덜컹거리기 시작할 때까지")]
    [SerializeField, Min(0f)] private float lessonDelay = 0.5f;         // TODO(임시)

    // 통이 늘었다고 알려 주는 때이거나, 첫 주문이 나와 칠 수 있게 된 때. 끝없는 배고픔에서는 라운드를 알리는 때
    protected override bool Ready => run.Guide is PlaytestGuide.NewBins or PlaytestGuide.HerbBins ? run.LessonSeconds >= lessonDelay
                          : run.State == PlaytestState.Playing && !run.IsPaused && run.Guide == PlaytestGuide.None
                          && (run.OrderNumber > 0 || run.Announcing) && !run.Choosing && (run.Race == null || run.Race.Phase == RacePhase.Running);

    protected override void OnUnseen(CounterKeyGrid counter, Key key) => counter.ReleaseLid(key);

    // 재료 칸이 새로 열리는 것은 1라운드와 끝없는 배고픔뿐이다. 게임을 켜고 뒤 라운드부터 시작하면(이어 하기, 라운드 고르기) 이미 열려 있던 것처럼 바로 치운다.
    protected override void Watch()
    {
        if (run.State != PlaytestState.Playing || run.RoundNumber == 1 || run.Endless != null)
            return;
        foreach (CounterKeyGrid counter in Counters)
            foreach (Key key in TypingKeyLayout.AllKeys)
                if (run.Race == null || (key != PlaytestRun.SleepyKey && key != PlaytestRun.ZippyKey))
                    counter.ReleaseLid(key);
    }
}
