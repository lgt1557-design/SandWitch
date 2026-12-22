using System;
using DG.Tweening;
using UnityEngine;

// 같은 자리에 겹쳐 둔 조리대들을 바꿔 보여 준다: 열린 통이 한꺼번에 뒤집히면 다음 조리대의 재료가 나온다.
// 카메라가 좌우로 오가면 어지럽다는 의견이 있어서 카메라 대신 통을 움직인다. (구현 중 결정 2026-12-22)
// 보여 주기만 한다. 뒤집히는 동안에도 키는 다음 조리대에 바로 들어간다.
public class CounterFlip : MonoBehaviour
{
    [SerializeField] private CounterKeyGrid[] counters = Array.Empty<CounterKeyGrid>();
    [Tooltip("통이 다 뒤집히는 시간(초)")]
    [SerializeField, Min(0.01f)] private float seconds = 0.25f;   // TODO(임시)
    [Tooltip("뒤집히는 모양. OutBack = 살짝 지나쳤다가 돌아온다")]
    [SerializeField] private Ease ease = Ease.OutBack;

    private const float Half = 90f;   // 통이 서서 옆면만 보이는 각도. 이때 조리대를 바꾼다
    private const float Full = 180f;

    private CounterKeyGrid shown;
    private CounterKeyGrid leaving;   // 뒤집히며 사라지는 조리대. 다 바뀌었으면 null
    private Tween flip;

    // 처음에는 바로 보이고, 그다음부터는 뒤집힌다.
    public void Show(ZoneType zone)
    {
        CounterKeyGrid next = Array.Find(counters, counter => counter.Zone == zone);
        if (next == null || next == shown)
            return;

        if (shown == null)
        {
            shown = next;
            foreach (CounterKeyGrid counter in counters)
                counter.SetShown(counter == next);
            return;
        }

        flip?.Kill();
        Turn(Full);   // 앞의 뒤집기가 덜 끝났으면 마저 끝낸다
        leaving = shown;
        shown = next;
        flip = DOVirtual.Float(0f, Full, seconds, Turn).SetEase(ease);
    }

    private void Turn(float angle)
    {
        if (leaving != null && angle < Half)
        {
            leaving.TurnOpenBins(angle);
            return;
        }
        if (leaving != null)
        {
            leaving.TurnOpenBins(0f);
            leaving.SetShown(false);
            shown.SetShown(true);
            leaving = null;
        }
        shown.TurnOpenBins(angle - Full);
    }

    private void OnDestroy() => flip?.Kill();
}
