using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 주문서를 가리는 벌레의 그림. 보여 주기만 한다. 무엇을 가리는지는 PlaytestRun의 TicketBug에서, 자리는 TicketView에서 읽는다.
// 키는 한 마리가, 개수는 끝의 두 자리를 무당벌레·나비 두 마리나 옆으로 엎드린 장수풍뎅이 한 마리가 덮는다. (2026-12-25 사용자)
// 내쫓으면 날아가고, 무시하고 조리대를 확정해도 그 자리에서 날아간다. 새 주문서에는 새 벌레가 따로 온다. (2026-12-25 사용자)
// 내쫓을 때만 바람 줄기가 벌레를 밀고 지나간다. 보여 주기만 하고 아무것도 기다리지 않는다. (2026-12-26 사용자)
// 그림과 움직임은 Docs/Art/모델/만들기/벌레 (make_bugs.py, preview_bug.py, wind_sheet.html)에서 왔다.
[RequireComponent(typeof(RectTransform))]
public class TicketBugView : MonoBehaviour
{
    // 벌레 하나의 모습. 크기는 모형의 1이 화면에서 몇 픽셀인가.
    [Serializable]
    private class Look
    {
        public Texture2D sheet;
        [Tooltip("그림 한 칸에 담긴 모형의 넓이")] public float span = 2.9f;
        [Tooltip("몸 가운데가 칸 가운데보다 얼마나 위인가 (모형 크기로)")] public float middle;
        [Header("키를 가릴 때 (한 마리)")]
        public float keySize = 62f;
        [Header("끝의 두 자리를 가릴 때")]
        public float tailSize = 66f;
        [Tooltip("마리마다 앉은 각도. 개수가 곧 몇 마리인가")] public float[] tailAngles = { 7f, -9f };
    }

    [SerializeField] private PlaytestRun run;
    [SerializeField] private TicketView ticket;

    [Header("벌레 (BugKind 순서: 무당벌레, 나비, 장수풍뎅이)")]
    [SerializeField] private Look[] looks =
    {
        new Look { span = 2.9f, middle = -0.10f, keySize = 62f, tailSize = 66f, tailAngles = new[] { 7f, -9f } },
        new Look { span = 2f, middle = 0f, keySize = 52f, tailSize = 60f, tailAngles = new[] { 7f, -9f } },
        new Look { span = 3f, middle = 0.04f, keySize = 62f, tailSize = 84f, tailAngles = new[] { -86f } },
    };
    [Tooltip("날아와 앉는 시간(초)")]
    [SerializeField, Min(0.01f)] private float comeSeconds = 0.4f;
    [Tooltip("놀라서 달아나는 시간(초)")]
    [SerializeField, Min(0.01f)] private float goSeconds = 0.4f;
    [Tooltip("두 마리일 때 둘째가 늦게 오는 시간(초)")]
    [SerializeField, Min(0f)] private float secondDelay = 0.06f;

    [Header("내쫓는 바람")]
    [SerializeField] private Texture2D windSheet;
    [Tooltip("바람이 불고 사라지는 시간(초)")]
    [SerializeField, Min(0.01f)] private float windSeconds = 0.48f;
    [Tooltip("바람의 크기. 1이면 가로 360픽셀")]
    [SerializeField, Min(0f)] private float windSize = 1f;

    // 그림 한 장의 칸: 가로 6, 세로 5. 0~15 앉아서 꼼지락, 16~19 날갯짓, 20~25 내려앉기, 26~29 놀라기
    private const int Columns = 6;
    private const int Rows = 5;
    private const int IdleCells = 16, FlyCell = 16, FlyCells = 4, LandCell = 20, LandCells = 6, StartleCell = 26, StartleCells = 4;
    private const int WindColumns = 4, WindRows = 6;   // 바람 그림. 가운데가 벌레가 앉은 자리, 오른쪽이 부는 쪽
    private static readonly Vector2 WindCell = new Vector2(360f, 180f);
    private const float AwayAngle = 38f;   // 바람이 불고 벌레가 날아가는 쪽 (오른쪽 위)
    private const float KeyAngle = -6f;
    private const float KeySpotSize = 42f;   // 크기를 맞춘 키 칸. 섞인 순서 주문서처럼 칸이 작으면 벌레도 작아진다

    private readonly List<RawImage> bodies = new List<RawImage>();   // 모자라면 더 만들고 남으면 끈다
    private readonly List<RawImage> winds = new List<RawImage>();
    private readonly Vector3[] corners = new Vector3[4];
    private TicketBug shown;
    private float sinceShown;
    private float sinceChased;
    private int used;
    private int usedWinds;

