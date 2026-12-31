using UnityEngine;
using UnityEngine.InputSystem;

// 가게에서 뚜껑을 여는 때: 새 재료가 나온 뒤 주인공이 조리대에 서 있으면 연다. 평판은 샌드위치를 내주는 동안, 곧 조리대를 떠나 있을 때 오르므로 돌아와서 볼 때까지 덮어 둔다.
// 안 보이는 쪽 조리대의 뚜껑도 그 조리대로 넘어갈 때까지 기다린다. 게임을 켤 때 이미 나와 있던 재료는 처음부터 열려 있다.
public class ShopLidOpener : CounterLidOpener
{
    [Header("가게")]
    [SerializeField] private LunchRun run;
    [Tooltip("조리대에 선 뒤 뚜껑이 덜컹거리기 시작할 때까지(초). 조리대가 화면에 다 올라올 만큼")]
    [SerializeField, Min(0f)] private float arriveDelay = 0.35f;        // TODO(임시)

    private float stood;   // 조리대에 서 있은 지(초)

    protected override bool Ready => stood >= arriveDelay;

    protected override void Watch() => stood = run.IsWorking && run.AtCounter ? stood + Time.deltaTime : 0f;

    protected override void OnUnseen(CounterKeyGrid counter, Key key) { }
}
