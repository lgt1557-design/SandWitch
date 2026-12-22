using UnityEngine;

// 단계를 나누는 기준과 단계마다의 음악 빠르기. 모든 곡이 같은 것을 쓴다. (기획서 4.16)
// 기준의 단위는 쓰는 쪽이 정한다: 본 게임은 타수(타/분), 조리대 플레이테스트는 초당 점수.
// 곡이 달라도 "내가 빨라졌다"는 신호가 같게 느껴지도록 곡마다 두지 않는다.
[CreateAssetMenu(fileName = "MusicStageRules", menuName = "Sandwich/Music Stage Rules")]
public class MusicStageRules : ScriptableObject
{
    [Tooltip("한 단계 올라가는 기준(타/분 또는 점/초). 작은 것부터. 개수가 곧 단계 수(보통 제외)")]
    public float[] thresholds = { 120f, 200f };   // TODO(임시): 플레이 테스트로 정한다

    [Tooltip("단계마다 음악 빠르기. 0번 = 보통, 그다음부터 위 기준과 차례로 짝. 기준보다 하나 많게. 곡에 있는 빠르기(1.0~1.4) 중 가장 가까운 파일을 쓴다")]
    public float[] tempos = { 1f, 1.2f, 1.4f };   // TODO(임시): 들어 보고 정한다

    [Tooltip("올라가는 기준을 이 시간 동안 계속 넘어야 한 단계 올라간다(초)")]
    [Min(0f)] public float upHoldSeconds = 4f;     // TODO(임시)

    [Tooltip("내려갈 때는 기준보다 이만큼 낮아야 한다(기준과 같은 단위). 기준 근처에서 오르내리지 않게")]
    [Min(0f)] public float downMargin = 20f;       // TODO(임시)

    [Tooltip("내려가는 기준 아래에 이 시간 동안 계속 있어야 한 단계 내려간다(초)")]
    [Min(0f)] public float downHoldSeconds = 6f;   // TODO(임시)

    public float TempoOf(int stage) => tempos.Length == 0 ? 1f : tempos[Mathf.Clamp(stage, 0, tempos.Length - 1)];
}