    // 벌레가 앉은 자리들. 주문서에서 그 칸이 없어진 뒤에도 그 자리에서 날아갈 수 있게 적어 둔다.
    private readonly List<Rect> seats = new List<Rect>();
    private readonly List<Rect> found = new List<Rect>();
    private int staying = -1;   // 아직 앉아 있는 자리 수. 섞인 순서 주문서는 가려진 재료를 칠 때마다 줄어든다. 자리를 찾기 전에는 -1

    // 내쫓지 않았는데 앉은 칸이 없어져 날아가는 중인 벌레들
    private readonly List<Leaving> leaving = new List<Leaving>();
    private struct Leaving
    {
        public Rect seat;
        public BugKind kind;
        public bool onCount;
        public float since;
    }

    // 불고 있는 바람들. 불기 시작하면 벌레나 주문서가 어떻게 되든 그 자리에서 끝까지 분다
    private readonly List<Gust> gusts = new List<Gust>();
    private bool blown;   // 지금 벌레에게 이미 불었다
    private struct Gust
    {
        public Rect seat;
        public bool onCount;
        public float since;
    }

    // 안내: 벌레가 와서 첫 재료의 키를, 다음에는 개수를 가리고, 내쫓는 키에 달아나는 시범을 되풀이한다 (초). 올 때마다 다른 벌레다.
    private const float LessonSeconds = 3.2f;
    private const float LessonChaseAt = 2.3f;

    public bool LessonChasing { get; private set; }   // 시범에서 내쫓는 키가 눌린 순간. 안내 화면 제목의 키가 같이 눌린다

    // 내쫓지 않은 벌레가 앉은 칸이 없어져 날아가기 시작하는 순간
    public event Action<TicketBug> FlewOff;

    // 개수를 가리면 한 자리에 여러 마리가 앉기도 한다. 소리도 이만큼 낸다
    public int CountOf(TicketBug bug) => bug.HidesCount ? looks[(int)bug.Kind].tailAngles.Length : 1;

    // 주문서가 그 프레임의 배치를 마친 뒤에 자리를 읽는다. 먼저 읽으면 다시 그린 주문서에서 한 프레임 어긋난다.
    private void OnEnable() => Canvas.willRenderCanvases += Draw;

    private void OnDisable()
    {
        Canvas.willRenderCanvases -= Draw;
        seats.Clear();   // 다시 켜졌을 때 옛 벌레가 날아가지 않게
        leaving.Clear();
        gusts.Clear();
    }

    // 가려질 자리를 주문서에 알린다. 내쫓은 뒤에도 그대로 두어 주문서가 흔들리지 않게 한다.
    private void Update()
    {
        TicketBug bug = run.Bug;
        if (run.Guide == PlaytestGuide.Bugs)
            ticket.HideTail(0, 1);
        else if (bug != null && bug.HidesCount)
            ticket.HideTail(bug.Line, bug.Under);
        else
            ticket.HideTail(-1, 0);
    }

    private void Draw()
    {
        used = usedWinds = 0;
        if (run.Guide == PlaytestGuide.Bugs)
            DrawLesson();
        else
            DrawGame();
        for (int i = used; i < bodies.Count; i++)
            bodies[i].gameObject.SetActive(false);
        for (int i = usedWinds; i < winds.Count; i++)
            winds[i].gameObject.SetActive(false);
    }

    private void DrawGame()
    {
        LessonChasing = false;
        TicketBug bug = run.Bug;
        if (bug != shown)
        {
            LetGo(seats.Count);   // 무시하고 확정했다
            seats.Clear();
            staying = -1;
            shown = bug;
            sinceShown = sinceChased = 0f;
            blown = false;
        }
        if (bug != null && bug.Appeared && sinceChased < goSeconds)
        {
            sinceShown += Time.deltaTime;
            if (bug.Chased)
                sinceChased += Time.deltaTime;
            if (ticket.Shows(bug.Session))   // 주문서가 먼저 넘어간 프레임에는 앞 자리를 그대로 쓴다
                Settle(bug);
            if (bug.Chased && !blown && seats.Count > 0)
            {
                blown = true;
                Blow(bug.HidesCount);
            }
            foreach (Rect seat in seats)
                DrawBugs(seat, bug.Kind, bug.HidesCount, bug.Chased ? sinceChased : -1f);
        }
        else
            seats.Clear();

        for (int i = leaving.Count - 1; i >= 0; i--)
        {
            Leaving one = leaving[i];
            one.since += Time.deltaTime;
            leaving[i] = one;
            if (one.since < goSeconds)
                DrawBugs(one.seat, one.kind, one.onCount, one.since);
            else
                leaving.RemoveAt(i);
        }

        for (int i = gusts.Count - 1; i >= 0; i--)
        {
            Gust gust = gusts[i];
            DrawWind(gust.seat, gust.onCount, gust.since);
            gust.since += Time.deltaTime;
            gusts[i] = gust;
            if (gust.since >= windSeconds)
                gusts.RemoveAt(i);
        }
    }

