using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// 조리대에 서 있는 동안 화면 가운데에 조리대와 주문서가 나온다: 조리대는 아래에서, 주문서는 위에서. 보여 주기만 하고, 키는 다 나오기를 기다리지 않는다.
// (Docs/가게_초안.md 7장, 시안 Docs/UI/조리대가운데_시안.html D)
// 조리대는 매장에서 멀리 떨어진 곳에 따로 있고, 전용 카메라가 배경이 투명한 그림에 그려 화면에 얹는다. 그래서 주문서와 조리대 사이로는 뒤의 매장이 그대로 보인다.
// 그림은 화면과 같은 크기다. 통의 글자와 그림 주문은 카메라에게 자리를 물어 그대로 화면의 자리로 쓰므로, 카메라 안에서 조리대를 옮기면 함께 옮겨진다.
public class CounterPanel : MonoBehaviour
{
    [SerializeField] private LunchRun run;
    [SerializeField] private Camera view;
    [Tooltip("조리대 그림. 통의 글자보다 뒤, 매장의 손님 표시보다 앞에 있어야 한다")]
    [SerializeField] private RawImage picture;
    [Tooltip("주문서와 인내심처럼 위에서 함께 내려오는 UI")]
    [SerializeField] private RectTransform content;

    [Header("자리 (화면의 너비와 높이가 1)")]
    [Tooltip("조리대와 주문서의 한가운데")]
    [SerializeField, Range(0f, 1f)] private float center = 0.5f;          // 사용자가 정함(2026-12-30): 화면 가운데
    [Tooltip("조리대가 차지하는 너비. 넓은 조리대 모델을 쓰면 이것을 늘린다")]
    [SerializeField, Range(0.1f, 1f)] private float width = 0.25f;        // 사용자가 정함(2026-12-29): 사분의 일 정도
    [Tooltip("주문서가 걸리는 너비")]
    [SerializeField, Range(0.1f, 0.5f)] private float ticketWidth = 0.25f;
    [Tooltip("조리대를 아래로 내리는 만큼. 밑동이 화면 밖으로 나간다")]
    [SerializeField, Range(0f, 0.5f)] private float drop = 0.074f;        // TODO(임시): 시안의 80/1080
    [Tooltip("숨을 때 조리대는 아래로, 주문서는 위로 이만큼 간다")]
    [SerializeField, Range(0.1f, 1f)] private float hideDistance = 0.6f;  // TODO(임시)
    [Tooltip("나오는 부드러움(초). 이 시간의 두 배 반쯤 지나면 거의 다 나온다. 카메라(AreaCamera)와 함께 출발하되, 주문서를 빨리 읽게 먼저 닿는다")]
    [SerializeField, Min(0.01f)] private float comeSmoothSeconds = 0.1f;  // TODO(임시): 0.22초에 확 나오던 것을 바꿈(사용자의 요청 2026-12-31)
    [Tooltip("들어가는 부드러움(초)")]
    [SerializeField, Min(0.01f)] private float goSmoothSeconds = 0.12f;   // TODO(임시)

    [Header("가리는 곳 (손님의 표시가 비켜난다). 메뉴 '가운데 조리대를 씬에 넣기'가 채운다")]
    [Tooltip("같은 자리에 겹친 조리대들")]
    [SerializeField] private CounterKeyGrid[] counters = Array.Empty<CounterKeyGrid>();
    [Tooltip("빵이 놓이는 자리")]
    [SerializeField] private Transform bread;
    [Tooltip("빵과 그 위에 떠 있는 재료의 크기(m)")]
    [SerializeField] private Vector3 breadSize = new Vector3(0.7f, 0.3f, 0.5f);   // TODO(임시)

    private RenderTexture drawn;
    private TicketView ticket;
    private ComboView combo;
    private float hidden = 1f;   // 아직 덜 나온 만큼. 1 숨음, 0 다 나옴
    private float speed;         // hidden이 바뀌는 빠르기. 나오다가 되돌아가도 튀지 않게 이어받는다
    private Rect? paper;   // 마지막으로 본 주문서의 자리. 주문이 바뀌는 사이에도 손님의 표시가 돌아오지 않게 기억한다
    private readonly Vector3[] corners = new Vector3[4];

    private const float CloseEnough = 0.002f;   // 이만큼 남으면 다 움직인 것으로 본다

    private bool IsCalled => run.IsWorking && run.AtCounter;

    // 조리대와 주문서가 있는 칸의 오른쪽 끝과 왼쪽 끝 (화면의 너비가 1)
    public float Right => center + Mathf.Max(width, ticketWidth) / 2f;
    public float Left => center - Mathf.Max(width, ticketWidth) / 2f;

    private void Awake()
    {
        ticket = content.GetComponentInChildren<TicketView>(true);
        combo = content.GetComponentInChildren<ComboView>(true);
        picture.raycastTarget = false;
        view.allowHDR = false;   // HDR 그림에는 투명도를 담을 자리가 없다
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = Color.clear;
        Place();
    }

