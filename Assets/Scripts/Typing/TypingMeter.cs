using System.Collections.Generic;
using UnityEngine;

// 최근 타이핑 속도(타/분)와 정확도를 잰다. 낮·밤 공통 타이핑 틀의 일부이고 게임에 하나. (기획서 4.4, 4.16)
// 자격증 시험과 실시간 음악은 여기 값을 읽기만 한다.
// 키 격자(KeyGridView, CounterKeyGrid)가 열린 칸이 눌릴 때 Record로 알린다. 닫힌 칸은 세지 않는다(소리 없음과 같다).
// 시계는 타이핑 화면에 있을 때(TypingInput이 켜져 있을 때)만 흐른다. 걸어 다니거나 멈춘 동안 값이 그대로 남는다.
// CounterSkins처럼 낮 씬과 전투 씬 모두에 두고, 먼저 생긴 하나(Active)만 남는다.
[DefaultExecutionOrder(-100)]
public class TypingMeter : MonoBehaviour
{
    public static TypingMeter Active { get; private set; }

    [Tooltip("최근 몇 초를 재는가")]
    [SerializeField, Min(1f)] private float windowSeconds = 10f;   // TODO(임시): 기획서 4.16 '약 10초'
    [Tooltip("막 시작했을 때 이보다 짧은 시간으로는 나누지 않는다. 첫 키 몇 번에 숫자가 튀지 않게")]
    [SerializeField, Min(0.1f)] private float minSeconds = 3f;     // TODO(임시)

    private struct Press
    {
        public float Time;
        public bool Right;
    }

    private readonly Queue<Press> presses = new Queue<Press>();
    private float clock;            // 타이핑 화면에 있던 시간만 흐르는 시계
    private float firstPressTime = -1f;
    private int rightCount;

    // 최근 시간 창 안의 타수(맞는 키 + 틀린 키, 1분 기준). (구현 중 결정 2026-12-20)
    public float KeysPerMinute { get; private set; }
    // 최근 시간 창 안의 정확도(0~1) = 맞는 키 ÷ 누른 키. 누른 키가 없으면 1.
    public float Accuracy { get; private set; } = 1f;
    // 최근 시간 창 안에 누른 키 수. 0이면 아직 잴 것이 없다.
    public int RecentPresses => presses.Count;

    // 타이핑 입력은 켜져 있지만 재면 안 되는 화면(플레이테스트의 결과·고르기 화면)에서 쓰는 쪽이 켠다.
    public bool Paused { get; set; }
    // 지금 시계가 흐르나. 음악 단계도 이때만 따진다.
    public bool IsMeasuring => !Paused && TypingInput.AnyEnabled;

    private void Awake()
    {
        if (Active != null && Active != this)
        {
            Destroy(gameObject);
            return;
        }
        Active = this;
    }

    private void OnDestroy()
    {
        if (Active == this)
            Active = null;
    }

    private void Update()
    {
        if (!IsMeasuring)
            return;
        clock += Time.deltaTime;
        Recalculate();
    }

    // 처음부터 다시 잰다 (플레이테스트의 새 라운드).
    public void Clear()
    {
        presses.Clear();
        rightCount = 0;
        firstPressTime = -1f;
        KeysPerMinute = 0f;
        Accuracy = 1f;
    }

    // 열린 칸을 눌렀다. right: 맞는 키인가.
    public void Record(bool right)
    {
        if (Paused)
            return;   // 라운드 전에 손을 올리는 키는 세지 않는다
        if (firstPressTime < 0f)
            firstPressTime = clock;
        presses.Enqueue(new Press { Time = clock, Right = right });
        if (right)
            rightCount++;
        Recalculate();
    }

    private void Recalculate()
    {
        while (presses.Count > 0 && presses.Peek().Time < clock - windowSeconds)
        {
            if (presses.Dequeue().Right)
                rightCount--;
        }

        if (firstPressTime < 0f)
            return;
        float seconds = Mathf.Clamp(clock - firstPressTime, minSeconds, windowSeconds);
        KeysPerMinute = presses.Count / seconds * 60f;
        Accuracy = presses.Count > 0 ? (float)rightCount / presses.Count : 1f;
    }
}