    // 지금 주문서에서 앉을 자리를 찾는다. 칸이 앞에서부터 줄었으면 그 칸의 벌레는 날아간다. Backspace로 칸이 다시 생겨도 돌아오지 않는다.
    private void Settle(TicketBug bug)
    {
        FindSeats(bug.Line, bug.HidesCount);
        if (staying < 0 && found.Count == 0)
            return;   // 주문서가 아직 자리를 마련하지 않았다
        if (staying >= 0 && found.Count > staying)
            found.RemoveRange(0, found.Count - staying);
        LetGo(seats.Count - found.Count);
        staying = found.Count;
        seats.Clear();
        seats.AddRange(found);
    }

    // 앞에서부터 count자리의 벌레가 날아간다. 이미 달아나던 중이면 이어서 난다.
    private void LetGo(int count)
    {
        if (count > 0 && !shown.Chased)
            FlewOff?.Invoke(shown);
        for (int i = 0; i < count; i++)
            leaving.Add(new Leaving { seat = seats[i], kind = shown.Kind, onCount = shown.HidesCount, since = sinceChased });
    }

    // 앉은 자리마다 바람이 분다. 옆 칸에 나란히 앉았으면(바람 폭의 반보다 가까우면) 묶어서 한 번만 분다. 겹치면 줄기가 엉켜 보인다.
    private void Blow(bool onCount)
    {
        Rect group = seats[0];
        for (int i = 1; i < seats.Count; i++)
        {
            Rect seat = seats[i];
            if (Mathf.Abs(seat.center.y - group.center.y) < seat.height / 2f && seat.xMin - group.xMax < WindSize(seat, onCount).y / 2f)
            {
                group.xMax = seat.xMax;
                continue;
            }
            gusts.Add(new Gust { seat = group, onCount = onCount });
            group = seat;
        }
        gusts.Add(new Gust { seat = group, onCount = onCount });
    }

    private void FindSeats(int line, bool hidesCount)
    {
        found.Clear();
        foreach (RectTransform spot in ticket.SpotsOf(line, hidesCount))
            if (spot != null)
                found.Add(LocalRect(spot));
    }

    private void DrawLesson()
    {
        float passed = run.LessonSeconds;
        int turn = Mathf.FloorToInt(passed / LessonSeconds);
        sinceShown = Mathf.Repeat(passed, LessonSeconds);
        LessonChasing = sinceShown >= LessonChaseAt;
        float chased = LessonChasing ? sinceShown - LessonChaseAt : -1f;
        bool onCount = turn % 2 == 1;
        FindSeats(0, onCount);
        if (chased < goSeconds)
            foreach (Rect seat in found)
                DrawBugs(seat, (BugKind)(turn % looks.Length), onCount, chased);
        if (LessonChasing && chased < windSeconds)
            foreach (Rect seat in found)
                DrawWind(seat, onCount, chased);
    }

    // 한 자리의 벌레들. chased: 달아나기 시작한 뒤 지난 시간. 앉아 있으면 음수
    private void DrawBugs(Rect seat, BugKind kind, bool onCount, float chased)
    {
        Look look = looks[(int)kind];
        if (!onCount)
        {
            DrawBug(look, seat.center, look.keySize * seat.height / KeySpotSize, KeyAngle, 0, 1, chased);
            return;
        }
        int count = look.tailAngles.Length;
        for (int i = 0; i < count; i++)
            DrawBug(look, new Vector2(seat.xMin + seat.width * (i + 0.5f) / count, seat.center.y), look.tailSize, look.tailAngles[i], i, count, chased);
    }