    private void OnDestroy() => Release();

    // 화면의 세로로 긴 칸. 위아래는 화면 끝까지다
    private void Fill(RectTransform rect, float wide)
    {
        rect.anchorMin = new Vector2(center - wide / 2f, 0f);
        rect.anchorMax = new Vector2(center + wide / 2f, 1f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    // 통의 글자(LateUpdate)보다 먼저 움직인다
    private void Update()
    {
        Slide(IsCalled ? 0f : 1f);
        Place();
    }

    // 천천히 출발해 천천히 멈춘다
    private void Slide(float goal)
    {
        if (hidden == goal || Time.deltaTime <= 0f)
            return;
        hidden = Mathf.SmoothDamp(hidden, goal, ref speed, goal > hidden ? goSmoothSeconds : comeSmoothSeconds);
        if (Mathf.Abs(hidden - goal) > CloseEnough)
            return;
        hidden = goal;
        speed = 0f;
    }

    private void Place()
    {
        Fill(content, ticketWidth);
        content.anchoredPosition = new Vector2(0f, hidden * hideDistance * content.rect.height);
        picture.enabled = view.enabled = hidden < 1f;
        if (!view.enabled)
            return;

        Fit();
        // 그림에서 조리대의 칸만 잘라 보인다. 칸 밖으로 날아가는 샌드위치가 매장 위를 지나가지 않는다
        Fill(picture.rectTransform, width);
        picture.uvRect = new Rect(center - width / 2f, 0f, width, 1f);
        // 그림은 제자리에 두고 그 안의 조리대를 옮긴다 (카메라의 화면은 -1에서 1까지라 두 배)
        Matrix4x4 slide = Matrix4x4.Translate(new Vector3(2f * center - 1f, -2f * (drop + hidden * hideDistance), 0f));
        view.projectionMatrix = slide * Matrix4x4.Perspective(view.fieldOfView, (float)drawn.width / drawn.height, view.nearClipPlane, view.farClipPlane);
    }

    // 그림의 한 점이 화면의 한 점이 되게 크기를 맞춘다
    private void Fit()
    {
        int wide = Mathf.Max(1, Screen.width), high = Mathf.Max(1, Screen.height);
        if (drawn != null && drawn.width == wide && drawn.height == high)
            return;
        Release();
        drawn = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32) { name = "Counter", antiAliasing = Mathf.Max(1, UniversalRenderPipeline.asset.msaaSampleCount) };
        view.targetTexture = drawn;
        picture.texture = drawn;
    }

    private void Release()
    {
        if (drawn == null)
            return;
        if (view != null)
            view.targetTexture = null;
        drawn.Release();
        Destroy(drawn);
        drawn = null;
    }

    // ---------- 가리는 곳: 화면의 픽셀 ----------

    // 조리대와 주문서가 매장을 가리는 칸들. 나오는 중이어도 다 나온 자리로 알려 준다. 조리대에 없으면 빈 목록.
    public void FindCovers(List<Rect> covers)
    {
        covers.Clear();
        if (!IsCalled || hidden >= 1f)
        {
            paper = null;
            return;
        }

        float scale = content.lossyScale.y;
        Vector2 toRest = Vector2.down * (content.anchoredPosition.y * scale) - ticket.Nudge * scale;   // 종이의 흔들림도 뺀다
        if (ticket.Paper.gameObject.activeInHierarchy)
            paper = Moved(OnScreen(ticket.Paper), toRest);
        if (paper != null)
            covers.Add(paper.Value);
        if (combo != null && combo.Tag != null)
            covers.Add(Moved(OnScreen(combo.Tag), toRest));

        Vector2 rise = Vector2.up * (hidden * hideDistance * Screen.height);
        CounterKeyGrid shown = counters.FirstOrDefault(counter => counter.IsShown);
        if (shown != null)
        {
            Rect body = Moved(shown.BodyOnScreen(), rise);
            body.xMin = Mathf.Max(body.xMin, (center - width / 2f) * Screen.width);   // 보이는 칸을 넘지 않는다
            body.xMax = Mathf.Min(body.xMax, (center + width / 2f) * Screen.width);
            covers.Add(body);
        }
        if (bread != null)
            covers.Add(Moved(CounterKeyGrid.OnScreen(view, new Bounds(bread.position + Vector3.up * (breadSize.y / 2f), breadSize)), rise));
    }

    private Rect OnScreen(RectTransform rect)
    {
        rect.GetWorldCorners(corners);   // 화면에 바로 그리는 Canvas라 월드의 자리가 곧 픽셀이다
        return Rect.MinMaxRect(corners.Min(corner => corner.x), corners.Min(corner => corner.y), corners.Max(corner => corner.x), corners.Max(corner => corner.y));
    }

    private static Rect Moved(Rect rect, Vector2 by) => new Rect(rect.position + by, rect.size);
}
