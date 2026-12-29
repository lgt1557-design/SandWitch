using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

// 새로 열린 칸의 뚜껑을 연다: 덜컹거리다가 톡 튀어 올라 돌면서 화면 아래로 떨어진다. (사용자, 2026-12-25)
// 보여 주기만 한다. 뚜껑이 움직이는 동안에도 그 칸의 키는 바로 들어간다.
// 통이 늘었다는 안내가 뜨면 그때 연다. 안내를 이미 봤으면 첫 주문이 나올 때까지 덮어 두었다가 연다. 안 보이는 조리대의 뚜껑은 조용히 치운다.
public class CounterLidOpener : MonoBehaviour
{
    [SerializeField] private PlaytestRun run;
    [SerializeField] private CounterKeyGrid[] counters;
    [SerializeField] private Camera viewCamera;

    [Header("빠르기(초)")]
    [Tooltip("덜컹거리는 시간")]
    [SerializeField, Min(0.01f)] private float rattleSeconds = 0.45f;   // TODO(임시)
    [Tooltip("튀어 올라 화면 아래로 떨어지기까지")]
    [SerializeField, Min(0.01f)] private float flySeconds = 0.8f;       // TODO(임시)
    [Tooltip("여러 칸이 열릴 때 뚜껑 사이의 간격")]
    [SerializeField, Min(0f)] private float stagger = 0.12f;            // TODO(임시)
    [Tooltip("한꺼번에 많이 열릴 때 첫 뚜껑과 마지막 뚜껑 사이의 최대 시간. 33칸 라운드는 스물한 칸이 라운드를 알리는 3초 안에 다 열려야 한다")]
    [SerializeField, Min(0f)] private float maxSpread = 1.3f;           // TODO(임시)

    [Tooltip("통이 늘었다는 안내가 뜬 뒤 뚜껑이 덜컹거리기 시작할 때까지")]
    [SerializeField, Min(0f)] private float lessonDelay = 0.5f;         // TODO(임시)

    [Header("덜컹거림")]
    [SerializeField, Min(1)] private int rattles = 3;
    [Tooltip("마지막에 기우는 각도. 처음에는 작다")]
    [SerializeField, Min(0f)] private float rattleDegrees = 8f;
    [Tooltip("마지막에 들썩이는 높이(m)")]
    [SerializeField, Min(0f)] private float rattleHeight = 0.02f;

    [Header("날아감 (화면 기준, m)")]
    [SerializeField, Min(0f)] private float jump = 0.22f;
    [SerializeField, Min(0f)] private float fall = 1.6f;
    [SerializeField, Min(0f)] private float sideways = 0.16f;
    [Tooltip("카메라 쪽으로 나오는 거리. 조리대와 도마 앞을 지나가게 한다")]
    [SerializeField, Min(0f)] private float towardCamera = 0.6f;
    [SerializeField] private float spinDegrees = 300f;

    private const float JumpPart = 0.38f;   // 나는 시간 가운데 튀어 오르는 몫

    public event Action Rattled;   // 보이는 뚜껑 하나가 덜컹거리기 시작했다
    public event Action Popped;    // 뚜껑 하나가 튀어 올랐다

    private readonly HashSet<(CounterKeyGrid, Key)> opening = new HashSet<(CounterKeyGrid, Key)>();
    private readonly List<(CounterKeyGrid counter, Key key, Transform lid)> toOpen = new List<(CounterKeyGrid, Key, Transform)>();   // 이번 프레임에 열기 시작할 뚜껑
    private bool holding;

    // 통이 늘었다고 알려 주는 때이거나, 첫 주문이 나와 칠 수 있게 된 때. 끝없는 배고픔에서는 라운드를 알리는 때
    private bool Ready => run.Guide is PlaytestGuide.NewBins or PlaytestGuide.HerbBins ? run.LessonSeconds >= lessonDelay
                          : run.State == PlaytestState.Playing && !run.IsPaused && run.Guide == PlaytestGuide.None
                          && (run.OrderNumber > 0 || run.Announcing) && !run.Choosing && (run.Race == null || run.Race.Phase == RacePhase.Running);