    // 벌레 한 마리. at: 몸 가운데가 앉을 자리, size: 모형의 1이 몇 픽셀인가, index: 몇 마리 가운데 몇 번째
    private void DrawBug(Look look, Vector2 at, float size, float rest, int index, int count, float chased)
    {
        int cell;
        Vector2 offset = Vector2.zero;
        float angle = rest, alpha = 1f;
        float time = sinceShown - index * secondDelay;
        if (chased >= 0f)
        {
            // 화들짝 놀라고, 갈수록 빠르게 날아간다. 두 마리면 서로 다른 쪽으로.
            float heading = count == 1 ? AwayAngle : Mathf.Lerp(80f, 35f, (float)index / (count - 1));
            float way = 380f * chased + 1500f * chased * chased;
            offset = new Vector2(Mathf.Cos(heading * Mathf.Deg2Rad), Mathf.Sin(heading * Mathf.Deg2Rad)) * way;
            int frame = (int)(chased * 30f);
            cell = frame < StartleCells ? StartleCell + frame : FlyCell + frame % FlyCells;
            angle = Mathf.Lerp(rest, heading - 90f, chased / 0.12f);
            alpha = 1f - Mathf.InverseLerp(goSeconds * 0.65f, goSeconds, chased);
        }
        else if (time < comeSeconds)
        {
            // 오른쪽 위에서 날아와, 반쯤 왔을 때부터 날개를 접으며 앉는다
            float t = Mathf.Max(0f, time);
            float left = Mathf.Pow(1f - Mathf.Clamp01(t / (comeSeconds * 0.8f)), 3f);   // 1이면 멀리, 0이면 제자리
            offset = new Vector2(300f * left, 70f * left + 26f * Mathf.Sin(Mathf.PI * left));
            float landing = t - comeSeconds / 2f;
            cell = landing < 0f ? FlyCell + (int)(t * 30f) % FlyCells : LandCell + Mathf.Min(LandCells - 1, (int)(landing * 30f));
            angle = Mathf.Lerp(rest, 80f, left * 2.2f);
            alpha = Mathf.Clamp01(time / 0.06f);
        }
        else
            cell = ((int)((time - comeSeconds) * 15f) + index * 5) % IdleCells;

        RawImage body = Next(bodies, ref used, "Bug", 0);
        body.texture = look.sheet;
        body.uvRect = CellRect(cell, Columns, Rows);
        body.color = new Color(1f, 1f, 1f, alpha);
        RectTransform rect = body.rectTransform;
        rect.sizeDelta = Vector2.one * (look.span * size);
        Quaternion turn = Quaternion.Euler(0f, 0f, angle);
        rect.localRotation = turn;
        rect.anchoredPosition = at + offset - (Vector2)(turn * new Vector3(0f, look.middle * size, 0f));
    }

    // 키를 가렸을 때는 벌레처럼 칸 크기를 따른다
    private Vector2 WindSize(Rect seat, bool onCount) => WindCell * (windSize * (onCount ? 1f : seat.height / KeySpotSize));

    // 한 자리에 부는 바람. 벌레보다 앞에 그린다.
    private void DrawWind(Rect seat, bool onCount, float since)
    {
        int cell = Mathf.Min(WindColumns * WindRows - 1, (int)(since / windSeconds * WindColumns * WindRows));
        RawImage wind = Next(winds, ref usedWinds, "Wind", bodies.Count);
        wind.texture = windSheet;
        wind.uvRect = CellRect(cell, WindColumns, WindRows);
        RectTransform rect = wind.rectTransform;
        rect.sizeDelta = WindSize(seat, onCount);
        rect.localRotation = Quaternion.Euler(0f, 0f, AwayAngle);
        rect.anchoredPosition = seat.center;
    }

    // 왼쪽 위부터 세는 칸의 자리
    private static Rect CellRect(int cell, int columns, int rows) =>
        new Rect((float)(cell % columns) / columns, 1f - (cell / columns + 1f) / rows, 1f / columns, 1f / rows);

    // 만들어 둔 그림을 앞에서부터 하나씩 꺼낸다. 모자라면 만든다. first: 이 목록의 그림이 몇 번째 자식부터인가
    private RawImage Next(List<RawImage> images, ref int count, string label, int first)
    {
        if (count == images.Count)
        {
            var made = new GameObject(label, typeof(RectTransform)).AddComponent<RawImage>();
            made.transform.SetParent(transform, false);
            made.transform.SetSiblingIndex(first + count);
            made.raycastTarget = false;
            images.Add(made);
        }
        RawImage image = images[count++];
        image.gameObject.SetActive(true);
        return image;
    }

    private Rect LocalRect(RectTransform target)
    {
        target.GetWorldCorners(corners);
        Vector2 min = transform.InverseTransformPoint(corners[0]);
        Vector2 max = min;
        for (int i = 1; i < corners.Length; i++)
        {
            Vector2 corner = transform.InverseTransformPoint(corners[i]);
            min = Vector2.Min(min, corner);
            max = Vector2.Max(max, corner);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }
}
