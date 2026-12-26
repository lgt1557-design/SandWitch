using System;
using UnityEngine;
using UnityEngine.UI;

// 마녀가 친구들이라며 소개하는 벌레들. 모자 챙에 나란히 날아와 앉아 있다가, 대화가 끝나면(건너뛰어도) 날아간다. (2026-12-26 사용자)
// 보여 주기만 한다. 언제 오는지는 PlaytestRun의 Talk에서 읽고, 벌레의 그림은 주문서의 벌레(TicketBugView)와 같은 것을 쓴다.
// 화면에 그리지만 자리와 크기는 마녀의 머리뼈를 따라간다. 카메라가 움직여도 모자에 붙어 있다.
[RequireComponent(typeof(RectTransform))]
public class TalkBugs : MonoBehaviour
{
    [Serializable]
    private class Seat
    {
        public BugKind kind;
        [Tooltip("머리뼈에서 앉을 자리까지 (마녀가 보는 쪽이 +z, m)")] public Vector3 place;
        [Tooltip("모형의 1이 몇 m인가")] public float size = 0.1f;
        [Tooltip("앉은 각도")] public float angle;
        [Tooltip("날아오고 날아가는 쪽 (오른쪽이 0, 위가 90)")] public float heading = 90f;
    }

    [SerializeField] private PlaytestRun run;
    [SerializeField] private TicketBugView looks;
    [Tooltip("마녀의 머리뼈")]
    [SerializeField] private Transform head;
    [Header("앉는 자리: 화면 왼쪽부터")]
    [SerializeField] private Seat[] seats = new Seat[0];   // TODO(임시)
    [Header("시간(초)")]
    [SerializeField, Min(0.01f)] private float comeSeconds = 0.8f;    // TODO(임시)
    [SerializeField, Min(0.01f)] private float goSeconds = 0.7f;      // TODO(임시)
    [Tooltip("한 마리씩 이만큼 늦게 온다")]
    [SerializeField, Min(0f)] private float comeGap = 0.3f;           // TODO(임시)
    [Tooltip("한 마리씩 이만큼 늦게 떠난다")]
    [SerializeField, Min(0f)] private float goGap = 0.08f;            // TODO(임시)
    [Tooltip("얼마나 먼 데서 날아오나 (m)")]
    [SerializeField, Min(0f)] private float reach = 1.3f;             // TODO(임시)

    private Camera view;
    private RawImage[] bodies;
    private bool here;
    private float sinceCame;
    private float sinceLeft;

    public event Action<BugKind> FlewOff;   // 한 마리가 모자를 떠나는 순간. 소리는 ForestSounds가 낸다

    private void Awake()
    {
        view = Camera.main;
        bodies = new RawImage[seats.Length];
        for (int i = 0; i < seats.Length; i++)
        {
            bodies[i] = new GameObject(seats[i].kind.ToString(), typeof(RectTransform)).AddComponent<RawImage>();
            bodies[i].transform.SetParent(transform, false);
            bodies[i].raycastTarget = false;
            bodies[i].enabled = false;
        }
    }

    // 카메라와 마녀가 그 프레임의 자리를 잡은 뒤에 그린다
    private void OnEnable() => Canvas.willRenderCanvases += Draw;

    private void OnDisable()
    {
        Canvas.willRenderCanvases -= Draw;
        here = false;
        foreach (RawImage body in bodies)
            body.enabled = false;
    }

    private void Update()
    {
        if (run.Talk != null && run.Talk.BugsCame && !run.Talk.Parting)
        {
            if (!here)
                sinceCame = 0f;
            here = true;
            sinceLeft = 0f;
            sinceCame += Time.deltaTime;
        }
        else if (here)
        {
            float before = sinceLeft;
            sinceLeft += Time.deltaTime;
            for (int i = 0; i < seats.Length; i++)
                if (ComeTime(i) > 0f && before <= i * goGap && sinceLeft > i * goGap)
                    FlewOff?.Invoke(seats[i].kind);
            here = sinceLeft < goSeconds + (seats.Length - 1) * goGap;
        }
    }

    private float ComeTime(int i) => sinceCame - i * comeGap;

    private void Draw()
    {
        for (int i = 0; i < seats.Length; i++)
        {
            bodies[i].enabled = here && ComeTime(i) > 0f;
            if (bodies[i].enabled)
                DrawBug(seats[i], bodies[i], i);
        }
    }

    private void DrawBug(Seat seat, RawImage body, int index)
    {
        float come = ComeTime(index), gone = sinceLeft - index * goGap;
        float far = 0f;   // 앉을 자리에서 떨어진 거리(m)
        float turned = 0f;   // 1이면 나는 쪽을 본다
        float alpha = 1f;
        int cell;
        if (come < comeSeconds)
        {
            // 빠르게 다가와, 거의 다 왔을 때 날개를 접으며 앉는다
            float left = Mathf.Pow(1f - Mathf.Clamp01(come / (comeSeconds * 0.85f)), 2.2f);
            far = reach * left;
            turned = Mathf.Clamp01(left * 2.5f);
            float landing = come - comeSeconds * 0.75f;
            cell = landing < 0f ? BugLook.Flying(come) : BugLook.Landing(landing);
            alpha = Mathf.Clamp01(come / 0.08f);
        }
        else
            cell = BugLook.Sitting(come - comeSeconds, index);
        if (gone > 0f)
        {
            float share = Mathf.Clamp01(gone / goSeconds);
            far += reach * 1.6f * share * share;
            turned = Mathf.Max(turned, Mathf.Clamp01(gone / 0.15f));
            cell = BugLook.Startled(gone);
            alpha *= 1f - Mathf.InverseLerp(0.7f, 1f, share);
        }

        Vector3 at = view.WorldToScreenPoint(head.position + head.rotation * seat.place);
        float scale = transform.lossyScale.x;   // 화면의 픽셀과 캔버스의 단위
        float metre = view.pixelHeight / (2f * at.z * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad)) / scale;
        Vector2 way = new Vector2(Mathf.Cos(seat.heading * Mathf.Deg2Rad), Mathf.Sin(seat.heading * Mathf.Deg2Rad));
        // 올 때는 살짝 휘어서 온다
        Vector2 sway = new Vector2(-way.y, way.x) * (0.12f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(far / reach)));
        Vector2 spot = (Vector2)transform.InverseTransformPoint(new Vector3(at.x, at.y, 0f));
        looks.LookOf(seat.kind).Place(body, cell, spot + (way * far + sway) * metre, seat.size * metre,
                                      Mathf.LerpAngle(seat.angle, seat.heading - 90f, turned), alpha);
    }
}