    private void Update()
    {
        if (!holding)
        {
            // 게임을 켤 때 이미 열려 있는 칸은 그냥 열려 있게, 모두의 Start가 끝난 뒤부터 잡아 둔다.
            holding = true;
            foreach (CounterKeyGrid counter in counters)
                counter.HoldLids = true;
        }
        ReleaseOldLids();
        if (!Ready)
            return;

        toOpen.Clear();
        foreach (CounterKeyGrid counter in counters)
            foreach (Key key in TypingKeyLayout.AllKeys)
            {
                Transform lid = counter.HeldLid(key);
                if (lid == null || opening.Contains((counter, key)))
                    continue;
                if (counter.IsShown)
                    toOpen.Add((counter, key, lid));
                else
                    counter.ReleaseLid(key);
            }

        float gap = Mathf.Min(stagger, maxSpread / Mathf.Max(1, toOpen.Count - 1));
        for (int i = 0; i < toOpen.Count; i++)
            Open(toOpen[i].counter, toOpen[i].key, toOpen[i].lid, i, i * gap);
    }

    // 재료 칸이 새로 열리는 것은 1라운드와 끝없는 배고픔뿐이다. 게임을 켜고 뒤 라운드부터 시작하면(이어 하기, 라운드 고르기) 이미 열려 있던 것처럼 바로 치운다.
    private void ReleaseOldLids()
    {
        if (run.State != PlaytestState.Playing || run.RoundNumber == 1 || run.Endless != null)
            return;
        foreach (CounterKeyGrid counter in counters)
            foreach (Key key in TypingKeyLayout.AllKeys)
                if (run.Race == null || (key != PlaytestRun.SleepyKey && key != PlaytestRun.ZippyKey))
                    counter.ReleaseLid(key);
    }

    private void OnDestroy() => DOTween.Kill(this);

    private void Open(CounterKeyGrid counter, Key key, Transform lid, int order, float delay)
    {
        opening.Add((counter, key));
        Vector3 position = lid.localPosition;
        Quaternion rotation = lid.localRotation;
        float side = order % 2 == 0 ? -1f : 1f;

        // 덜컹거리는 동안은 통에 붙은 뚜껑 그대로다. 도중에 칸이 다시 닫혀도 제자리로 돌아간다.
        DOVirtual.Float(0f, 1f, rattleSeconds, Rattle).SetEase(Ease.Linear).SetDelay(delay).SetTarget(this)
                 .OnStart(() => Rattled?.Invoke())
                 .OnComplete(() =>
                 {
                     Rest();
                     if (counter.HeldLid(key) == null || !counter.IsShown)
                     {
                         Release();
                         return;
                     }
                     Fly(lid, side);
                     Popped?.Invoke();
                     lid.gameObject.SetActive(false);
                     // 글자는 뚜껑 앞에 그려지므로, 뚜껑이 다 튀어 오른 뒤에 띄운다.
                     DOVirtual.DelayedCall(flySeconds * JumpPart, Release, false).SetTarget(this);
                 });

        void Release()
        {
            opening.Remove((counter, key));
            counter.ReleaseLid(key);
        }

        void Rest() => lid.SetLocalPositionAndRotation(position, rotation);

        void Rattle(float t)
        {
            Rest();
            float swing = Mathf.Sin(t * rattles * Mathf.PI);   // 들썩일 때마다 반대쪽으로 기운다
            float strength = Mathf.Lerp(0.5f, 1f, t);
            lid.position += viewCamera.transform.up * (Mathf.Abs(swing) * strength * rattleHeight);
            lid.rotation = Quaternion.AngleAxis(swing * strength * rattleDegrees * side, viewCamera.transform.forward) * lid.rotation;
        }
    }

    // 통에서 떼어 낸 뚜껑 하나를 날린다. 통이 눌리거나 조리대가 뒤집혀도 상관없이 떨어진다.
    private void Fly(Transform lid, float side)
    {
        Transform flying = Instantiate(lid, lid.position, lid.rotation);
        flying.localScale = lid.lossyScale;
        Vector3 start = flying.position;
        Quaternion rotation = flying.rotation;
        Transform view = viewCamera.transform;
        Vector3 axis = lid.parent.up;   // 뚜껑의 윗면을 축으로 돈다. 다른 축으로 돌면 빛을 등져 갑자기 어두워진다
        DOVirtual.Float(0f, 1f, flySeconds, Move).SetEase(Ease.Linear).SetTarget(this)
                 .OnComplete(() => Destroy(flying.gameObject));

        void Move(float t)
        {
            float up = t < JumpPart ? jump * Mathf.Sin(t / JumpPart * Mathf.PI / 2f)
                                    : jump - fall * Mathf.Pow((t - JumpPart) / (1f - JumpPart), 2f);
            float near = Mathf.Min(1f, t / JumpPart);
            flying.position = start + view.up * up + view.right * (side * sideways * t) - view.forward * (towardCamera * near);
            flying.rotation = Quaternion.AngleAxis(side * spinDegrees * t, axis) * rotation;
        }
    }
}
