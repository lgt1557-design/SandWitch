using UnityEngine;

// 음악 단계(보통 / 빠름 / 최고)를 나누는 타수 기준. 모든 곡이 같은 것을 쓴다. (기획서 4.16)
// 곡이 달라도 "내가 빨라졌다"는 신호가 같게 느껴지도록 곡마다 두지 않는다.
[CreateAssetMenu(fileName = "MusicStageRules", menuName = "Sandwich/Music Stage Rules")]
public class MusicStageRules : ScriptableObject
{
    [Tooltip("한 단계 올라가는 타수(타/분). 0번 = 보통→빠름, 1번 = 빠름→최고. 작은 것부터")]
    public float[] thresholds = { 120f, 200f };   // TODO(임시): 플레이 테스트로 정한다

    [Tooltip("올라가는 기준을 이 시간 동안 계속 넘어야 한 단계 올라간다(초)")]
    [Min(0f)] public float upHoldSeconds = 4f;     // TODO(임시)

    [Tooltip("내려갈 때는 기준보다 이만큼 낮아야 한다(타/분). 기준 근처에서 오르내리지 않게")]
    [Min(0f)] public float downMargin = 20f;       // TODO(임시)

    [Tooltip("내려가는 기준 아래에 이 시간 동안 계속 있어야 한 단계 내려간다(초)")]
    [Min(0f)] public float downHoldSeconds = 6f;   // TODO(임시)
}
